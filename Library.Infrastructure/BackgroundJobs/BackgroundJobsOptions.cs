namespace Library.Infrastructure.BackgroundJobs;

/// <summary>Scheduling and safety options for hosted background jobs (BR-19, BR-24, BR-25, BR-35).</summary>
public sealed class BackgroundJobsOptions
{
    public const string SectionName = "BackgroundJobs";

    /// <summary>Master switch for hosted background jobs. Disabled in integration test hosts by default.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Whether periodic jobs run immediately upon host startup before waiting for the first interval.</summary>
    public bool RunOnStartup { get; set; } = false;

    /// <summary>Local library hour (0..23, Africa/Addis_Ababa) when daily overdue processing runs.</summary>
    public int OverdueRunHourLocal { get; set; } = 8;

    /// <summary>Interval in minutes between reservation-expiry checks.</summary>
    public int ExpiryIntervalMinutes { get; set; } = 60;

    /// <summary>Interval in minutes between pending email dispatch passes.</summary>
    public int DispatchIntervalMinutes { get; set; } = 60;

    /// <summary>Maximum consecutive retry attempts after a batch-level job failure before pausing until the next scheduled window.</summary>
    public int MaxConsecutiveFailures { get; set; } = 5;

    /// <summary>Base backoff delay in minutes after a batch-level job failure.</summary>
    public int RetryBackoffMinutes { get; set; } = 5;
}
