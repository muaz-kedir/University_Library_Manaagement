namespace Library.Application.DTOs.Staff;

/// <summary>
/// Safe representation of a staff account returned by API endpoints.
/// Never includes PasswordHash or credentials.
/// </summary>
public sealed record StaffResponseDto
{
    public int StaffId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public string AccountStatus { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Request payload for Manager-only staff account creation (POST /api/v1/staff).
/// </summary>
public sealed record CreateStaffRequestDto
{
    public string FullName { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
}

/// <summary>
/// Request payload for updating editable staff fields (PUT /api/v1/staff/{id}).
/// Protected fields (StaffId, Username, Role, AccountStatus, PasswordHash) cannot be altered here.
/// </summary>
public sealed record UpdateStaffRequestDto
{
    public string FullName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
}

/// <summary>
/// Request payload for Manager-only staff role changes (PUT /api/v1/staff/{id}/role).
/// </summary>
public sealed record ChangeStaffRoleRequestDto
{
    public string Role { get; init; } = string.Empty;
}

/// <summary>
/// Query parameters for paginated staff listing (GET /api/v1/staff).
/// </summary>
public sealed record StaffListQueryDto
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
