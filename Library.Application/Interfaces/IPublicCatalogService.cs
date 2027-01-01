using Library.Application.Common;
using Library.Application.DTOs.Public;

namespace Library.Application.Interfaces;

/// <summary>
/// Read-only public catalog service (US-05, BR-29, BR-30, BR-34).
/// Exposes only non-archived resources and never returns private copy, shelf, member, or staff fields.
/// </summary>
public interface IPublicCatalogService
{
    Task<PagedResult<PublicCatalogItemDto>> SearchAsync(
        PublicCatalogQueryDto query,
        CancellationToken cancellationToken = default);

    Task<PublicCatalogDetailDto> GetByIdAsync(
        int resourceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PublicFilterOptionDto>> GetResourceTypesAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PublicFilterOptionDto>> GetSubjectCategoriesAsync(
        CancellationToken cancellationToken = default);
}
