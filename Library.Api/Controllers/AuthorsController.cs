using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Authors;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Staff author management endpoints (Schema §3.5, US-06).
/// Accessible to authenticated Library Assistants and Managers via StaffOnly policy per authoritative SRS.
/// </summary>
[Route("api/v1/authors")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class AuthorsController : ApiControllerBase
{
    private readonly IAuthorService _authorService;

    public AuthorsController(IAuthorService authorService)
    {
        _authorService = authorService;
    }

    /// <summary>
    /// Returns a paginated list of authors with optional case-insensitive name search.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AuthorResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<AuthorResponseDto>>> List(
        [FromQuery] AuthorListQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _authorService.ListAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Returns an author's details and associated resources.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AuthorDetailResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorDetailResponseDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var author = await _authorService.GetByIdAsync(id, cancellationToken);
        return Ok(author);
    }

    /// <summary>
    /// Registers a new author. Duplicate full names are permitted because Authors.FullName is non-unique in the approved schema.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(AuthorResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthorResponseDto>> Create(
        [FromBody] CreateAuthorRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _authorService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.AuthorId }, created);
    }

    /// <summary>
    /// Updates an existing author's full name.
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AuthorResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AuthorResponseDto>> Update(
        int id,
        [FromBody] UpdateAuthorRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _authorService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }
}
