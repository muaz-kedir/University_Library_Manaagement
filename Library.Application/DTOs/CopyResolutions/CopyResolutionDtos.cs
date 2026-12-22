namespace Library.Application.DTOs.CopyResolutions;

public sealed record CopyResolutionRequestDto
{
    public string Reason { get; init; } = string.Empty;
}

public sealed record ReplaceLostCopyRequestDto
{
    public string Reason { get; init; } = string.Empty;
    public string? Barcode { get; init; }
    public string? Notes { get; init; }
}

public sealed record PendingCopyResolutionDto
{
    public int CopyId { get; init; }
    public string? Barcode { get; init; }
    public int ResourceId { get; init; }
    public string ResourceTitle { get; init; } = string.Empty;
    public string ResourceType { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public PendingCopyLoanItemDto? LatestLoanItem { get; init; }
}

public sealed record PendingCopyLoanItemDto
{
    public int LoanItemId { get; init; }
    public int LoanId { get; init; }
    public DateOnly DueDate { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime? ReturnedAt { get; init; }
    public string? ReturnCondition { get; init; }
    public string? ReturnNote { get; init; }
}

public sealed record CopyResolutionResponseDto
{
    public int ResolutionId { get; init; }
    public int CopyId { get; init; }
    public string CopyStatusBefore { get; init; } = string.Empty;
    public string Decision { get; init; } = string.Empty;
    public string Reason { get; init; } = string.Empty;
    public int? ReplacementCopyId { get; init; }
    public ResolvedReplacementCopyDto? ReplacementCopy { get; init; }
    public int ResolvedBy { get; init; }
    public string ResolvedByName { get; init; } = string.Empty;
    public DateTime ResolvedAt { get; init; }
}

public sealed record ResolvedReplacementCopyDto
{
    public int CopyId { get; init; }
    public int ResourceId { get; init; }
    public string? Barcode { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}
