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

/// <summary>Staff-assisted reservation creation, cancellation, collection, expiry, and queue listing (US-15/16, BR-16..19).</summary>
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
    private const int MaxQueueLockRetries = 5;

    public async Task<ReservationDto> CreateAsync(CreateReservationRequestDto request, int staffId, CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        if (staffId <= 0) throw new UnauthorizedAppException("Invalid authentication token.");

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        // Global lock order: Members -> Copies (ASC) -> Resources -> Reservations (ASC).
        await LockMember(request.MemberId, cancellationToken);
        var copyIds = await db.Copies.AsNoTracking()
            .Where(x => x.ResourceId == request.ResourceId)
            .OrderBy(x => x.CopyId)
            .Select(x => x.CopyId)
            .ToListAsync(cancellationToken);
        foreach (var copyId in copyIds)
            await LockCopy(copyId, cancellationToken);
        await LockResource(request.ResourceId, cancellationToken);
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
            throw new ConflictException("Copies are available; borrow instead");
        if (await db.Reservations.AnyAsync(x => x.ResourceId == resource.ResourceId && x.MemberId == member.MemberId &&
                (x.Status == DomainConstants.ReservationStatuses.Waiting || x.Status == DomainConstants.ReservationStatuses.Allocated), cancellationToken))
            throw new ConflictException("Reservation already exists");

        var row = new Reservation
        {
            ResourceId = resource.ResourceId,
            MemberId = member.MemberId,
            CreatedBy = staffId,
            CreatedAt = clock.UtcNow,
            Status = DomainConstants.ReservationStatuses.Waiting
        };
        db.Reservations.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("Reservation already exists");
        }

        await tx.CommitAsync(cancellationToken);
        logger.LogInformation("Reservation {ReservationId} created for MemberId {MemberId}, ResourceId {ResourceId} by StaffId {StaffId}.",
            row.ReservationId, member.MemberId, resource.ResourceId, staffId);
        return await GetDto(row.ReservationId, cancellationToken);
    }

    public async Task<ReservationDto> GetByIdAsync(int reservationId, CancellationToken cancellationToken = default)
    {
        if (reservationId <= 0)
            throw new RequestValidationException("ReservationId", "ReservationId must be greater than 0.");

        return await QueryDtos(db.Reservations.AsNoTracking().Where(x => x.ReservationId == reservationId))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Reservation {reservationId} was not found.");
    }

    public async Task<ReservationDto> CancelAsync(int reservationId, CancelReservationRequestDto request, CancellationToken cancellationToken = default)
    {
        if (reservationId <= 0)
            throw new RequestValidationException("ReservationId", "ReservationId must be greater than 0.");
        await cancelValidator.ValidateAndThrowAsync(request, cancellationToken);

        for (var attempt = 0; attempt < MaxQueueLockRetries; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            var target = await db.Reservations.AsNoTracking()
                .Where(x => x.ReservationId == reservationId)
                .Select(x => new { x.MemberId, x.ResourceId, x.AllocatedCopyId })
                .SingleOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException($"Reservation {reservationId} was not found.");

            var lockedMembers = await LockQueueMembersAsync(target.ResourceId, target.MemberId, cancellationToken);
            if (target.AllocatedCopyId.HasValue)
                await LockCopy(target.AllocatedCopyId.Value, cancellationToken);
            await LockResource(target.ResourceId, cancellationToken);
            await LockQueueAndTargetReservationsAsync(target.ResourceId, reservationId, cancellationToken);

            // Re-verify snapshot stability after acquiring Resource lock to prevent unlocked Copy/Member access.
            if (await IsQueueOrAllocationStaleAsync(target.ResourceId, reservationId, target.AllocatedCopyId, lockedMembers, cancellationToken))
            {
                await tx.RollbackAsync(cancellationToken);
                logger.LogWarning("Retrying cancellation for ReservationId {ReservationId} (attempt {Attempt}) because queue or allocation changed during lock acquisition.",
                    reservationId, attempt + 1);
                continue;
            }

            var row = await db.Reservations.SingleAsync(x => x.ReservationId == reservationId, cancellationToken);
            if (row.Status is not (DomainConstants.ReservationStatuses.Waiting or DomainConstants.ReservationStatuses.Allocated))
                throw new ConflictException("Only Waiting or Allocated reservations can be cancelled.");

            Copy? releasedCopy = null;
            if (row.AllocatedCopyId.HasValue)
            {
                releasedCopy = await db.Copies.SingleAsync(x => x.CopyId == row.AllocatedCopyId.Value, cancellationToken);
                if (releasedCopy.ResourceId != row.ResourceId)
                    throw new ConflictException($"Allocated copy {releasedCopy.CopyId} does not belong to resource {row.ResourceId}.");
                if (releasedCopy.Status != DomainConstants.CopyStatuses.Reserved)
                    throw new ConflictException($"Allocated copy {releasedCopy.CopyId} is {releasedCopy.Status} and cannot be released.");
                row.AllocatedAt = null;
                row.CollectionDeadline = null;
                row.AllocatedCopyId = null;
            }

            var now = clock.UtcNow;
            row.Status = DomainConstants.ReservationStatuses.Cancelled;
            row.CancelReason = request.Reason;
            row.ClosedAt = now;

            // Flush closing state before reallocating the same copy to avoid non-deferrable UX_Reservations_AllocatedCopyId collisions
            // when the next eligible Waiting reservation has a lower ReservationId than the cancelled reservation.
            await db.SaveChangesAsync(cancellationToken);

            if (releasedCopy is not null)
            {
                await allocationService.AllocateNextAsync(row.ResourceId, releasedCopy, now, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);
            logger.LogInformation("Cancelled ReservationId {ReservationId} (ResourceId {ResourceId}, MemberId {MemberId}).",
                reservationId, row.ResourceId, row.MemberId);
            return await GetDto(reservationId, cancellationToken);
        }

        throw new ConflictException("Reservation queue changed during cancellation. Please retry.");
    }

    public async Task<CollectReservationResultDto> CollectAsync(int reservationId, int staffId, CancellationToken cancellationToken = default)
    {
        var receipt = await loanService.CollectReservationAsync(reservationId, staffId, cancellationToken);
        var reservation = await GetDto(reservationId, cancellationToken);
        return new CollectReservationResultDto
        {
            Reservation = reservation,
            Receipt = receipt
        };
    }

    public async Task<PagedResult<ReservationDto>> ListAsync(ReservationListQueryDto query, CancellationToken cancellationToken = default)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        var rows = db.Reservations.AsNoTracking();
        if (query.MemberId.HasValue) rows = rows.Where(x => x.MemberId == query.MemberId);
        if (query.ResourceId.HasValue) rows = rows.Where(x => x.ResourceId == query.ResourceId);
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            rows = rows.Where(x => x.Status == status);
        }

        var count = await rows.CountAsync(cancellationToken);
        var items = await QueryDtos(rows.OrderBy(x => x.CreatedAt).ThenBy(x => x.ReservationId)
                .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize))
            .ToListAsync(cancellationToken);
        return new PagedResult<ReservationDto> { Items = items, Page = query.Page, PageSize = query.PageSize, TotalCount = count };
    }

    public async Task ExpireDueAsync(CancellationToken cancellationToken = default)
    {
        var failedIds = new HashSet<int>();
        var expiredCount = 0;

        while (true)
        {
            var now = clock.UtcNow;
            var id = await db.Reservations.AsNoTracking()
                .Where(x => x.Status == DomainConstants.ReservationStatuses.Allocated
                            && x.CollectionDeadline <= now
                            && !failedIds.Contains(x.ReservationId))
                .OrderBy(x => x.CollectionDeadline)
                .ThenBy(x => x.ReservationId)
                .Select(x => (int?)x.ReservationId)
                .FirstOrDefaultAsync(cancellationToken);

            if (!id.HasValue)
            {
                if (expiredCount > 0 || failedIds.Count > 0)
                {
                    logger.LogInformation("Reservation expiry pass completed: {ExpiredCount} expired, {FailedCount} failed.",
                        expiredCount, failedIds.Count);
                }
                return;
            }

            try
            {
                var expired = await ExpireOneAsync(id.Value, cancellationToken);
                if (expired) expiredCount++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                db.ChangeTracker.Clear();
                failedIds.Add(id.Value);
                logger.LogError(ex, "Failed to expire ReservationId {ReservationId}; continuing with remaining due reservations.", id.Value);
            }
        }
    }

    private async Task<bool> ExpireOneAsync(int reservationId, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxQueueLockRetries; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            var target = await db.Reservations.AsNoTracking()
                .Where(x => x.ReservationId == reservationId)
                .Select(x => new { x.MemberId, x.ResourceId, x.AllocatedCopyId })
                .SingleOrDefaultAsync(cancellationToken);
            if (target is null)
            {
                await tx.RollbackAsync(cancellationToken);
                return false;
            }

            var lockedMembers = await LockQueueMembersAsync(target.ResourceId, target.MemberId, cancellationToken);
            if (target.AllocatedCopyId.HasValue)
                await LockCopy(target.AllocatedCopyId.Value, cancellationToken);
            await LockResource(target.ResourceId, cancellationToken);
            await LockQueueAndTargetReservationsAsync(target.ResourceId, reservationId, cancellationToken);

            if (await IsQueueOrAllocationStaleAsync(target.ResourceId, reservationId, target.AllocatedCopyId, lockedMembers, cancellationToken))
            {
                await tx.RollbackAsync(cancellationToken);
                logger.LogWarning("Retrying expiry for ReservationId {ReservationId} (attempt {Attempt}) because queue or allocation changed during lock acquisition.",
                    reservationId, attempt + 1);
                continue;
            }

            var now = clock.UtcNow;
            var row = await db.Reservations.SingleAsync(x => x.ReservationId == reservationId, cancellationToken);
            if (row.Status != DomainConstants.ReservationStatuses.Allocated || row.CollectionDeadline > now)
            {
                await tx.RollbackAsync(cancellationToken);
                return false;
            }

            Copy? copy = null;
            if (row.AllocatedCopyId.HasValue)
            {
                copy = await db.Copies.SingleAsync(x => x.CopyId == row.AllocatedCopyId.Value, cancellationToken);
                if (copy.ResourceId != row.ResourceId)
                    throw new ConflictException($"Allocated copy {copy.CopyId} does not belong to resource {row.ResourceId}.");
                if (copy.Status != DomainConstants.CopyStatuses.Reserved)
                    throw new ConflictException($"Allocated copy {copy.CopyId} is {copy.Status} and cannot be released on expiry.");
            }

            row.Status = DomainConstants.ReservationStatuses.Expired;
            row.ClosedAt = now;

            var existingExpiredNotification = await db.EmailNotifications.SingleOrDefaultAsync(x =>
                x.ReservationId == row.ReservationId && x.Type == DomainConstants.EmailTypes.HoldExpired, cancellationToken);
            if (existingExpiredNotification is null)
            {
                db.EmailNotifications.Add(new EmailNotification
                {
                    MemberId = row.MemberId,
                    ReservationId = row.ReservationId,
                    Type = DomainConstants.EmailTypes.HoldExpired,
                    Status = DomainConstants.EmailStatuses.Pending,
                    AttemptCount = 0,
                    CreatedAt = now
                });
            }
            else if (existingExpiredNotification.MemberId != row.MemberId)
            {
                throw new ConflictException("Existing hold-expired notification does not match the reservation member.");
            }

            // Flush Expired status before reallocating the copy to avoid UX_Reservations_AllocatedCopyId collisions.
            await db.SaveChangesAsync(cancellationToken);

            if (copy is not null)
            {
                await allocationService.AllocateNextAsync(row.ResourceId, copy, now, cancellationToken);
                await db.SaveChangesAsync(cancellationToken);
            }

            await tx.CommitAsync(cancellationToken);
            logger.LogInformation("Expired ReservationId {ReservationId} (ResourceId {ResourceId}, MemberId {MemberId}).",
                reservationId, row.ResourceId, row.MemberId);
            return true;
        }

        throw new ConflictException($"Reservation queue changed repeatedly while expiring ReservationId {reservationId}.");
    }

    private async Task<int[]> LockQueueMembersAsync(int resourceId, int targetMemberId, CancellationToken cancellationToken)
    {
        var queuedMemberIds = await db.Reservations.AsNoTracking()
            .Where(x => x.ResourceId == resourceId && x.Status == DomainConstants.ReservationStatuses.Waiting)
            .Select(x => x.MemberId)
            .Distinct()
            .ToListAsync(cancellationToken);
        queuedMemberIds.Add(targetMemberId);
        var lockedMembers = queuedMemberIds.Distinct().OrderBy(x => x).ToArray();
        foreach (var memberId in lockedMembers)
            await LockMember(memberId, cancellationToken);
        return lockedMembers;
    }

    private Task LockQueueAndTargetReservationsAsync(int resourceId, int reservationId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync(
            """
            SELECT "ReservationId"
            FROM public."Reservations"
            WHERE ("ResourceId" = {0} AND "Status" = {1}) OR "ReservationId" = {2}
            ORDER BY "ReservationId"
            FOR UPDATE
            """,
            [resourceId, DomainConstants.ReservationStatuses.Waiting, reservationId],
            cancellationToken);

    private async Task<bool> IsQueueOrAllocationStaleAsync(
        int resourceId,
        int reservationId,
        int? lockedAllocatedCopyId,
        int[] lockedMembers,
        CancellationToken cancellationToken)
    {
        var currentCopyId = await db.Reservations.AsNoTracking()
            .Where(x => x.ReservationId == reservationId)
            .Select(x => x.AllocatedCopyId)
            .SingleOrDefaultAsync(cancellationToken);
        if (currentCopyId != lockedAllocatedCopyId)
            return true;

        return await db.Reservations.AsNoTracking()
            .AnyAsync(x => x.ResourceId == resourceId
                           && x.Status == DomainConstants.ReservationStatuses.Waiting
                           && !lockedMembers.Contains(x.MemberId),
                cancellationToken);
    }

    private Task<ReservationDto> GetDto(int id, CancellationToken cancellationToken) =>
        QueryDtos(db.Reservations.AsNoTracking().Where(x => x.ReservationId == id))
            .SingleAsync(cancellationToken);

    private IQueryable<ReservationDto> QueryDtos(IQueryable<Reservation> query) =>
        query.Select(x => new ReservationDto
        {
            ReservationId = x.ReservationId,
            ResourceId = x.ResourceId,
            ResourceTitle = x.Resource.Title,
            MemberId = x.MemberId,
            MemberName = x.Member.FullName,
            MemberIdType = x.Member.IdType,
            MemberIdNumber = x.Member.IdNumber,
            CreatedAt = x.CreatedAt,
            Status = x.Status,
            AllocatedCopyId = x.AllocatedCopyId,
            AllocatedAt = x.AllocatedAt,
            CollectionDeadline = x.CollectionDeadline,
            LoanItemId = x.LoanItemId,
            LoanId = x.LoanItem != null ? x.LoanItem.LoanId : null,
            CancelReason = x.CancelReason,
            ClosedAt = x.ClosedAt,
            QueuePosition = x.Status == DomainConstants.ReservationStatuses.Waiting
                ? db.Reservations.Count(r => r.ResourceId == x.ResourceId && r.Status == DomainConstants.ReservationStatuses.Waiting &&
                    (r.CreatedAt < x.CreatedAt || (r.CreatedAt == x.CreatedAt && r.ReservationId <= x.ReservationId)))
                : null
        });

    private Task<int> LockMember(int memberId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync("""SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""", [memberId], cancellationToken);

    private Task<int> LockCopy(int copyId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync("""SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""", [copyId], cancellationToken);

    private Task<int> LockResource(int resourceId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlRawAsync("""SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""", [resourceId], cancellationToken);
}
