using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Staff;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>
/// Implements staff-only login, current profile lookup, and database-backed
/// active-account/role validation for issued JWT bearer tokens (US-01, BR-26, BR-31).
/// </summary>
public sealed class AuthenticationService : IAuthenticationService
{
    private const string InvalidCredentialsMessage = "Invalid username or password.";

    // Pre-computed dummy BCrypt hash used to equalize verification work for unknown usernames.
    private static readonly string DummyPasswordHash = BCrypt.Net.BCrypt.HashPassword("__ulms_timing_equalizer__");

    private readonly LibraryDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        LibraryDbContext db,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        ILogger<AuthenticationService> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public async Task<LoginResponseDto> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var username = request.Username.Trim();
        var lowerUsername = username.ToLowerInvariant();

        var staff = await _db.StaffUsers
            .AsNoTracking()
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.Username.ToLower() == lowerUsername, cancellationToken);

        if (staff is null)
        {
            _passwordHasher.Verify(request.Password, DummyPasswordHash);
            _logger.LogWarning("Failed login attempt for unknown staff identifier.");
            throw new UnauthorizedAppException(InvalidCredentialsMessage);
        }

        var passwordValid = _passwordHasher.Verify(request.Password, staff.PasswordHash);
        if (!passwordValid || staff.AccountStatus != DomainConstants.AccountStatuses.Active)
        {
            _logger.LogWarning(
                "Failed login attempt for StaffId {StaffId} (Inactive={IsInactive}).",
                staff.StaffId,
                staff.AccountStatus != DomainConstants.AccountStatuses.Active);
            throw new UnauthorizedAppException(InvalidCredentialsMessage);
        }

        var token = _jwtTokenService.GenerateToken(staff.StaffId, staff.Username, staff.Role.RoleName);

        _logger.LogInformation("StaffId {StaffId} authenticated successfully with role {Role}.", staff.StaffId, staff.Role.RoleName);

        return new LoginResponseDto
        {
            AccessToken = token.Token,
            TokenType = "Bearer",
            ExpiresAtUtc = token.ExpiresAtUtc,
            Staff = MapToResponse(staff)
        };
    }

    public async Task<StaffResponseDto> GetCurrentProfileAsync(
        int staffId,
        CancellationToken cancellationToken = default)
    {
        var staff = await _db.StaffUsers
            .AsNoTracking()
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken);

        if (staff is null || staff.AccountStatus != DomainConstants.AccountStatuses.Active)
        {
            throw new UnauthorizedAppException("Staff account is inactive or unavailable.");
        }

        return MapToResponse(staff);
    }

    public async Task<StaffTokenValidationResult> ValidateActiveTokenAsync(
        int staffId,
        string tokenRole,
        CancellationToken cancellationToken = default)
    {
        var staff = await _db.StaffUsers
            .AsNoTracking()
            .Where(s => s.StaffId == staffId)
            .Select(s => new { s.AccountStatus, RoleName = s.Role.RoleName })
            .FirstOrDefaultAsync(cancellationToken);

        if (staff is null)
        {
            return new StaffTokenValidationResult(false, "Staff account no longer exists.");
        }

        if (staff.AccountStatus != DomainConstants.AccountStatuses.Active)
        {
            return new StaffTokenValidationResult(false, "Staff account is inactive.");
        }

        if (!string.Equals(staff.RoleName, tokenRole, StringComparison.Ordinal))
        {
            return new StaffTokenValidationResult(false, "Staff role has changed; please sign in again.");
        }

        return new StaffTokenValidationResult(true);
    }

    internal static StaffResponseDto MapToResponse(Library.Domain.Entities.StaffUser staff)
    {
        return new StaffResponseDto
        {
            StaffId = staff.StaffId,
            FullName = staff.FullName,
            Username = staff.Username,
            Email = staff.Email,
            Role = staff.Role.RoleName,
            AccountStatus = staff.AccountStatus,
            CreatedAt = staff.CreatedAt
        };
    }
}
