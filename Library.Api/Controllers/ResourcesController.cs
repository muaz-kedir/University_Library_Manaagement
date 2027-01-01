using Library.Api.Extensions;
using Library.Api.Middleware;
using Library.Application.Common;
using Library.Application.DTOs.Resources;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Staff bibliographic resource, ordered ResourceAuthors, archive, and Manager-only permanent delete endpoints
/// (US-06, US-08, BR-27, BR-28, BR-33, Addendum 2.2).
/// </summary>
[Route("api/v1/resources")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class ResourcesController : ApiControllerBase
{
    private const long MaxCoverImageBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] AllowedCoverExtensions = [".jpg", ".jpeg", ".png"];
    private static readonly string[] AllowedCoverContentTypes = ["image/jpeg", "image/png"];

    private readonly IResourceService _resourceService;
    private readonly IWebHostEnvironment _environment;

    public ResourcesController(IResourceService resourceService, IWebHostEnvironment environment)
    {
        _resourceService = resourceService;
        _environment = environment;
    }

    /// <summary>
    /// Returns a paginated staff list of resources (including ShelfLocation and derived copy counts).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ResourceSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<ResourceSummaryDto>>> List(
        [FromQuery] ResourceListQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _resourceService.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Returns full staff details for a resource (Active or Archived), including ShelfLocation and derived copy counts.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ResourceDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceDetailDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var detail = await _resourceService.GetByIdAsync(id, cancellationToken);
        return Ok(detail);
    }

    /// <summary>
    /// Uploads a resource cover image (JPG, JPEG, or PNG, max 2 MB) from the local file manager
    /// and returns its relative URL path to store in CoverImagePath.
    /// </summary>
    [HttpPost("cover-image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxCoverImageBytes + 64 * 1024)]
    [ProducesResponseType(typeof(CoverImageUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CoverImageUploadResponse>> UploadCoverImage(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequestCoverImage("Please choose a JPG or PNG image file to upload.");
        }

        if (file.Length > MaxCoverImageBytes)
        {
            return BadRequestCoverImage("Cover image must be 2 MB or smaller.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedCoverExtensions.Contains(extension, StringComparer.Ordinal))
        {
            return BadRequestCoverImage("Only .jpg, .jpeg, and .png cover images are allowed.");
        }

        if (!AllowedCoverContentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequestCoverImage("Cover image must have a valid JPEG or PNG content type.");
        }

        await using var stream = file.OpenReadStream();
        var header = new byte[8];
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (!HasValidImageSignature(header.AsSpan(0, bytesRead), extension))
        {
            return BadRequestCoverImage("The uploaded file is not a valid JPG or PNG image.");
        }

        stream.Position = 0;

        var coversDirectory = Path.Combine(_environment.ContentRootPath, "uploads", "covers");
        Directory.CreateDirectory(coversDirectory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(coversDirectory, fileName);

        await using (var target = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await stream.CopyToAsync(target, cancellationToken);
        }

        return Ok(new CoverImageUploadResponse($"/uploads/covers/{fileName}"));
    }

    /// <summary>
    /// Registers a new Active bibliographic resource with zero copies and optional ordered authors.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ResourceDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ResourceDetailDto>> Create(
        [FromBody] CreateResourceRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _resourceService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ResourceId }, created);
    }

    /// <summary>
    /// Updates bibliographic metadata for an existing resource. Newly assigned classifications must be active.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ResourceDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceDetailDto>> Update(
        int id,
        [FromBody] UpdateResourceRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _resourceService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Archives a resource when zero open loans and zero Waiting/Allocated reservations exist (BR-28, US-08).
    /// Idempotent if already archived.
    /// </summary>
    [HttpPut("{id:int}/archive")]
    [ProducesResponseType(typeof(ResourceDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResourceDetailDto>> Archive(
        int id,
        CancellationToken cancellationToken)
    {
        var archived = await _resourceService.ArchiveAsync(id, cancellationToken);
        return Ok(archived);
    }

    /// <summary>
    /// Permanently deletes an archived resource that has zero loan, reservation, or copy resolution history
    /// (Manager only: BR-27, BR-33). Assistants receive HTTP 403.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await _resourceService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Lists authors associated with a resource ordered by AuthorOrder ascending.
    /// </summary>
    [HttpGet("{id:int}/authors")]
    [ProducesResponseType(typeof(IReadOnlyList<ResourceAuthorItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ResourceAuthorItemDto>>> GetAuthors(
        int id,
        CancellationToken cancellationToken)
    {
        var authors = await _resourceService.GetAuthorsAsync(id, cancellationToken);
        return Ok(authors);
    }

    /// <summary>
    /// Associates an author with a resource (assigns next contiguous order if AuthorOrder is omitted).
    /// </summary>
    [HttpPost("{id:int}/authors")]
    [ProducesResponseType(typeof(IReadOnlyList<ResourceAuthorItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<ResourceAuthorItemDto>>> AddAuthor(
        int id,
        [FromBody] AddResourceAuthorRequestDto request,
        CancellationToken cancellationToken)
    {
        var authors = await _resourceService.AddAuthorAsync(id, request, cancellationToken);
        return Ok(authors);
    }

    /// <summary>
    /// Atomically replaces and reorders all authors associated with a resource using contiguous 1..N ordering.
    /// </summary>
    [HttpPut("{id:int}/authors")]
    [ProducesResponseType(typeof(IReadOnlyList<ResourceAuthorItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ResourceAuthorItemDto>>> ReplaceAuthors(
        int id,
        [FromBody] ReplaceResourceAuthorsRequestDto request,
        CancellationToken cancellationToken)
    {
        var authors = await _resourceService.ReplaceAuthorsAsync(id, request, cancellationToken);
        return Ok(authors);
    }

    /// <summary>
    /// Removes an author association from a resource and compacts remaining author orders contiguously (1..N).
    /// </summary>
    [HttpDelete("{id:int}/authors/{authorId:int}")]
    [ProducesResponseType(typeof(IReadOnlyList<ResourceAuthorItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ResourceAuthorItemDto>>> RemoveAuthor(
        int id,
        int authorId,
        CancellationToken cancellationToken)
    {
        var authors = await _resourceService.RemoveAuthorAsync(id, authorId, cancellationToken);
        return Ok(authors);
    }

    private ActionResult<CoverImageUploadResponse> BadRequestCoverImage(string detail)
    {
        var correlationId = HttpContext.Items.TryGetValue(CorrelationIdMiddleware.HeaderName, out var cid)
            ? cid?.ToString()
            : HttpContext.TraceIdentifier;

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation Failed",
            Detail = detail,
            Type = "https://httpstatuses.com/400",
            Instance = HttpContext.Request.Path
        };
        problem.Extensions["traceId"] = HttpContext.TraceIdentifier;
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            problem.Extensions["correlationId"] = correlationId;
        }

        return BadRequest(problem);
    }

    private static bool HasValidImageSignature(ReadOnlySpan<byte> header, string extension)
    {
        if (extension is ".jpg" or ".jpeg")
        {
            return header.Length >= 3 &&
                   header[0] == 0xFF &&
                   header[1] == 0xD8 &&
                   header[2] == 0xFF;
        }

        if (extension == ".png")
        {
            return header.Length >= 8 &&
                   header[0] == 0x89 &&
                   header[1] == 0x50 &&
                   header[2] == 0x4E &&
                   header[3] == 0x47 &&
                   header[4] == 0x0D &&
                   header[5] == 0x0A &&
                   header[6] == 0x1A &&
                   header[7] == 0x0A;
        }

        return false;
    }
}

public sealed record CoverImageUploadResponse(string CoverImagePath);
