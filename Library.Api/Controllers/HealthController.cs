using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Liveness probe keeping backward compatibility with the root /health endpoint.
/// Readiness (including PostgreSQL connectivity) is served at /health/ready.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("health")]
public sealed class HealthController : ControllerBase
{
    /// <summary>
    /// Returns basic API liveness status without exposing secrets or infrastructure details.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "ok",
            database = "postgresql",
            architecture = "layered-mvc"
        });
    }
}
