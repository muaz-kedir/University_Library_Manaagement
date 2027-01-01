using Library.Application.Common;
using Library.Application.DTOs.Resources;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Library.Infrastructure.Services;

/// <summary>
/// Manages bibliographic resources, ordered ResourceAuthors associations, and safe archiving
/// (US-06, US-08, BR-28, Addendum 2.2). Physical copy management and permanent deletion are deferred.
/// </summary>
public sealed class ResourceService : IResourceService
{
    private readonly LibraryDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<ResourceService> _logger;

    public ResourceService(
        LibraryDbContext db,
        IClock clock,
        ILogger<ResourceService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PagedResult<ResourceSummaryDto>> ListAsync(
        ResourceListQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var resources = _db.Resources.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            resources = resources.Where(r =>
                r.Title.ToLower().Contains(term) ||
                r.ResourceAuthors.Any(ra => ra.Author.FullName.ToLower().Contains(term)) ||
                (r.IsbnIssn != null && r.IsbnIssn.ToLower().Contains(term)));
        }

        if (query.ResourceTypeId.HasValue)
        {
            resources = resources.Where(r => r.ResourceTypeId == query.ResourceTypeId.Value);
        }

        if (query.SubjectCategoryId.HasValue)
        {
            resources = resources.Where(r => r.SubjectCategoryId == query.SubjectCategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            resources = resources.Where(r => r.Status == status);
        }

        var totalCount = await resources.CountAsync(cancellationToken);

        var items = await resources
            .OrderBy(r => r.Title)
            .ThenBy(r => r.ResourceId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ResourceSummaryDto
            {
                ResourceId = r.ResourceId,
                Title = r.Title,
                ResourceTypeId = r.ResourceTypeId,
                ResourceTypeName = r.ResourceType.TypeName,
                SubjectCategoryId = r.SubjectCategoryId,
                SubjectCategoryName = r.SubjectCategory.SubjectName,
                PublicationYear = r.PublicationYear,
                Publisher = r.Publisher,
                IsbnIssn = r.IsbnIssn,
                ShelfLocation = r.ShelfLocation,
                CoverImagePath = r.CoverImagePath,
                Status = r.Status,
                Authors = r.ResourceAuthors
                    .OrderBy(ra => ra.AuthorOrder)
                    .Select(ra => new ResourceAuthorItemDto
                    {
                        ResourceAuthorId = ra.ResourceAuthorId,
                        AuthorId = ra.AuthorId,
                        FullName = ra.Author.FullName,
                        AuthorOrder = ra.AuthorOrder
                    })
                    .ToList(),
                TotalCopies = r.Copies.Count,
                AvailableCopies = r.Copies.Count(c => c.Status == DomainConstants.CopyStatuses.Available)
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<ResourceSummaryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ResourceDetailDto> GetByIdAsync(
        int resourceId,
        CancellationToken cancellationToken = default)
    {
        var detail = await _db.Resources
            .AsNoTracking()
            .Where(r => r.ResourceId == resourceId)
            .Select(r => new ResourceDetailDto
            {
                ResourceId = r.ResourceId,
                Title = r.Title,
                ResourceTypeId = r.ResourceTypeId,
                ResourceTypeName = r.ResourceType.TypeName,
                SubjectCategoryId = r.SubjectCategoryId,
                SubjectCategoryName = r.SubjectCategory.SubjectName,
                PublicationYear = r.PublicationYear,
                Publisher = r.Publisher,
                IsbnIssn = r.IsbnIssn,
                ShelfLocation = r.ShelfLocation,
                CoverImagePath = r.CoverImagePath,
                Status = r.Status,
                ArchivedAt = r.ArchivedAt,
                CreatedAt = r.CreatedAt,
                UpdatedAt = r.UpdatedAt,
                Authors = r.ResourceAuthors
                    .OrderBy(ra => ra.AuthorOrder)
                    .Select(ra => new ResourceAuthorItemDto
                    {
                        ResourceAuthorId = ra.ResourceAuthorId,
                        AuthorId = ra.AuthorId,
                        FullName = ra.Author.FullName,
                        AuthorOrder = ra.AuthorOrder
                    })
                    .ToList(),
                TotalCopies = r.Copies.Count,
                AvailableCopies = r.Copies.Count(c => c.Status == DomainConstants.CopyStatuses.Available)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return detail ?? throw new NotFoundException($"Resource {resourceId} was not found.");
    }

    public async Task<ResourceDetailDto> CreateAsync(
        CreateResourceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        await ValidateLookupReferencesAsync(
            request.ResourceTypeId,
            request.SubjectCategoryId,
            currentResourceTypeId: null,
            currentSubjectCategoryId: null,
            cancellationToken);

        var authorIds = request.AuthorIds ?? Array.Empty<int>();
        if (authorIds.Count > 0)
        {
            await ValidateAuthorsExistAsync(authorIds, cancellationToken);
        }

        var now = _clock.UtcNow;
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var resource = new Resource
        {
            Title = request.Title.Trim(),
            ResourceTypeId = request.ResourceTypeId,
            SubjectCategoryId = request.SubjectCategoryId,
            PublicationYear = request.PublicationYear,
            Publisher = NormalizeOptional(request.Publisher),
            IsbnIssn = NormalizeOptional(request.IsbnIssn),
            ShelfLocation = NormalizeOptional(request.ShelfLocation),
            CoverImagePath = NormalizeOptional(request.CoverImagePath),
            Status = DomainConstants.ResourceStatuses.Active,
            ArchivedAt = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Resources.Add(resource);
        await _db.SaveChangesAsync(cancellationToken);

        if (authorIds.Count > 0)
        {
            for (var i = 0; i < authorIds.Count; i++)
            {
                _db.ResourceAuthors.Add(new ResourceAuthor
                {
                    ResourceId = resource.ResourceId,
                    AuthorId = authorIds[i],
                    AuthorOrder = (byte)(i + 1)
                });
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        await tx.CommitAsync(cancellationToken);
        _logger.LogInformation("Created resource {ResourceId} with {AuthorCount} author(s).", resource.ResourceId, authorIds.Count);
        return await GetByIdAsync(resource.ResourceId, cancellationToken);
    }

    public async Task<ResourceDetailDto> UpdateAsync(
        int resourceId,
        UpdateResourceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var resource = await _db.Resources
            .FirstOrDefaultAsync(r => r.ResourceId == resourceId, cancellationToken)
            ?? throw new NotFoundException($"Resource {resourceId} was not found.");

        await ValidateLookupReferencesAsync(
            request.ResourceTypeId,
            request.SubjectCategoryId,
            currentResourceTypeId: resource.ResourceTypeId,
            currentSubjectCategoryId: resource.SubjectCategoryId,
            cancellationToken);

        resource.Title = request.Title.Trim();
        resource.ResourceTypeId = request.ResourceTypeId;
        resource.SubjectCategoryId = request.SubjectCategoryId;
        resource.PublicationYear = request.PublicationYear;
        resource.Publisher = NormalizeOptional(request.Publisher);
        resource.IsbnIssn = NormalizeOptional(request.IsbnIssn);
        resource.ShelfLocation = NormalizeOptional(request.ShelfLocation);
        resource.CoverImagePath = NormalizeOptional(request.CoverImagePath);
        resource.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Updated resource {ResourceId}.", resource.ResourceId);
        return await GetByIdAsync(resource.ResourceId, cancellationToken);
    }

    public async Task<ResourceDetailDto> ArchiveAsync(
        int resourceId,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var resource = await _db.Resources
            .FirstOrDefaultAsync(r => r.ResourceId == resourceId, cancellationToken)
            ?? throw new NotFoundException($"Resource {resourceId} was not found.");

        if (resource.Status == DomainConstants.ResourceStatuses.Archived)
        {
            await tx.CommitAsync(cancellationToken);
            return await GetByIdAsync(resourceId, cancellationToken);
        }

        // BR-28 / US-08 AC2: block archiving while open loans or unresolved reservations exist.
        var activeLoans = await _db.LoanItems
            .CountAsync(
                li => li.Copy.ResourceId == resourceId &&
                      li.Status != DomainConstants.LoanItemStatuses.Closed,
                cancellationToken);

        var activeReservations = await _db.Reservations
            .CountAsync(
                res => res.ResourceId == resourceId &&
                       (res.Status == DomainConstants.ReservationStatuses.Waiting ||
                        res.Status == DomainConstants.ReservationStatuses.Allocated),
                cancellationToken);

        if (activeLoans > 0 || activeReservations > 0)
        {
            throw new ConflictException(
                $"Cannot archive resource: {activeLoans} active loan(s) and {activeReservations} unresolved reservation(s) exist.");
        }

        var now = _clock.UtcNow;
        resource.Status = DomainConstants.ResourceStatuses.Archived;
        resource.ArchivedAt = now;
        resource.UpdatedAt = now;

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        _logger.LogInformation("Archived resource {ResourceId}.", resourceId);
        return await GetByIdAsync(resourceId, cancellationToken);
    }

    public async Task DeleteAsync(
        int resourceId,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Serialize deletion checks against concurrent archive/copy/history operations on this resource.
        await _db.Database.ExecuteSqlRawAsync(
            """SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""",
            [resourceId],
            cancellationToken);

        var resource = await _db.Resources
            .FirstOrDefaultAsync(r => r.ResourceId == resourceId, cancellationToken)
            ?? throw new NotFoundException($"Resource {resourceId} was not found.");

        // BR-33: permanent deletion is allowed only for archived resources with no history.
        if (resource.Status != DomainConstants.ResourceStatuses.Archived)
        {
            throw new ConflictException("Only archived resources can be permanently deleted.");
        }

        var hasLoans = await _db.LoanItems
            .AnyAsync(li => li.Copy.ResourceId == resourceId, cancellationToken);
        var hasReservations = await _db.Reservations
            .AnyAsync(res => res.ResourceId == resourceId, cancellationToken);
        var hasResolutions = await _db.CopyResolutions
            .AnyAsync(
                cr => cr.Copy.ResourceId == resourceId ||
                      (cr.ReplacementCopy != null && cr.ReplacementCopy.ResourceId == resourceId),
                cancellationToken);

        if (hasLoans || hasReservations || hasResolutions)
        {
            throw new ConflictException(
                "Cannot permanently delete resource because loan, reservation, or copy resolution history exists.");
        }

        _db.Resources.Remove(resource);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new ConflictException(
                "Cannot permanently delete resource because related historical records exist.");
        }

        _logger.LogInformation("Permanently deleted archived resource {ResourceId} with no history.", resourceId);
    }

    public async Task<IReadOnlyList<ResourceAuthorItemDto>> GetAuthorsAsync(
        int resourceId,
        CancellationToken cancellationToken = default)
    {
        var resourceExists = await _db.Resources
            .AsNoTracking()
            .AnyAsync(r => r.ResourceId == resourceId, cancellationToken);
        if (!resourceExists)
        {
            throw new NotFoundException($"Resource {resourceId} was not found.");
        }

        return await QueryOrderedAuthorsAsync(resourceId, cancellationToken);
    }

    public async Task<IReadOnlyList<ResourceAuthorItemDto>> AddAuthorAsync(
        int resourceId,
        AddResourceAuthorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var resourceExists = await _db.Resources
            .AnyAsync(r => r.ResourceId == resourceId, cancellationToken);
        if (!resourceExists)
        {
            throw new NotFoundException($"Resource {resourceId} was not found.");
        }

        var authorExists = await _db.Authors
            .AnyAsync(a => a.AuthorId == request.AuthorId, cancellationToken);
        if (!authorExists)
        {
            throw new NotFoundException($"Author {request.AuthorId} was not found.");
        }

        var existingLinks = await _db.ResourceAuthors
            .Where(ra => ra.ResourceId == resourceId)
            .OrderBy(ra => ra.AuthorOrder)
            .ToListAsync(cancellationToken);

        if (existingLinks.Any(ra => ra.AuthorId == request.AuthorId))
        {
            throw new ConflictException($"Author {request.AuthorId} is already associated with resource {resourceId}.");
        }

        byte assignedOrder;
        if (request.AuthorOrder.HasValue)
        {
            assignedOrder = request.AuthorOrder.Value;
            if (existingLinks.Any(ra => ra.AuthorOrder == assignedOrder))
            {
                throw new ConflictException($"Author order {assignedOrder} is already occupied for resource {resourceId}.");
            }
        }
        else
        {
            var nextOrder = existingLinks.Count == 0 ? 1 : existingLinks.Max(ra => ra.AuthorOrder) + 1;
            if (nextOrder > byte.MaxValue)
            {
                throw new ConflictException("Cannot assign author order beyond 255 for this resource.");
            }
            assignedOrder = (byte)nextOrder;
        }

        _db.ResourceAuthors.Add(new ResourceAuthor
        {
            ResourceId = resourceId,
            AuthorId = request.AuthorId,
            AuthorOrder = assignedOrder
        });

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("The author or author order conflicts with an existing association on this resource.");
        }

        _logger.LogInformation("Added author {AuthorId} to resource {ResourceId} at order {AuthorOrder}.", request.AuthorId, resourceId, assignedOrder);
        return await QueryOrderedAuthorsAsync(resourceId, cancellationToken);
    }

    public async Task<IReadOnlyList<ResourceAuthorItemDto>> ReplaceAuthorsAsync(
        int resourceId,
        ReplaceResourceAuthorsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var authorIds = request.AuthorIds ?? Array.Empty<int>();
        if (authorIds.Distinct().Count() != authorIds.Count)
        {
            throw new RequestValidationException(nameof(request.AuthorIds), "Duplicate author IDs are not allowed for the same resource.");
        }

        if (authorIds.Count > byte.MaxValue)
        {
            throw new RequestValidationException(nameof(request.AuthorIds), "A resource cannot have more than 255 authors.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var resourceExists = await _db.Resources
            .AnyAsync(r => r.ResourceId == resourceId, cancellationToken);
        if (!resourceExists)
        {
            throw new NotFoundException($"Resource {resourceId} was not found.");
        }

        if (authorIds.Count > 0)
        {
            await ValidateAuthorsExistAsync(authorIds, cancellationToken);
        }

        // Remove and flush before re-inserting contiguous 1..N order to avoid transient
        // UX_ResourceAuthors_Resource_AuthorOrder collisions during reordering.
        var existingLinks = await _db.ResourceAuthors
            .Where(ra => ra.ResourceId == resourceId)
            .ToListAsync(cancellationToken);

        if (existingLinks.Count > 0)
        {
            _db.ResourceAuthors.RemoveRange(existingLinks);
            await _db.SaveChangesAsync(cancellationToken);
        }

        for (var i = 0; i < authorIds.Count; i++)
        {
            _db.ResourceAuthors.Add(new ResourceAuthor
            {
                ResourceId = resourceId,
                AuthorId = authorIds[i],
                AuthorOrder = (byte)(i + 1)
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        _logger.LogInformation("Replaced authors for resource {ResourceId} with {AuthorCount} ordered author(s).", resourceId, authorIds.Count);
        return await QueryOrderedAuthorsAsync(resourceId, cancellationToken);
    }

    public async Task<IReadOnlyList<ResourceAuthorItemDto>> RemoveAuthorAsync(
        int resourceId,
        int authorId,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        var resourceExists = await _db.Resources
            .AnyAsync(r => r.ResourceId == resourceId, cancellationToken);
        if (!resourceExists)
        {
            throw new NotFoundException($"Resource {resourceId} was not found.");
        }

        var existingLinks = await _db.ResourceAuthors
            .Where(ra => ra.ResourceId == resourceId)
            .OrderBy(ra => ra.AuthorOrder)
            .ToListAsync(cancellationToken);

        var toRemove = existingLinks.FirstOrDefault(ra => ra.AuthorId == authorId)
            ?? throw new NotFoundException($"Author {authorId} is not associated with resource {resourceId}.");

        var remainingAuthorIds = existingLinks
            .Where(ra => ra.AuthorId != authorId)
            .Select(ra => ra.AuthorId)
            .ToList();

        // Re-pack remaining authors contiguously (1..N) per Technical Corrections Addendum 2.2.
        _db.ResourceAuthors.RemoveRange(existingLinks);
        await _db.SaveChangesAsync(cancellationToken);

        for (var i = 0; i < remainingAuthorIds.Count; i++)
        {
            _db.ResourceAuthors.Add(new ResourceAuthor
            {
                ResourceId = resourceId,
                AuthorId = remainingAuthorIds[i],
                AuthorOrder = (byte)(i + 1)
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        _logger.LogInformation("Removed author {AuthorId} from resource {ResourceId} and compacted author order.", authorId, resourceId);
        return await QueryOrderedAuthorsAsync(resourceId, cancellationToken);
    }

    private async Task ValidateLookupReferencesAsync(
        int resourceTypeId,
        int subjectCategoryId,
        int? currentResourceTypeId,
        int? currentSubjectCategoryId,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        var resourceType = await _db.ResourceTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(rt => rt.ResourceTypeId == resourceTypeId, cancellationToken);
        if (resourceType is null)
        {
            errors["ResourceTypeId"] = [$"Resource type {resourceTypeId} does not exist."];
        }
        else if (!resourceType.IsActive && currentResourceTypeId != resourceTypeId)
        {
            errors["ResourceTypeId"] = [$"Resource type '{resourceType.TypeName}' is deactivated and cannot be assigned."];
        }

        var subjectCategory = await _db.SubjectCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(sc => sc.SubjectCategoryId == subjectCategoryId, cancellationToken);
        if (subjectCategory is null)
        {
            errors["SubjectCategoryId"] = [$"Subject category {subjectCategoryId} does not exist."];
        }
        else if (!subjectCategory.IsActive && currentSubjectCategoryId != subjectCategoryId)
        {
            errors["SubjectCategoryId"] = [$"Subject category '{subjectCategory.SubjectName}' is deactivated and cannot be assigned."];
        }

        if (errors.Count > 0)
        {
            throw new RequestValidationException(errors, "One or more classification references are invalid.");
        }
    }

    private async Task ValidateAuthorsExistAsync(
        IReadOnlyList<int> authorIds,
        CancellationToken cancellationToken)
    {
        var existingIds = await _db.Authors
            .AsNoTracking()
            .Where(a => authorIds.Contains(a.AuthorId))
            .Select(a => a.AuthorId)
            .ToListAsync(cancellationToken);

        var missing = authorIds.Except(existingIds).ToList();
        if (missing.Count > 0)
        {
            throw new RequestValidationException(
                "AuthorIds",
                $"Author ID(s) not found: {string.Join(", ", missing)}.");
        }
    }

    private async Task<IReadOnlyList<ResourceAuthorItemDto>> QueryOrderedAuthorsAsync(
        int resourceId,
        CancellationToken cancellationToken)
    {
        return await _db.ResourceAuthors
            .AsNoTracking()
            .Where(ra => ra.ResourceId == resourceId)
            .OrderBy(ra => ra.AuthorOrder)
            .Select(ra => new ResourceAuthorItemDto
            {
                ResourceAuthorId = ra.ResourceAuthorId,
                AuthorId = ra.AuthorId,
                FullName = ra.Author.FullName,
                AuthorOrder = ra.AuthorOrder
            })
            .ToListAsync(cancellationToken);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
