using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Overdue;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>Staff-only overdue loan items view (US-17 AC3, BR-24).</summary>
[Route("api/v1/overdue")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class OverdueController(IOverdueQueryService overdueQueryService) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OverdueLoanItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<OverdueLoanItemDto>>> List(
        [FromQuery] OverdueQueryDto query,
        CancellationToken cancellationToken)
        => Ok(await overdueQueryService.ListAsync(query, cancellationToken));
}
