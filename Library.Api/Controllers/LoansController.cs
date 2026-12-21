using System.Security.Claims;
using Library.Api.Extensions;
using Library.Application.Common;
using Library.Application.DTOs.Loans;
using Library.Application.Exceptions;
using Library.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

/// <summary>
/// Staff-assisted borrowing and checkout endpoints (US-11, BR-01, BR-06, BR-11, BR-12, BR-13, BR-28, BR-32).
/// Renewals and returns are intentionally out of scope for Prompt 8.
/// </summary>
[Route("api/v1/loans")]
[Authorize(Policy = AuthorizationPolicies.StaffOnly)]
public sealed class LoansController : ApiControllerBase
{
    private readonly ILoanService _loanService;

    public LoansController(ILoanService loanService)
    {
        _loanService = loanService;
    }

    /// <summary>
    /// Processes an atomic multi-copy checkout for an eligible Active member and returns the loan receipt.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(LoanReceiptDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanReceiptDto>> Checkout(
        [FromBody] CheckoutRequestDto request,
        CancellationToken cancellationToken)
    {
        var staffIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(staffIdClaim, out var staffId))
        {
            throw new UnauthorizedAppException("Invalid authentication token.");
        }

        var receipt = await _loanService.CheckoutAsync(request, staffId, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = receipt.LoanId }, receipt);
    }

    /// <summary>
    /// Retrieves a loan receipt by LoanId (which also serves as the receipt number).
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(LoanReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoanReceiptDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var receipt = await _loanService.GetByIdAsync(id, cancellationToken);
        return Ok(receipt);
    }

    /// <summary>
    /// Returns a paginated list of checkout transactions, optionally filtered by MemberId.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<LoanSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<LoanSummaryDto>>> List(
        [FromQuery] LoanListQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _loanService.ListAsync(query, cancellationToken);
        return Ok(result);
    }
}
