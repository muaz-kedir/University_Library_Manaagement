using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Staff;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Manager-only staff account management endpoints (US-02, BR-26).
/// Library Assistants receive HTTP 403 on every action in this controller.
/// </summary>
[Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
public sealed class StaffController : ApiControllerBase
{
    private readonly IStaffManagementService _staffService;

    public StaffController(IStaffManagementService staffService)
    {
        _staffService = staffService;
    }

    /// <summary>
    /// Creates a new active staff account with an approved role (Manager or Assistant).
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(StaffResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StaffResponseDto>> Create(
        [FromBody] CreateStaffRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _staffService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.StaffId }, created);
    }

    /// <summary>
    /// Returns a paginated list of staff accounts without sensitive credentials.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<StaffResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<StaffResponseDto>>> List(
        [FromQuery] StaffListQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _staffService.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Returns a single staff account by its identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(StaffResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var staff = await _staffService.GetByIdAsync(id, cancellationToken);
        return Ok(staff);
    }

    /// <summary>
    /// Updates editable profile information (FullName and Email) for a staff account.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(StaffResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffResponseDto>> Update(
        int id,
        [FromBody] UpdateStaffRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _staffService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Changes a staff account's role between Manager and Assistant while protecting the last active Manager.
    /// </summary>
    [HttpPut("{id:int}/role")]
    [ProducesResponseType(typeof(StaffResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StaffResponseDto>> ChangeRole(
        int id,
        [FromBody] ChangeStaffRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _staffService.ChangeRoleAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Activates an inactive staff account. Calling this on an already-active account is idempotent.
    /// </summary>
    [HttpPut("{id:int}/activate")]
    [ProducesResponseType(typeof(StaffResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StaffResponseDto>> Activate(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _staffService.ActivateAsync(id, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Deactivates an active staff account while protecting the last active Manager.
    /// Calling this on an already-inactive account is idempotent.
    /// </summary>
    [HttpPut("{id:int}/deactivate")]
    [ProducesResponseType(typeof(StaffResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StaffResponseDto>> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _staffService.DeactivateAsync(id, cancellationToken);
        return Ok(updated);
    }
}
