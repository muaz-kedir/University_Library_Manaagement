using Library.Application.Common;
using Library.Application.DTOs.Authors;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages Authors records (Schema §3.5). Authors.FullName is intentionally non-unique in the approved schema.
/// </summary>
public interface IAuthorService
{
    Task<PagedResult<AuthorResponseDto>> ListAsync(
        AuthorListQueryDto query,
        CancellationToken cancellationToken = default);

    Task<AuthorDetailResponseDto> GetByIdAsync(
        int authorId,
        CancellationToken cancellationToken = default);

    Task<AuthorResponseDto> CreateAsync(
        CreateAuthorRequestDto request,
        CancellationToken cancellationToken = default);

    Task<AuthorResponseDto> UpdateAsync(
        int authorId,
        UpdateAuthorRequestDto request,
        CancellationToken cancellationToken = default);
}
