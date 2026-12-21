namespace OjtMonitoringSystem.Services;

// FSD v1.1, 7.1: timestamps are stored in UTC and displayed in Philippine time.
// The Philippines is UTC+8 all year (no daylight saving), so a fixed offset is enough
// and works the same on macOS, Windows and Linux.
public static class PhilippineTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(8);

    /// <summary>UTC to Philippine time (for display and for working out LogDate).</summary>
    public static DateTime ToLocal(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Unspecified) + Offset;

    /// <summary>Philippine time to UTC (for storing).</summary>
    public static DateTime ToUtc(DateTime local) =>
        DateTime.SpecifyKind(local - Offset, DateTimeKind.Utc);

    /// <summary>The Philippine calendar date of a UTC moment. This is what LogDate holds.</summary>
    public static DateTime LocalDate(DateTime utc) => ToLocal(utc).Date;

    /// <summary>Today's date in the Philippines. Use this instead of DateTime.Today, which depends on the server's time zone.</summary>
    public static DateTime Today => LocalDate(DateTime.UtcNow);
}
