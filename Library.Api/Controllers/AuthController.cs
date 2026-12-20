using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Staff;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Staff-only authentication endpoints (US-01, BR-31).
/// Registered library members do not have login accounts.
/// </summary>
public sealed class AuthController : ApiControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    /// <summary>
    /// Authenticates an active staff account and issues a signed JWT access token.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var response = await _authenticationService.LoginAsync(request, cancellationToken);
        return Ok(response);
    }

    /// <summary>
    /// Returns the authenticated staff member's safe profile from the database.
    /// </summary>
    [HttpGet("me")]
    [Authorize(Policy = AuthorizationPolicies.StaffOnly)]
    [ProducesResponseType(typeof(StaffResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<StaffResponseDto>> Me(CancellationToken cancellationToken)
    {
        var staffIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(staffIdClaim, out var staffId))
        {
            throw new UnauthorizedAppException("Invalid authentication token.");
        }

        var profile = await _authenticationService.GetCurrentProfileAsync(staffId, cancellationToken);
        return Ok(profile);
    }
}
