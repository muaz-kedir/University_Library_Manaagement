using Library.Application.Common;
using Library.Application.DTOs.Resources;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages Resources bibliographic records, ResourceAuthors associations, and resource archiving
/// (US-06, US-08, BR-28, Addendum 2.2). Permanent deletion and physical copy management are deferred.
/// </summary>
public interface IResourceService
{
    Task<PagedResult<ResourceSummaryDto>> ListAsync(
        ResourceListQueryDto query,
        CancellationToken cancellationToken = default);

    Task<ResourceDetailDto> GetByIdAsync(
        int resourceId,
        CancellationToken cancellationToken = default);

    Task<ResourceDetailDto> CreateAsync(
        CreateResourceRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ResourceDetailDto> UpdateAsync(
        int resourceId,
        UpdateResourceRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ResourceDetailDto> ArchiveAsync(
        int resourceId,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        int resourceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResourceAuthorItemDto>> GetAuthorsAsync(
        int resourceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResourceAuthorItemDto>> AddAuthorAsync(
        int resourceId,
        AddResourceAuthorRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResourceAuthorItemDto>> ReplaceAuthorsAsync(
        int resourceId,
        ReplaceResourceAuthorsRequestDto request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResourceAuthorItemDto>> RemoveAuthorAsync(
        int resourceId,
        int authorId,
        CancellationToken cancellationToken = default);
}
