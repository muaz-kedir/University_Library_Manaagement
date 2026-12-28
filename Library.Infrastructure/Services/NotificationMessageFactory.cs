using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;

namespace Library.Infrastructure.Services;

/// <summary>Builds plain-text notification messages from persisted targets in library local time.</summary>
public static class NotificationMessageFactory
{
    public static EmailMessage Create(EmailNotification notification, TimeZoneInfo? libraryTimeZone = null)
    {
        var member = notification.Member;
        return notification.Type switch
        {
            DomainConstants.EmailTypes.OverdueReminder when notification.LoanItem is { } item => new EmailMessage(
                member.Email,
                $"Overdue library item: {item.Copy.Resource.Title}",
                $"Dear {member.FullName},\n\nOur records show that '{item.Copy.Resource.Title}' was due on {item.DueDate:yyyy-MM-dd}. Please return it or contact the library desk. No fine has been assessed.\n\nUniversity Library",
                member.FullName),
            DomainConstants.EmailTypes.HoldAvailable when notification.Reservation is { } reservation => new EmailMessage(
                member.Email,
                $"Reserved item ready for collection: {reservation.Resource.Title}",
                $"Dear {member.FullName},\n\nA copy of '{reservation.Resource.Title}' is ready for collection. Please collect it by {FormatDeadline(reservation.CollectionDeadline, libraryTimeZone)}.\n\nUniversity Library",
                member.FullName),
            DomainConstants.EmailTypes.HoldExpired when notification.Reservation is { } reservation => new EmailMessage(
                member.Email,
                $"Reservation expired: {reservation.Resource.Title}",
                $"Dear {member.FullName},\n\nThe collection period for your reservation of '{reservation.Resource.Title}' has expired.\n\nUniversity Library",
                member.FullName),
            _ => throw new ConflictException($"Notification {notification.EmailId} has an invalid type or missing target.")
        };
    }

    private static string FormatDeadline(DateTime? deadlineUtc, TimeZoneInfo? libraryTimeZone)
    {
        if (!deadlineUtc.HasValue)
            return "the stated collection deadline";

        var tz = libraryTimeZone ?? ResolveDefaultTimeZone();
        var utc = deadlineUtc.Value.Kind == DateTimeKind.Utc
            ? deadlineUtc.Value
            : DateTime.SpecifyKind(deadlineUtc.Value, DateTimeKind.Utc);
        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        return $"{local:yyyy-MM-dd HH:mm} EAT";
    }

    private static TimeZoneInfo ResolveDefaultTimeZone()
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
