using FluentValidation;
using Library.Application.Common;
using Library.Application.DTOs.Renewals;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>Staff-assisted renewal (BR-04, BR-06, BR-14, BR-15, BR-32).</summary>
public sealed class RenewalService(
    LibraryDbContext db,
    IClock clock,
    IValidator<RenewalRequestDto> requestValidator,
    IValidator<RenewalHistoryQueryDto> queryValidator,
    ILogger<RenewalService> logger) : IRenewalService
{
    public async Task<RenewalResultDto> ProcessAsync(int loanId, RenewalRequestDto request, int staffId,
        CancellationToken cancellationToken = default)
    {
        ValidateLoanId(loanId);
        await requestValidator.ValidateAndThrowAsync(request, cancellationToken);
        if (staffId <= 0)
            throw new UnauthorizedAppException("Invalid authentication token.");
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        // Resolve immutable ownership without tracking before taking the member-first lock.
        var target = await db.LoanItems.AsNoTracking()
            .Where(x => x.LoanId == loanId && x.LoanItemId == request.LoanItemId)
            .Select(x => new { x.Loan.MemberId, x.CopyId, x.Copy.ResourceId })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Loan item {request.LoanItemId} was not found in loan {loanId}.");

        // Compatible with checkout and status administration: member before copy before loan item.
        await db.Database.ExecuteSqlRawAsync(
            """SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""",
            [target.MemberId], cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""",
            [target.CopyId], cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """SELECT "LoanItemId" FROM public."LoanItems" WHERE "LoanItemId" = {0} FOR UPDATE""",
            [request.LoanItemId], cancellationToken);
        // Future reservation transactions must coordinate on this resource lock before queue changes.
        await db.Database.ExecuteSqlRawAsync(
            """SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""",
            [target.ResourceId], cancellationToken);

        // Read the decision state only after locks are granted; no earlier tracked loan state.
        var item = await db.LoanItems.Include(x => x.Loan).ThenInclude(x => x.Member)
            .ThenInclude(x => x.MemberCategory).Include(x => x.Copy)
            .SingleOrDefaultAsync(x => x.LoanId == loanId && x.LoanItemId == request.LoanItemId, cancellationToken)
            ?? throw new NotFoundException($"Loan item {request.LoanItemId} was not found in loan {loanId}.");

        var today = clock.LibraryToday;
        var now = clock.UtcNow;
        // If the two clock reads straddle library midnight, use the date of the recorded instant.
        var timestampDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, clock.LibraryTimeZone));
        if (today != timestampDate) today = timestampDate;
        var member = item.Loan.Member;
        var category = member.MemberCategory;
        var oldDueDate = item.DueDate;

        string? reason = request.Decision == DomainConstants.RenewalDecisions.Rejected
            ? request.RejectionReason!.Trim()
            : await EligibilityRejectionAsync(item, today, cancellationToken);

        DateOnly? newDueDate = null;
        if (reason is null)
        {
            newDueDate = oldDueDate.AddDays(category.LoanDurationDays);
            item.DueDate = newDueDate.Value;
            item.RenewalCount++;
        }

        var history = new RenewalRequest
        {
            LoanItemId = item.LoanItemId,
            RequestedAt = now,
            Decision = reason is null ? DomainConstants.RenewalDecisions.Approved : DomainConstants.RenewalDecisions.Rejected,
            RejectionReason = reason,
            OldDueDate = oldDueDate,
            NewDueDate = newDueDate,
            ProcessedBy = staffId
        };
        db.RenewalRequests.Add(history);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Processed renewal {RenewalId} for loan {LoanId}, item {LoanItemId}: {Decision} by staff {StaffId}.",
            history.RenewalId, loanId, item.LoanItemId, history.Decision, staffId);

        // Both decisions are successful audit operations, returned only after durable commit.
        return new RenewalResultDto
        {
            LoanId = loanId,
            Renewal = new RenewalHistoryDto
            {
                RenewalId = history.RenewalId, LoanItemId = history.LoanItemId,
                RequestedAt = history.RequestedAt, Decision = history.Decision,
                RejectionReason = history.RejectionReason, OldDueDate = history.OldDueDate,
                NewDueDate = history.NewDueDate, ProcessedBy = history.ProcessedBy
            },
            DueDate = item.DueDate, RenewalCount = item.RenewalCount, Status = item.Status
        };
    }

    private async Task<string?> EligibilityRejectionAsync(LoanItem item, DateOnly today, CancellationToken cancellationToken)
    {
        var member = item.Loan.Member;
        var category = member.MemberCategory;
        if (member.Status != DomainConstants.MemberStatuses.Active)
            return $"Member is {member.Status}.";
        if (item.Status == DomainConstants.LoanItemStatuses.Overdue ||
            (item.Status != DomainConstants.LoanItemStatuses.Closed && item.DueDate < today))
            return "Loan item is overdue.";
        if (item.Status != DomainConstants.LoanItemStatuses.Active)
            return "Loan item is no longer Active.";
        if (item.Copy.Status != DomainConstants.CopyStatuses.Borrowed)
            return $"Physical copy is {item.Copy.Status}.";

        if (await db.LoanItems.AnyAsync(x => x.Loan.MemberId == member.MemberId &&
                x.LoanItemId != item.LoanItemId && x.Status != DomainConstants.LoanItemStatuses.Closed &&
                (x.Status == DomainConstants.LoanItemStatuses.Overdue || x.DueDate < today), cancellationToken))
            return "Member has another overdue loan.";
        if (!category.RenewalAllowed)
            return "Member category does not permit renewal.";
        if (item.RenewalCount >= category.MaxRenewals)
            return "Maximum renewal count has been reached.";
        if (await db.Reservations.AnyAsync(x => x.ResourceId == item.Copy.ResourceId &&
                x.MemberId != member.MemberId && x.Status == DomainConstants.ReservationStatuses.Waiting, cancellationToken))
            return "Resource has pending reservations";

        return null;
    }

    public async Task<PagedResult<RenewalHistoryDto>> ListAsync(int loanId, RenewalHistoryQueryDto query,
        CancellationToken cancellationToken = default)
    {
        ValidateLoanId(loanId);
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);
        if (!await db.Loans.AnyAsync(x => x.LoanId == loanId, cancellationToken))
            throw new NotFoundException($"Loan {loanId} was not found.");

        var history = db.RenewalRequests.AsNoTracking().Where(x => x.LoanItem.LoanId == loanId);
        var count = await history.CountAsync(cancellationToken);
        var offset = (long)(query.Page - 1) * query.PageSize;
        var items = offset >= count ? new List<RenewalHistoryDto>() : await history
            .OrderByDescending(x => x.RequestedAt).ThenByDescending(x => x.RenewalId)
            .Skip((int)offset).Take(query.PageSize)
            .Select(x => new RenewalHistoryDto
            {
                RenewalId = x.RenewalId, LoanItemId = x.LoanItemId, RequestedAt = x.RequestedAt,
                Decision = x.Decision, RejectionReason = x.RejectionReason, OldDueDate = x.OldDueDate,
                NewDueDate = x.NewDueDate, ProcessedBy = x.ProcessedBy
            }).ToListAsync(cancellationToken);
        return new PagedResult<RenewalHistoryDto> { Items = items, TotalCount = count, Page = query.Page, PageSize = query.PageSize };
    }

    private static void ValidateLoanId(int loanId)
    {
        if (loanId <= 0) throw new RequestValidationException("LoanId", "LoanId must be greater than 0.");
    }
}
