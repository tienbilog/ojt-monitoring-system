using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Services;

/// <summary>A validation problem for one field (Field matches the input property name).</summary>
public sealed record TimeLogError(string Field, string Message);

/// <summary>
/// The time-log rules of FSD v1.1 (MS-005, MS-006) as plain code: no database, no HTTP,
/// so every rule can be unit tested. The controller does the lookups and the saving.
/// All times passed in or stored on the log are UTC unless a parameter says "local".
/// </summary>
public static class TimeLogCalculator
{
    /// <summary>The fixed break deducted from every log.</summary>
    public const int DefaultBreakMinutes = AppLimits.DefaultBreakMinutes;

    /// <summary>A clock-in running longer than this gets a warning flag (the timer keeps running).</summary>
    public static readonly TimeSpan LongShiftAfter = TimeSpan.FromHours(12);

    /// <summary>A clock-in still open after this is closed by the system.</summary>
    public static readonly TimeSpan AutoCloseAfter = TimeSpan.FromHours(24);

    public const string LongShiftWarning = "Long shift: hours may not be accurate.";
    public const string TimesOrderMessage = "Time out must be later than time in.";
    public const string TooLongMessage = "The adjusted times cannot be more than 24 hours apart.";

    // ------------------------------------------------------------ hours

    /// <summary>
    /// Hours = (timeOut - timeIn) - breakMinutes, rounded to 2 decimals (halves round up),
    /// and 0 if the result is negative (FSD 7.2 D).
    /// Example (TS-05): 08:00 to 17:00 with a 60-minute break = 8.00.
    /// </summary>
    public static decimal ComputeHours(DateTime timeIn, DateTime timeOut, int breakMinutes)
    {
        var minutes = (decimal)(timeOut - timeIn).Ticks / TimeSpan.TicksPerMinute - breakMinutes;
        if (minutes <= 0) return 0m;
        return Math.Round(minutes / 60m, 2, MidpointRounding.AwayFromZero);
    }

    // ------------------------------------------------------------ 12 / 24 hour rules

    /// <summary>More than 12 hours since clock-in (TS-20).</summary>
    public static bool IsLongShift(DateTime timeIn, DateTime now) => now - timeIn > LongShiftAfter;

    /// <summary>More than 24 hours since clock-in (TS-21).</summary>
    public static bool IsAutoCloseDue(DateTime timeIn, DateTime now) => now - timeIn > AutoCloseAfter;

    // ------------------------------------------------------------ clock in / out

    /// <summary>A new Open log. LogDate is the Philippine date of the clock-in. Times come from the server clock.</summary>
    public static TimeLog NewOpenLog(int placementId, DateTime utcNow) => new()
    {
        PlacementId = placementId,
        LogDate = PhilippineTime.LocalDate(utcNow),
        TimeIn = utcNow,
        BreakMinutes = DefaultBreakMinutes,
        Status = LogStatus.Open,
        TasksDone = string.Empty
    };

    /// <summary>
    /// The first reason a clock-in is not allowed, or null if it is allowed. Order matters:
    /// placement (E-009), then an already open clock-in (E-014), then a log for this date (E-005).
    /// </summary>
    public static string? ValidateClockIn(
        DateTime localDate,
        bool hasActivePlacement,
        DateTime placementStart,
        DateTime placementEnd,
        bool hasOpenLog,
        bool hasLogForDate)
    {
        if (!hasActivePlacement ||
            localDate.Date < placementStart.Date ||
            localDate.Date > placementEnd.Date)
            return ErrorMessages.ClockInOutsidePlacement;

        if (hasOpenLog) return ErrorMessages.AlreadyClockedIn;
        if (hasLogForDate) return ErrorMessages.DuplicateLogDate;
        return null;
    }

    /// <summary>
    /// Clock-out: the server sets TimeOut, deducts the fixed break, computes the hours and saves the log as Pending.
    /// A session that ran past 12 hours is flagged "LongShift". Call the page-load checks first so a clock-in older
    /// than 24 hours is auto-closed instead.
    /// </summary>
    public static void ClockOut(TimeLog log, DateTime utcNow, string tasksDone)
    {
        log.TimeOut = utcNow;
        log.Hours = ComputeHours(log.TimeIn, utcNow, log.BreakMinutes);
        log.TasksDone = tasksDone;
        log.Status = LogStatus.Pending;

        if (IsLongShift(log.TimeIn, utcNow) && !log.IsFlagged)
        {
            log.IsFlagged = true;
            log.FlagReason = FlagReasons.LongShift;
        }
    }

    /// <summary>
    /// The page-load check (the free hosting has no scheduler): for one Open log,
    /// auto-close it at TimeIn + 24 hours when it is overdue, otherwise flag a long shift.
    /// Returns true if the log changed.
    /// </summary>
    public static bool ApplyPageLoadChecks(TimeLog log, DateTime utcNow)
    {
        if (log.Status != LogStatus.Open) return false;

        if (IsAutoCloseDue(log.TimeIn, utcNow))
        {
            log.TimeOut = log.TimeIn + AutoCloseAfter;
            log.Hours = ComputeHours(log.TimeIn, log.TimeOut.Value, log.BreakMinutes);
            log.Status = LogStatus.Pending;
            log.IsFlagged = true;
            log.FlagReason = FlagReasons.AutoClosed;
            return true;
        }

        if (IsLongShift(log.TimeIn, utcNow) && !log.IsFlagged)
        {
            log.IsFlagged = true;
            log.FlagReason = FlagReasons.LongShift;
            return true;
        }

        return false;
    }

    // ------------------------------------------------------------ weekly review

    /// <summary>The Monday of the week that contains this date (weeks run Monday to Sunday).</summary>
    public static DateTime WeekStart(DateTime date)
    {
        var d = date.Date;
        var daysSinceMonday = ((int)d.DayOfWeek + 6) % 7;
        return d.AddDays(-daysSinceMonday);
    }

    /// <summary>
    /// "Approve week" (TS-24): the Pending, unflagged logs whose LogDate is in the week.
    /// Flagged logs are left out: they need an individual decision.
    /// </summary>
    public static List<TimeLog> GetApprovableInWeek(IEnumerable<TimeLog> logs, DateTime weekStart)
    {
        var start = weekStart.Date;
        var end = start.AddDays(6);
        return logs
            .Where(l => l.Status == LogStatus.Pending && !l.IsFlagged &&
                        l.LogDate.Date >= start && l.LogDate.Date <= end)
            .ToList();
    }

    /// <summary>
    /// Checks a supervisor's adjustment (TS-23): a remark is required (E-007), and the adjusted
    /// time out must be later than the time in. Times are UTC.
    /// </summary>
    public static List<TimeLogError> ValidateAdjustment(DateTime newTimeIn, DateTime newTimeOut, string? remarks)
    {
        var errors = new List<TimeLogError>();

        if (string.IsNullOrWhiteSpace(remarks))
            errors.Add(new TimeLogError("Remarks", ErrorMessages.RemarksRequiredOnReject));

        if (newTimeOut <= newTimeIn)
            errors.Add(new TimeLogError("TimeOut", TimesOrderMessage));
        else if (newTimeOut - newTimeIn > AutoCloseAfter)
            errors.Add(new TimeLogError("TimeOut", TooLongMessage));

        return errors;
    }

    /// <summary>
    /// Applies an adjustment (TS-22): the original times are kept the first time and never overwritten,
    /// the hours are recomputed and the log is marked Adjusted. LogDate does not change.
    /// </summary>
    public static void ApplyAdjustment(TimeLog log, DateTime newTimeIn, DateTime newTimeOut)
    {
        log.OriginalTimeIn ??= log.TimeIn;
        log.OriginalTimeOut ??= log.TimeOut;

        log.TimeIn = newTimeIn;
        log.TimeOut = newTimeOut;
        log.Hours = ComputeHours(newTimeIn, newTimeOut, log.BreakMinutes);
        log.IsAdjusted = true;
    }
}