using Library.Application.Common;
using Library.Application.DTOs.Public;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Anonymous read-only public catalog endpoints (US-05, BR-29, BR-30, BR-34).
/// Returns only non-archived resources and never exposes ShelfLocation, CopyId, Barcode,
/// copy counts, member data, or staff data.
/// </summary>
[Route("api/v1/catalog")]
[AllowAnonymous]
public sealed class CatalogController : ApiControllerBase
{
    private readonly IPublicCatalogService _catalogService;

    public CatalogController(IPublicCatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    /// <summary>
    /// Searches and filters non-archived library resources without authentication (default 10 per page).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PublicCatalogItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<PublicCatalogItemDto>>> Search(
        [FromQuery] PublicCatalogQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _catalogService.SearchAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Returns safe public bibliographic details and availability status for a non-archived resource.
    /// Archived or nonexistent resources return HTTP 404 ("Resource not found.").
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PublicCatalogDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicCatalogDetailDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var detail = await _catalogService.GetByIdAsync(id, cancellationToken);
        return Ok(detail);
    }

    /// <summary>
    /// Returns active resource types for the anonymous public catalog filter dropdown.
    /// </summary>
    [HttpGet("resource-types")]
    [ProducesResponseType(typeof(IReadOnlyList<PublicFilterOptionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicFilterOptionDto>>> GetResourceTypes(
        CancellationToken cancellationToken)
    {
        var options = await _catalogService.GetResourceTypesAsync(cancellationToken);
        return Ok(options);
    }

    /// <summary>
    /// Returns active subject categories for the anonymous public catalog filter dropdown.
    /// </summary>
    [HttpGet("subject-categories")]
    [ProducesResponseType(typeof(IReadOnlyList<PublicFilterOptionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PublicFilterOptionDto>>> GetSubjectCategories(
        CancellationToken cancellationToken)
    {
        var options = await _catalogService.GetSubjectCategoriesAsync(cancellationToken);
        return Ok(options);
    }
}
