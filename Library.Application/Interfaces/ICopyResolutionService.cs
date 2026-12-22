using Library.Application.DTOs.CopyResolutions;

namespace Library.Application.Interfaces;

public interface ICopyResolutionService
{
    Task<IReadOnlyList<PendingCopyResolutionDto>> GetPendingAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CopyResolutionResponseDto>> GetHistoryAsync(
        int copyId,
        CancellationToken cancellationToken = default);

    Task<CopyResolutionResponseDto> RepairAsync(
        int copyId,
        CopyResolutionRequestDto request,
        int resolvedByStaffId,
        CancellationToken cancellationToken = default);

    Task<CopyResolutionResponseDto> ReplaceAsync(
        int copyId,
        ReplaceLostCopyRequestDto request,
        int resolvedByStaffId,
        CancellationToken cancellationToken = default);

    Task<CopyResolutionResponseDto> WriteOffAsync(
        int copyId,
        CopyResolutionRequestDto request,
        int resolvedByStaffId,
        CancellationToken cancellationToken = default);
}
