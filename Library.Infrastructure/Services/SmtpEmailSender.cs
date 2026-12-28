using Library.Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Library.Infrastructure.Services;

/// <summary>Outbound SMTP sender powered by MailKit with mandatory TLS and explicit timeouts.</summary>
public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Host) ||
            string.IsNullOrWhiteSpace(settings.FromAddress) ||
            settings.Port is < 1 or > 65535)
        {
            throw new InvalidOperationException("SMTP host, sender address, and a valid port must be configured.");
        }

        var secureSocketOptions = ResolveSecurityMode(settings.SecurityMode, settings.Port);

        var mimeMessage = new MimeMessage();
        mimeMessage.From.Add(new MailboxAddress(settings.FromName, settings.FromAddress));
        mimeMessage.To.Add(new MailboxAddress(message.ToName ?? string.Empty, message.ToAddress));
        mimeMessage.Subject = message.Subject;
        mimeMessage.Body = new TextPart("plain") { Text = message.BodyText };

        using var client = new SmtpClient
        {
            Timeout = Math.Clamp(settings.TimeoutMs, 1000, 120000)
        };

        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, secureSocketOptions, cancellationToken);
            if (!string.IsNullOrWhiteSpace(settings.Username))
            {
                await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
            }

            await client.SendAsync(mimeMessage, cancellationToken);
        }
        finally
        {
            if (client.IsConnected)
            {
                using var disconnectCts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await client.DisconnectAsync(quit: true, disconnectCts.Token);
            }
        }
    }

    internal static SecureSocketOptions ResolveSecurityMode(string? securityMode, int port)
    {
        if (string.Equals(securityMode, "SslOnConnect", StringComparison.OrdinalIgnoreCase))
            return SecureSocketOptions.SslOnConnect;

        if (string.Equals(securityMode, "StartTls", StringComparison.OrdinalIgnoreCase))
            return port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

        throw new InvalidOperationException("Unsupported SMTP security mode; insecure plaintext SMTP is disallowed.");
    }
}
