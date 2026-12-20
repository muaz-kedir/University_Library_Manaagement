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
/// Concrete MailKit/SMTP delivery and retry workflows are implemented in later phases.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
