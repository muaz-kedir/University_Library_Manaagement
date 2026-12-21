using Library.Application.Common;
using Library.Application.DTOs.Authors;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Library.Domain.Entities;
using Library.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>
/// Manages Authors records (Schema §3.5).
/// Authors.FullName has no UNIQUE constraint in the approved schema, so distinct authors
/// sharing the same name are permitted.
/// </summary>
public sealed class AuthorService : IAuthorService
{
    private readonly LibraryDbContext _db;
    private readonly ILogger<AuthorService> _logger;

    public AuthorService(LibraryDbContext db, ILogger<AuthorService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<AuthorResponseDto>> ListAsync(
        AuthorListQueryDto query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var authors = _db.Authors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            authors = authors.Where(a => a.FullName.ToLower().Contains(term));
        }

        var totalCount = await authors.CountAsync(cancellationToken);
        var items = await authors
            .OrderBy(a => a.FullName)
            .ThenBy(a => a.AuthorId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuthorResponseDto
            {
                AuthorId = a.AuthorId,
                FullName = a.FullName
            })
            .ToListAsync(cancellationToken);

        return new PagedResult<AuthorResponseDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<AuthorDetailResponseDto> GetByIdAsync(
        int authorId,
        CancellationToken cancellationToken = default)
    {
        var author = await _db.Authors
            .AsNoTracking()
            .Where(a => a.AuthorId == authorId)
            .Select(a => new AuthorDetailResponseDto
            {
                AuthorId = a.AuthorId,
                FullName = a.FullName,
                Resources = a.ResourceAuthors
                    .OrderBy(ra => ra.Resource.Title)
                    .ThenBy(ra => ra.ResourceId)
                    .Select(ra => new AuthorResourceSummaryDto
                    {
                        ResourceId = ra.ResourceId,
                        Title = ra.Resource.Title,
                        PublicationYear = ra.Resource.PublicationYear,
                        Status = ra.Resource.Status,
                        AuthorOrder = ra.AuthorOrder
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        return author ?? throw new NotFoundException($"Author {authorId} was not found.");
    }

    public async Task<AuthorResponseDto> CreateAsync(
        CreateAuthorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var author = new Author
        {
            FullName = request.FullName.Trim()
        };

        _db.Authors.Add(author);
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created author {AuthorId}.", author.AuthorId);
        return new AuthorResponseDto
        {
            AuthorId = author.AuthorId,
            FullName = author.FullName
        };
    }

    public async Task<AuthorResponseDto> UpdateAsync(
        int authorId,
        UpdateAuthorRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var author = await _db.Authors
            .FirstOrDefaultAsync(a => a.AuthorId == authorId, cancellationToken)
            ?? throw new NotFoundException($"Author {authorId} was not found.");

        author.FullName = request.FullName.Trim();
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated author {AuthorId}.", author.AuthorId);
        return new AuthorResponseDto
        {
            AuthorId = author.AuthorId,
            FullName = author.FullName
        };
    }
}
