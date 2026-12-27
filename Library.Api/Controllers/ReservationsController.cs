using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Reservations;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[Route("api/v1/reservations")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class ReservationsController(IReservationService reservations) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ReservationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ReservationDto>>> List([FromQuery] ReservationListQueryDto query, CancellationToken cancellationToken)
        => Ok(await reservations.ListAsync(query, cancellationToken));

    [HttpPost]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationDto>> Create([FromBody] CreateReservationRequestDto request, CancellationToken cancellationToken)
    {
        var staffId = GetStaffId();
        var result = await reservations.CreateAsync(request, staffId, cancellationToken);
        return CreatedAtAction(nameof(List), new { memberId = result.MemberId }, result);
    }

    [HttpPut("{id:int}/cancel")]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationDto>> Cancel(int id, [FromBody] CancelReservationRequestDto request, CancellationToken cancellationToken)
        => Ok(await reservations.CancelAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/collect")]
    [ProducesResponseType(typeof(ReservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReservationDto>> Collect(int id, CancellationToken cancellationToken)
        => Ok(await reservations.CollectAsync(id, GetStaffId(), cancellationToken));

    private int GetStaffId()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var staffId) || staffId <= 0)
            throw new UnauthorizedAppException("Invalid authentication token.");
        return staffId;
    }
}
