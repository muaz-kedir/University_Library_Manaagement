namespace Library.Application.DTOs.Configuration;

/// <summary>
/// Representation of the singleton LibrarySettings record (SettingId = 1).
/// </summary>
public sealed record LibrarySettingsResponseDto
{
    public int SettingId { get; init; }
    public int CollectionPeriodHours { get; init; }
    public int? UpdatedBy { get; init; }
    public string? UpdatedByName { get; init; }
    public DateTime UpdatedAt { get; init; }
}

/// <summary>
/// Request payload for updating the singleton library settings (PUT /api/v1/settings).
/// </summary>
public sealed record UpdateLibrarySettingsRequestDto
{
    public int CollectionPeriodHours { get; init; }
}
