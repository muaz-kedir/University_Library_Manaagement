using System.ComponentModel.DataAnnotations;

namespace Library.Api.Extensions;

/// <summary>
/// Configuration options for JWT Bearer authentication (section "Jwt").
/// SecretKey must be supplied via environment variables or dotnet user-secrets.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinimumSecretKeyLength = 32;

    [Required]
    public string Issuer { get; set; } = string.Empty;

    [Required]
    public string Audience { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;

    [Range(1, 1440)]
    public int ExpirationMinutes { get; set; } = 60;

    public bool HasValidSigningKey =>
        !string.IsNullOrWhiteSpace(SecretKey) && SecretKey.Length >= MinimumSecretKeyLength;

    public IReadOnlyList<string> ValidateForAuthentication()
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(Issuer))
            errors.Add("Jwt:Issuer is required.");
        if (string.IsNullOrWhiteSpace(Audience))
            errors.Add("Jwt:Audience is required.");
        if (ExpirationMinutes is < 1 or > 1440)
            errors.Add("Jwt:ExpirationMinutes must be between 1 and 1440.");
        if (!HasValidSigningKey)
            errors.Add($"Jwt:SecretKey must be at least {MinimumSecretKeyLength} characters.");
        return errors;
    }
}
