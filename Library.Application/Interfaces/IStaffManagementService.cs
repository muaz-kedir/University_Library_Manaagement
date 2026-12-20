using Library.Application.Common;
using Library.Application.DTOs.Staff;

namespace Library.Application.Interfaces;

/// <summary>
/// Application contract for Manager-only staff account management (US-02, BR-26).
/// </summary>
public interface IStaffManagementService
{
    Task<StaffResponseDto> CreateAsync(CreateStaffRequestDto request, CancellationToken cancellationToken = default);
    Task<PagedResult<StaffResponseDto>> ListAsync(StaffListQueryDto query, CancellationToken cancellationToken = default);
    Task<StaffResponseDto> GetByIdAsync(int staffId, CancellationToken cancellationToken = default);
    Task<StaffResponseDto> UpdateAsync(int staffId, UpdateStaffRequestDto request, CancellationToken cancellationToken = default);
    Task<StaffResponseDto> ChangeRoleAsync(int staffId, ChangeStaffRoleRequestDto request, CancellationToken cancellationToken = default);
    Task<StaffResponseDto> ActivateAsync(int staffId, CancellationToken cancellationToken = default);
    Task<StaffResponseDto> DeactivateAsync(int staffId, CancellationToken cancellationToken = default);
}
