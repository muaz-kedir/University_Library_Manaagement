using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class MemberCategory
{
    public int MemberCategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string IdType { get; set; } = DomainConstants.IdTypes.University;
    public int MaxLoans { get; set; }
    public int LoanDurationDays { get; set; }
    public int MaxRenewals { get; set; }
    public bool RenewalAllowed { get; set; } = true;

    public ICollection<Member> Members { get; set; } = new List<Member>();
}
