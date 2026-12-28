namespace Library.Application.Interfaces;

/// <summary>
/// Immutable outbound email message payload. SMTP implementation belongs in Library.Infrastructure.
/// </summary>
public sealed record EmailMessage(
    string ToAddress,
    string Subject,
    string BodyText,
    string? ToName = null);

/// <summary>
/// Abstraction for outbound email notifications (OverdueReminder, HoldAvailable, HoldExpired).
/// Concrete SMTP delivery is implemented in Infrastructure. Notification persistence and retries
/// are coordinated by the notification service so no SMTP secrets enter application code.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
