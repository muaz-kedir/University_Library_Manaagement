namespace Library.Application.DTOs.Reservations;

public sealed record CreateReservationRequestDto
{
    public int MemberId { get; init; }
    public int ResourceId { get; init; }
}

public sealed record CancelReservationRequestDto
{
    public string Reason { get; init; } = string.Empty;
}

public sealed record ReservationDto
{
    public int ReservationId { get; init; }
    public int ResourceId { get; init; }
    public string ResourceTitle { get; init; } = string.Empty;
    public int MemberId { get; init; }
    public string MemberName { get; init; } = string.Empty;
    public string MemberIdType { get; init; } = string.Empty;
    public string MemberIdNumber { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public string Status { get; init; } = string.Empty;
    public int? AllocatedCopyId { get; init; }
    public DateTime? AllocatedAt { get; init; }
    public DateTime? CollectionDeadline { get; init; }
    public int? LoanItemId { get; init; }
    public int? LoanId { get; init; }
    public string? CancelReason { get; init; }
    public DateTime? ClosedAt { get; init; }
    public int? QueuePosition { get; init; }
}

public sealed record CollectReservationResultDto
{
    public ReservationDto Reservation { get; init; } = null!;
    public Library.Application.DTOs.Loans.LoanReceiptDto Receipt { get; init; } = null!;
}

public sealed record ReservationListQueryDto
{
    public int? MemberId { get; init; }
    public int? ResourceId { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}
