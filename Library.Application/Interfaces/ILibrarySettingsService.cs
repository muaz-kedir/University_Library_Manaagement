using Library.Application.DTOs.Configuration;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages the singleton LibrarySettings configuration record (SettingId = 1, BR-18, BR-36).
/// </summary>
public interface ILibrarySettingsService
{
    Task<LibrarySettingsResponseDto> GetAsync(CancellationToken cancellationToken = default);
    Task<LibrarySettingsResponseDto> UpdateAsync(
        UpdateLibrarySettingsRequestDto request,
        int updatedByStaffId,
        CancellationToken cancellationToken = default);
}
