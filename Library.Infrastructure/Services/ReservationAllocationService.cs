using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Infrastructure.Services;

/// <summary>Allocates one copy to the first eligible Active member in FIFO queue order.</summary>
public sealed class ReservationAllocationService(LibraryDbContext db) : IReservationAllocationService
{
    public async Task<Library.Application.DTOs.Returns.ReturnAllocationDto?> AllocateNextAsync(int resourceId, Copy copy, DateTime now, CancellationToken cancellationToken = default)
    {
        var waiting = db.Reservations.Where(x => x.ResourceId == resourceId && x.Status == DomainConstants.ReservationStatuses.Waiting);
        var next = await waiting.Where(x => x.Member.Status == DomainConstants.MemberStatuses.Active)
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.ReservationId).FirstOrDefaultAsync(cancellationToken);
        if (next is null)
        {
            copy.Status = DomainConstants.CopyStatuses.Available;
            return null;
        }

        var period = await db.LibrarySettings.Where(x => x.SettingId == DomainConstants.SingletonSettingId)
            .Select(x => (int?)x.CollectionPeriodHours).SingleOrDefaultAsync(cancellationToken)
            ?? throw new ConflictException("Library collection period is not configured.");
        var deadline = now.AddHours(period);
        next.Status = DomainConstants.ReservationStatuses.Allocated;
        next.AllocatedCopyId = copy.CopyId;
        next.AllocatedAt = now;
        next.CollectionDeadline = deadline;
        copy.Status = DomainConstants.CopyStatuses.Reserved;

        var notification = await db.EmailNotifications.SingleOrDefaultAsync(x =>
            x.ReservationId == next.ReservationId && x.Type == DomainConstants.EmailTypes.HoldAvailable, cancellationToken);
        if (notification is null)
            db.EmailNotifications.Add(new EmailNotification
            {
                MemberId = next.MemberId,
                ReservationId = next.ReservationId,
                Type = DomainConstants.EmailTypes.HoldAvailable,
                Status = DomainConstants.EmailStatuses.Pending,
                AttemptCount = 0,
                CreatedAt = now
            });
        else if (notification.MemberId != next.MemberId)
            throw new ConflictException("Existing hold notification does not match the reservation member.");
        return new Library.Application.DTOs.Returns.ReturnAllocationDto(next.ReservationId, next.MemberId, copy.CopyId, now, deadline);
    }
}
