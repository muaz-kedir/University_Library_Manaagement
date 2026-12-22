using Library.Domain.Constants;

namespace Library.Application.DTOs.Renewals;

public sealed record RenewalRequestDto
{
    public int LoanItemId { get; init; }
    public string Decision { get; init; } = DomainConstants.RenewalDecisions.Approved;
    public string? RejectionReason { get; init; }
}

public sealed record RenewalHistoryQueryDto
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed record RenewalHistoryDto
{
    public int RenewalId { get; init; }
    public int LoanItemId { get; init; }
    public DateTime RequestedAt { get; init; }
    public string Decision { get; init; } = string.Empty;
    public string? RejectionReason { get; init; }
    public DateOnly OldDueDate { get; init; }
    public DateOnly? NewDueDate { get; init; }
    public int ProcessedBy { get; init; }
}

public sealed record RenewalResultDto
{
    public int LoanId { get; init; }
    public RenewalHistoryDto Renewal { get; init; } = null!;
    public DateOnly DueDate { get; init; }
    public int RenewalCount { get; init; }
    public string Status { get; init; } = string.Empty;
}
