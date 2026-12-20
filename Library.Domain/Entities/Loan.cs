using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class Loan
{
    public int LoanId { get; set; }
    public int MemberId { get; set; }
    public int CheckedOutBy { get; set; }
    public DateTime CheckoutAt { get; set; }

    public Member Member { get; set; } = null!;
    public StaffUser CheckedOutByStaff { get; set; } = null!;
    public ICollection<LoanItem> LoanItems { get; set; } = new List<LoanItem>();
}
