using Library.Application.Common;
using Library.Application.DTOs.Staff;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Library.Infrastructure.Services;

/// <summary>
/// Implements Manager-only staff account management (US-02, BR-26) with
/// PostgreSQL row-locked last-active-Manager protection against concurrent
/// deactivation or demotion requests.
/// </summary>
public sealed class StaffManagementService : IStaffManagementService
{
    private const string LastActiveManagerMessage = "Cannot deactivate or demote the last active Manager.";

    private readonly LibraryDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;
    private readonly ILogger<StaffManagementService> _logger;

    public StaffManagementService(
        LibraryDbContext db,
        IPasswordHasher passwordHasher,
        IClock clock,
        ILogger<StaffManagementService> logger)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _clock = clock;
        _logger = logger;
    }

    public async Task<StaffResponseDto> CreateAsync(
        CreateStaffRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var roleName = NormalizeApprovedRole(request.Role);
        var username = request.Username.Trim();
        var lowerUsername = username.ToLowerInvariant();

        var role = await _db.Roles
            .FirstOrDefaultAsync(r => r.RoleName == roleName, cancellationToken)
            ?? throw new NotFoundException($"Role '{roleName}' does not exist.");

        var usernameExists = await _db.StaffUsers
            .AnyAsync(s => s.Username.ToLower() == lowerUsername, cancellationToken);
        if (usernameExists)
        {
            throw new ConflictException($"Username '{username}' is already in use.");
        }

        var staff = new StaffUser
        {
            FullName = request.FullName.Trim(),
            Username = username,
            Email = request.Email.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            RoleId = role.RoleId,
            AccountStatus = DomainConstants.AccountStatuses.Active,
            CreatedAt = _clock.UtcNow
        };

        _db.StaffUsers.Add(staff);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"Username '{username}' is already in use.");
        }

        staff.Role = role;
        _logger.LogInformation("Created staff account StaffId {StaffId} with role {Role}.", staff.StaffId, role.RoleName);
        return AuthenticationService.MapToResponse(staff);
    }

    public async Task<PagedResult<StaffResponseDto>> ListAsync(
        StaffListQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var baseQuery = _db.StaffUsers
            .AsNoTracking()
            .Include(s => s.Role)
            .OrderBy(s => s.StaffId);

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var items = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new StaffResponseDto
            {
                StaffId = s.StaffId,
                FullName = s.FullName,
                Username = s.Username,
                Email = s.Email,
                Role = s.Role.RoleName,
                AccountStatus = s.AccountStatus,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<StaffResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<StaffResponseDto> GetByIdAsync(
        int staffId,
        CancellationToken cancellationToken = default)
    {
        var staff = await _db.StaffUsers
            .AsNoTracking()
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken)
            ?? throw new NotFoundException($"Staff account {staffId} was not found.");

        return AuthenticationService.MapToResponse(staff);
    }

    public async Task<StaffResponseDto> UpdateAsync(
        int staffId,
        UpdateStaffRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var staff = await _db.StaffUsers
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken)
            ?? throw new NotFoundException($"Staff account {staffId} was not found.");

        staff.FullName = request.FullName.Trim();
        staff.Email = request.Email.Trim();

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Updated editable profile fields for StaffId {StaffId}.", staff.StaffId);
        return AuthenticationService.MapToResponse(staff);
    }

    public async Task<StaffResponseDto> ChangeRoleAsync(
        int staffId,
        ChangeStaffRoleRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var targetRoleName = NormalizeApprovedRole(request.Role);

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Serialize Manager-role count checks with a PostgreSQL row lock on the Manager role row.
        await LockManagerRoleRowAsync(cancellationToken);

        var staff = await _db.StaffUsers
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken)
            ?? throw new NotFoundException($"Staff account {staffId} was not found.");

        var targetRole = await _db.Roles
            .FirstOrDefaultAsync(r => r.RoleName == targetRoleName, cancellationToken)
            ?? throw new NotFoundException($"Role '{targetRoleName}' does not exist.");

        if (staff.RoleId == targetRole.RoleId)
        {
            await tx.CommitAsync(cancellationToken);
            return AuthenticationService.MapToResponse(staff);
        }

        var demotingActiveManager =
            staff.Role.RoleName == DomainConstants.RoleNames.Manager &&
            targetRole.RoleName != DomainConstants.RoleNames.Manager &&
            staff.AccountStatus == DomainConstants.AccountStatuses.Active;

        if (demotingActiveManager)
        {
            await EnsureAnotherActiveManagerExistsAsync(staff.StaffId, cancellationToken);
        }

        staff.RoleId = targetRole.RoleId;
        staff.Role = targetRole;
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        _logger.LogInformation("Changed role of StaffId {StaffId} to {Role}.", staff.StaffId, targetRole.RoleName);
        return AuthenticationService.MapToResponse(staff);
    }

    public async Task<StaffResponseDto> ActivateAsync(
        int staffId,
        CancellationToken cancellationToken = default)
    {
        var staff = await _db.StaffUsers
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken)
            ?? throw new NotFoundException($"Staff account {staffId} was not found.");

        if (staff.AccountStatus != DomainConstants.AccountStatuses.Active)
        {
            staff.AccountStatus = DomainConstants.AccountStatuses.Active;
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Activated StaffId {StaffId}.", staff.StaffId);
        }

        return AuthenticationService.MapToResponse(staff);
    }

    public async Task<StaffResponseDto> DeactivateAsync(
        int staffId,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Serialize concurrent deactivation/demotion requests against the single Manager role row.
        await LockManagerRoleRowAsync(cancellationToken);

        var staff = await _db.StaffUsers
            .Include(s => s.Role)
            .FirstOrDefaultAsync(s => s.StaffId == staffId, cancellationToken)
            ?? throw new NotFoundException($"Staff account {staffId} was not found.");

        if (staff.AccountStatus == DomainConstants.AccountStatuses.Inactive)
        {
            await tx.CommitAsync(cancellationToken);
            return AuthenticationService.MapToResponse(staff);
        }

        if (staff.Role.RoleName == DomainConstants.RoleNames.Manager)
        {
            await EnsureAnotherActiveManagerExistsAsync(staff.StaffId, cancellationToken);
        }

        staff.AccountStatus = DomainConstants.AccountStatuses.Inactive;
        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        _logger.LogInformation("Deactivated StaffId {StaffId}.", staff.StaffId);
        return AuthenticationService.MapToResponse(staff);
    }

    private async Task LockManagerRoleRowAsync(CancellationToken cancellationToken)
    {
        // PostgreSQL row-level exclusive lock prevents concurrent transactions from both
        // observing count == 2 and leaving zero active Managers.
        await _db.Database.ExecuteSqlRawAsync(
            """SELECT "RoleId" FROM public."Roles" WHERE "RoleName" = 'Manager' FOR UPDATE""",
            cancellationToken);
    }

    private async Task EnsureAnotherActiveManagerExistsAsync(int excludingStaffId, CancellationToken cancellationToken)
    {
        var hasAnotherActiveManager = await _db.StaffUsers
            .AnyAsync(
                s => s.StaffId != excludingStaffId &&
                     s.AccountStatus == DomainConstants.AccountStatuses.Active &&
                     s.Role.RoleName == DomainConstants.RoleNames.Manager,
                cancellationToken);

        if (!hasAnotherActiveManager)
        {
            throw new ConflictException(LastActiveManagerMessage);
        }
    }

    private static string NormalizeApprovedRole(string? role)
    {
        var trimmed = role?.Trim() ?? string.Empty;
        if (string.Equals(trimmed, DomainConstants.RoleNames.Manager, StringComparison.Ordinal))
        {
            return DomainConstants.RoleNames.Manager;
        }

        if (string.Equals(trimmed, DomainConstants.RoleNames.Assistant, StringComparison.Ordinal))
        {
            return DomainConstants.RoleNames.Assistant;
        }

        throw new RequestValidationException("Role", "Role must be either 'Manager' or 'Assistant'.");
    }
}
