using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Base controller establishing the versioned REST API routing convention: /api/v1/[controller].
/// Derived controllers must delegate to Application services and never inject LibraryDbContext.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
}
