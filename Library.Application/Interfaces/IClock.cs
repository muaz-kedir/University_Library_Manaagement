namespace Library.Application.Interfaces;

/// <summary>
/// Clock abstraction supporting UTC persistence timestamps and library local
/// calendar-date evaluation (Africa/Addis_Ababa, EAT / UTC+3).
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
    TimeZoneInfo LibraryTimeZone { get; }
    DateOnly LibraryToday { get; }
}
