using FluentValidation;
using Library.Application.Common;
using Library.Application.DTOs.Reservations;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Library.Infrastructure.Services;

/// <summary>Staff-assisted reservation creation, cancellation, collection, and queue listing (US-15/16, BR-16..19).</summary>
public sealed class ReservationService(
    LibraryDbContext db,
    IClock clock,
    IValidator<CreateReservationRequestDto> createValidator,
    IValidator<CancelReservationRequestDto> cancelValidator,
    IValidator<ReservationListQueryDto> listValidator,
    IReservationAllocationService allocationService,
    ILoanService loanService,
    ILogger<ReservationService> logger) : IReservationService
{
    public async Task<ReservationDto> CreateAsync(CreateReservationRequestDto request, int staffId, CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        if (staffId <= 0) throw new UnauthorizedAppException("Invalid authentication token.");
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var queuedMemberIds = await db.Reservations.AsNoTracking().Where(x => x.ResourceId == request.ResourceId && x.Status == DomainConstants.ReservationStatuses.Waiting)
            .Select(x => x.MemberId).Distinct().ToListAsync(cancellationToken);
        queuedMemberIds.Add(request.MemberId);
        foreach (var memberId in queuedMemberIds.Distinct().OrderBy(x => x)) await LockMember(memberId, cancellationToken);
        var copyIds = await db.Copies.AsNoTracking().Where(x => x.ResourceId == request.ResourceId)
            .OrderBy(x => x.CopyId).Select(x => x.CopyId).ToListAsync(cancellationToken);
        foreach (var copyId in copyIds)
            await LockCopy(copyId, cancellationToken);
        await db.Database.ExecuteSqlRawAsync("""SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""", [request.ResourceId], cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """SELECT "ReservationId" FROM public."Reservations" WHERE "ResourceId" = {0} AND "Status" = {1} ORDER BY "ReservationId" FOR UPDATE""",
            [request.ResourceId, DomainConstants.ReservationStatuses.Waiting], cancellationToken);
        var member = await db.Members.SingleOrDefaultAsync(x => x.MemberId == request.MemberId, cancellationToken)
            ?? throw new NotFoundException($"Member {request.MemberId} was not found.");
        var resource = await db.Resources.SingleOrDefaultAsync(x => x.ResourceId == request.ResourceId, cancellationToken)
            ?? throw new NotFoundException($"Resource {request.ResourceId} was not found.");
        if (member.Status != DomainConstants.MemberStatuses.Active)
            throw new ConflictException("Only Active members may make reservations.");
        if (resource.Status != DomainConstants.ResourceStatuses.Active)
            throw new ConflictException("Reservations cannot be made for archived resources.");
        if (await db.Copies.AnyAsync(x => x.ResourceId == resource.ResourceId && x.Status == DomainConstants.CopyStatuses.Available, cancellationToken))
            throw new ConflictException("A reservation can only be made when no copies are available.");
        if (await db.Reservations.AnyAsync(x => x.ResourceId == resource.ResourceId && x.MemberId == member.MemberId &&
                (x.Status == DomainConstants.ReservationStatuses.Waiting || x.Status == DomainConstants.ReservationStatuses.Allocated), cancellationToken))
            throw new ConflictException("Member already has an active reservation for this resource.");

        var row = new Reservation { ResourceId = resource.ResourceId, MemberId = member.MemberId, CreatedBy = staffId,
            CreatedAt = clock.UtcNow, Status = DomainConstants.ReservationStatuses.Waiting };
        db.Reservations.Add(row);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        { throw new ConflictException("Member already has an active reservation for this resource."); }
        await tx.CommitAsync(cancellationToken);
        logger.LogInformation("Reservation {ReservationId} created for MemberId {MemberId}, ResourceId {ResourceId} by StaffId {StaffId}.", row.ReservationId, member.MemberId, resource.ResourceId, staffId);
        return await GetDto(row.ReservationId, cancellationToken);
    }

    public async Task<ReservationDto> CancelAsync(int reservationId, CancelReservationRequestDto request, CancellationToken cancellationToken = default)
    {
        await cancelValidator.ValidateAndThrowAsync(request, cancellationToken);
        var target = await db.Reservations.AsNoTracking().Where(x => x.ReservationId == reservationId)
            .Select(x => new { x.MemberId, x.ResourceId, x.AllocatedCopyId }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Reservation {reservationId} was not found.");
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var queuedMemberIds = await db.Reservations.AsNoTracking().Where(x => x.ResourceId == target.ResourceId && x.Status == DomainConstants.ReservationStatuses.Waiting)
            .Select(x => x.MemberId).Distinct().ToListAsync(cancellationToken);
        queuedMemberIds.Add(target.MemberId);
        foreach (var memberId in queuedMemberIds.Distinct().OrderBy(x => x)) await LockMember(memberId, cancellationToken);
        if (target.AllocatedCopyId.HasValue)
            await db.Database.ExecuteSqlRawAsync("""SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""", [target.AllocatedCopyId.Value], cancellationToken);
        await db.Database.ExecuteSqlRawAsync("""SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""", [target.ResourceId], cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """SELECT "ReservationId" FROM public."Reservations" WHERE "ResourceId" = {0} AND "Status" = {1} ORDER BY "ReservationId" FOR UPDATE""",
            [target.ResourceId, DomainConstants.ReservationStatuses.Waiting], cancellationToken);
        await db.Database.ExecuteSqlRawAsync("""SELECT "ReservationId" FROM public."Reservations" WHERE "ReservationId" = {0} FOR UPDATE""", [reservationId], cancellationToken);
        var row = await db.Reservations.SingleAsync(x => x.ReservationId == reservationId, cancellationToken);
        if (row.Status is not (DomainConstants.ReservationStatuses.Waiting or DomainConstants.ReservationStatuses.Allocated))
            throw new ConflictException("Only Waiting or Allocated reservations can be cancelled.");
        Copy? releasedCopy = null;
        if (row.AllocatedCopyId.HasValue)
        {
            releasedCopy = await db.Copies.SingleAsync(x => x.CopyId == row.AllocatedCopyId.Value, cancellationToken);
            row.AllocatedAt = null;
            row.CollectionDeadline = null;
            row.AllocatedCopyId = null;
        }
        row.Status = DomainConstants.ReservationStatuses.Cancelled;
        row.CancelReason = request.Reason;
        row.ClosedAt = clock.UtcNow;
        if (releasedCopy is not null) await allocationService.AllocateNextAsync(row.ResourceId, releasedCopy, row.ClosedAt.Value, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return await GetDto(reservationId, cancellationToken);
    }

    public async Task<ReservationDto> CollectAsync(int reservationId, int staffId, CancellationToken cancellationToken = default)
    {
        await loanService.CollectReservationAsync(reservationId, staffId, cancellationToken);
        return await GetDto(reservationId, cancellationToken);
    }

    public async Task<PagedResult<ReservationDto>> ListAsync(ReservationListQueryDto query, CancellationToken cancellationToken = default)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        var rows = db.Reservations.AsNoTracking();
        if (query.MemberId.HasValue) rows = rows.Where(x => x.MemberId == query.MemberId);
        if (query.ResourceId.HasValue) rows = rows.Where(x => x.ResourceId == query.ResourceId);
        if (query.Status is not null) rows = rows.Where(x => x.Status == query.Status);
        var count = await rows.CountAsync(cancellationToken);
        var items = await rows.OrderBy(x => x.CreatedAt).ThenBy(x => x.ReservationId)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new ReservationDto { ReservationId = x.ReservationId, ResourceId = x.ResourceId,
                ResourceTitle = x.Resource.Title, MemberId = x.MemberId, MemberName = x.Member.FullName,
                CreatedAt = x.CreatedAt, Status = x.Status, AllocatedCopyId = x.AllocatedCopyId,
                AllocatedAt = x.AllocatedAt, CollectionDeadline = x.CollectionDeadline, LoanItemId = x.LoanItemId,
                CancelReason = x.CancelReason, ClosedAt = x.ClosedAt,
                QueuePosition = x.Status == DomainConstants.ReservationStatuses.Waiting
                    ? db.Reservations.Count(r => r.ResourceId == x.ResourceId && r.Status == DomainConstants.ReservationStatuses.Waiting &&
                        (r.CreatedAt < x.CreatedAt || (r.CreatedAt == x.CreatedAt && r.ReservationId <= x.ReservationId))) : null }).ToListAsync(cancellationToken);
        return new PagedResult<ReservationDto> { Items = items, Page = query.Page, PageSize = query.PageSize, TotalCount = count };
    }

    public async Task ExpireDueAsync(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            var id = await db.Reservations.AsNoTracking().Where(x => x.Status == DomainConstants.ReservationStatuses.Allocated && x.CollectionDeadline <= clock.UtcNow)
                .OrderBy(x => x.CollectionDeadline).ThenBy(x => x.ReservationId).Select(x => (int?)x.ReservationId).FirstOrDefaultAsync(cancellationToken);
            if (!id.HasValue) return;
            var target = await db.Reservations.AsNoTracking().Where(x => x.ReservationId == id.Value)
                .Select(x => new { x.MemberId, x.ResourceId, x.AllocatedCopyId }).SingleAsync(cancellationToken);
            var queued = await db.Reservations.AsNoTracking().Where(x => x.ResourceId == target.ResourceId && x.Status == DomainConstants.ReservationStatuses.Waiting)
                .Select(x => x.MemberId).Distinct().ToListAsync(cancellationToken);
            queued.Add(target.MemberId);
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            foreach (var memberId in queued.Distinct().OrderBy(x => x)) await LockMember(memberId, cancellationToken);
            if (target.AllocatedCopyId.HasValue)
                await db.Database.ExecuteSqlRawAsync("""SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""", [target.AllocatedCopyId.Value], cancellationToken);
            await db.Database.ExecuteSqlRawAsync("""SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""", [target.ResourceId], cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                """SELECT "ReservationId" FROM public."Reservations" WHERE "ResourceId" = {0} AND "Status" = {1} ORDER BY "ReservationId" FOR UPDATE""",
                [target.ResourceId, DomainConstants.ReservationStatuses.Waiting], cancellationToken);
            await db.Database.ExecuteSqlRawAsync("""SELECT "ReservationId" FROM public."Reservations" WHERE "ReservationId" = {0} FOR UPDATE""", [id.Value], cancellationToken);
            var row = await db.Reservations.SingleAsync(x => x.ReservationId == id.Value, cancellationToken);
            if (row.Status != DomainConstants.ReservationStatuses.Allocated || row.CollectionDeadline > clock.UtcNow)
            { await tx.RollbackAsync(cancellationToken); continue; }
            row.Status = DomainConstants.ReservationStatuses.Expired;
            row.ClosedAt = clock.UtcNow;
            if (row.AllocatedCopyId.HasValue)
            {
                var copy = await db.Copies.SingleAsync(x => x.CopyId == row.AllocatedCopyId.Value, cancellationToken);
                await allocationService.AllocateNextAsync(row.ResourceId, copy, row.ClosedAt.Value, cancellationToken);
            }
            if (!await db.EmailNotifications.AnyAsync(x =>
                    x.ReservationId == row.ReservationId && x.Type == DomainConstants.EmailTypes.HoldExpired, cancellationToken))
            {
                db.EmailNotifications.Add(new EmailNotification { MemberId = row.MemberId, ReservationId = row.ReservationId,
                    Type = DomainConstants.EmailTypes.HoldExpired, Status = DomainConstants.EmailStatuses.Pending,
                    AttemptCount = 0, CreatedAt = row.ClosedAt.Value });
            }
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
    }


    private async Task<ReservationDto> GetDto(int id, CancellationToken cancellationToken) =>
        await db.Reservations.AsNoTracking().Where(x => x.ReservationId == id)
            .Select(x => new ReservationDto { ReservationId = x.ReservationId, ResourceId = x.ResourceId,
                ResourceTitle = x.Resource.Title, MemberId = x.MemberId, MemberName = x.Member.FullName,
                CreatedAt = x.CreatedAt, Status = x.Status, AllocatedCopyId = x.AllocatedCopyId,
                AllocatedAt = x.AllocatedAt, CollectionDeadline = x.CollectionDeadline, LoanItemId = x.LoanItemId,
                CancelReason = x.CancelReason, ClosedAt = x.ClosedAt,
                QueuePosition = x.Status == DomainConstants.ReservationStatuses.Waiting
                    ? db.Reservations.Count(r => r.ResourceId == x.ResourceId && r.Status == DomainConstants.ReservationStatuses.Waiting &&
                        (r.CreatedAt < x.CreatedAt || (r.CreatedAt == x.CreatedAt && r.ReservationId <= x.ReservationId))) : null })
            .SingleAsync(cancellationToken);

    private Task<int> LockMember(int memberId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync("""SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""", [memberId], cancellationToken);

    private Task<int> LockCopy(int copyId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync("""SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""", [copyId], cancellationToken);
}
