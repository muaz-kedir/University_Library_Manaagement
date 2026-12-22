using FluentValidation;
using Library.Application.Common;
using Library.Application.DTOs.Returns;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>Staff-assisted item closure and return-triggered allocation (US-13, BR-17/18/20-25).</summary>
public sealed class ReturnService(
    LibraryDbContext db,
    IClock clock,
    IValidator<ReturnRequestDto> requestValidator,
    IValidator<OpenReturnQueryDto> queryValidator,
    ILogger<ReturnService> logger) : IReturnService
{
    public async Task<PagedResult<OpenReturnItemDto>> ListOpenAsync(OpenReturnQueryDto query,
        CancellationToken cancellationToken = default)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var items = db.LoanItems.AsNoTracking().Where(x => x.Status == DomainConstants.LoanItemStatuses.Active ||
            x.Status == DomainConstants.LoanItemStatuses.Overdue);
        if (query.MemberId.HasValue) items = items.Where(x => x.Loan.MemberId == query.MemberId);
        if (query.CopyId.HasValue) items = items.Where(x => x.CopyId == query.CopyId);
        if (query.LoanItemId.HasValue) items = items.Where(x => x.LoanItemId == query.LoanItemId);
        if (!string.IsNullOrWhiteSpace(query.IdType))
        {
            var idType = query.IdType.Trim();
            items = items.Where(x => x.Loan.Member.IdType == idType);
        }
        if (!string.IsNullOrWhiteSpace(query.IdNumber))
        {
            var pattern = ContainsPattern(query.IdNumber.Trim());
            items = items.Where(x => EF.Functions.ILike(x.Loan.Member.IdNumber, pattern, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(query.Barcode))
        {
            var pattern = ContainsPattern(query.Barcode.Trim());
            items = items.Where(x => x.Copy.Barcode != null && EF.Functions.ILike(x.Copy.Barcode, pattern, "\\"));
        }
        if (!string.IsNullOrWhiteSpace(query.ResourceTitle))
        {
            var pattern = ContainsPattern(query.ResourceTitle.Trim());
            items = items.Where(x => EF.Functions.ILike(x.Copy.Resource.Title, pattern, "\\"));
        }

        var count = await items.CountAsync(cancellationToken);
        var offset = (long)(query.Page - 1) * query.PageSize;
        var rows = offset >= count ? new List<OpenReturnItemDto>() : await items.OrderBy(x => x.LoanItemId)
            .Skip((int)offset).Take(query.PageSize).Select(x => new OpenReturnItemDto
            {
                LoanId = x.LoanId, LoanItemId = x.LoanItemId, MemberId = x.Loan.MemberId,
                MemberName = x.Loan.Member.FullName, MemberIdType = x.Loan.Member.IdType,
                MemberIdNumber = x.Loan.Member.IdNumber, CopyId = x.CopyId, Barcode = x.Copy.Barcode,
                ResourceId = x.Copy.ResourceId, ResourceTitle = x.Copy.Resource.Title,
                CheckoutAt = x.Loan.CheckoutAt, DueDate = x.DueDate, RenewalCount = x.RenewalCount, Status = x.Status
            }).ToListAsync(cancellationToken);
        var today = clock.LibraryToday;
        return new PagedResult<OpenReturnItemDto>
        {
            Items = rows.Select(x => x with { OverdueDays = OverdueDays(today, x.DueDate) }).ToList(),
            Page = query.Page, PageSize = query.PageSize, TotalCount = count
        };
    }

    public async Task<ReturnResultDto> ProcessAsync(ReturnRequestDto request, int staffId,
        CancellationToken cancellationToken = default)
    {
        await requestValidator.ValidateAndThrowAsync(request, cancellationToken);
        if (staffId <= 0) throw new UnauthorizedAppException("Invalid authentication token.");

        // Retry only when a new waiting member appeared during lock acquisition. No writes or tracked
        // entities are created before this check, so retries never replay an applied return.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            var target = await db.LoanItems.AsNoTracking().Where(x => x.LoanItemId == request.LoanItemId)
                .Select(x => new { x.Loan.MemberId, x.CopyId, x.Copy.ResourceId }).SingleOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException($"Loan item {request.LoanItemId} was not found.");

            var good = request.ReturnCondition == DomainConstants.ReturnConditions.Good;
            var queue = db.Reservations.Where(x => x.ResourceId == target.ResourceId &&
                x.Status == DomainConstants.ReservationStatuses.Waiting);
            var members = good ? await queue.AsNoTracking().Select(x => x.MemberId).Distinct().ToListAsync(cancellationToken)
                : new List<int>();
            members.Add(target.MemberId);
            var lockedMembers = members.Distinct().OrderBy(x => x).ToArray();

            // All involved members first (including potential notification recipients), then copy,
            // item, resource and reservation rows. Never acquire a new member after the resource.
            foreach (var memberId in lockedMembers)
                await db.Database.ExecuteSqlRawAsync(
                    """SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""", [memberId], cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""", [target.CopyId], cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "LoanItemId" FROM public."LoanItems" WHERE "LoanItemId" = {0} FOR UPDATE""", [request.LoanItemId], cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""", [target.ResourceId], cancellationToken);

            if (good)
            {
                await db.Database.ExecuteSqlRawAsync(
                    """SELECT "ReservationId" FROM public."Reservations" WHERE "ResourceId" = {0} AND "Status" = {1} ORDER BY "ReservationId" FOR UPDATE""",
                    [target.ResourceId, DomainConstants.ReservationStatuses.Waiting], cancellationToken);
                if (await queue.AsNoTracking().AnyAsync(x => !lockedMembers.Contains(x.MemberId), cancellationToken))
                {
                    logger.LogWarning(
                        "Reservation queue changed during return processing for loan item {LoanItemId}; rolling back attempt {Attempt}/5 to retry.",
                        request.LoanItemId, attempt + 1);
                    await tx.RollbackAsync(cancellationToken);
                    continue;
                }
            }

            var item = await db.LoanItems.Include(x => x.Copy).Include(x => x.Loan)
                .SingleAsync(x => x.LoanItemId == request.LoanItemId, cancellationToken);
            if (item.Status is not (DomainConstants.LoanItemStatuses.Active or DomainConstants.LoanItemStatuses.Overdue)
                || item.ReturnedAt.HasValue)
            {
                logger.LogWarning(
                    "Rejected return for loan item {LoanItemId} by staff {StaffId}: item already closed or returned.",
                    request.LoanItemId, staffId);
                throw new ConflictException("Loan item has already been closed or returned.");
            }
            if (item.Copy.Status != DomainConstants.CopyStatuses.Borrowed)
            {
                logger.LogWarning(
                    "Rejected return for loan item {LoanItemId} (copy {CopyId}) by staff {StaffId}: copy status is {CopyStatus}.",
                    request.LoanItemId, item.CopyId, staffId, item.Copy.Status);
                throw new ConflictException("Physical copy is not in the Borrowed state.");
            }

            var now = clock.UtcNow;
            var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, clock.LibraryTimeZone));
            item.Status = DomainConstants.LoanItemStatuses.Closed;
            item.ReturnedAt = now;
            item.ReturnedBy = staffId;
            item.ReturnCondition = request.ReturnCondition;
            item.ReturnNote = string.IsNullOrWhiteSpace(request.ReturnNote) ? null : request.ReturnNote.Trim();
            item.OverdueDays = OverdueDays(today, item.DueDate);

            ReturnAllocationDto? allocation = null;
            if (good)
            {
                allocation = await AllocateNextAsync(queue, item.Copy, now, cancellationToken);
                item.Copy.Status = allocation is null ? DomainConstants.CopyStatuses.Available : DomainConstants.CopyStatuses.Reserved;
            }
            else
                item.Copy.Status = request.ReturnCondition == DomainConstants.ReturnConditions.Damaged
                    ? DomainConstants.CopyStatuses.Damaged : DomainConstants.CopyStatuses.Lost;

            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            logger.LogInformation(
                "Processed return for loan {LoanId}, item {LoanItemId}, copy {CopyId}: condition {ReturnCondition}, copy status {CopyStatus}, overdue days {OverdueDays}, allocated reservation {ReservationId}, staff {StaffId}.",
                item.LoanId, item.LoanItemId, item.CopyId, item.ReturnCondition, item.Copy.Status, item.OverdueDays.Value, allocation?.ReservationId, staffId);
            return new ReturnResultDto
            {
                LoanId = item.LoanId, LoanItemId = item.LoanItemId, MemberId = item.Loan.MemberId,
                CopyId = item.CopyId, ResourceId = item.Copy.ResourceId, ReturnCondition = item.ReturnCondition,
                ReturnNote = item.ReturnNote, ReturnedAt = now, ReturnedBy = staffId, DueDate = item.DueDate,
                OverdueDays = item.OverdueDays.Value, Status = item.Status, CopyStatus = item.Copy.Status,
                Allocation = allocation
            };
        }
        logger.LogWarning(
            "Aborted return for loan item {LoanItemId} by staff {StaffId}: reservation queue changed across all 5 retry attempts.",
            request.LoanItemId, staffId);
        throw new ConflictException("Reservation queue changed during return processing. Please retry.");
    }

    private async Task<ReturnAllocationDto?> AllocateNextAsync(IQueryable<Reservation> queue, Copy copy,
        DateTime now, CancellationToken cancellationToken)
    {
        // Queue and all candidate members are locked by the caller; only current Active members qualify.
        var next = await queue.Where(x => x.Member.Status == DomainConstants.MemberStatuses.Active)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.ReservationId).FirstOrDefaultAsync(cancellationToken);
        if (next is null) return null;
        var period = await db.LibrarySettings.AsNoTracking().Where(x => x.SettingId == DomainConstants.SingletonSettingId)
            .Select(x => (int?)x.CollectionPeriodHours).SingleOrDefaultAsync(cancellationToken)
            ?? throw new ConflictException("Library collection period is not configured.");
        var deadline = now.AddHours(period);
        next.Status = DomainConstants.ReservationStatuses.Allocated;
        next.AllocatedCopyId = copy.CopyId;
        next.AllocatedAt = now;
        next.CollectionDeadline = deadline;

        var existing = await db.EmailNotifications.AsNoTracking().SingleOrDefaultAsync(x =>
            x.ReservationId == next.ReservationId && x.Type == DomainConstants.EmailTypes.HoldAvailable, cancellationToken);
        if (existing is null)
            db.EmailNotifications.Add(new EmailNotification
            {
                MemberId = next.MemberId, ReservationId = next.ReservationId,
                Type = DomainConstants.EmailTypes.HoldAvailable, Status = DomainConstants.EmailStatuses.Pending,
                AttemptCount = 0, CreatedAt = now
            });
        else if (existing.MemberId != next.MemberId)
            throw new ConflictException("Existing hold notification does not match the reservation member.");
        return new ReturnAllocationDto(next.ReservationId, next.MemberId, copy.CopyId, now, deadline);
    }

    private static string ContainsPattern(string term)
        => $"%{term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_")}%";

    private static int OverdueDays(DateOnly today, DateOnly dueDate) => Math.Max(0, today.DayNumber - dueDate.DayNumber);
}
