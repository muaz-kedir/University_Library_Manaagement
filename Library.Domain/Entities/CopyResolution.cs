using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class CopyResolution
{
    public int ResolutionId { get; set; }
    public int CopyId { get; set; }
    public string CopyStatusBefore { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public int? ReplacementCopyId { get; set; }
    public int ResolvedBy { get; set; }
    public DateTime ResolvedAt { get; set; }

    public Copy Copy { get; set; } = null!;
    public Copy? ReplacementCopy { get; set; }
    public StaffUser ResolvedByStaff { get; set; } = null!;
}
