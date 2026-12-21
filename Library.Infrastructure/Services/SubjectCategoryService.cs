using Library.Application.DTOs.Configuration;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Library.Infrastructure.Services;

/// <summary>
/// Manages SubjectCategories lookup records (US-03, BR-36).
/// Uses deactivation instead of destructive deletion to preserve existing Resources references.
/// </summary>
public sealed class SubjectCategoryService : ISubjectCategoryService
{
    private readonly LibraryDbContext _db;
    private readonly ILogger<SubjectCategoryService> _logger;

    public SubjectCategoryService(LibraryDbContext db, ILogger<SubjectCategoryService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SubjectCategoryResponseDto>> ListAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.SubjectCategories.AsNoTracking();
        if (activeOnly.HasValue)
        {
            query = query.Where(sc => sc.IsActive == activeOnly.Value);
        }

        return await query
            .OrderBy(sc => sc.SubjectName)
            .Select(sc => new SubjectCategoryResponseDto
            {
                SubjectCategoryId = sc.SubjectCategoryId,
                SubjectName = sc.SubjectName,
                IsActive = sc.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<SubjectCategoryResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _db.SubjectCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(sc => sc.SubjectCategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Subject category {id} was not found.");

        return MapToResponse(category);
    }

    public async Task<SubjectCategoryResponseDto> CreateAsync(
        CreateSubjectCategoryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var subjectName = request.SubjectName.Trim();
        var lowerName = subjectName.ToLowerInvariant();

        var exists = await _db.SubjectCategories
            .AnyAsync(sc => sc.SubjectName.ToLower() == lowerName, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Subject category '{subjectName}' already exists.");
        }

        var entity = new SubjectCategory
        {
            SubjectName = subjectName,
            IsActive = true
        };

        _db.SubjectCategories.Add(entity);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"Subject category '{subjectName}' already exists.");
        }

        _logger.LogInformation("Created subject category {SubjectCategoryId} ('{SubjectName}').", entity.SubjectCategoryId, entity.SubjectName);
        return MapToResponse(entity);
    }

    public async Task<SubjectCategoryResponseDto> UpdateAsync(
        int id,
        UpdateSubjectCategoryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.SubjectCategories
            .FirstOrDefaultAsync(sc => sc.SubjectCategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Subject category {id} was not found.");

        var subjectName = request.SubjectName.Trim();
        var lowerName = subjectName.ToLowerInvariant();

        var duplicate = await _db.SubjectCategories
            .AnyAsync(sc => sc.SubjectCategoryId != id && sc.SubjectName.ToLower() == lowerName, cancellationToken);
        if (duplicate)
        {
            throw new ConflictException($"Subject category '{subjectName}' already exists.");
        }

        entity.SubjectName = subjectName;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"Subject category '{subjectName}' already exists.");
        }

        _logger.LogInformation("Updated subject category {SubjectCategoryId} to '{SubjectName}'.", entity.SubjectCategoryId, entity.SubjectName);
        return MapToResponse(entity);
    }

    public async Task<SubjectCategoryResponseDto> ActivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SubjectCategories
            .FirstOrDefaultAsync(sc => sc.SubjectCategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Subject category {id} was not found.");

        if (!entity.IsActive)
        {
            entity.IsActive = true;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Activated subject category {SubjectCategoryId}.", entity.SubjectCategoryId);
        }

        return MapToResponse(entity);
    }

    public async Task<SubjectCategoryResponseDto> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.SubjectCategories
            .FirstOrDefaultAsync(sc => sc.SubjectCategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Subject category {id} was not found.");

        if (entity.IsActive)
        {
            entity.IsActive = false;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Deactivated subject category {SubjectCategoryId}.", entity.SubjectCategoryId);
        }

        return MapToResponse(entity);
    }

    private static SubjectCategoryResponseDto MapToResponse(SubjectCategory entity) => new()
    {
        SubjectCategoryId = entity.SubjectCategoryId,
        SubjectName = entity.SubjectName,
        IsActive = entity.IsActive
    };
}
