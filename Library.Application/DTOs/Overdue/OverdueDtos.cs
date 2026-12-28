namespace Library.Application.DTOs.Overdue;

public sealed record OverdueQueryDto
{
    public int? MemberCategoryId { get; init; }
    public string? SortBy { get; init; } = "overdueDays";
    public string? SortDirection { get; init; } = "desc";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record OverdueLoanItemDto
{
    public int LoanId { get; init; }
    public int LoanItemId { get; init; }
    public int MemberId { get; init; }
    public string MemberName { get; init; } = string.Empty;
    public string MemberIdType { get; init; } = string.Empty;
    public string MemberIdNumber { get; init; } = string.Empty;
    public int MemberCategoryId { get; init; }
    public string MemberCategoryName { get; init; } = string.Empty;
    public int CopyId { get; init; }
    public string? Barcode { get; init; }
    public int ResourceId { get; init; }
    public string ResourceTitle { get; init; } = string.Empty;
    public DateOnly DueDate { get; init; }
    public int OverdueDays { get; init; }
    public int RenewalCount { get; init; }
    public string Status { get; init; } = string.Empty;
}
