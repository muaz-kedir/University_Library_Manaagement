namespace Library.Application.DTOs.Configuration;

/// <summary>
/// Representation of a member category policy record.
/// Note: MemberCategories has no IsActive column in the approved 18-table schema.
/// </summary>
public sealed record MemberCategoryResponseDto
{
    public int MemberCategoryId { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string IdType { get; init; } = string.Empty;
    public int MaxLoans { get; init; }
    public int LoanDurationDays { get; init; }
    public int MaxRenewals { get; init; }
    public bool RenewalAllowed { get; init; }
}

/// <summary>
/// Request payload for creating a member category (POST /api/v1/member-categories).
/// </summary>
public sealed record CreateMemberCategoryRequestDto
{
    public string CategoryName { get; init; } = string.Empty;
    public string IdType { get; init; } = string.Empty;
    public int MaxLoans { get; init; }
    public int LoanDurationDays { get; init; }
    public int MaxRenewals { get; init; }
    public bool RenewalAllowed { get; init; }
}

/// <summary>
/// Request payload for updating a member category (PUT /api/v1/member-categories/{id}).
/// Changes apply to subsequent borrowing, renewal, and reservation operations only (BR-04).
/// </summary>
public sealed record UpdateMemberCategoryRequestDto
{
    public string CategoryName { get; init; } = string.Empty;
    public string IdType { get; init; } = string.Empty;
    public int MaxLoans { get; init; }
    public int LoanDurationDays { get; init; }
    public int MaxRenewals { get; init; }
    public bool RenewalAllowed { get; init; }
}
