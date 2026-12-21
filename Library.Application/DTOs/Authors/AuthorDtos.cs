namespace Library.Application.DTOs.Authors;

/// <summary>
/// Query parameters for paginated author listing and search.
/// </summary>
public sealed record AuthorListQueryDto
{
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>
/// Summary DTO representing an author record.
/// </summary>
public sealed record AuthorResponseDto
{
    public int AuthorId { get; init; }
    public string FullName { get; init; } = string.Empty;
}

/// <summary>
/// Lightweight reference to a resource associated with an author (staff view).
/// </summary>
public sealed record AuthorResourceSummaryDto
{
    public int ResourceId { get; init; }
    public string Title { get; init; } = string.Empty;
    public int PublicationYear { get; init; }
    public string Status { get; init; } = string.Empty;
    public byte AuthorOrder { get; init; }
}

/// <summary>
/// Detailed author response including associated resources ordered by title.
/// </summary>
public sealed record AuthorDetailResponseDto
{
    public int AuthorId { get; init; }
    public string FullName { get; init; } = string.Empty;
    public IReadOnlyList<AuthorResourceSummaryDto> Resources { get; init; } = Array.Empty<AuthorResourceSummaryDto>();
}

/// <summary>
/// Request payload for creating an author (POST /api/v1/authors).
/// </summary>
public sealed record CreateAuthorRequestDto
{
    public string FullName { get; init; } = string.Empty;
}

/// <summary>
/// Request payload for updating an author's name (PUT /api/v1/authors/{id}).
/// </summary>
public sealed record UpdateAuthorRequestDto
{
    public string FullName { get; init; } = string.Empty;
}
