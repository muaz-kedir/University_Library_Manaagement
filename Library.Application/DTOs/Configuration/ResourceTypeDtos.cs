namespace Library.Application.DTOs.Configuration;

/// <summary>
/// Representation of a resource type lookup record.
/// </summary>
public sealed record ResourceTypeResponseDto
{
    public int ResourceTypeId { get; init; }
    public string TypeName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}

/// <summary>
/// Request payload for creating a resource type (POST /api/v1/resource-types).
/// </summary>
public sealed record CreateResourceTypeRequestDto
{
    public string TypeName { get; init; } = string.Empty;
}

/// <summary>
/// Request payload for updating a resource type name (PUT /api/v1/resource-types/{id}).
/// </summary>
public sealed record UpdateResourceTypeRequestDto
{
    public string TypeName { get; init; } = string.Empty;
}
