using Library.Application.Common;
using Library.Application.DTOs.Copies;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages individual physical copies of library resources (US-07, BR-09, BR-10, BR-11, BR-21).
/// Direct status mutation is intentionally disallowed; status transitions occur only through
/// circulation, resolution, and lifecycle workflows.
/// </summary>
public interface ICopyService
{
    Task<PagedResult<CopyResponseDto>> ListAsync(
        CopyListQueryDto query,
        CancellationToken cancellationToken = default);

    Task<CopyResponseDto> GetByIdAsync(
        int copyId,
        CancellationToken cancellationToken = default);

    Task<ResourceCopiesResponseDto> ListByResourceAsync(
        int resourceId,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<CopyResponseDto> CreateAsync(
        int resourceId,
        CreateCopyRequestDto request,
        CancellationToken cancellationToken = default);

    Task<CopyResponseDto> UpdateAsync(
        int copyId,
        UpdateCopyRequestDto request,
        CancellationToken cancellationToken = default);
}
