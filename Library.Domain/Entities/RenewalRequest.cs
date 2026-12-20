using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class RenewalRequest
{
    public int RenewalId { get; set; }
    public int LoanItemId { get; set; }
    public DateTime RequestedAt { get; set; }
    public string Decision { get; set; } = string.Empty;
    public string? RejectionReason { get; set; }
    public DateOnly OldDueDate { get; set; }
    public DateOnly? NewDueDate { get; set; }
    public int ProcessedBy { get; set; }

    public LoanItem LoanItem { get; set; } = null!;
    public StaffUser ProcessedByStaff { get; set; } = null!;
}
