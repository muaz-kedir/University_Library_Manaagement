using Library.Application.DTOs.Configuration;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>
/// Manages the singleton LibrarySettings record (SettingId = 1, BR-18, BR-36).
/// </summary>
public sealed class LibrarySettingsService : ILibrarySettingsService
{
    private readonly LibraryDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<LibrarySettingsService> _logger;

    public LibrarySettingsService(
        LibraryDbContext db,
        IClock clock,
        ILogger<LibrarySettingsService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<LibrarySettingsResponseDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _db.LibrarySettings
            .AsNoTracking()
            .Include(ls => ls.UpdatedByStaff)
            .FirstOrDefaultAsync(ls => ls.SettingId == DomainConstants.SingletonSettingId, cancellationToken)
            ?? throw new NotFoundException("Library settings record was not found.");

        return MapToResponse(settings);
    }

    public async Task<LibrarySettingsResponseDto> UpdateAsync(
        UpdateLibrarySettingsRequestDto request,
        int updatedByStaffId,
        CancellationToken cancellationToken = default)
    {
        if (request.CollectionPeriodHours < 1)
        {
            throw new RequestValidationException(
                nameof(request.CollectionPeriodHours),
                "Collection period must be at least 1 hour.");
        }

        var settings = await _db.LibrarySettings
            .Include(ls => ls.UpdatedByStaff)
            .FirstOrDefaultAsync(ls => ls.SettingId == DomainConstants.SingletonSettingId, cancellationToken)
            ?? throw new NotFoundException("Library settings record was not found.");

        settings.CollectionPeriodHours = request.CollectionPeriodHours;
        settings.UpdatedBy = updatedByStaffId;
        settings.UpdatedAt = _clock.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        var updatedByName = await _db.StaffUsers
            .AsNoTracking()
            .Where(s => s.StaffId == updatedByStaffId)
            .Select(s => s.FullName)
            .FirstOrDefaultAsync(cancellationToken);

        _logger.LogInformation(
            "Updated LibrarySettings CollectionPeriodHours to {Hours} by StaffId {StaffId}.",
            settings.CollectionPeriodHours,
            updatedByStaffId);

        return new LibrarySettingsResponseDto
        {
            SettingId = settings.SettingId,
            CollectionPeriodHours = settings.CollectionPeriodHours,
            UpdatedBy = settings.UpdatedBy,
            UpdatedByName = updatedByName,
            UpdatedAt = settings.UpdatedAt
        };
    }

    private static LibrarySettingsResponseDto MapToResponse(Domain.Entities.LibrarySettings settings)
    {
        return new LibrarySettingsResponseDto
        {
            SettingId = settings.SettingId,
            CollectionPeriodHours = settings.CollectionPeriodHours,
            UpdatedBy = settings.UpdatedBy,
            UpdatedByName = settings.UpdatedByStaff?.FullName,
            UpdatedAt = settings.UpdatedAt
        };
    }
}
