using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Staff;

namespace Library.Application.Interfaces;

/// <summary>
/// Application contract for staff authentication, current profile retrieval,
/// and token-to-database active-account validation.
/// </summary>
public interface IAuthenticationService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<StaffResponseDto> GetCurrentProfileAsync(int staffId, CancellationToken cancellationToken = default);
    Task<StaffTokenValidationResult> ValidateActiveTokenAsync(int staffId, string tokenRole, CancellationToken cancellationToken = default);
}
