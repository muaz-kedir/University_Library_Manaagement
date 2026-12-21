using Library.Api.Extensions;
using Library.Application.DTOs.Configuration;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Member category policy management endpoints (US-04, BR-04, BR-36).
/// Authenticated staff may read member categories; only Managers may create or update them.
/// Activate/deactivate and delete endpoints are intentionally omitted because MemberCategories
/// has no IsActive column in the approved 18-table schema and Members references it with RESTRICT.
/// </summary>
[Route("api/v1/member-categories")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class MemberCategoriesController : ApiControllerBase
{
    private readonly IMemberCategoryService _memberCategoryService;

    public MemberCategoriesController(IMemberCategoryService memberCategoryService)
    {
        _memberCategoryService = memberCategoryService;
    }

    /// <summary>
    /// Lists all configured member categories and their borrowing/renewal limits.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MemberCategoryResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MemberCategoryResponseDto>>> List(CancellationToken cancellationToken)
    {
        var items = await _memberCategoryService.ListAsync(cancellationToken);
        return Ok(items);
    }

    /// <summary>
    /// Retrieves a single member category by its identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MemberCategoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MemberCategoryResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _memberCategoryService.GetByIdAsync(id, cancellationToken);
        return Ok(item);
    }

    /// <summary>
    /// Creates a new member category policy (Manager only).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(MemberCategoryResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberCategoryResponseDto>> Create(
        [FromBody] CreateMemberCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _memberCategoryService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.MemberCategoryId }, created);
    }

    /// <summary>
    /// Updates a member category policy (Manager only). Changes apply to subsequent transactions only (BR-04).
    /// Changing IdType is blocked if members are already registered under this category.
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(MemberCategoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberCategoryResponseDto>> Update(
        int id,
        [FromBody] UpdateMemberCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _memberCategoryService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }
}
