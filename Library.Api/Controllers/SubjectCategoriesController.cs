using Library.Api.Extensions;
using Library.Application.DTOs.Configuration;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Subject category lookup management endpoints (US-03, BR-36).
/// Authenticated staff may read subject categories; only Managers may create, update, activate, or deactivate them.
/// </summary>
[Route("api/v1/subject-categories")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class SubjectCategoriesController : ApiControllerBase
{
    private readonly ISubjectCategoryService _subjectCategoryService;

    public SubjectCategoriesController(ISubjectCategoryService subjectCategoryService)
    {
        _subjectCategoryService = subjectCategoryService;
    }

    /// <summary>
    /// Lists subject categories, optionally filtered by active status.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SubjectCategoryResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<SubjectCategoryResponseDto>>> List(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken)
    {
        var items = await _subjectCategoryService.ListAsync(activeOnly, cancellationToken);
        return Ok(items);
    }

    /// <summary>
    /// Retrieves a single subject category by its identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(SubjectCategoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectCategoryResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _subjectCategoryService.GetByIdAsync(id, cancellationToken);
        return Ok(item);
    }

    /// <summary>
    /// Creates a new active subject category (Manager only).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(SubjectCategoryResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubjectCategoryResponseDto>> Create(
        [FromBody] CreateSubjectCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _subjectCategoryService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.SubjectCategoryId }, created);
    }

    /// <summary>
    /// Updates the name of an existing subject category (Manager only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(SubjectCategoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubjectCategoryResponseDto>> Update(
        int id,
        [FromBody] UpdateSubjectCategoryRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _subjectCategoryService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Activates an inactive subject category (Manager only). Idempotent if already active.
    /// </summary>
    [HttpPut("{id:int}/activate")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(SubjectCategoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectCategoryResponseDto>> Activate(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _subjectCategoryService.ActivateAsync(id, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Deactivates a subject category so it is hidden from new registrations while existing resources remain intact (Manager only). Idempotent if already inactive.
    /// </summary>
    [HttpPut("{id:int}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(SubjectCategoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectCategoryResponseDto>> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _subjectCategoryService.DeactivateAsync(id, cancellationToken);
        return Ok(updated);
    }
}
