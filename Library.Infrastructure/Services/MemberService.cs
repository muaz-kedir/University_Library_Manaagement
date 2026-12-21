using Library.Application.Common;
using Library.Application.DTOs.Members;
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
/// Manages library members, composite identity uniqueness (IdType, IdNumber),
/// immutable identification, row-locked status transitions with unreturned-loan protection,
/// and atomic MemberStatusHistory logging (US-09, US-10, BR-01..BR-03, BR-05, BR-07, BR-08, Addendum 2.1).
/// </summary>
public sealed class MemberService : IMemberService
{
    private static readonly string[] ActiveOnly = [DomainConstants.MemberStatuses.Active];
    private static readonly string[] SuspendedOnly = [DomainConstants.MemberStatuses.Suspended];
    private static readonly string[] ActiveOrSuspended = [DomainConstants.MemberStatuses.Active, DomainConstants.MemberStatuses.Suspended];
    private static readonly string[] InactiveOnly = [DomainConstants.MemberStatuses.Inactive];

    private readonly LibraryDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<MemberService> _logger;

    public MemberService(
        LibraryDbContext db,
        IClock clock,
        ILogger<MemberService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PagedResult<MemberSummaryDto>> ListAsync(
        MemberListQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var members = _db.Members.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            members = members.Where(m =>
                m.FullName.ToLower().Contains(term) ||
                m.IdNumber.ToLower().Contains(term) ||
                m.Email.ToLower().Contains(term) ||
                m.Phone.ToLower().Contains(term));
        }

        if (query.MemberCategoryId.HasValue)
        {
            members = members.Where(m => m.MemberCategoryId == query.MemberCategoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            members = members.Where(m => m.Status == status);
        }

        var totalCount = await members.CountAsync(cancellationToken);

        var items = await members
            .OrderBy(m => m.FullName)
            .ThenBy(m => m.MemberId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new MemberSummaryDto
            {
                MemberId = m.MemberId,
                IdType = m.IdType,
                IdNumber = m.IdNumber,
                FullName = m.FullName,
                MemberCategoryId = m.MemberCategoryId,
                MemberCategoryName = m.MemberCategory.CategoryName,
                Email = m.Email,
                Phone = m.Phone,
                Status = m.Status,
                RegisteredAt = m.RegisteredAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<MemberSummaryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<MemberDetailDto> GetByIdAsync(
        int memberId,
        CancellationToken cancellationToken = default)
    {
        var detail = await _db.Members
            .AsNoTracking()
            .Where(m => m.MemberId == memberId)
            .Select(m => new MemberDetailDto
            {
                MemberId = m.MemberId,
                IdType = m.IdType,
                IdNumber = m.IdNumber,
                FullName = m.FullName,
                MemberCategoryId = m.MemberCategoryId,
                MemberCategoryName = m.MemberCategory.CategoryName,
                CategoryIdType = m.MemberCategory.IdType,
                MaxLoans = m.MemberCategory.MaxLoans,
                LoanDurationDays = m.MemberCategory.LoanDurationDays,
                MaxRenewals = m.MemberCategory.MaxRenewals,
                RenewalAllowed = m.MemberCategory.RenewalAllowed,
                Email = m.Email,
                Phone = m.Phone,
                Status = m.Status,
                RegisteredAt = m.RegisteredAt,
                OpenLoansCount = m.Loans
                    .SelectMany(l => l.LoanItems)
                    .Count(li => li.Status != DomainConstants.LoanItemStatuses.Closed)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return detail ?? throw new NotFoundException($"Member {memberId} was not found.");
    }

    public async Task<MemberDetailDto> RegisterAsync(
        RegisterMemberRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var idType = NormalizeIdType(request.IdType);
        var idNumber = request.IdNumber.Trim();

        var category = await _db.MemberCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(mc => mc.MemberCategoryId == request.MemberCategoryId, cancellationToken);
        if (category is null)
        {
            throw new RequestValidationException(
                nameof(request.MemberCategoryId),
                $"Member category {request.MemberCategoryId} does not exist.");
        }

        // Addendum 2.1 / BR-02 / BR-03: Members.IdType must match MemberCategories.IdType on registration.
        if (!string.Equals(category.IdType, idType, StringComparison.Ordinal))
        {
            throw new RequestValidationException(
                nameof(request.IdType),
                $"Member category '{category.CategoryName}' requires ID type '{category.IdType}'.");
        }

        var duplicateExists = await _db.Members
            .AsNoTracking()
            .AnyAsync(m => m.IdType == idType && m.IdNumber == idNumber, cancellationToken);
        if (duplicateExists)
        {
            throw new ConflictException($"A member with {idType} ID '{idNumber}' is already registered.");
        }

        var member = new Member
        {
            IdType = idType,
            IdNumber = idNumber,
            FullName = request.FullName.Trim(),
            MemberCategoryId = request.MemberCategoryId,
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            Status = DomainConstants.MemberStatuses.Active,
            RegisteredAt = _clock.UtcNow
        };

        _db.Members.Add(member);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"A member with {idType} ID '{idNumber}' is already registered.");
        }

        _logger.LogInformation(
            "Registered member {MemberId} under category {MemberCategoryId} ({IdType}).",
            member.MemberId,
            member.MemberCategoryId,
            member.IdType);

        return await GetByIdAsync(member.MemberId, cancellationToken);
    }

    public async Task<MemberDetailDto> UpdateAsync(
        int memberId,
        UpdateMemberRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var member = await _db.Members
            .FirstOrDefaultAsync(m => m.MemberId == memberId, cancellationToken)
            ?? throw new NotFoundException($"Member {memberId} was not found.");

        var category = await _db.MemberCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(mc => mc.MemberCategoryId == request.MemberCategoryId, cancellationToken);
        if (category is null)
        {
            throw new RequestValidationException(
                nameof(request.MemberCategoryId),
                $"Member category {request.MemberCategoryId} does not exist.");
        }

        // Addendum 2.1: IdType and IdNumber are immutable; category changes cannot silently change IdType.
        if (!string.Equals(category.IdType, member.IdType, StringComparison.Ordinal))
        {
            throw new ConflictException(
                $"Cannot assign category '{category.CategoryName}' ({category.IdType}) to a member registered with '{member.IdType}' ID.");
        }

        member.FullName = request.FullName.Trim();
        member.MemberCategoryId = request.MemberCategoryId;
        member.Email = request.Email.Trim();
        member.Phone = request.Phone.Trim();

        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Updated profile fields for member {MemberId}.", member.MemberId);
        return await GetByIdAsync(member.MemberId, cancellationToken);
    }

    public Task<MemberDetailDto> SuspendAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default)
    {
        return TransitionStatusAsync(
            memberId,
            allowedFromStatuses: ActiveOnly,
            targetStatus: DomainConstants.MemberStatuses.Suspended,
            checkUnreturnedLoans: true,
            reason: request.Reason,
            changedByStaffId: changedByStaffId,
            cancellationToken: cancellationToken);
    }

    public Task<MemberDetailDto> LiftSuspensionAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default)
    {
        return TransitionStatusAsync(
            memberId,
            allowedFromStatuses: SuspendedOnly,
            targetStatus: DomainConstants.MemberStatuses.Active,
            checkUnreturnedLoans: false,
            reason: request.Reason,
            changedByStaffId: changedByStaffId,
            cancellationToken: cancellationToken);
    }

    public Task<MemberDetailDto> DeactivateAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default)
    {
        return TransitionStatusAsync(
            memberId,
            allowedFromStatuses: ActiveOrSuspended,
            targetStatus: DomainConstants.MemberStatuses.Inactive,
            checkUnreturnedLoans: true,
            reason: request.Reason,
            changedByStaffId: changedByStaffId,
            cancellationToken: cancellationToken);
    }

    public Task<MemberDetailDto> ReactivateAsync(
        int memberId,
        ChangeMemberStatusRequestDto request,
        int changedByStaffId,
        CancellationToken cancellationToken = default)
    {
        return TransitionStatusAsync(
            memberId,
            allowedFromStatuses: InactiveOnly,
            targetStatus: DomainConstants.MemberStatuses.Active,
            checkUnreturnedLoans: false,
            reason: request.Reason,
            changedByStaffId: changedByStaffId,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<MemberStatusHistoryItemDto>> GetStatusHistoryAsync(
        int memberId,
        CancellationToken cancellationToken = default)
    {
        var memberExists = await _db.Members
            .AsNoTracking()
            .AnyAsync(m => m.MemberId == memberId, cancellationToken);
        if (!memberExists)
        {
            throw new NotFoundException($"Member {memberId} was not found.");
        }

        return await _db.MemberStatusHistory
            .AsNoTracking()
            .Where(h => h.MemberId == memberId)
            .OrderByDescending(h => h.ChangedAt)
            .ThenByDescending(h => h.HistoryId)
            .Select(h => new MemberStatusHistoryItemDto
            {
                HistoryId = h.HistoryId,
                MemberId = h.MemberId,
                OldStatus = h.OldStatus,
                NewStatus = h.NewStatus,
                Reason = h.Reason,
                ChangedBy = h.ChangedBy,
                ChangedByName = h.ChangedByStaff.FullName,
                ChangedAt = h.ChangedAt
            })
            .ToListAsync(cancellationToken);
    }

    private async Task<MemberDetailDto> TransitionStatusAsync(
        int memberId,
        string[] allowedFromStatuses,
        string targetStatus,
        bool checkUnreturnedLoans,
        string reason,
        int changedByStaffId,
        CancellationToken cancellationToken)
    {
        var trimmedReason = reason?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedReason))
        {
            throw new RequestValidationException("Reason", "A reason is required for member status changes.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync(cancellationToken);

        // Addendum p. 18 (BR-07 & BR-08): serialize status change and open-loan check on the member row.
        // Future borrowing checkout MUST lock the same Members row FOR UPDATE.
        await _db.Database.ExecuteSqlRawAsync(
            """SELECT "MemberId" FROM public."Members" WHERE "MemberId" = {0} FOR UPDATE""",
            [memberId],
            cancellationToken);

        var member = await _db.Members
            .FirstOrDefaultAsync(m => m.MemberId == memberId, cancellationToken)
            ?? throw new NotFoundException($"Member {memberId} was not found.");

        if (!allowedFromStatuses.Contains(member.Status, StringComparer.Ordinal))
        {
            throw new ConflictException(
                $"Cannot change member status from '{member.Status}' to '{targetStatus}'.");
        }

        if (checkUnreturnedLoans)
        {
            var openLoans = await _db.LoanItems
                .CountAsync(
                    li => li.Loan.MemberId == memberId &&
                          li.Status != DomainConstants.LoanItemStatuses.Closed,
                    cancellationToken);

            if (openLoans > 0)
            {
                throw new ConflictException(
                    $"Cannot change member status to '{targetStatus}': {openLoans} unreturned loan(s) exist.");
            }
        }

        var oldStatus = member.Status;
        member.Status = targetStatus;

        _db.MemberStatusHistory.Add(new MemberStatusHistory
        {
            MemberId = member.MemberId,
            OldStatus = oldStatus,
            NewStatus = targetStatus,
            Reason = trimmedReason,
            ChangedBy = changedByStaffId,
            ChangedAt = _clock.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Changed member {MemberId} status from {OldStatus} to {NewStatus} by StaffId {StaffId}.",
            member.MemberId,
            oldStatus,
            targetStatus,
            changedByStaffId);

        return await GetByIdAsync(member.MemberId, cancellationToken);
    }

    private static string NormalizeIdType(string? idType)
    {
        var trimmed = idType?.Trim() ?? string.Empty;
        if (string.Equals(trimmed, DomainConstants.IdTypes.University, StringComparison.Ordinal))
        {
            return DomainConstants.IdTypes.University;
        }

        if (string.Equals(trimmed, DomainConstants.IdTypes.National, StringComparison.Ordinal))
        {
            return DomainConstants.IdTypes.National;
        }

        throw new RequestValidationException("IdType", "ID type must be either 'University' or 'National'.");
    }
}
