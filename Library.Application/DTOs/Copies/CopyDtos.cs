namespace Library.Application.DTOs.Copies;

/// <summary>
/// Query parameters for searching, filtering, and paging physical copies (staff only).
/// Search matches numeric CopyId, Barcode, or Resource Title.
/// </summary>
public sealed record CopyListQueryDto
{
    public string? Search { get; init; }
    public int? ResourceId { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Staff-only representation of an individual physical copy (US-07, BR-09, BR-10).
/// Includes ResourceTitle and ResourceShelfLocation via read-only join from Resources.
/// Never used for public catalog endpoints (BR-30).
/// </summary>
public sealed record CopyResponseDto
{
    public int CopyId { get; init; }
    public int ResourceId { get; init; }
    public string ResourceTitle { get; init; } = string.Empty;
    public string? ResourceShelfLocation { get; init; }
    public string? Barcode { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? Notes { get; init; }
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Staff-only summary of all physical copies for a single resource, including derived counts (BR-09).
/// </summary>
public sealed record ResourceCopiesResponseDto
{
    public int ResourceId { get; init; }
    public string ResourceTitle { get; init; } = string.Empty;
    public string? ShelfLocation { get; init; }
    public string ResourceStatus { get; init; } = string.Empty;
    public int TotalCopies { get; init; }
    public int AvailableCopies { get; init; }
    public int BorrowedCopies { get; init; }
    public int ReservedCopies { get; init; }
    public int DamagedCopies { get; init; }
    public int LostCopies { get; init; }
    public int ArchivedCopies { get; init; }
    public IReadOnlyList<CopyResponseDto> Copies { get; init; } = Array.Empty<CopyResponseDto>();
}

/// <summary>
/// Request payload for registering a physical copy for a resource (POST /api/v1/resources/{resourceId}/copies).
/// Status always starts as 'Available' per BR-09.
/// </summary>
public sealed record CreateCopyRequestDto
{
    public string? Barcode { get; init; }
    public string? Notes { get; init; }
}

/// <summary>
/// Request payload for updating editable copy metadata (PUT /api/v1/copies/{id}).
/// Status cannot be modified here because Borrowed, Reserved, Damaged, and Lost change
/// only through circulation or resolution workflows (US-07 AC3, BR-11, BR-21).
/// </summary>
public sealed record UpdateCopyRequestDto
{
    public string? Barcode { get; init; }
    public string? Notes { get; init; }
}
