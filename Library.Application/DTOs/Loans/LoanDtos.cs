namespace Library.Application.DTOs.Loans;

/// <summary>
/// Query parameters for paginated loan/receipt history (staff only).
/// </summary>
public sealed record LoanListQueryDto
{
    public int? MemberId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Request payload for multi-copy staff-assisted checkout (POST /api/v1/loans).
/// Copies may be identified by system-generated CopyId and/or scanned Barcode (US-11 AC1).
/// At least one copy must be supplied in total.
/// </summary>
public sealed record CheckoutRequestDto
{
    public int MemberId { get; init; }
    public IReadOnlyList<int>? CopyIds { get; init; }
    public IReadOnlyList<string>? Barcodes { get; init; }
}

/// <summary>
/// Line item returned on a checkout receipt or loan detail response.
/// </summary>
public sealed record LoanItemDto
{
    public int LoanItemId { get; init; }
    public int CopyId { get; init; }
    public int ResourceId { get; init; }
    public string ResourceTitle { get; init; } = string.Empty;
    public string? Barcode { get; init; }
    public DateOnly DueDate { get; init; }
    public int RenewalCount { get; init; }
    public string Status { get; init; } = string.Empty;
}

/// <summary>
/// Summary row returned in paginated loan listings.
/// </summary>
public sealed record LoanSummaryDto
{
    public int LoanId { get; init; }
    public int MemberId { get; init; }
    public string MemberName { get; init; } = string.Empty;
    public string MemberIdNumber { get; init; } = string.Empty;
    public int CheckedOutBy { get; init; }
    public string CheckedOutByName { get; init; } = string.Empty;
    public DateTime CheckoutAt { get; init; }
    public int ItemCount { get; init; }
}

/// <summary>
/// Full checkout receipt / loan detail (LoanId serves as receipt number per Schema §3.12, BR-13).
/// </summary>
public sealed record LoanReceiptDto
{
    public int LoanId { get; init; }
    public int MemberId { get; init; }
    public string MemberName { get; init; } = string.Empty;
    public string MemberIdType { get; init; } = string.Empty;
    public string MemberIdNumber { get; init; } = string.Empty;
    public string MemberCategoryName { get; init; } = string.Empty;
    public int LoanDurationDays { get; init; }
    public int CheckedOutBy { get; init; }
    public string CheckedOutByName { get; init; } = string.Empty;
    public DateTime CheckoutAt { get; init; }
    public IReadOnlyList<LoanItemDto> Items { get; init; } = Array.Empty<LoanItemDto>();
}
