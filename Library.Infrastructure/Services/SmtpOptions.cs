using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Library.Infrastructure.Services;

/// <summary>SMTP connection settings bound from the Smtp configuration section.</summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    /// <summary>Enables startup validation and enforces real SMTP configuration when true.</summary>
    public bool Enabled { get; set; } = false;

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;

    /// <summary>Supported TLS modes: StartTls (default for 587) or SslOnConnect (port 465). Unencrypted None is disallowed.</summary>
    public string SecurityMode { get; set; } = "StartTls";

    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "University Library";
    public int TimeoutMs { get; set; } = 15000;
}

public sealed class SmtpOptionsValidator : IValidateOptions<SmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
    {
        var failures = new List<string>();

        if (options.Port is < 1 or > 65535)
            failures.Add("Smtp:Port must be between 1 and 65535.");

        if (options.TimeoutMs is < 1000 or > 120000)
            failures.Add("Smtp:TimeoutMs must be between 1000 and 120000 ms.");

        if (!string.Equals(options.SecurityMode, "StartTls", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(options.SecurityMode, "SslOnConnect", StringComparison.OrdinalIgnoreCase))
        {
            failures.Add("Smtp:SecurityMode must be 'StartTls' or 'SslOnConnect'. Insecure plaintext SMTP is not allowed.");
        }

        if (options.Enabled)
        {
            if (string.IsNullOrWhiteSpace(options.Host))
                failures.Add("Smtp:Host is required when Smtp:Enabled is true.");

            if (string.IsNullOrWhiteSpace(options.FromAddress) || !MailAddress.TryCreate(options.FromAddress, out _))
                failures.Add("Smtp:FromAddress must be a valid email address when Smtp:Enabled is true.");

            if (!string.IsNullOrWhiteSpace(options.Username) && string.IsNullOrEmpty(options.Password))
                failures.Add("Smtp:Password is required when Smtp:Username is configured.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}
