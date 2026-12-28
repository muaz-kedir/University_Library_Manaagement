using FluentValidation;
using Library.Application.Common;
using Library.Application.DTOs.Overdue;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Infrastructure.Services;

/// <summary>Read-only overdue loans listing with derived overdue days, no fines (US-17 AC3, BR-24).</summary>
public sealed class OverdueQueryService(
    LibraryDbContext db,
    IClock clock,
    IValidator<OverdueQueryDto> queryValidator) : IOverdueQueryService
{
    public async Task<PagedResult<OverdueLoanItemDto>> ListAsync(OverdueQueryDto query, CancellationToken cancellationToken = default)
    {
        await queryValidator.ValidateAndThrowAsync(query, cancellationToken);

        var today = clock.LibraryToday;
        var items = db.LoanItems.AsNoTracking()
            .Where(x => x.Status != DomainConstants.LoanItemStatuses.Closed
                        && (x.Status == DomainConstants.LoanItemStatuses.Overdue || x.DueDate < today));

        if (query.MemberCategoryId.HasValue)
        {
            items = items.Where(x => x.Loan.Member.MemberCategoryId == query.MemberCategoryId.Value);
        }

        var totalCount = await items.CountAsync(cancellationToken);

        var sortByDueDate = string.Equals(query.SortBy?.Trim(), "dueDate", StringComparison.OrdinalIgnoreCase);
        var ascending = string.Equals(query.SortDirection?.Trim(), "asc", StringComparison.OrdinalIgnoreCase);

        // OverdueDays = today - DueDate, so OverdueDays DESC == DueDate ASC and OverdueDays ASC == DueDate DESC.
        var orderByDueDateAsc = sortByDueDate ? ascending : !ascending;
        var ordered = orderByDueDateAsc
            ? items.OrderBy(x => x.DueDate).ThenBy(x => x.LoanItemId)
            : items.OrderByDescending(x => x.DueDate).ThenBy(x => x.LoanItemId);

        var offset = (long)(query.Page - 1) * query.PageSize;
        var rows = offset >= totalCount
            ? new List<OverdueLoanItemDto>()
            : await ordered
                .Skip((int)offset)
                .Take(query.PageSize)
                .Select(x => new OverdueLoanItemDto
                {
                    LoanId = x.LoanId,
                    LoanItemId = x.LoanItemId,
                    MemberId = x.Loan.MemberId,
                    MemberName = x.Loan.Member.FullName,
                    MemberIdType = x.Loan.Member.IdType,
                    MemberIdNumber = x.Loan.Member.IdNumber,
                    MemberCategoryId = x.Loan.Member.MemberCategoryId,
                    MemberCategoryName = x.Loan.Member.MemberCategory.CategoryName,
                    CopyId = x.CopyId,
                    Barcode = x.Copy.Barcode,
                    ResourceId = x.Copy.ResourceId,
                    ResourceTitle = x.Copy.Resource.Title,
                    DueDate = x.DueDate,
                    RenewalCount = x.RenewalCount,
                    Status = x.Status
                })
                .ToListAsync(cancellationToken);

        var results = rows
            .Select(x => x with { OverdueDays = Math.Max(0, today.DayNumber - x.DueDate.DayNumber) })
            .ToList();

        return new PagedResult<OverdueLoanItemDto>
        {
            Items = results,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        };
    }
}
