using Library.Application.DTOs.Configuration;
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
/// Manages MemberCategories policy records (US-04, BR-04, BR-36).
/// Changes apply to subsequent borrowing, renewal, and reservation operations only.
/// </summary>
public sealed class MemberCategoryService : IMemberCategoryService
{
    private readonly LibraryDbContext _db;
    private readonly ILogger<MemberCategoryService> _logger;

    public MemberCategoryService(LibraryDbContext db, ILogger<MemberCategoryService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<IReadOnlyList<MemberCategoryResponseDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await _db.MemberCategories
            .AsNoTracking()
            .OrderBy(mc => mc.CategoryName)
            .Select(mc => new MemberCategoryResponseDto
            {
                MemberCategoryId = mc.MemberCategoryId,
                CategoryName = mc.CategoryName,
                IdType = mc.IdType,
                MaxLoans = mc.MaxLoans,
                LoanDurationDays = mc.LoanDurationDays,
                MaxRenewals = mc.MaxRenewals,
                RenewalAllowed = mc.RenewalAllowed
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<MemberCategoryResponseDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _db.MemberCategories
            .AsNoTracking()
            .FirstOrDefaultAsync(mc => mc.MemberCategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Member category {id} was not found.");

        return MapToResponse(category);
    }

    public async Task<MemberCategoryResponseDto> CreateAsync(
        CreateMemberCategoryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var categoryName = request.CategoryName.Trim();
        var lowerName = categoryName.ToLowerInvariant();
        var idType = NormalizeIdType(request.IdType);

        var exists = await _db.MemberCategories
            .AnyAsync(mc => mc.CategoryName.ToLower() == lowerName, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Member category '{categoryName}' already exists.");
        }

        var entity = new MemberCategory
        {
            CategoryName = categoryName,
            IdType = idType,
            MaxLoans = request.MaxLoans,
            LoanDurationDays = request.LoanDurationDays,
            MaxRenewals = request.MaxRenewals,
            RenewalAllowed = request.RenewalAllowed
        };

        _db.MemberCategories.Add(entity);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"Member category '{categoryName}' already exists.");
        }

        _logger.LogInformation(
            "Created member category {MemberCategoryId} ('{CategoryName}', IdType: {IdType}).",
            entity.MemberCategoryId,
            entity.CategoryName,
            entity.IdType);

        return MapToResponse(entity);
    }

    public async Task<MemberCategoryResponseDto> UpdateAsync(
        int id,
        UpdateMemberCategoryRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.MemberCategories
            .FirstOrDefaultAsync(mc => mc.MemberCategoryId == id, cancellationToken)
            ?? throw new NotFoundException($"Member category {id} was not found.");

        var categoryName = request.CategoryName.Trim();
        var lowerName = categoryName.ToLowerInvariant();
        var idType = NormalizeIdType(request.IdType);

        var duplicate = await _db.MemberCategories
            .AnyAsync(mc => mc.MemberCategoryId != id && mc.CategoryName.ToLower() == lowerName, cancellationToken);
        if (duplicate)
        {
            throw new ConflictException($"Member category '{categoryName}' already exists.");
        }

        // Preserve Member/MemberCategory IdType consistency for already-registered members.
        if (!string.Equals(entity.IdType, idType, StringComparison.Ordinal))
        {
            var hasMembers = await _db.Members
                .AnyAsync(m => m.MemberCategoryId == id, cancellationToken);
            if (hasMembers)
            {
                throw new ConflictException(
                    "Cannot change IdType for a member category that already has registered members.");
            }
        }

        entity.CategoryName = categoryName;
        entity.IdType = idType;
        entity.MaxLoans = request.MaxLoans;
        entity.LoanDurationDays = request.LoanDurationDays;
        entity.MaxRenewals = request.MaxRenewals;
        entity.RenewalAllowed = request.RenewalAllowed;

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new ConflictException($"Member category '{categoryName}' already exists.");
        }

        _logger.LogInformation(
            "Updated member category {MemberCategoryId} ('{CategoryName}').",
            entity.MemberCategoryId,
            entity.CategoryName);

        return MapToResponse(entity);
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

    private static MemberCategoryResponseDto MapToResponse(MemberCategory entity) => new()
    {
        MemberCategoryId = entity.MemberCategoryId,
        CategoryName = entity.CategoryName,
        IdType = entity.IdType,
        MaxLoans = entity.MaxLoans,
        LoanDurationDays = entity.LoanDurationDays,
        MaxRenewals = entity.MaxRenewals,
        RenewalAllowed = entity.RenewalAllowed
    };
}
