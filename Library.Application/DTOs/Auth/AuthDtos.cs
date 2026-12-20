namespace Library.Application.DTOs.Auth;

/// <summary>
/// Request payload for staff authentication (POST /api/v1/auth/login).
/// </summary>
public sealed record LoginRequestDto
{
    public string Username { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
}

/// <summary>
/// Response payload returned after successful staff login.
/// Contains only safe staff profile fields (never password hashes or secrets).
/// </summary>
public sealed record LoginResponseDto
{
    public string AccessToken { get; init; } = string.Empty;
    public string TokenType { get; init; } = "Bearer";
    public DateTime ExpiresAtUtc { get; init; }
    public Staff.StaffResponseDto Staff { get; init; } = null!;
}

/// <summary>
/// Represents a generated JWT access token and its UTC expiration instant.
/// </summary>
public sealed record GeneratedTokenResult(string Token, DateTime ExpiresAtUtc);

/// <summary>
/// Result of validating that a token's staff account still exists, is active,
/// and holds the same role as embedded in the token.
/// </summary>
public sealed record StaffTokenValidationResult(bool IsValid, string? Reason = null);
