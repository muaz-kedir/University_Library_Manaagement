using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;

namespace Library.Infrastructure.Services;

/// <summary>Builds plain-text notification messages from persisted targets.</summary>
public static class NotificationMessageFactory
{
    public static EmailMessage Create(EmailNotification notification)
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
                $"Dear {member.FullName},\n\nA copy of '{reservation.Resource.Title}' is ready for collection. Please collect it by {reservation.CollectionDeadline:yyyy-MM-dd HH:mm} UTC.\n\nUniversity Library",
                member.FullName),
            DomainConstants.EmailTypes.HoldExpired when notification.Reservation is { } reservation => new EmailMessage(
                member.Email,
                $"Reservation expired: {reservation.Resource.Title}",
                $"Dear {member.FullName},\n\nThe collection period for your reservation of '{reservation.Resource.Title}' has expired.\n\nUniversity Library",
                member.FullName),
            _ => throw new ConflictException($"Notification {notification.EmailId} has an invalid type or missing target.")
        };
    }
}
