using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.DTOs.CopyResolutions;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[Route("api/v1/copy-resolutions")]
[Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
public sealed class CopyResolutionsController : ApiControllerBase
{
    private readonly ICopyResolutionService _resolutionService;

    public CopyResolutionsController(ICopyResolutionService resolutionService)
    {
        _resolutionService = resolutionService;
    }

    /// <summary>
    /// Lists Damaged and Lost copies that are awaiting a Manager resolution.
    /// </summary>
    [HttpGet("pending")]
    [ProducesResponseType(typeof(IReadOnlyList<PendingCopyResolutionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PendingCopyResolutionDto>>> GetPending(
        CancellationToken cancellationToken)
    {
        return Ok(await _resolutionService.GetPendingAsync(cancellationToken));
    }

    /// <summary>
    /// Retrieves preserved resolution history for a physical copy, newest first.
    /// </summary>
    [HttpGet("copies/{copyId:int}/history")]
    [ProducesResponseType(typeof(IReadOnlyList<CopyResolutionResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CopyResolutionResponseDto>>> GetHistory(
        int copyId,
        CancellationToken cancellationToken)
    {
        return Ok(await _resolutionService.GetHistoryAsync(copyId, cancellationToken));
    }

    /// <summary>
    /// Repairs a Damaged copy, recording the Manager's decision and returning the copy to Available.
    /// </summary>
    [HttpPost("copies/{copyId:int}/repair")]
    [ProducesResponseType(typeof(CopyResolutionResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CopyResolutionResponseDto>> Repair(
        int copyId,
        [FromBody] CopyResolutionRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _resolutionService.RepairAsync(copyId, request, GetCurrentStaffId(), cancellationToken);
        return CreatedAtAction(nameof(GetHistory), new { copyId }, result);
    }

    /// <summary>
    /// Replaces a Lost copy with a new Available copy of the same resource.
    /// </summary>
    [HttpPost("copies/{copyId:int}/replace")]
    [ProducesResponseType(typeof(CopyResolutionResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CopyResolutionResponseDto>> Replace(
        int copyId,
        [FromBody] ReplaceLostCopyRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _resolutionService.ReplaceAsync(copyId, request, GetCurrentStaffId(), cancellationToken);
        return CreatedAtAction(nameof(GetHistory), new { copyId }, result);
    }

    /// <summary>
    /// Writes off a Damaged or Lost copy by archiving it and preserving the Manager's decision.
    /// </summary>
    [HttpPost("copies/{copyId:int}/write-off")]
    [ProducesResponseType(typeof(CopyResolutionResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CopyResolutionResponseDto>> WriteOff(
        int copyId,
        [FromBody] CopyResolutionRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _resolutionService.WriteOffAsync(copyId, request, GetCurrentStaffId(), cancellationToken);
        return CreatedAtAction(nameof(GetHistory), new { copyId }, result);
    }

    private int GetCurrentStaffId()
    {
        var staffIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(staffIdClaim, out var staffId))
        {
            throw new UnauthorizedAppException("Invalid authentication token.");
        }

        return staffId;
    }
}
