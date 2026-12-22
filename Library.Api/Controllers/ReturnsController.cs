using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Returns;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[Route("api/v1/returns")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class ReturnsController(IReturnService returns) : ApiControllerBase
{
    /// <summary>Searches outstanding loan items for staff selection.</summary>
    [HttpGet("open-items")]
    [ProducesResponseType(typeof(PagedResult<OpenReturnItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<OpenReturnItemDto>>> ListOpen(
        [FromQuery] OpenReturnQueryDto query, CancellationToken cancellationToken)
        => Ok(await returns.ListOpenAsync(query, cancellationToken));

    /// <summary>Closes one outstanding loan item and records its physical return condition.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ReturnResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnResultDto>> Process([FromBody] ReturnRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var staffId) || staffId <= 0)
            throw new UnauthorizedAppException("Invalid authentication token.");
        return Ok(await returns.ProcessAsync(request, staffId, cancellationToken));
    }
}
