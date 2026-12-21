using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Members;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Staff-only library member management and status administration endpoints
/// (US-09, US-10, BR-01..BR-03, BR-05, BR-07, BR-08, Addendum 2.1).
/// Registered library members never have login accounts.
/// </summary>
[Route("api/v1/members")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class MembersController : ApiControllerBase
{
    private readonly IMemberService _memberService;

    public MembersController(IMemberService memberService)
    {
        _memberService = memberService;
    }

    /// <summary>
    /// Searches, filters, and paginates registered library members (by FullName, IdNumber, Email, or Phone).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<MemberSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<MemberSummaryDto>>> List(
        [FromQuery] MemberListQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _memberService.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Returns full staff details for a registered member, including assigned category policy and open-loan count.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MemberDetailDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var member = await _memberService.GetByIdAsync(id, cancellationToken);
        return Ok(member);
    }

    /// <summary>
    /// Registers a new Active library member. IdType must match the selected category's IdType.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberDetailDto>> Register(
        [FromBody] RegisterMemberRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _memberService.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.MemberId }, created);
    }

    /// <summary>
    /// Updates editable member contact details and category (preserving immutable IdType and IdNumber).
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberDetailDto>> Update(
        int id,
        [FromBody] UpdateMemberRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _memberService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Suspends an Active member who has zero unreturned loans (Assistant or Manager).
    /// </summary>
    [HttpPut("{id:int}/suspend")]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberDetailDto>> Suspend(
        int id,
        [FromBody] ChangeMemberStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _memberService.SuspendAsync(id, request, GetCurrentStaffId(), cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Lifts suspension on a Suspended member, restoring Active status (Assistant or Manager).
    /// Cannot be used to reactivate an Inactive member.
    /// </summary>
    [HttpPut("{id:int}/lift-suspension")]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberDetailDto>> LiftSuspension(
        int id,
        [FromBody] ChangeMemberStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _memberService.LiftSuspensionAsync(id, request, GetCurrentStaffId(), cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Deactivates an Active or Suspended member who has zero unreturned loans (Manager only: BR-08).
    /// </summary>
    [HttpPut("{id:int}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberDetailDto>> Deactivate(
        int id,
        [FromBody] ChangeMemberStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _memberService.DeactivateAsync(id, request, GetCurrentStaffId(), cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Reactivates an Inactive member, restoring Active status and category privileges (Manager only: BR-08).
    /// </summary>
    [HttpPut("{id:int}/reactivate")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(MemberDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberDetailDto>> Reactivate(
        int id,
        [FromBody] ChangeMemberStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _memberService.ReactivateAsync(id, request, GetCurrentStaffId(), cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Returns the immutable status-change audit history for a member, newest first (BR-08).
    /// </summary>
    [HttpGet("{id:int}/status-history")]
    [ProducesResponseType(typeof(IReadOnlyList<MemberStatusHistoryItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MemberStatusHistoryItemDto>>> GetStatusHistory(
        int id,
        CancellationToken cancellationToken)
    {
        var history = await _memberService.GetStatusHistoryAsync(id, cancellationToken);
        return Ok(history);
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
