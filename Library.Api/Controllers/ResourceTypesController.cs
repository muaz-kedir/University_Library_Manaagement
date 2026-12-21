using Library.Api.Extensions;
using Library.Application.DTOs.Configuration;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Resource type lookup management endpoints (US-03, BR-36).
/// Authenticated staff may read resource types; only Managers may create, update, activate, or deactivate them.
/// </summary>
[Route("api/v1/resource-types")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class ResourceTypesController : ApiControllerBase
{
    private readonly IResourceTypeService _resourceTypeService;

    public ResourceTypesController(IResourceTypeService resourceTypeService)
    {
        _resourceTypeService = resourceTypeService;
    }

    /// <summary>
    /// Lists resource types, optionally filtered by active status.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ResourceTypeResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<ResourceTypeResponseDto>>> List(
        [FromQuery] bool? activeOnly,
        CancellationToken cancellationToken)
    {
        var items = await _resourceTypeService.ListAsync(activeOnly, cancellationToken);
        return Ok(items);
    }

    /// <summary>
    /// Retrieves a single resource type by its identifier.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ResourceTypeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceTypeResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _resourceTypeService.GetByIdAsync(id, cancellationToken);
        return Ok(item);
    }

    /// <summary>
    /// Creates a new active resource type (Manager only).
    /// </summary>
    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(ResourceTypeResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResourceTypeResponseDto>> Create(
        [FromBody] CreateResourceTypeRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _resourceTypeService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ResourceTypeId }, created);
    }

    /// <summary>
    /// Updates the name of an existing resource type (Manager only).
    /// </summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(ResourceTypeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResourceTypeResponseDto>> Update(
        int id,
        [FromBody] UpdateResourceTypeRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _resourceTypeService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Activates an inactive resource type (Manager only). Idempotent if already active.
    /// </summary>
    [HttpPut("{id:int}/activate")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(ResourceTypeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceTypeResponseDto>> Activate(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _resourceTypeService.ActivateAsync(id, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Deactivates a resource type so it is hidden from new registrations while existing resources remain intact (Manager only). Idempotent if already inactive.
    /// </summary>
    [HttpPut("{id:int}/deactivate")]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(ResourceTypeResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourceTypeResponseDto>> Deactivate(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _resourceTypeService.DeactivateAsync(id, cancellationToken);
        return Ok(updated);
    }
}
