using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>Persists day-one and every-three-day overdue reminders (BR-04/05, BR-33/34).</summary>
public sealed class OverdueProcessingService(
    LibraryDbContext db,
    IClock clock,
    ILogger<OverdueProcessingService> logger) : IOverdueProcessingService
{
    public async Task<int> ProcessAsync(CancellationToken cancellationToken = default)
    {
        var now = clock.UtcNow;
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, clock.LibraryTimeZone));
        var ids = await db.LoanItems.AsNoTracking()
            .Where(x => x.Status != DomainConstants.LoanItemStatuses.Closed && x.DueDate < today)
            .OrderBy(x => x.LoanItemId).Select(x => x.LoanItemId).ToListAsync(cancellationToken);

        var created = 0;
        foreach (var id in ids)
        {
            var candidate = await db.LoanItems.AsNoTracking().Where(x => x.LoanItemId == id)
                .Select(x => new { x.Loan.MemberId, x.CopyId, x.Copy.ResourceId }).SingleAsync(cancellationToken);
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""",
                [candidate.MemberId], cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""",
                [candidate.CopyId], cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "LoanItemId" FROM public."LoanItems" WHERE "LoanItemId" = {0} FOR UPDATE""",
                [id], cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""",
                [candidate.ResourceId], cancellationToken);

            var item = await db.LoanItems.Include(x => x.Loan)
                .SingleAsync(x => x.LoanItemId == id, cancellationToken);
            if (item.Status == DomainConstants.LoanItemStatuses.Closed || item.DueDate >= today)
            {
                await tx.RollbackAsync(cancellationToken);
                continue;
            }

            if (item.Status == DomainConstants.LoanItemStatuses.Active)
                item.Status = DomainConstants.LoanItemStatuses.Overdue;

            var daysOverdue = today.DayNumber - item.DueDate.DayNumber;
            var reminderDue = daysOverdue >= 1 && (daysOverdue - 1) % 3 == 0;
            if (reminderDue && item.ReturnCondition != DomainConstants.ReturnConditions.LostMissing)
            {
                var exists = await db.EmailNotifications.AnyAsync(x => x.Type == DomainConstants.EmailTypes.OverdueReminder &&
                    x.LoanItemId == id && x.ReminderDate == today, cancellationToken);
                if (!exists)
                {
                    // PostgreSQL unique-index arbitration makes duplicate concurrent job runs harmless.
                    created += await db.Database.ExecuteSqlInterpolatedAsync($"""
                        INSERT INTO public."EmailNotifications"
                            ("MemberId", "LoanItemId", "Type", "ReminderDate", "Status", "AttemptCount", "CreatedAt")
                        VALUES ({item.Loan.MemberId}, {id}, {DomainConstants.EmailTypes.OverdueReminder}, {today},
                            {DomainConstants.EmailStatuses.Pending}, {0}, {now})
                        ON CONFLICT DO NOTHING
                        """, cancellationToken);
                }
            }
            else
            {
            }
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }

        logger.LogInformation("Overdue processing completed for {LoanItemCount} candidates; created {ReminderCount} reminders.", ids.Count, created);
        return created;
    }
}
