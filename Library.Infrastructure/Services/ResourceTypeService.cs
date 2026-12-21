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
/// Manages ResourceTypes lookup records (US-03, BR-36).
/// Uses deactivation instead of destructive deletion to preserve existing Resources references.
/// </summary>
public sealed class ResourceTypeService : IResourceTypeService
{
    private readonly LibraryDbContext _db;
    private readonly ILogger<ResourceTypeService> _logger;

    public ResourceTypeService(LibraryDbContext db, ILogger<ResourceTypeService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ResourceTypeResponseDto>> ListAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var query = _db.ResourceTypes.AsNoTracking();
        if (activeOnly.HasValue)
        {
            query = query.Where(rt => rt.IsActive == activeOnly.Value);
        }

        return await query
            .OrderBy(rt => rt.TypeName)
            .Select(rt => new ResourceTypeResponseDto
            {
                ResourceTypeId = rt.ResourceTypeId,
                TypeName = rt.TypeName,
                IsActive = rt.IsActive
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<ResourceTypeResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var resourceType = await _db.ResourceTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(rt => rt.ResourceTypeId == id, cancellationToken)
            ?? throw new NotFoundException($"Resource type {id} was not found.");

        return MapToResponse(resourceType);
    }

    public async Task<ResourceTypeResponseDto> CreateAsync(
        CreateResourceTypeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var typeName = request.TypeName.Trim();
        var lowerName = typeName.ToLowerInvariant();

        var exists = await _db.ResourceTypes
            .AnyAsync(rt => rt.TypeName.ToLower() == lowerName, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Resource type '{typeName}' already exists.");
        }

        var entity = new ResourceType
        {
            TypeName = typeName,
            IsActive = true
        };

        _db.ResourceTypes.Add(entity);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"Resource type '{typeName}' already exists.");
        }

        _logger.LogInformation("Created resource type {ResourceTypeId} ('{TypeName}').", entity.ResourceTypeId, entity.TypeName);
        return MapToResponse(entity);
    }

    public async Task<ResourceTypeResponseDto> UpdateAsync(
        int id,
        UpdateResourceTypeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.ResourceTypes
            .FirstOrDefaultAsync(rt => rt.ResourceTypeId == id, cancellationToken)
            ?? throw new NotFoundException($"Resource type {id} was not found.");

        var typeName = request.TypeName.Trim();
        var lowerName = typeName.ToLowerInvariant();

        var duplicate = await _db.ResourceTypes
            .AnyAsync(rt => rt.ResourceTypeId != id && rt.TypeName.ToLower() == lowerName, cancellationToken);
        if (duplicate)
        {
            throw new ConflictException($"Resource type '{typeName}' already exists.");
        }

        entity.TypeName = typeName;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"Resource type '{typeName}' already exists.");
        }

        _logger.LogInformation("Updated resource type {ResourceTypeId} to '{TypeName}'.", entity.ResourceTypeId, entity.TypeName);
        return MapToResponse(entity);
    }

    public async Task<ResourceTypeResponseDto> ActivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.ResourceTypes
            .FirstOrDefaultAsync(rt => rt.ResourceTypeId == id, cancellationToken)
            ?? throw new NotFoundException($"Resource type {id} was not found.");

        if (!entity.IsActive)
        {
            entity.IsActive = true;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Activated resource type {ResourceTypeId}.", entity.ResourceTypeId);
        }

        return MapToResponse(entity);
    }

    public async Task<ResourceTypeResponseDto> DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.ResourceTypes
            .FirstOrDefaultAsync(rt => rt.ResourceTypeId == id, cancellationToken)
            ?? throw new NotFoundException($"Resource type {id} was not found.");

        if (entity.IsActive)
        {
            entity.IsActive = false;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Deactivated resource type {ResourceTypeId}.", entity.ResourceTypeId);
        }

        return MapToResponse(entity);
    }

    private static ResourceTypeResponseDto MapToResponse(ResourceType entity) => new()
    {
        ResourceTypeId = entity.ResourceTypeId,
        TypeName = entity.TypeName,
        IsActive = entity.IsActive
    };
}
