using Library.Application.Common;
using Library.Application.DTOs.Members;

namespace Library.Application.Interfaces;

/// <summary>
/// Manages staff-administered library member records, immutable composite identity enforcement,
/// status transitions with unreturned-loan protection, and immutable audit history
/// (US-09, US-10, BR-01..BR-03, BR-05, BR-07, BR-08, Addendum 2.1).
/// </summary>
public interface IMemberService
{
    Task<PagedResult<MemberSummaryDto>> ListAsync(
        MemberListQueryDto query,
        CancellationToken cancellationToken = default);

    Task<MemberDetailDto> GetByIdAsync(
        int memberId,
        CancellationToken cancellationToken = default);

    Task<MemberDetailDto> RegisterAsync(
        RegisterMemberRequestDto request,
        CancellationToken cancellationToken = default);

    Task<MemberDetailDto> UpdateAsync(
        int memberId,
        UpdateMemberRequestDto request,
        CancellationToken cancellationToken = default);

    Task<MemberDetailDto> SuspendAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default);

    Task<MemberDetailDto> LiftSuspensionAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default);

    Task<MemberDetailDto> DeactivateAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default);

    Task<MemberDetailDto> ReactivateAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MemberStatusHistoryItemDto>> GetStatusHistoryAsync(
        int memberId,
        CancellationToken cancellationToken = default);
}
