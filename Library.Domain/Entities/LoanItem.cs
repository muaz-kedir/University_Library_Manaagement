using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class LoanItem
{
    public int LoanItemId { get; set; }
    public int LoanId { get; set; }
    public int CopyId { get; set; }
    public DateOnly DueDate { get; set; }
    public int RenewalCount { get; set; }
    public string Status { get; set; } = DomainConstants.LoanItemStatuses.Active;
    public DateTime? ReturnedAt { get; set; }
    public int? OverdueDays { get; set; }
    public string? ReturnCondition { get; set; }
    public string? ReturnNote { get; set; }
    public int? ReturnedBy { get; set; }

    public Loan Loan { get; set; } = null!;
    public Copy Copy { get; set; } = null!;
    public StaffUser? ReturnedByStaff { get; set; }
    public ICollection<RenewalRequest> RenewalRequests { get; set; } = new List<RenewalRequest>();
    public Reservation? FulfilledReservation { get; set; }
    public ICollection<EmailNotification> EmailNotifications { get; set; } = new List<EmailNotification>();
}
