using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.DTOs.Configuration;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Singleton library settings endpoints (US-04, BR-18, BR-36).
/// Authenticated staff may read current settings; only Managers may update them.
/// </summary>
[Route("api/v1/settings")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class SettingsController : ApiControllerBase
{
    private readonly ILibrarySettingsService _settingsService;

    public SettingsController(ILibrarySettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    /// <summary>
    /// Retrieves the current singleton library settings record (SettingId = 1).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(LibrarySettingsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LibrarySettingsResponseDto>> Get(CancellationToken cancellationToken)
    {
        var settings = await _settingsService.GetAsync(cancellationToken);
        return Ok(settings);
    }

    /// <summary>
    /// Updates the reservation collection period (Manager only). Changes apply to subsequent allocations only.
    /// </summary>
    [HttpPut]
    [Authorize(Policy = AuthorizationPolicies.ManagerOnly)]
    [ProducesResponseType(typeof(LibrarySettingsResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LibrarySettingsResponseDto>> Update(
        [FromBody] UpdateLibrarySettingsRequestDto request,
        CancellationToken cancellationToken)
    {
        var staffIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(staffIdClaim, out var staffId))
        {
            throw new UnauthorizedAppException("Invalid authentication token.");
        }

        var updated = await _settingsService.UpdateAsync(request, staffId, cancellationToken);
        return Ok(updated);
    }
}
