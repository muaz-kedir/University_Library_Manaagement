using Library.Application.Common;
using Library.Application.DTOs.Public;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Infrastructure.Services;

/// <summary>
/// Read-only public catalog implementation (US-05, BR-29, BR-30, BR-34).
/// Projects directly to public DTOs so private columns (ShelfLocation, CopyId, Barcode,
/// member data, staff data) are never even fetched from PostgreSQL.
/// </summary>
public sealed class PublicCatalogService : IPublicCatalogService
{
    private const string AvailableLabel = "Available";
    private const string NotAvailableLabel = "Not available";

    private readonly LibraryDbContext _db;

    public PublicCatalogService(LibraryDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<PublicCatalogItemDto>> SearchAsync(
        PublicCatalogQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var resources = _db.Resources
            .AsNoTracking()
            .Where(r => r.Status == DomainConstants.ResourceStatuses.Active);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            resources = resources.Where(r =>
                r.Title.ToLower().Contains(term) ||
                r.ResourceAuthors.Any(ra => ra.Author.FullName.ToLower().Contains(term)));
        }

        if (query.ResourceTypeId.HasValue)
        {
            resources = resources.Where(r => r.ResourceTypeId == query.ResourceTypeId.Value);
        }

        if (query.SubjectCategoryId.HasValue)
        {
            resources = resources.Where(r => r.SubjectCategoryId == query.SubjectCategoryId.Value);
        }

        var totalCount = await resources.CountAsync(cancellationToken);

        var items = await resources
            .OrderBy(r => r.Title)
            .ThenBy(r => r.ResourceId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new PublicCatalogItemDto
            {
                ResourceId = r.ResourceId,
                Title = r.Title,
                Authors = r.ResourceAuthors
                    .OrderBy(ra => ra.AuthorOrder)
                    .Select(ra => ra.Author.FullName)
                    .ToList(),
                ResourceTypeName = r.ResourceType.TypeName,
                SubjectCategoryName = r.SubjectCategory.SubjectName,
                PublicationYear = r.PublicationYear,
                CoverImagePath = r.CoverImagePath,
                AvailabilityStatus = r.Copies.Any(c => c.Status == DomainConstants.CopyStatuses.Available)
                    ? AvailableLabel
                    : NotAvailableLabel
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<PublicCatalogItemDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<PublicCatalogDetailDto> GetByIdAsync(
        int resourceId,
        CancellationToken cancellationToken = default)
    {
        var detail = await _db.Resources
            .AsNoTracking()
            .Where(r => r.ResourceId == resourceId && r.Status == DomainConstants.ResourceStatuses.Active)
            .Select(r => new PublicCatalogDetailDto
            {
                ResourceId = r.ResourceId,
                Title = r.Title,
                Authors = r.ResourceAuthors
                    .OrderBy(ra => ra.AuthorOrder)
                    .Select(ra => ra.Author.FullName)
                    .ToList(),
                ResourceTypeName = r.ResourceType.TypeName,
                SubjectCategoryName = r.SubjectCategory.SubjectName,
                PublicationYear = r.PublicationYear,
                Publisher = r.Publisher,
                IsbnIssn = r.IsbnIssn,
                CoverImagePath = r.CoverImagePath,
                AvailabilityStatus = r.Copies.Any(c => c.Status == DomainConstants.CopyStatuses.Available)
                    ? AvailableLabel
                    : NotAvailableLabel
            })
            .FirstOrDefaultAsync(cancellationToken);

        return detail ?? throw new NotFoundException("Resource not found.");
    }

    public async Task<IReadOnlyList<PublicFilterOptionDto>> GetResourceTypesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _db.ResourceTypes
            .AsNoTracking()
            .Where(rt => rt.IsActive)
            .OrderBy(rt => rt.TypeName)
            .Select(rt => new PublicFilterOptionDto
            {
                Id = rt.ResourceTypeId,
                Name = rt.TypeName
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PublicFilterOptionDto>> GetSubjectCategoriesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _db.SubjectCategories
            .AsNoTracking()
            .Where(sc => sc.IsActive)
            .OrderBy(sc => sc.SubjectName)
            .Select(sc => new PublicFilterOptionDto
            {
                Id = sc.SubjectCategoryId,
                Name = sc.SubjectName
            })
            .ToListAsync(cancellationToken);
    }
}
