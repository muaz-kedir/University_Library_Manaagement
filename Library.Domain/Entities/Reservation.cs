using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class Reservation
{
    public int ReservationId { get; set; }
    public int ResourceId { get; set; }
    public int MemberId { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = DomainConstants.ReservationStatuses.Waiting;
    public int? AllocatedCopyId { get; set; }
    public DateTime? AllocatedAt { get; set; }
    public DateTime? CollectionDeadline { get; set; }
    public int? LoanItemId { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? ClosedAt { get; set; }

    public Resource Resource { get; set; } = null!;
    public Member Member { get; set; } = null!;
    public StaffUser CreatedByStaff { get; set; } = null!;
    public Copy? AllocatedCopy { get; set; }
    public LoanItem? LoanItem { get; set; }
    public ICollection<EmailNotification> EmailNotifications { get; set; } = new List<EmailNotification>();
}
