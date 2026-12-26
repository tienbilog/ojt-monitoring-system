namespace OjtMonitoringSystem.Services;

public static class PhilippineTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(8);
    public static DateTime ToLocal(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Unspecified) + Offset;
    public static DateTime ToUtc(DateTime local) =>
        DateTime.SpecifyKind(local - Offset, DateTimeKind.Utc);
    public static DateTime LocalDate(DateTime utc) => ToLocal(utc).Date;
    public static DateTime Today => LocalDate(DateTime.UtcNow);
}
