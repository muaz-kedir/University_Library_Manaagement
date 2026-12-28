using Library.Application.Common;
using Library.Application.DTOs.Loans;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Library.Infrastructure.Services;

/// <summary>
/// Implements atomic, deadlock-free multi-copy borrowing and checkout (US-11, BR-01, BR-04,
/// BR-06, BR-11, BR-12, BR-13, BR-28, BR-32).
/// Locking order: Members row FOR UPDATE first, then Copies rows ordered by CopyId ASC FOR UPDATE.
/// This coordinates directly with MemberService status transitions and prevents double-borrowing
/// and limit overruns under concurrent requests.
/// </summary>
public sealed class LoanService : ILoanService
{
    private readonly LibraryDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<LoanService> _logger;

    public LoanService(
        LibraryDbContext db,
        IClock clock,
        ILogger<LoanService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<LoanReceiptDto> CheckoutAsync(
        CheckoutRequestDto request,
        int checkedOutByStaffId,
        CancellationToken cancellationToken = default)
    {
        var requestedIds = request.CopyIds ?? Array.Empty<int>();
        var requestedBarcodes = (request.Barcodes ?? Array.Empty<string>())
            .Select(b => b.Trim())
            .ToList();

        if (requestedIds.Count == 0 && requestedBarcodes.Count == 0)
        {
            throw new RequestValidationException("CopyIds", "At least one copy ID or barcode is required for checkout.");
        }

        var today = _clock.LibraryToday;
        var now = _clock.UtcNow;

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Lock 1: Serialize against concurrent checkouts and member suspend/deactivate operations (BR-07, BR-12).
        await _db.Database.ExecuteSqlRawAsync(
            """SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""",
            [request.MemberId],
            cancellationToken);

        var member = await LoadAndValidateEligibleMemberAsync(request.MemberId, today, cancellationToken);

        // Resolve barcodes to CopyIds inside the transaction.
        var allCopyIds = new List<int>(requestedIds);
        if (requestedBarcodes.Count > 0)
        {
            var matched = await _db.Copies
                .AsNoTracking()
                .Where(c => c.Barcode != null && requestedBarcodes.Contains(c.Barcode))
                .Select(c => new { c.CopyId, c.Barcode })
                .ToListAsync(cancellationToken);

            var barcodeMap = matched.ToDictionary(x => x.Barcode!, x => x.CopyId, StringComparer.Ordinal);
            foreach (var barcode in requestedBarcodes)
            {
                if (!barcodeMap.TryGetValue(barcode, out var matchedCopyId))
                {
                    throw new NotFoundException($"Copy with barcode '{barcode}' was not found.");
                }
                allCopyIds.Add(matchedCopyId);
            }
        }

        if (allCopyIds.Distinct().Count() != allCopyIds.Count)
        {
            throw new RequestValidationException("CopyIds", "Duplicate copies are not allowed in a single checkout.");
        }

        // Deterministic ascending lock order prevents deadlocks across overlapping multi-copy checkouts.
        allCopyIds.Sort();

        // BR-12: open loans + selected copies <= category MaxLoans.
        await EnsureWithinLoanLimitAsync(member, allCopyIds.Count, cancellationToken);

        // Lock 2: Acquire row locks on all requested Copies in ascending CopyId order.
        foreach (var copyId in allCopyIds)
        {
            await _db.Database.ExecuteSqlRawAsync(
                """SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""",
                [copyId],
                cancellationToken);
        }

        var copies = await _db.Copies
            .Include(c => c.Resource)
            .Where(c => allCopyIds.Contains(c.CopyId))
            .OrderBy(c => c.CopyId)
            .ToListAsync(cancellationToken);

        var copiesById = copies.ToDictionary(c => c.CopyId);
        foreach (var copyId in allCopyIds)
        {
            if (!copiesById.TryGetValue(copyId, out var copy))
            {
                throw new NotFoundException($"Copy {copyId} was not found.");
            }

            if (copy.Resource.Status != DomainConstants.ResourceStatuses.Active)
            {
                throw new ConflictException($"Copy {copy.CopyId} belongs to an archived resource and cannot be borrowed.");
            }

            if (copy.Status != DomainConstants.CopyStatuses.Available)
            {
                throw new ConflictException($"Copy {copy.CopyId} is not available.");
            }
        }

        // Double-check open LoanItems inside the lock window before relying on UX_LoanItems_OpenCopyId.
        var alreadyOpenCopyId = await _db.LoanItems
            .AsNoTracking()
            .Where(li => allCopyIds.Contains(li.CopyId) && li.Status != DomainConstants.LoanItemStatuses.Closed)
            .Select(li => (int?)li.CopyId)
            .FirstOrDefaultAsync(cancellationToken);

        if (alreadyOpenCopyId.HasValue)
        {
            throw new ConflictException($"Copy {alreadyOpenCopyId.Value} is not available.");
        }

        // BR-13: DueDate = library local checkout calendar date + category LoanDurationDays.
        var dueDate = today.AddDays(member.MemberCategory.LoanDurationDays);

        var loan = new Loan
        {
            MemberId = member.MemberId,
            CheckedOutBy = checkedOutByStaffId,
            CheckoutAt = now
        };
        _db.Loans.Add(loan);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);

            foreach (var copy in copies)
            {
                _db.LoanItems.Add(new LoanItem
                {
                    LoanId = loan.LoanId,
                    CopyId = copy.CopyId,
                    DueDate = dueDate,
                    RenewalCount = 0,
                    Status = DomainConstants.LoanItemStatuses.Active
                });

                copy.Status = DomainConstants.CopyStatuses.Borrowed;
            }

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("One or more requested copies are already checked out.");
        }

        _logger.LogInformation(
            "Checked out LoanId {LoanId} ({CopyCount} cop(ies)) to MemberId {MemberId} by StaffId {StaffId}, DueDate {DueDate}.",
            loan.LoanId,
            copies.Count,
            member.MemberId,
            checkedOutByStaffId,
            dueDate);

        return await GetByIdAsync(loan.LoanId, cancellationToken);
    }

    public async Task<LoanReceiptDto> CollectReservationAsync(int reservationId, int checkedOutByStaffId,
        CancellationToken cancellationToken = default)
    {
        if (reservationId <= 0) throw new RequestValidationException("ReservationId", "ReservationId must be greater than 0.");
        if (checkedOutByStaffId <= 0) throw new UnauthorizedAppException("Invalid authentication token.");
        var target = await _db.Reservations.AsNoTracking().Where(x => x.ReservationId == reservationId)
            .Select(x => new { x.MemberId, x.ResourceId, x.AllocatedCopyId }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException($"Reservation {reservationId} was not found.");
        if (!target.AllocatedCopyId.HasValue) throw new ConflictException("Reservation has no allocated copy.");

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);
        await _db.Database.ExecuteSqlRawAsync("""SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""", [target.MemberId], cancellationToken);
        await _db.Database.ExecuteSqlRawAsync("""SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""", [target.AllocatedCopyId.Value], cancellationToken);
        var loanItemIds = await _db.LoanItems.AsNoTracking()
            .Where(x => x.Loan.MemberId == target.MemberId && x.Status != DomainConstants.LoanItemStatuses.Closed)
            .OrderBy(x => x.LoanItemId).Select(x => x.LoanItemId).ToListAsync(cancellationToken);
        foreach (var loanItemId in loanItemIds)
            await _db.Database.ExecuteSqlRawAsync("""SELECT "LoanItemId" FROM public."LoanItems" WHERE "LoanItemId" = {0} FOR UPDATE""", [loanItemId], cancellationToken);
        await _db.Database.ExecuteSqlRawAsync("""SELECT "ResourceId" FROM public."Resources" WHERE "ResourceId" = {0} FOR UPDATE""", [target.ResourceId], cancellationToken);
        await _db.Database.ExecuteSqlRawAsync("""SELECT "ReservationId" FROM public."Reservations" WHERE "ReservationId" = {0} FOR UPDATE""", [reservationId], cancellationToken);

        var reservation = await _db.Reservations.SingleAsync(x => x.ReservationId == reservationId, cancellationToken);
        if (reservation.Status != DomainConstants.ReservationStatuses.Allocated || reservation.CollectionDeadline is null)
            throw new ConflictException("Only an Allocated reservation can be collected.");
        var now = _clock.UtcNow;
        if (reservation.CollectionDeadline <= now) throw new ConflictException("The reservation collection deadline has passed.");
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(now, _clock.LibraryTimeZone));
        var member = await LoadAndValidateEligibleMemberAsync(target.MemberId, today, cancellationToken);
        await EnsureWithinLoanLimitAsync(member, 1, cancellationToken);

        var copy = await _db.Copies.SingleAsync(x => x.CopyId == target.AllocatedCopyId.Value, cancellationToken);
        var resource = await _db.Resources.AsNoTracking().SingleAsync(x => x.ResourceId == target.ResourceId, cancellationToken);
        if (copy.ResourceId != reservation.ResourceId)
            throw new ConflictException($"Allocated copy {copy.CopyId} does not belong to resource {reservation.ResourceId}.");
        if (resource.Status != DomainConstants.ResourceStatuses.Active || copy.Status != DomainConstants.CopyStatuses.Reserved)
            throw new ConflictException("Allocated copy is not eligible for collection.");

        var hasOpenLoan = await _db.LoanItems.AsNoTracking()
            .AnyAsync(li => li.CopyId == copy.CopyId && li.Status != DomainConstants.LoanItemStatuses.Closed, cancellationToken);
        if (hasOpenLoan)
            throw new ConflictException($"Copy {copy.CopyId} is already checked out.");

        var dueDate = today.AddDays(member.MemberCategory.LoanDurationDays);
        var loan = new Loan { MemberId = member.MemberId, CheckedOutBy = checkedOutByStaffId, CheckoutAt = now };
        _db.Loans.Add(loan);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            var item = new LoanItem
            {
                LoanId = loan.LoanId,
                CopyId = copy.CopyId,
                DueDate = dueDate,
                RenewalCount = 0,
                Status = DomainConstants.LoanItemStatuses.Active
            };
            _db.LoanItems.Add(item);
            copy.Status = DomainConstants.CopyStatuses.Borrowed;
            reservation.Status = DomainConstants.ReservationStatuses.Collected;
            reservation.LoanItem = item;
            reservation.ClosedAt = now;
            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("The reserved copy is already checked out or linked to another loan item.");
        }

        _logger.LogInformation(
            "Collected ReservationId {ReservationId} as LoanId {LoanId} (CopyId {CopyId}) for MemberId {MemberId} by StaffId {StaffId}, DueDate {DueDate}.",
            reservationId, loan.LoanId, copy.CopyId, member.MemberId, checkedOutByStaffId, dueDate);

        return await GetByIdAsync(loan.LoanId, cancellationToken);
    }

    private async Task<Member> LoadAndValidateEligibleMemberAsync(int memberId, DateOnly today, CancellationToken cancellationToken)
    {
        var member = await _db.Members
            .Include(m => m.MemberCategory)
            .FirstOrDefaultAsync(m => m.MemberId == memberId, cancellationToken)
            ?? throw new NotFoundException($"Member {memberId} was not found.");

        if (member.Status != DomainConstants.MemberStatuses.Active)
        {
            throw new ConflictException($"Member {member.MemberId} is {member.Status} and cannot borrow.");
        }

        // BR-32: block borrowing/collection if the member has any Overdue loan (or any past-due open loan not yet flagged by job).
        var hasOverdue = await _db.LoanItems
            .AnyAsync(
                li => li.Loan.MemberId == member.MemberId &&
                      (li.Status == DomainConstants.LoanItemStatuses.Overdue ||
                       (li.Status != DomainConstants.LoanItemStatuses.Closed && li.DueDate < today)),
                cancellationToken);

        if (hasOverdue)
        {
            throw new ConflictException($"Member {member.MemberId} has overdue loan(s) and cannot borrow until returned.");
        }

        return member;
    }

    private async Task EnsureWithinLoanLimitAsync(Member member, int requestedCount, CancellationToken cancellationToken)
    {
        var openLoansCount = await _db.LoanItems
            .CountAsync(
                li => li.Loan.MemberId == member.MemberId &&
                      li.Status != DomainConstants.LoanItemStatuses.Closed,
                cancellationToken);

        if (openLoansCount + requestedCount > member.MemberCategory.MaxLoans)
        {
            throw new ConflictException(
                $"Limit of {member.MemberCategory.MaxLoans} loans exceeded (open: {openLoansCount}, requested: {requestedCount}).");
        }
    }

    public async Task<LoanReceiptDto> GetByIdAsync(
        int loanId,
        CancellationToken cancellationToken = default)
    {
        var receipt = await _db.Loans
            .AsNoTracking()
            .Where(l => l.LoanId == loanId)
            .Select(l => new LoanReceiptDto
            {
                LoanId = l.LoanId,
                MemberId = l.MemberId,
                MemberName = l.Member.FullName,
                MemberIdType = l.Member.IdType,
                MemberIdNumber = l.Member.IdNumber,
                MemberCategoryName = l.Member.MemberCategory.CategoryName,
                LoanDurationDays = l.Member.MemberCategory.LoanDurationDays,
                CheckedOutBy = l.CheckedOutBy,
                CheckedOutByName = l.CheckedOutByStaff.FullName,
                CheckoutAt = l.CheckoutAt,
                Items = l.LoanItems
                    .OrderBy(li => li.LoanItemId)
                    .Select(li => new LoanItemDto
                    {
                        LoanItemId = li.LoanItemId,
                        CopyId = li.CopyId,
                        ResourceId = li.Copy.ResourceId,
                        ResourceTitle = li.Copy.Resource.Title,
                        Barcode = li.Copy.Barcode,
                        DueDate = li.DueDate,
                        RenewalCount = li.RenewalCount,
                        Status = li.Status
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return receipt ?? throw new NotFoundException($"Loan {loanId} was not found.");
    }

    public async Task<PagedResult<LoanSummaryDto>> ListAsync(
        LoanListQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var loans = _db.Loans.AsNoTracking();
        if (query.MemberId.HasValue)
        {
            loans = loans.Where(l => l.MemberId == query.MemberId.Value);
        }

        var totalCount = await loans.CountAsync(cancellationToken);

        var items = await loans
            .OrderByDescending(l => l.CheckoutAt)
            .ThenByDescending(l => l.LoanId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new LoanSummaryDto
            {
                LoanId = l.LoanId,
                MemberId = l.MemberId,
                MemberName = l.Member.FullName,
                MemberIdNumber = l.Member.IdNumber,
                CheckedOutBy = l.CheckedOutBy,
                CheckedOutByName = l.CheckedOutByStaff.FullName,
                CheckoutAt = l.CheckoutAt,
                ItemCount = l.LoanItems.Count
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<LoanSummaryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }
}
