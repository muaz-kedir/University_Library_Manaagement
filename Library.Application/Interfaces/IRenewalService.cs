using Library.Application.Common;
using Library.Application.DTOs.Renewals;

namespace Library.Application.Interfaces;

public interface IRenewalService
{
    Task<RenewalResultDto> ProcessAsync(int loanId, RenewalRequestDto request, int staffId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<RenewalHistoryDto>> ListAsync(int loanId, RenewalHistoryQueryDto query,
        CancellationToken cancellationToken = default);
}
