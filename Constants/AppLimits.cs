namespace OjtMonitoringSystem.Constants;

public static class AppLimits
{
    public const int MaxActiveStudents = 50;          // E-015
    public const int MaxCompanies = 50;               // E-016
    public const decimal DefaultRequiredHours = 300m;
    public const int DefaultBreakMinutes = 60;
    public const decimal MaxDailyHours = 12m;         // E-011
    public const int MaxFailedLoginAttempts = 5;      // E-002
    public const int LockoutMinutes = 15;             // E-002
    public const double BehindScheduleThreshold = 0.80;
}
