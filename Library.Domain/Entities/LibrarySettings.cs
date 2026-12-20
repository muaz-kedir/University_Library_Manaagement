using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class LibrarySettings
{
    public int SettingId { get; set; } = DomainConstants.SingletonSettingId;
    public int CollectionPeriodHours { get; set; } = DomainConstants.DefaultCollectionPeriodHours;
    public int? UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }

    public StaffUser? UpdatedByStaff { get; set; }
}
