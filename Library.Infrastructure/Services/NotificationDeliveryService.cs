using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>Validates and delivers persisted notifications with a bounded three-attempt limit.</summary>
public sealed class NotificationDeliveryService(
    LibraryDbContext db,
    IEmailSender sender,
    IClock clock,
    ILogger<NotificationDeliveryService> logger) : INotificationService
{
    private sealed record Candidate(int Id, int MemberId, int? TargetMemberId, int? CopyId, int? LoanItemId, int? ResourceId, int? ReservationId);

    public async Task<int> ProcessPendingAsync(CancellationToken cancellationToken = default)
    {
        // Snapshot IDs once so one failed row is attempted at most once in this invocation.
        var candidates = await db.EmailNotifications.AsNoTracking()
            .Where(x => x.Status == DomainConstants.EmailStatuses.Pending)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.EmailId)
            .Select(x => new Candidate(x.EmailId, x.MemberId,
                x.Type == DomainConstants.EmailTypes.OverdueReminder ? x.LoanItem!.Loan.MemberId : x.Reservation!.MemberId,
                x.Type == DomainConstants.EmailTypes.OverdueReminder ? x.LoanItem!.CopyId : x.Reservation!.AllocatedCopyId,
                x.LoanItemId,
                x.Type == DomainConstants.EmailTypes.OverdueReminder ? x.LoanItem!.Copy.ResourceId : x.Reservation!.ResourceId,
                x.ReservationId))
            .ToListAsync(cancellationToken);
        var processed = 0;
        foreach (var candidate in candidates)
            if (await ProcessOneAsync(candidate, cancellationToken)) processed++;
        return processed;
    }

    private async Task<bool> ProcessOneAsync(Candidate candidate, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var memberIds = new[] { candidate.MemberId, candidate.TargetMemberId }.Where(x => x.HasValue).Select(x => x!.Value).Distinct().Order().ToArray();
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
            return false;
        }

        var notification = await db.EmailNotifications
            .Include(x => x.Member)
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
            logger.LogInformation("Notification {EmailId} suppressed because its target is no longer eligible.", candidate.Id);
            return true;
        }

        if (notification.AttemptCount >= DomainConstants.MaxEmailAttempts)
        {
            notification.Status = DomainConstants.EmailStatuses.Failed;
            notification.LastError = "Delivery attempt limit reached.";
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        var nextAttempt = notification.AttemptCount + 1;
        try
        {
            await sender.SendAsync(NotificationMessageFactory.Create(notification), cancellationToken);
            notification.AttemptCount = nextAttempt;
            notification.Status = DomainConstants.EmailStatuses.Sent;
            notification.SentAt = clock.UtcNow;
            notification.LastError = null;
            logger.LogInformation("Notification {EmailId} delivered on attempt {AttemptCount}.", candidate.Id, nextAttempt);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            notification.AttemptCount = nextAttempt;
            notification.LastError = Truncate($"SMTP delivery failed ({ex.GetType().Name}).");
            notification.Status = nextAttempt >= DomainConstants.MaxEmailAttempts
                ? DomainConstants.EmailStatuses.Failed
                : DomainConstants.EmailStatuses.Pending;
            logger.LogWarning("Notification {EmailId} delivery attempt {AttemptCount} failed.", candidate.Id, nextAttempt);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private string? GetSuppressionReason(Library.Domain.Entities.EmailNotification notification)
    {
        return notification.Type switch
        {
            DomainConstants.EmailTypes.OverdueReminder when notification.LoanItem is null
                => "loan item target is missing",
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
