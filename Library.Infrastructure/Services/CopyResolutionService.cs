using Library.Application.DTOs.CopyResolutions;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Constants;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Library.Infrastructure.Services;

public sealed class CopyResolutionService : ICopyResolutionService
{
    private readonly LibraryDbContext _db;
    private readonly IClock _clock;
    private readonly ILogger<CopyResolutionService> _logger;

    public CopyResolutionService(
        LibraryDbContext db,
        IClock clock,
        ILogger<CopyResolutionService> logger)
    {
        _db = db;
        _clock = clock;
        _logger = logger;
    }

    public async Task<IReadOnlyList<PendingCopyResolutionDto>> GetPendingAsync(
        CancellationToken cancellationToken = default)
    {
        return await _db.Copies
            .AsNoTracking()
            .Where(copy =>
                copy.Status == DomainConstants.CopyStatuses.Damaged ||
                copy.Status == DomainConstants.CopyStatuses.Lost)
            .OrderBy(copy => copy.CopyId)
            .Select(copy => new PendingCopyResolutionDto
            {
                CopyId = copy.CopyId,
                Barcode = copy.Barcode,
                ResourceId = copy.ResourceId,
                ResourceTitle = copy.Resource.Title,
                ResourceType = copy.Resource.ResourceType.TypeName,
                Status = copy.Status,
                Notes = copy.Notes,
                LatestLoanItem = copy.LoanItems
                    .OrderByDescending(item => item.Loan.CheckoutAt)
                    .ThenByDescending(item => item.LoanItemId)
                    .Select(item => new PendingCopyLoanItemDto
                    {
                        LoanItemId = item.LoanItemId,
                        LoanId = item.LoanId,
                        DueDate = item.DueDate,
                        Status = item.Status,
                        ReturnedAt = item.ReturnedAt,
                        ReturnCondition = item.ReturnCondition,
                        ReturnNote = item.ReturnNote
                    })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CopyResolutionResponseDto>> GetHistoryAsync(
        int copyId,
        CancellationToken cancellationToken = default)
    {
        ValidateCopyId(copyId);

        var copyExists = await _db.Copies
            .AsNoTracking()
            .AnyAsync(copy => copy.CopyId == copyId, cancellationToken);
        if (!copyExists)
        {
            throw new NotFoundException($"Copy {copyId} was not found.");
        }

        var history = await _db.CopyResolutions
            .AsNoTracking()
            .Include(resolution => resolution.ReplacementCopy)
            .Include(resolution => resolution.ResolvedByStaff)
            .Where(resolution => resolution.CopyId == copyId)
            .OrderByDescending(resolution => resolution.ResolvedAt)
            .ThenByDescending(resolution => resolution.ResolutionId)
            .ToListAsync(cancellationToken);

        return history.Select(ProjectResponse).ToList();
    }

    public Task<CopyResolutionResponseDto> RepairAsync(
        int copyId,
        CopyResolutionRequestDto request,
        int resolvedByStaffId,
        CancellationToken cancellationToken = default)
    {
        return ResolveAsync(
            copyId,
            DomainConstants.ResolutionDecisions.Repair,
            [DomainConstants.CopyStatuses.Damaged],
            DomainConstants.CopyStatuses.Available,
            request.Reason,
            resolvedByStaffId,
            replacementBarcode: null,
            replacementNotes: null,
            cancellationToken);
    }

    public Task<CopyResolutionResponseDto> ReplaceAsync(
        int copyId,
        ReplaceLostCopyRequestDto request,
        int resolvedByStaffId,
        CancellationToken cancellationToken = default)
    {
        return ResolveAsync(
            copyId,
            DomainConstants.ResolutionDecisions.Replace,
            [DomainConstants.CopyStatuses.Lost],
            DomainConstants.CopyStatuses.Archived,
            request.Reason,
            resolvedByStaffId,
            request.Barcode,
            request.Notes,
            cancellationToken);
    }

    public Task<CopyResolutionResponseDto> WriteOffAsync(
        int copyId,
        CopyResolutionRequestDto request,
        int resolvedByStaffId,
        CancellationToken cancellationToken = default)
    {
        return ResolveAsync(
            copyId,
            DomainConstants.ResolutionDecisions.WriteOff,
            [DomainConstants.CopyStatuses.Damaged, DomainConstants.CopyStatuses.Lost],
            DomainConstants.CopyStatuses.Archived,
            request.Reason,
            resolvedByStaffId,
            replacementBarcode: null,
            replacementNotes: null,
            cancellationToken);
    }

    private async Task<CopyResolutionResponseDto> ResolveAsync(
        int copyId,
        string decision,
        string[] allowedStatuses,
        string resolvedStatus,
        string reason,
        int resolvedByStaffId,
        string? replacementBarcode,
        string? replacementNotes,
        CancellationToken cancellationToken)
    {
        ValidateCopyId(copyId);
        var trimmedReason = reason?.Trim() ?? string.Empty;
        if (trimmedReason.Length == 0)
        {
            throw new RequestValidationException(nameof(reason), "A resolution reason is required.");
        }

        if (trimmedReason.Length > 300)
        {
            throw new RequestValidationException(nameof(reason), "Reason must not exceed 300 characters.");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        await _db.Database.ExecuteSqlRawAsync(
            """SELECT "StaffId" FROM public."StaffUsers" WHERE "StaffId" = {0} FOR SHARE""",
            [resolvedByStaffId],
            cancellationToken);

        var manager = await _db.StaffUsers
            .AsNoTracking()
            .Where(staff => staff.StaffId == resolvedByStaffId)
            .Select(staff => new { staff.AccountStatus, RoleName = staff.Role.RoleName })
            .FirstOrDefaultAsync(cancellationToken);

        if (manager is null || manager.AccountStatus != DomainConstants.AccountStatuses.Active)
        {
            throw new UnauthorizedAppException("The authenticated staff account is not active.");
        }

        if (manager.RoleName != DomainConstants.RoleNames.Manager)
        {
            throw new ForbiddenException("Only a Library Manager can resolve copies.");
        }

        var barcode = NormalizeOptional(replacementBarcode);
        var notes = NormalizeOptional(replacementNotes);
        if (barcode is not null && barcode.Length > 50)
        {
            throw new RequestValidationException(nameof(replacementBarcode), "Barcode must not exceed 50 characters.");
        }

        if (notes is not null && notes.Length > 300)
        {
            throw new RequestValidationException(nameof(replacementNotes), "Notes must not exceed 300 characters.");
        }

        await _db.Database.ExecuteSqlRawAsync(
            """SELECT "CopyId" FROM public."Copies" WHERE "CopyId" = {0} FOR UPDATE""",
            [copyId],
            cancellationToken);

        var copy = await _db.Copies
            .Include(item => item.Resource)
            .FirstOrDefaultAsync(item => item.CopyId == copyId, cancellationToken)
            ?? throw new NotFoundException($"Copy {copyId} was not found.");

        if (!allowedStatuses.Contains(copy.Status, StringComparer.Ordinal))
        {
            var expectedStatus = string.Join(" or ", allowedStatuses);
            throw new ConflictException(
                $"Copy {copyId} is currently {copy.Status}; this decision requires a {expectedStatus} copy.");
        }

        var statusBefore = copy.Status;

        var hasOpenLoan = await _db.LoanItems
            .AnyAsync(
                item => item.CopyId == copyId && item.Status != DomainConstants.LoanItemStatuses.Closed,
                cancellationToken);
        if (hasOpenLoan)
        {
            throw new ConflictException($"Copy {copyId} still has an open loan and cannot be resolved.");
        }

        var hasAllocatedReservation = await _db.Reservations
            .AnyAsync(
                reservation =>
                    reservation.AllocatedCopyId == copyId &&
                    reservation.Status == DomainConstants.ReservationStatuses.Allocated,
                cancellationToken);
        if (hasAllocatedReservation)
        {
            throw new ConflictException($"Copy {copyId} is allocated to an active reservation and cannot be resolved.");
        }

        if (decision == DomainConstants.ResolutionDecisions.Replace &&
            copy.Resource.Status == DomainConstants.ResourceStatuses.Archived)
        {
            throw new ConflictException("Cannot register a replacement copy for an archived resource.");
        }

        if (barcode is not null)
        {
            var existingCopyId = await _db.Copies
                .AsNoTracking()
                .Where(existing => existing.Barcode == barcode)
                .Select(existing => (int?)existing.CopyId)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingCopyId.HasValue)
            {
                throw new ConflictException($"Barcode already assigned to copy {existingCopyId.Value}");
            }
        }

        Copy? replacementCopy = null;
        if (decision == DomainConstants.ResolutionDecisions.Replace)
        {
            replacementCopy = new Copy
            {
                ResourceId = copy.ResourceId,
                Barcode = barcode,
                Notes = notes,
                Status = DomainConstants.CopyStatuses.Available,
                CreatedAt = _clock.UtcNow
            };
            _db.Copies.Add(replacementCopy);
        }

        copy.Status = resolvedStatus;

        try
        {
            if (replacementCopy is not null)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }

            var resolution = new CopyResolution
            {
                CopyId = copy.CopyId,
                CopyStatusBefore = statusBefore,
                Decision = decision,
                Reason = trimmedReason,
                ReplacementCopyId = replacementCopy?.CopyId,
                ResolvedBy = resolvedByStaffId,
                ResolvedAt = _clock.UtcNow
            };

            _db.CopyResolutions.Add(resolution);
            await _db.SaveChangesAsync(cancellationToken);
            var response = await GetResolutionAsync(resolution.ResolutionId, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Resolved copy {CopyId} with decision {Decision} by Manager StaffId {StaffId}.",
                copyId,
                decision,
                resolvedByStaffId);

            return response;
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException pg &&
            pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException("The resolution conflicts with an existing unique value, such as a replacement barcode.");
        }
    }

    private async Task<CopyResolutionResponseDto> GetResolutionAsync(
        int resolutionId,
        CancellationToken cancellationToken)
    {
        var resolution = await _db.CopyResolutions
            .AsNoTracking()
            .Include(item => item.ReplacementCopy)
            .Include(item => item.ResolvedByStaff)
            .Where(resolution => resolution.ResolutionId == resolutionId)
            .FirstOrDefaultAsync(cancellationToken);

        return resolution is null
            ? throw new NotFoundException($"Copy resolution {resolutionId} was not found.")
            : ProjectResponse(resolution);
    }

    private static CopyResolutionResponseDto ProjectResponse(CopyResolution resolution)
    {
        return new CopyResolutionResponseDto
        {
            ResolutionId = resolution.ResolutionId,
            CopyId = resolution.CopyId,
            CopyStatusBefore = resolution.CopyStatusBefore,
            Decision = resolution.Decision,
            Reason = resolution.Reason,
            ReplacementCopyId = resolution.ReplacementCopyId,
            ReplacementCopy = resolution.ReplacementCopy == null
                ? null
                : new ResolvedReplacementCopyDto
                {
                    CopyId = resolution.ReplacementCopy.CopyId,
                    ResourceId = resolution.ReplacementCopy.ResourceId,
                    Barcode = resolution.ReplacementCopy.Barcode,
                    Status = resolution.ReplacementCopy.Status,
                    CreatedAt = resolution.ReplacementCopy.CreatedAt
                },
            ResolvedBy = resolution.ResolvedBy,
            ResolvedByName = resolution.ResolvedByStaff.FullName,
            ResolvedAt = resolution.ResolvedAt
        };
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static void ValidateCopyId(int copyId)
    {
        if (copyId <= 0)
        {
            throw new RequestValidationException(nameof(copyId), "CopyId must be greater than 0.");
        }
    }
}
