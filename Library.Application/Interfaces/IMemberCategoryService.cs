using Library.Application.DTOs.Configuration;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages MemberCategories policy records (US-04, BR-04, BR-36).
/// No delete or deactivate operation is supported because the approved schema has no IsActive column
/// and Members holds a RESTRICT foreign key to MemberCategories.
/// </summary>
public interface IMemberCategoryService
{
    Task<IReadOnlyList<MemberCategoryResponseDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<MemberCategoryResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<MemberCategoryResponseDto> CreateAsync(CreateMemberCategoryRequestDto request, CancellationToken cancellationToken = default);
    Task<MemberCategoryResponseDto> UpdateAsync(int id, UpdateMemberCategoryRequestDto request, CancellationToken cancellationToken = default);
}
