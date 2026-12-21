using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Copies;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Staff physical copy management endpoints (US-07, BR-09, BR-10, BR-11, BR-21).
/// Accessible to authenticated Library Assistants and Managers via StaffOnly policy.
/// Never exposed publicly (BR-30).
/// </summary>
[Route("api/v1/copies")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class CopiesController : ApiControllerBase
{
    private readonly ICopyService _copyService;

    public CopiesController(ICopyService copyService)
    {
        _copyService = copyService;
    }

    /// <summary>
    /// Searches, filters, and paginates physical copies (by numeric CopyId, Barcode, or Resource title).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CopyResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<CopyResponseDto>>> List(
        [FromQuery] CopyListQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _copyService.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Retrieves a single physical copy by its system-generated CopyId.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CopyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CopyResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var copy = await _copyService.GetByIdAsync(id, cancellationToken);
        return Ok(copy);
    }

    /// <summary>
    /// Lists all copies belonging to a resource along with derived status counts (BR-09).
    /// </summary>
    [HttpGet("/api/v1/resources/{resourceId:int}/copies")]
    [ProducesResponseType(typeof(ResourceCopiesResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceCopiesResponseDto>> ListByResource(
        int resourceId,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var result = await _copyService.ListByResourceAsync(resourceId, status, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Registers a new physical copy for an active resource. Initial status is always Available (BR-09).
    /// Duplicate barcodes return HTTP 409 with "Barcode already assigned to copy {ID}" (BR-10).
    /// </summary>
    [HttpPost("/api/v1/resources/{resourceId:int}/copies")]
    [ProducesResponseType(typeof(CopyResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CopyResponseDto>> Create(
        int resourceId,
        [FromBody] CreateCopyRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _copyService.CreateAsync(resourceId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.CopyId }, created);
    }

    /// <summary>
    /// Updates editable copy metadata (Barcode and Notes only). Copy status cannot be modified directly (US-07 AC3, BR-11, BR-21).
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CopyResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CopyResponseDto>> Update(
        int id,
        [FromBody] UpdateCopyRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _copyService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }
}
