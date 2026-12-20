using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class Copy
{
    public int CopyId { get; set; }
    public int ResourceId { get; set; }
    public string? Barcode { get; set; }
    public string Status { get; set; } = DomainConstants.CopyStatuses.Available;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public Resource Resource { get; set; } = null!;
    public ICollection<LoanItem> LoanItems { get; set; } = new List<LoanItem>();
    public ICollection<Reservation> AllocatedReservations { get; set; } = new List<Reservation>();
    public ICollection<CopyResolution> Resolutions { get; set; } = new List<CopyResolution>();
    public CopyResolution? ReplacedByResolution { get; set; }
}
