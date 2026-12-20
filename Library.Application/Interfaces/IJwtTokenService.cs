using Library.Application.DTOs.Auth;

namespace Library.Application.Interfaces;

/// <summary>
/// Abstraction for issuing signed JWT access tokens for authenticated staff accounts.
/// </summary>
public interface IJwtTokenService
{
    GeneratedTokenResult GenerateToken(int staffId, string username, string roleName);
}
