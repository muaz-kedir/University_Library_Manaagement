using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class EmailNotification
{
    public int EmailId { get; set; }
    public int MemberId { get; set; }
    public string Type { get; set; } = string.Empty;
    public int? LoanItemId { get; set; }
    public int? ReservationId { get; set; }
    public DateOnly? ReminderDate { get; set; }
    public string Status { get; set; } = DomainConstants.EmailStatuses.Pending;
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }

    public Member Member { get; set; } = null!;
    public LoanItem? LoanItem { get; set; }
    public Reservation? Reservation { get; set; }
}
