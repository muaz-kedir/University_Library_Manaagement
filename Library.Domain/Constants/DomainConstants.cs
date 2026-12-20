namespace Library.Domain.Constants;

/// <summary>
/// Authoritative string constants matching SQL Server CHECK constraints
/// in the Revised Logical Schema and Technical Corrections Addendum.
/// </summary>
public static class DomainConstants
{
    public static class RoleNames
    {
        public const string Manager = "Manager";
        public const string Assistant = "Assistant";
    }

    public static class AccountStatuses
    {
        public const string Active = "Active";
        public const string Inactive = "Inactive";
    }

    public static class ResourceStatuses
    {
        public const string Active = "Active";
        public const string Archived = "Archived";
    }

    public static class CopyStatuses
    {
        public const string Available = "Available";
        public const string Borrowed = "Borrowed";
        public const string Reserved = "Reserved";
        public const string Damaged = "Damaged";
        public const string Lost = "Lost";
        public const string Archived = "Archived";
    }

    public static class IdTypes
    {
        public const string University = "University";
        public const string National = "National";
    }

    public static class MemberStatuses
    {
        public const string Active = "Active";
        public const string Suspended = "Suspended";
        public const string Inactive = "Inactive";
    }

    public static class LoanItemStatuses
    {
        public const string Active = "Active";
        public const string Overdue = "Overdue";
        public const string Closed = "Closed";
    }

    public static class ReturnConditions
    {
        public const string Good = "Good";
        public const string Damaged = "Damaged";
        public const string LostMissing = "Lost/Missing";
    }

    public static class RenewalDecisions
    {
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }

    public static class ReservationStatuses
    {
        public const string Waiting = "Waiting";
        public const string Allocated = "Allocated";
        public const string Collected = "Collected";
        public const string Expired = "Expired";
        public const string Cancelled = "Cancelled";
    }

    public static class ResolutionStatusesBefore
    {
        public const string Damaged = "Damaged";
        public const string Lost = "Lost";
    }

    public static class ResolutionDecisions
    {
        public const string Repair = "Repair";
        public const string Replace = "Replace";
        public const string WriteOff = "Write-off";
    }

    public static class EmailTypes
    {
        public const string OverdueReminder = "OverdueReminder";
        public const string HoldAvailable = "HoldAvailable";
        public const string HoldExpired = "HoldExpired";
    }

    public static class EmailStatuses
    {
        public const string Pending = "Pending";
        public const string Sent = "Sent";
        public const string Failed = "Failed";
    }

    public const int SingletonSettingId = 1;
    public const int DefaultCollectionPeriodHours = 24;
    public const int MaxEmailAttempts = 3;
}
