using Library.Application.Common;
using Library.Application.DTOs.Returns;

namespace Library.Application.Interfaces;

public interface IReturnService
{
    Task<ReturnResultDto> ProcessAsync(ReturnRequestDto request, int staffId, CancellationToken cancellationToken = default);
    Task<PagedResult<OpenReturnItemDto>> ListOpenAsync(OpenReturnQueryDto query, CancellationToken cancellationToken = default);
}
