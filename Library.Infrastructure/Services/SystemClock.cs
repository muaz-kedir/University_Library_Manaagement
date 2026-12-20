using Library.Application.Interfaces;

namespace Library.Infrastructure.Services;

/// <summary>
/// Default clock implementation using UTC and the Haramaya University library
/// time zone (Africa/Addis_Ababa, EAT / UTC+3).
/// </summary>
public sealed class SystemClock : IClock
{
    private static readonly TimeZoneInfo AddisAbabaTimeZone = ResolveTimeZone();

    public DateTime UtcNow => DateTime.UtcNow;

    public TimeZoneInfo LibraryTimeZone => AddisAbabaTimeZone;

    public DateOnly LibraryToday => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, AddisAbabaTimeZone));

    private static TimeZoneInfo ResolveTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Africa/Addis_Ababa");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time");
        }
    }
}
