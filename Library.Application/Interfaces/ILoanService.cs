using Library.Application.Common;
using Library.Application.DTOs.Loans;

namespace Library.Application.Interfaces;

/// <summary>
/// Handles staff-assisted borrowing and checkout workflows with PostgreSQL row-locked
/// concurrency safety (US-11, BR-01, BR-04, BR-06, BR-11, BR-12, BR-13, BR-28, BR-32).
/// Renewals and returns are intentionally out of scope for Prompt 8.
/// </summary>
public interface ILoanService
{
    Task<LoanReceiptDto> CheckoutAsync(
        CheckoutRequestDto request,
        int checkedOutByStaffId,
        CancellationToken cancellationToken = default);

    Task<LoanReceiptDto> CollectReservationAsync(int reservationId, int checkedOutByStaffId, CancellationToken cancellationToken = default);

    Task<LoanReceiptDto> GetByIdAsync(
        int loanId,
        CancellationToken cancellationToken = default);

    Task<PagedResult<LoanSummaryDto>> ListAsync(
        LoanListQueryDto query,
        CancellationToken cancellationToken = default);
}
