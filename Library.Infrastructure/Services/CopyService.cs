using Library.Application.Common;
using Library.Application.DTOs.Copies;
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
/// Manages physical copies (US-07, BR-09, BR-10, BR-11, BR-21).
/// Enforces exact SRS duplicate-barcode message ("Barcode already assigned to copy {ID}")
/// and prohibits direct mutation of Copy.Status outside circulation/resolution workflows.
/// </summary>
public sealed class CopyService : ICopyService
{
    private static readonly string[] ValidStatuses =
    [
        DomainConstants.CopyStatuses.Available,
        DomainConstants.CopyStatuses.Borrowed,
        DomainConstants.CopyStatuses.Reserved,
        DomainConstants.CopyStatuses.Damaged,
        DomainConstants.CopyStatuses.Lost,
        DomainConstants.CopyStatuses.Archived
    ];

    private readonly LibraryDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<CopyService> _logger;

    public CopyService(
        LibraryDbContext db,
        IClock clock,
        ILogger<CopyService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PagedResult<CopyResponseDto>> ListAsync(
        CopyListQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var copies = _db.Copies.AsNoTracking();

        if (query.ResourceId.HasValue)
        {
            copies = copies.Where(c => c.ResourceId == query.ResourceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            copies = copies.Where(c => c.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var trimmed = query.Search.Trim();
            var lower = trimmed.ToLowerInvariant();
            if (int.TryParse(trimmed, out var copyIdSearch))
            {
                copies = copies.Where(c =>
                    c.CopyId == copyIdSearch ||
                    (c.Barcode != null && c.Barcode.ToLower().Contains(lower)) ||
                    c.Resource.Title.ToLower().Contains(lower));
            }
            else
            {
                copies = copies.Where(c =>
                    (c.Barcode != null && c.Barcode.ToLower().Contains(lower)) ||
                    c.Resource.Title.ToLower().Contains(lower));
            }
        }

        var totalCount = await copies.CountAsync(cancellationToken);

        var items = await copies
            .OrderBy(c => c.CopyId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CopyResponseDto
            {
                CopyId = c.CopyId,
                ResourceId = c.ResourceId,
                ResourceTitle = c.Resource.Title,
                ResourceShelfLocation = c.Resource.ShelfLocation,
                Barcode = c.Barcode,
                Status = c.Status,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<CopyResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<CopyResponseDto> GetByIdAsync(
        int copyId,
        CancellationToken cancellationToken = default)
    {
        var copy = await _db.Copies
            .AsNoTracking()
            .Where(c => c.CopyId == copyId)
            .Select(c => new CopyResponseDto
            {
                CopyId = c.CopyId,
                ResourceId = c.ResourceId,
                ResourceTitle = c.Resource.Title,
                ResourceShelfLocation = c.Resource.ShelfLocation,
                Barcode = c.Barcode,
                Status = c.Status,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        return copy ?? throw new NotFoundException($"Copy {copyId} was not found.");
    }

    public async Task<ResourceCopiesResponseDto> ListByResourceAsync(
        int resourceId,
        string? status = null,
        CancellationToken cancellationToken = default)
    {
        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            normalizedStatus = status.Trim();
            if (!ValidStatuses.Contains(normalizedStatus, StringComparer.Ordinal))
            {
                throw new RequestValidationException(
                    "Status",
                    "Status must be one of: Available, Borrowed, Reserved, Damaged, Lost, Archived.");
            }
        }

        var resource = await _db.Resources
            .AsNoTracking()
            .Where(r => r.ResourceId == resourceId)
            .Select(r => new
            {
                r.ResourceId,
                r.Title,
                r.ShelfLocation,
                r.Status
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Resource {resourceId} was not found.");

        var allCopies = await _db.Copies
            .AsNoTracking()
            .Where(c => c.ResourceId == resourceId)
            .OrderBy(c => c.CopyId)
            .Select(c => new CopyResponseDto
            {
                CopyId = c.CopyId,
                ResourceId = c.ResourceId,
                ResourceTitle = resource.Title,
                ResourceShelfLocation = resource.ShelfLocation,
                Barcode = c.Barcode,
                Status = c.Status,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var filtered = normalizedStatus is null
            ? allCopies
            : allCopies.Where(c => c.Status == normalizedStatus).ToList();

        return new ResourceCopiesResponseDto
        {
            ResourceId = resource.ResourceId,
            ResourceTitle = resource.Title,
            ShelfLocation = resource.ShelfLocation,
            ResourceStatus = resource.Status,
            TotalCopies = allCopies.Count,
            AvailableCopies = allCopies.Count(c => c.Status == DomainConstants.CopyStatuses.Available),
            BorrowedCopies = allCopies.Count(c => c.Status == DomainConstants.CopyStatuses.Borrowed),
            ReservedCopies = allCopies.Count(c => c.Status == DomainConstants.CopyStatuses.Reserved),
            DamagedCopies = allCopies.Count(c => c.Status == DomainConstants.CopyStatuses.Damaged),
            LostCopies = allCopies.Count(c => c.Status == DomainConstants.CopyStatuses.Lost),
            ArchivedCopies = allCopies.Count(c => c.Status == DomainConstants.CopyStatuses.Archived),
            Copies = filtered
        };
    }

    public async Task<CopyResponseDto> CreateAsync(
        int resourceId,
        CreateCopyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var resource = await _db.Resources
            .AsNoTracking()
            .Where(r => r.ResourceId == resourceId)
            .Select(r => new { r.ResourceId, r.Title, r.ShelfLocation, r.Status })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Resource {resourceId} was not found.");

        if (resource.Status == DomainConstants.ResourceStatuses.Archived)
        {
            throw new ConflictException("Cannot register copies for an archived resource.");
        }

        var barcode = NormalizeOptional(request.Barcode);
        var notes = NormalizeOptional(request.Notes);

        if (barcode is not null)
        {
            await EnsureBarcodeAvailableAsync(barcode, excludingCopyId: null, cancellationToken);
        }

        var copy = new Copy
        {
            ResourceId = resourceId,
            Barcode = barcode,
            Status = DomainConstants.CopyStatuses.Available,
            Notes = notes,
            CreatedAt = _clock.UtcNow
        };

        _db.Copies.Add(copy);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            if (barcode is not null)
            {
                await ThrowBarcodeConflictAsync(barcode, excludingCopyId: null, cancellationToken);
            }
            throw new ConflictException("A copy with conflicting unique values already exists.");
        }

        _logger.LogInformation("Registered copy {CopyId} for resource {ResourceId}.", copy.CopyId, resourceId);

        return new CopyResponseDto
        {
            CopyId = copy.CopyId,
            ResourceId = copy.ResourceId,
            ResourceTitle = resource.Title,
            ResourceShelfLocation = resource.ShelfLocation,
            Barcode = copy.Barcode,
            Status = copy.Status,
            Notes = copy.Notes,
            CreatedAt = copy.CreatedAt
        };
    }

    public async Task<CopyResponseDto> UpdateAsync(
        int copyId,
        UpdateCopyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var copy = await _db.Copies
            .Include(c => c.Resource)
            .FirstOrDefaultAsync(c => c.CopyId == copyId, cancellationToken)
            ?? throw new NotFoundException($"Copy {copyId} was not found.");

        var barcode = NormalizeOptional(request.Barcode);
        var notes = NormalizeOptional(request.Notes);

        if (barcode is not null && !string.Equals(copy.Barcode, barcode, StringComparison.Ordinal))
        {
            await EnsureBarcodeAvailableAsync(barcode, excludingCopyId: copyId, cancellationToken);
        }

        // US-07 AC3 / BR-11 / BR-21: only Barcode and Notes are editable here.
        // Status transitions happen exclusively through circulation, resolution, and lifecycle workflows.
        copy.Barcode = barcode;
        copy.Notes = notes;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            if (barcode is not null)
            {
                await ThrowBarcodeConflictAsync(barcode, excludingCopyId: copyId, cancellationToken);
            }
            throw new ConflictException("A copy with conflicting unique values already exists.");
        }

        _logger.LogInformation("Updated metadata for copy {CopyId}.", copy.CopyId);

        return new CopyResponseDto
        {
            CopyId = copy.CopyId,
            ResourceId = copy.ResourceId,
            ResourceTitle = copy.Resource.Title,
            ResourceShelfLocation = copy.Resource.ShelfLocation,
            Barcode = copy.Barcode,
            Status = copy.Status,
            Notes = copy.Notes,
            CreatedAt = copy.CreatedAt
        };
    }

    private async Task EnsureBarcodeAvailableAsync(
        string barcode,
        int? excludingCopyId,
        CancellationToken cancellationToken)
    {
        var existingCopyId = await _db.Copies
            .AsNoTracking()
            .Where(c => c.Barcode == barcode && (!excludingCopyId.HasValue || c.CopyId != excludingCopyId.Value))
            .Select(c => (int?)c.CopyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingCopyId.HasValue)
        {
            throw new ConflictException($"Barcode already assigned to copy {existingCopyId.Value}");
        }
    }

    private async Task ThrowBarcodeConflictAsync(
        string barcode,
        int? excludingCopyId,
        CancellationToken cancellationToken)
    {
        var existingCopyId = await _db.Copies
            .AsNoTracking()
            .Where(c => c.Barcode == barcode && (!excludingCopyId.HasValue || c.CopyId != excludingCopyId.Value))
            .Select(c => (int?)c.CopyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (existingCopyId.HasValue)
        {
            throw new ConflictException($"Barcode already assigned to copy {existingCopyId.Value}");
        }

        throw new ConflictException("Barcode is already assigned to another copy.");
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
