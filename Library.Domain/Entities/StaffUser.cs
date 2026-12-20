using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class StaffUser
{
    public int StaffId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public int RoleId { get; set; }
    public string AccountStatus { get; set; } = DomainConstants.AccountStatuses.Active;
    public DateTime CreatedAt { get; set; }

    public Role Role { get; set; } = null!;
    public ICollection<Loan> CheckedOutLoans { get; set; } = new List<Loan>();
    public ICollection<LoanItem> ReturnedLoanItems { get; set; } = new List<LoanItem>();
    public ICollection<RenewalRequest> ProcessedRenewals { get; set; } = new List<RenewalRequest>();
    public ICollection<MemberStatusHistory> MemberStatusChanges { get; set; } = new List<MemberStatusHistory>();
    public ICollection<Reservation> CreatedReservations { get; set; } = new List<Reservation>();
    public ICollection<CopyResolution> CopyResolutions { get; set; } = new List<CopyResolution>();
    public ICollection<LibrarySettings> UpdatedSettings { get; set; } = new List<LibrarySettings>();
}
