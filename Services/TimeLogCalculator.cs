using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Services;

public sealed record TimeLogError(string Field, string Message);
public static class TimeLogCalculator
{
        public const int DefaultBreakMinutes = AppLimits.DefaultBreakMinutes;
    public static readonly TimeSpan LongShiftAfter = TimeSpan.FromHours(12);
    public static readonly TimeSpan AutoCloseAfter = TimeSpan.FromHours(24);

    public const string LongShiftWarning = "Long shift: hours may not be accurate.";
    public const string TimesOrderMessage = "Time out must be later than time in.";
    public const string TooLongMessage = "The adjusted times cannot be more than 24 hours apart.";

    // ------------------------------------------------------------ hours

    public static decimal ComputeHours(DateTime timeIn, DateTime timeOut, int breakMinutes)
    {
        var minutes = (decimal)(timeOut - timeIn).Ticks / TimeSpan.TicksPerMinute - breakMinutes;
        if (minutes <= 0) return 0m;
        return Math.Round(minutes / 60m, 2, MidpointRounding.AwayFromZero);
    }

    // ------------------------------------------------------------ 12 / 24 hour rules
    public static bool IsLongShift(DateTime timeIn, DateTime now) => now - timeIn > LongShiftAfter;
    public static bool IsAutoCloseDue(DateTime timeIn, DateTime now) => now - timeIn > AutoCloseAfter;

    // ------------------------------------------------------------ clock in / out
    public static TimeLog NewOpenLog(int placementId, DateTime utcNow) => new()
    {
        PlacementId = placementId,
        LogDate = PhilippineTime.LocalDate(utcNow),
        TimeIn = utcNow,
        BreakMinutes = DefaultBreakMinutes,
        Status = LogStatus.Open,
        TasksDone = string.Empty
    };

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
    public static DateTime WeekStart(DateTime date)
    {
        var d = date.Date;
        var daysSinceMonday = ((int)d.DayOfWeek + 6) % 7;
        return d.AddDays(-daysSinceMonday);
    }

    public static List<TimeLog> GetApprovableInWeek(IEnumerable<TimeLog> logs, DateTime weekStart)
    {
        var start = weekStart.Date;
        var end = start.AddDays(6);
        return logs
            .Where(l => l.Status == LogStatus.Pending && !l.IsFlagged &&
                        l.LogDate.Date >= start && l.LogDate.Date <= end)
            .ToList();
    }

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