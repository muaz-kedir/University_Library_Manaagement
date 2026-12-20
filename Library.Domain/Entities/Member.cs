using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class Member
{
    public int MemberId { get; set; }
    public string IdType { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public int MemberCategoryId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Status { get; set; } = DomainConstants.MemberStatuses.Active;
    public DateTime RegisteredAt { get; set; }

    public MemberCategory MemberCategory { get; set; } = null!;
    public ICollection<MemberStatusHistory> StatusHistory { get; set; } = new List<MemberStatusHistory>();
    public ICollection<Loan> Loans { get; set; } = new List<Loan>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    public ICollection<EmailNotification> EmailNotifications { get; set; } = new List<EmailNotification>();
}
