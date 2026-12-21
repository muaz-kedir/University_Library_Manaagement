namespace Library.Application.DTOs.Members;

/// <summary>
/// Query parameters for searching, filtering, and paging library members (staff only).
/// Search matches FullName, IdNumber, Email, or Phone case-insensitively.
/// </summary>
public sealed record MemberListQueryDto
{
    public string? Search { get; init; }
    public int? MemberCategoryId { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Summary DTO representing a registered library member (never includes staff credentials or login data).
/// </summary>
public sealed record MemberSummaryDto
{
    public int MemberId { get; init; }
    public string IdType { get; init; } = string.Empty;
    public string IdNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public int MemberCategoryId { get; init; }
    public string MemberCategoryName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime RegisteredAt { get; init; }
}

/// <summary>
/// Detailed staff DTO representing a registered member, category policy summary, and derived open-loan count.
/// </summary>
public sealed record MemberDetailDto
{
    public int MemberId { get; init; }
    public string IdType { get; init; } = string.Empty;
    public string IdNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public int MemberCategoryId { get; init; }
    public string MemberCategoryName { get; init; } = string.Empty;
    public string CategoryIdType { get; init; } = string.Empty;
    public int MaxLoans { get; init; }
    public int LoanDurationDays { get; init; }
    public int MaxRenewals { get; init; }
    public bool RenewalAllowed { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime RegisteredAt { get; init; }
    public int OpenLoansCount { get; init; }
}

/// <summary>
/// Request payload for registering a new library member (POST /api/v1/members).
/// Status is always initialized to 'Active' (BR-05). IdType must match MemberCategory.IdType (Addendum 2.1).
/// </summary>
public sealed record RegisterMemberRequestDto
{
    public string IdType { get; init; } = string.Empty;
    public string IdNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public int MemberCategoryId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
}

/// <summary>
/// Request payload for updating editable member fields (PUT /api/v1/members/{id}).
/// IdType and IdNumber are intentionally excluded because they are immutable after registration (US-09 AC3, Addendum 2.1).
/// </summary>
public sealed record UpdateMemberRequestDto
{
    public string FullName { get; init; } = string.Empty;
    public int MemberCategoryId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string Phone { get; init; } = string.Empty;
}

/// <summary>
/// Request payload for member status transitions (suspend, lift-suspension, deactivate, reactivate).
/// </summary>
public sealed record ChangeMemberStatusRequestDto
{
    public string Reason { get; init; } = string.Empty;
}

/// <summary>
/// Read-only audit entry from MemberStatusHistory (BR-08, Schema §3.11).
/// </summary>
public sealed record MemberStatusHistoryItemDto
{
    public int HistoryId { get; init; }
    public int MemberId { get; init; }
    public string OldStatus { get; init; } = string.Empty;
    public string NewStatus { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public int ChangedBy { get; init; }
    public string ChangedByName { get; init; } = string.Empty;
    public DateTime ChangedAt { get; init; }
}
