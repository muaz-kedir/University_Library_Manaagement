using Library.Application.Common;
using Library.Application.DTOs.Reservations;

namespace Library.Application.Interfaces;

public interface IReservationService
{
    Task<ReservationDto> CreateAsync(CreateReservationRequestDto request, int staffId, CancellationToken cancellationToken = default);
    Task<ReservationDto> GetByIdAsync(int reservationId, CancellationToken cancellationToken = default);
    Task<ReservationDto> CancelAsync(int reservationId, CancelReservationRequestDto request, CancellationToken cancellationToken = default);
    Task<CollectReservationResultDto> CollectAsync(int reservationId, int staffId, CancellationToken cancellationToken = default);
    Task<PagedResult<ReservationDto>> ListAsync(ReservationListQueryDto query, CancellationToken cancellationToken = default);
    Task ExpireDueAsync(CancellationToken cancellationToken = default);
}
