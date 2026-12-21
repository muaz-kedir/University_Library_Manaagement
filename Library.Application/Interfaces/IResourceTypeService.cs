using Library.Application.DTOs.Configuration;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages ResourceTypes lookup records (US-03, BR-36).
/// Supports activation/deactivation instead of destructive deletion.
/// </summary>
public interface IResourceTypeService
{
    Task<IReadOnlyList<ResourceTypeResponseDto>> ListAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<ResourceTypeResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ResourceTypeResponseDto> CreateAsync(CreateResourceTypeRequestDto request, CancellationToken cancellationToken = default);
    Task<ResourceTypeResponseDto> UpdateAsync(int id, UpdateResourceTypeRequestDto request, CancellationToken cancellationToken = default);
    Task<ResourceTypeResponseDto> ActivateAsync(int id, CancellationToken cancellationToken = default);
    Task<ResourceTypeResponseDto> DeactivateAsync(int id, CancellationToken cancellationToken = default);
}
