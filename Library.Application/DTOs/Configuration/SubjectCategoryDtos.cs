namespace Library.Application.DTOs.Configuration;

/// <summary>
/// Representation of a subject category lookup record.
/// </summary>
public sealed record SubjectCategoryResponseDto
{
    public int SubjectCategoryId { get; init; }
    public string SubjectName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}

/// <summary>
/// Request payload for creating a subject category (POST /api/v1/subject-categories).
/// </summary>
public sealed record CreateSubjectCategoryRequestDto
{
    public string SubjectName { get; init; } = string.Empty;
}

/// <summary>
/// Request payload for updating a subject category name (PUT /api/v1/subject-categories/{id}).
/// </summary>
public sealed record UpdateSubjectCategoryRequestDto
{
    public string SubjectName { get; init; } = string.Empty;
}
