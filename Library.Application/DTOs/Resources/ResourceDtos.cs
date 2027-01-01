namespace Library.Application.DTOs.Resources;

/// <summary>
/// Query parameters for staff resource listing, search, and filtering.
/// </summary>
public sealed record ResourceListQueryDto
{
    public string? Search { get; init; }
    public int? ResourceTypeId { get; init; }
    public int? SubjectCategoryId { get; init; }
    public string? Status { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Ordered author link attached to a staff resource response.
/// </summary>
public sealed record ResourceAuthorItemDto
{
    public int ResourceAuthorId { get; init; }
    public int AuthorId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public byte AuthorOrder { get; init; }
}

/// <summary>
/// Staff summary representation of a bibliographic resource (includes ShelfLocation and derived copy counts).
/// Never used for public catalog endpoints (BR-30).
/// </summary>
public sealed record ResourceSummaryDto
{
    public int ResourceId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int ResourceTypeId { get; init; }
    public string ResourceTypeName { get; init; } = string.Empty;
    public int SubjectCategoryId { get; init; }
    public string SubjectCategoryName { get; init; } = string.Empty;
    public int PublicationYear { get; init; }
    public string? Publisher { get; init; }
    public string? IsbnIssn { get; init; }
    public string? ShelfLocation { get; init; }
    public string? CoverImagePath { get; init; }
    public string Status { get; init; } = string.Empty;
    public IReadOnlyList<ResourceAuthorItemDto> Authors { get; init; } = Array.Empty<ResourceAuthorItemDto>();
    public int TotalCopies { get; init; }
    public int AvailableCopies { get; init; }
}

/// <summary>
/// Staff detail representation of a bibliographic resource.
/// Never used for public catalog endpoints (BR-30).
/// </summary>
public sealed record ResourceDetailDto
{
    public int ResourceId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int ResourceTypeId { get; init; }
    public string ResourceTypeName { get; init; } = string.Empty;
    public int SubjectCategoryId { get; init; }
    public string SubjectCategoryName { get; init; } = string.Empty;
    public int PublicationYear { get; init; }
    public string? Publisher { get; init; }
    public string? IsbnIssn { get; init; }
    public string? ShelfLocation { get; init; }
    public string? CoverImagePath { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime? ArchivedAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
    public IReadOnlyList<ResourceAuthorItemDto> Authors { get; init; } = Array.Empty<ResourceAuthorItemDto>();
    public int TotalCopies { get; init; }
    public int AvailableCopies { get; init; }
}

/// <summary>
/// Request payload for registering a new bibliographic resource (POST /api/v1/resources).
/// Optional AuthorIds are assigned contiguously starting at AuthorOrder = 1 within one transaction.
/// </summary>
public sealed record CreateResourceRequestDto
{
    public string Title { get; init; } = string.Empty;
    public int ResourceTypeId { get; init; }
    public int SubjectCategoryId { get; init; }
    public int PublicationYear { get; init; }
    public string? Publisher { get; init; }
    public string? IsbnIssn { get; init; }
    public string? ShelfLocation { get; init; }
    public string? CoverImagePath { get; init; }
    public IReadOnlyList<int>? AuthorIds { get; init; }
}

/// <summary>
/// Request payload for updating bibliographic metadata (PUT /api/v1/resources/{id}).
/// </summary>
public sealed record UpdateResourceRequestDto
{
    public string Title { get; init; } = string.Empty;
    public int ResourceTypeId { get; init; }
    public int SubjectCategoryId { get; init; }
    public int PublicationYear { get; init; }
    public string? Publisher { get; init; }
    public string? IsbnIssn { get; init; }
    public string? ShelfLocation { get; init; }
    public string? CoverImagePath { get; init; }
}

/// <summary>
/// Request payload for adding a single author association to a resource.
/// If AuthorOrder is omitted, the next contiguous order (max + 1) is assigned.
/// </summary>
public sealed record AddResourceAuthorRequestDto
{
    public int AuthorId { get; init; }
    public byte? AuthorOrder { get; init; }
}

/// <summary>
/// Request payload for atomically replacing and reordering all authors on a resource.
/// Authors are persisted contiguously with AuthorOrder = 1..N.
/// </summary>
public sealed record ReplaceResourceAuthorsRequestDto
{
    public IReadOnlyList<int> AuthorIds { get; init; } = Array.Empty<int>();
}
