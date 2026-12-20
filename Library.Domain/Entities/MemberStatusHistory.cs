using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class MemberStatusHistory
{
    public int HistoryId { get; set; }
    public int MemberId { get; set; }
    public string OldStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public int ChangedBy { get; set; }
    public DateTime ChangedAt { get; set; }

    public Member Member { get; set; } = null!;
    public StaffUser ChangedByStaff { get; set; } = null!;
}
