using Library.Application.DTOs.Configuration;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages SubjectCategories lookup records (US-03, BR-36).
/// Supports activation/deactivation instead of destructive deletion.
/// </summary>
public interface ISubjectCategoryService
{
    Task<IReadOnlyList<SubjectCategoryResponseDto>> ListAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<SubjectCategoryResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<SubjectCategoryResponseDto> CreateAsync(CreateSubjectCategoryRequestDto request, CancellationToken cancellationToken = default);
    Task<SubjectCategoryResponseDto> UpdateAsync(int id, UpdateSubjectCategoryRequestDto request, CancellationToken cancellationToken = default);
    Task<SubjectCategoryResponseDto> ActivateAsync(int id, CancellationToken cancellationToken = default);
    Task<SubjectCategoryResponseDto> DeactivateAsync(int id, CancellationToken cancellationToken = default);
}
