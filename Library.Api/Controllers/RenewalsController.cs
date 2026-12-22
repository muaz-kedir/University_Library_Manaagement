using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Renewals;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[Route("api/v1/loans/{loanId:int}/renewals")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class RenewalsController(IRenewalService renewals) : ApiControllerBase
{
    /// <summary>Records an approved or rejected staff renewal decision for one loan item.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(RenewalResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RenewalResultDto>> Process(int loanId,
        [FromBody] RenewalRequestDto request, CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var staffId) || staffId <= 0)
            throw new UnauthorizedAppException("Invalid authentication token.");

        return Ok(await renewals.ProcessAsync(loanId, request, staffId, cancellationToken));
    }

    /// <summary>Returns both approved and rejected renewal decisions for a loan.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RenewalHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<RenewalHistoryDto>>> List(int loanId,
        [FromQuery] RenewalHistoryQueryDto query, CancellationToken cancellationToken)
        => Ok(await renewals.ListAsync(loanId, query, cancellationToken));
}
