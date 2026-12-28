using System.Net;
using System.Net.Mail;
using Library.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace Library.Infrastructure.Services;

/// <summary>Outbound SMTP sender using STARTTLS on the configured server.</summary>
public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) || string.IsNullOrWhiteSpace(settings.FromAddress) ||
            settings.Port is < 1 or > 65535)
            throw new InvalidOperationException("SMTP host, sender address, and a valid port must be configured.");

        using var mail = new MailMessage
        {
            From = new MailAddress(settings.FromAddress, settings.FromName),
            Subject = message.Subject,
            Body = message.BodyText,
            IsBodyHtml = false
        };
        mail.To.Add(new MailAddress(message.ToAddress, message.ToName ?? string.Empty));

#pragma warning disable SYSLIB0014 // Use the framework SMTP transport to keep this implementation restore-free in restricted environments.
        using var client = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false
        };
        if (!string.IsNullOrWhiteSpace(settings.Username))
            client.Credentials = new NetworkCredential(settings.Username, settings.Password);
        await client.SendMailAsync(mail, cancellationToken);
#pragma warning restore SYSLIB0014
    }
}
