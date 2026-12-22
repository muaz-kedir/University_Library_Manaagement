namespace Library.Application.DTOs.Returns;

public sealed record ReturnRequestDto
{
    public int LoanItemId { get; init; }
    public string ReturnCondition { get; init; } = string.Empty;
    public string? ReturnNote { get; init; }
}

public sealed record OpenReturnQueryDto
{
    public int? MemberId { get; init; }
    public string? IdType { get; init; }
    public string? IdNumber { get; init; }
    public int? CopyId { get; init; }
    public int? LoanItemId { get; init; }
    public string? Barcode { get; init; }
    public string? ResourceTitle { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record OpenReturnItemDto
{
    public int LoanId { get; init; }
    public int LoanItemId { get; init; }
    public int MemberId { get; init; }
    public string MemberName { get; init; } = string.Empty;
    public string MemberIdType { get; init; } = string.Empty;
    public string MemberIdNumber { get; init; } = string.Empty;
    public int CopyId { get; init; }
    public string? Barcode { get; init; }
    public int ResourceId { get; init; }
    public string ResourceTitle { get; init; } = string.Empty;
    public DateTime CheckoutAt { get; init; }
    public DateOnly DueDate { get; init; }
    public int RenewalCount { get; init; }
    public string Status { get; init; } = string.Empty;
    public int OverdueDays { get; init; }
}

public sealed record ReturnAllocationDto(int ReservationId, int MemberId, int CopyId,
    DateTime AllocatedAt, DateTime CollectionDeadline);

public sealed record ReturnResultDto
{
    public int LoanId { get; init; }
    public int LoanItemId { get; init; }
    public int MemberId { get; init; }
    public int CopyId { get; init; }
    public int ResourceId { get; init; }
    public string ReturnCondition { get; init; } = string.Empty;
    public string? ReturnNote { get; init; }
    public DateTime ReturnedAt { get; init; }
    public int ReturnedBy { get; init; }
    public DateOnly DueDate { get; init; }
    public int OverdueDays { get; init; }
    public string Status { get; init; } = string.Empty;
    public string CopyStatus { get; init; } = string.Empty;
    public ReturnAllocationDto? Allocation { get; init; }
}
