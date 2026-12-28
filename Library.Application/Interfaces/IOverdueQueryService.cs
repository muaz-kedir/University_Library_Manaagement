using Library.Application.Common;
using Library.Application.DTOs.Overdue;

namespace Library.Application.Interfaces;

/// <summary>Read-only query service for overdue loans list (US-17 AC3, BR-24).</summary>
public interface IOverdueQueryService
{
    Task<PagedResult<OverdueLoanItemDto>> ListAsync(OverdueQueryDto query, CancellationToken cancellationToken = default);
}
