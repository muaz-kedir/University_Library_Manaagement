using System.Data;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>
/// Validates and delivers persisted email notifications using a three-phase workflow:
/// 1) claim via PostgreSQL session advisory lock and validate target state in a short transaction,
/// 2) send SMTP outside all database transactions and table row locks,
/// 3) record Sent/Pending/Failed outcome in a short transaction.
/// Preserves the exact 18-table schema while preventing concurrent duplicate sends and lock contention.
/// </summary>
public sealed class NotificationDeliveryService(
    LibraryDbContext db,
    IEmailSender sender,
    IClock clock,
    ILogger<NotificationDeliveryService> logger) : INotificationService
{
    // Stable 32-bit advisory lock namespace ("ULMS" notification delivery).
    private const int AdvisoryLockNamespace = 0x554C4D53;
    private static readonly TimeSpan PostSendCommitTimeout = TimeSpan.FromSeconds(10);

    private sealed record Candidate(
        int Id,
        int MemberId,
        int? TargetMemberId,
        int? CopyId,
        int? LoanItemId,
        int? ResourceId,
        int? ReservationId);

    private sealed record PreparedSend(int NextAttempt, EmailMessage Message);

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        // Snapshot IDs once so each pending notification is attempted at most once per pass.
        var candidates = await db.EmailNotifications.AsNoTracking()
            .Where(x => x.Status == DomainConstants.EmailStatuses.Pending)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.EmailId)
            .Select(x => new Candidate(
                x.EmailId,
                x.MemberId,
                x.Type == DomainConstants.EmailTypes.OverdueReminder ? x.LoanItem!.Loan.MemberId : x.Reservation!.MemberId,
                x.Type == DomainConstants.EmailTypes.OverdueReminder ? x.LoanItem!.CopyId : x.Reservation!.AllocatedCopyId,
                x.LoanItemId,
                x.Type == DomainConstants.EmailTypes.OverdueReminder ? x.LoanItem!.Copy.ResourceId : x.Reservation!.ResourceId,
                x.ReservationId))
            .ToListAsync(cancellationToken);

        var processed = 0;
        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                if (await ProcessOneAsync(candidate, cancellationToken))
                    processed++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                db.ChangeTracker.Clear();
                logger.LogError(ex, "Unexpected failure while processing notification {EmailId}; continuing with remaining notifications.", candidate.Id);
            }
        }

        return processed;
    }

    private async Task<bool> ProcessOneAsync(Candidate candidate, CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
            await db.Database.OpenConnectionAsync(cancellationToken);

        var lockAcquired = false;
        try
        {
            // Session-level advisory lock prevents concurrent workers from claiming the same EmailId
            // without holding table row locks during SMTP I/O. Automatically released if the connection drops.
            lockAcquired = await db.Database.SqlQueryRaw<bool>(
                """SELECT pg_try_advisory_lock({0}, {1}) AS "Value" """,
                AdvisoryLockNamespace, candidate.Id)
                .SingleAsync(cancellationToken);

            if (!lockAcquired)
                return false;

            var prepared = await PrepareNotificationAsync(candidate, cancellationToken);
            if (prepared is null)
                return false;

            // Phase 2: Perform outbound SMTP I/O strictly outside any PostgreSQL transaction or row lock.
            Exception? deliveryFailure = null;
            try
            {
                await sender.SendAsync(prepared.Message, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                deliveryFailure = ex;
            }

            // Phase 3: Record outcome in a short, separate transaction using a bounded non-shutdown token
            // so an accepted SMTP send is still committed as Sent if shutdown races just after SendAsync returns.
            await RecordOutcomeAsync(candidate.Id, prepared.NextAttempt, deliveryFailure);
            return true;
        }
        finally
        {
            db.ChangeTracker.Clear();
            if (lockAcquired)
            {
                await TryReleaseAdvisoryLockAsync(candidate.Id);
            }
            if (openedHere && connection.State == ConnectionState.Open)
            {
                await db.Database.CloseConnectionAsync();
            }
        }
    }

    private async Task<PreparedSend?> PrepareNotificationAsync(Candidate candidate, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Global lock order: Members (ASC) -> Copies -> LoanItems -> Resources -> Reservations -> EmailNotifications.
        var memberIds = new[] { candidate.MemberId, candidate.TargetMemberId }
            .Where(x => x.HasValue)
            .Select(x => x!.Value)
            .Distinct()
            .OrderBy(x => x)
            .ToArray();
        foreach (var memberId in memberIds)
            await db.Database.ExecuteSqlRawAsync("""SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""", [memberId], cancellationToken);
        if (candidate.CopyId.HasValue)
            await db.Database.ExecuteSqlRawAsync("""SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""", [candidate.CopyId.Value], cancellationToken);
        if (candidate.LoanItemId.HasValue)
            await db.Database.ExecuteSqlRawAsync("""SELECT "LoanItemId" FROM public."LoanItems" WHERE "LoanItemId" = {0} FOR UPDATE""", [candidate.LoanItemId.Value], cancellationToken);
        if (candidate.ResourceId.HasValue)
            await db.Database.ExecuteSqlRawAsync("""SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""", [candidate.ResourceId.Value], cancellationToken);
        if (candidate.ReservationId.HasValue)
            await db.Database.ExecuteSqlRawAsync("""SELECT "ReservationId" FROM public."Reservations" WHERE "ReservationId" = {0} FOR UPDATE""", [candidate.ReservationId.Value], cancellationToken);

        var lockedId = await db.Database.SqlQueryRaw<int>("""
            SELECT "EmailId" AS "Value"
            FROM public."EmailNotifications"
            WHERE "EmailId" = {0} AND "Status" = 'Pending'
            LIMIT 1
            FOR UPDATE SKIP LOCKED
            """, candidate.Id).SingleOrDefaultAsync(cancellationToken);
        if (lockedId == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        // Eagerly load Loan alongside Copy -> Resource so OverdueReminder validation never dereferences null Loan.
        var notification = await db.EmailNotifications
            .Include(x => x.Member)
            .Include(x => x.LoanItem).ThenInclude(x => x!.Loan)
            .Include(x => x.LoanItem).ThenInclude(x => x!.Copy).ThenInclude(x => x.Resource)
            .Include(x => x.Reservation).ThenInclude(x => x!.Resource)
            .SingleAsync(x => x.EmailId == lockedId, cancellationToken);

        var suppression = GetSuppressionReason(notification);
        if (suppression is not null)
        {
            notification.Status = DomainConstants.EmailStatuses.Failed;
            notification.LastError = Truncate($"Not sent: {suppression}");
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogInformation("Notification {EmailId} suppressed: {Reason}.", candidate.Id, suppression);
            return null;
        }

        if (notification.AttemptCount >= DomainConstants.MaxEmailAttempts)
        {
            notification.Status = DomainConstants.EmailStatuses.Failed;
            notification.LastError = "Delivery attempt limit reached.";
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var message = NotificationMessageFactory.Create(notification, clock.LibraryTimeZone);
        var nextAttempt = notification.AttemptCount + 1;

        // Release all table row locks before starting outbound SMTP communication.
        await transaction.CommitAsync(cancellationToken);
        return new PreparedSend(nextAttempt, message);
    }

    private async Task RecordOutcomeAsync(int emailId, int nextAttempt, Exception? deliveryFailure)
    {
        using var cts = new CancellationTokenSource(PostSendCommitTimeout);
        db.ChangeTracker.Clear();

        await using var transaction = await db.Database.BeginTransactionAsync(cts.Token);
        var notification = await db.EmailNotifications
            .FromSqlInterpolated($"""SELECT * FROM public."EmailNotifications" WHERE "EmailId" = {emailId} FOR UPDATE""")
            .SingleOrDefaultAsync(cts.Token);

        if (notification is null || notification.Status != DomainConstants.EmailStatuses.Pending)
        {
            await transaction.RollbackAsync(cts.Token);
            return;
        }

        if (deliveryFailure is null)
        {
            notification.AttemptCount = nextAttempt;
            notification.Status = DomainConstants.EmailStatuses.Sent;
            notification.SentAt = clock.UtcNow;
            notification.LastError = null;
            logger.LogInformation("Notification {EmailId} delivered on attempt {AttemptCount}.", emailId, nextAttempt);
        }
        else
        {
            notification.AttemptCount = nextAttempt;
            notification.SentAt = null;
            notification.LastError = Truncate($"SMTP delivery failed ({deliveryFailure.GetType().Name}).");
            notification.Status = nextAttempt >= DomainConstants.MaxEmailAttempts
                ? DomainConstants.EmailStatuses.Failed
                : DomainConstants.EmailStatuses.Pending;
            logger.LogWarning("Notification {EmailId} delivery attempt {AttemptCount} failed ({ErrorType}).",
                emailId, nextAttempt, deliveryFailure.GetType().Name);
        }

        await db.SaveChangesAsync(cts.Token);
        await transaction.CommitAsync(cts.Token);
    }

    private async Task TryReleaseAdvisoryLockAsync(int emailId)
    {
        try
        {
            using var unlockCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await db.Database.SqlQueryRaw<bool>(
                """SELECT pg_advisory_unlock({0}, {1}) AS "Value" """,
                AdvisoryLockNamespace, emailId)
                .SingleAsync(unlockCts.Token);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not explicitly release advisory lock for notification {EmailId}; closing connection will release it.", emailId);
        }
    }

    private string? GetSuppressionReason(EmailNotification notification)
    {
        return notification.Type switch
        {
            DomainConstants.EmailTypes.OverdueReminder when notification.LoanItem is null
                => "loan item target is missing",
            DomainConstants.EmailTypes.OverdueReminder when notification.LoanItem!.Loan is null
                => "loan target is missing",
            DomainConstants.EmailTypes.OverdueReminder when notification.LoanItem!.Loan.MemberId != notification.MemberId
                => "member does not match loan item",
            DomainConstants.EmailTypes.OverdueReminder when notification.LoanItem!.Status == DomainConstants.LoanItemStatuses.Closed
                || notification.LoanItem.ReturnCondition == DomainConstants.ReturnConditions.LostMissing
                || notification.LoanItem.DueDate >= clock.LibraryToday
                => "loan item is no longer overdue and open",
            DomainConstants.EmailTypes.HoldAvailable when notification.Reservation is null
                => "reservation target is missing",
            DomainConstants.EmailTypes.HoldAvailable when notification.Reservation!.MemberId != notification.MemberId
                => "member does not match reservation",
            DomainConstants.EmailTypes.HoldAvailable when notification.Reservation!.Status != DomainConstants.ReservationStatuses.Allocated
                => "reservation is no longer allocated",
            DomainConstants.EmailTypes.HoldExpired when notification.Reservation is null
                => "reservation target is missing",
            DomainConstants.EmailTypes.HoldExpired when notification.Reservation!.MemberId != notification.MemberId
                => "member does not match reservation",
            DomainConstants.EmailTypes.HoldExpired when notification.Reservation!.Status != DomainConstants.ReservationStatuses.Expired
                => "reservation has not expired",
            DomainConstants.EmailTypes.OverdueReminder or DomainConstants.EmailTypes.HoldAvailable or DomainConstants.EmailTypes.HoldExpired
                => null,
            _ => "notification type is invalid"
        };
    }

    private static string Truncate(string value) => value.Length <= 300 ? value : value[..300];
}
