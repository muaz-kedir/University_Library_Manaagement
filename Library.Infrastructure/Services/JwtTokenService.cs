using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Library.Application.DTOs.Auth;
using Library.Application.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Library.Infrastructure.Services;

/// <summary>
/// JWT token-issuance settings bound from the "Jwt" configuration section.
/// </summary>
public sealed class JwtTokenSettings
{
    public const string SectionName = "Jwt";
    public const int MinimumSecretKeyLength = 32;

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;
}

/// <summary>
/// Issues HS256-signed JWT access tokens using the configured "Jwt" section.
/// Includes only minimal claims (StaffId, Username, Role, JTI). Never hardcodes secrets.
/// </summary>
public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtTokenSettings _settings;
    private readonly IClock _clock;

    public JwtTokenService(IOptions<JwtTokenSettings> options, IClock clock)
    {
        _settings = options.Value;
        _clock = clock;
    }

    public GeneratedTokenResult GenerateToken(int staffId, string username, string roleName)
    {
        if (string.IsNullOrWhiteSpace(_settings.Issuer) ||
            string.IsNullOrWhiteSpace(_settings.Audience) ||
            string.IsNullOrWhiteSpace(_settings.SecretKey) ||
            _settings.SecretKey.Length < JwtTokenSettings.MinimumSecretKeyLength ||
            _settings.ExpirationMinutes is < 1 or > 1440)
        {
            throw new InvalidOperationException(
                "JWT signing configuration is missing or invalid. Configure Jwt:Issuer, Jwt:Audience, Jwt:SecretKey (min 32 chars), and Jwt:ExpirationMinutes.");
        }

        var now = _clock.UtcNow;
        var expiresAt = now.AddMinutes(_settings.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, staffId.ToString()),
            new(ClaimTypes.NameIdentifier, staffId.ToString()),
            new(ClaimTypes.Name, username),
            new(ClaimTypes.Role, roleName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        var serialized = new JwtSecurityTokenHandler().WriteToken(token);
        return new GeneratedTokenResult(serialized, expiresAt);
    }
}
