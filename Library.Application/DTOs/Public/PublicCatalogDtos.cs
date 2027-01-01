namespace Library.Application.DTOs.Public;

/// <summary>
/// Query parameters for searching, filtering, and paging the public catalog (US-05, BR-29).
/// Default PageSize is 10 per Mini-SRS US-05 AC1.
/// </summary>
public sealed record PublicCatalogQueryDto
{
    public string? Search { get; init; }
    public int? ResourceTypeId { get; init; }
    public int? SubjectCategoryId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Public catalog summary item returned without authentication.
/// Intentionally excludes ShelfLocation, CopyId, Barcode, copy counts, status internals,
/// member data, and staff data (BR-30).
/// </summary>
public sealed record PublicCatalogItemDto
{
    public int ResourceId { get; init; }
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<string> Authors { get; init; } = Array.Empty<string>();
    public string ResourceTypeName { get; init; } = string.Empty;
    public string SubjectCategoryName { get; init; } = string.Empty;
    public int PublicationYear { get; init; }
    public string? CoverImagePath { get; init; }
    public string AvailabilityStatus { get; init; } = string.Empty;
}

/// <summary>
/// Minimal active classification option exposed to anonymous public catalog filter dropdowns.
/// </summary>
public sealed record PublicFilterOptionDto
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
}

/// <summary>
/// Public bibliographic detail view returned without authentication (US-05 AC3, BR-29, BR-30, BR-34).
/// Never includes ShelfLocation, CopyId, Barcode, copy counts, internal status/audit fields,
/// member data, or staff data.
/// </summary>
public sealed record PublicCatalogDetailDto
{
    public int ResourceId { get; init; }
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<string> Authors { get; init; } = Array.Empty<string>();
    public string ResourceTypeName { get; init; } = string.Empty;
    public string SubjectCategoryName { get; init; } = string.Empty;
    public int PublicationYear { get; init; }
    public string? Publisher { get; init; }
    public string? IsbnIssn { get; init; }
    public string? CoverImagePath { get; init; }
    public string AvailabilityStatus { get; init; } = string.Empty;
}
