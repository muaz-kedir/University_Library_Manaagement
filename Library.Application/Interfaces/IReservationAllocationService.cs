using Library.Application.DTOs.Returns;
using Library.Domain.Entities;

namespace Library.Application.Interfaces;

/// <summary>Single authoritative FIFO allocation implementation, called inside an existing transaction.</summary>
public interface IReservationAllocationService
{
    Task<ReturnAllocationDto?> AllocateNextAsync(int resourceId, Copy copy, DateTime now, CancellationToken cancellationToken = default);
}
