using OjtMonitoringSystem.Constants;

namespace OjtMonitoringSystem.Services;

/// <summary>A validation problem for one form field (Field matches the view model property name).</summary>
public sealed record TimeLogError(string Field, string Message);

/// <summary>
/// Pure time-log logic (MS-005): no database, no HTTP, so it is easy to unit test.
/// The controller adds the checks that need the database (E-007 duplicate date, finding the placement).
/// </summary>
public static class TimeLogCalculator
{
    /// <summary>FSD data model: 0 &lt; Hours &lt;= 12.</summary>
    public const decimal MaxDailyHours = 12m;

    public const string NegativeBreakMessage = "Break minutes cannot be negative.";
    public const string BreakTooLongMessage = "Break time cannot be longer than the time worked.";

    /// <summary>
    /// Hours = (timeOut - timeIn) - breakMinutes/60, rounded to 2 decimals (halves round up).
    /// Example (TS-05): 08:00 to 17:00 with a 60-minute break = 8.00.
    /// This only calculates. It does not check the result; use <see cref="Validate"/> for that,
    /// so a break longer than the shift comes back negative instead of throwing.
    /// </summary>
    public static decimal ComputeHours(TimeSpan timeIn, TimeSpan timeOut, int breakMinutes)
    {
        var workedMinutes = (decimal)(timeOut - timeIn).Ticks / TimeSpan.TicksPerMinute;
        var netHours = (workedMinutes - breakMinutes) / 60m;
        return Math.Round(netHours, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Checks the rules that need no database:
    /// E-005 (time out after time in), E-006 (no future date), E-011 (at most 12 hours),
    /// E-012 (date inside the placement period), plus a sensible break.
    /// Pass <paramref name="today"/> in (do not call DateTime.Today here) so tests are repeatable.
    /// Pass the placement dates, or null to skip the E-012 check.
    /// An empty list means the log is valid.
    /// </summary>
    public static List<TimeLogError> Validate(
        DateTime logDate,
        TimeSpan timeIn,
        TimeSpan timeOut,
        int breakMinutes,
        DateTime today,
        DateTime? placementStart = null,
        DateTime? placementEnd = null)
    {
        var errors = new List<TimeLogError>();

        // E-006
        if (logDate.Date > today.Date)
            errors.Add(new TimeLogError("LogDate", ErrorMessages.FutureLogDate));

        // E-012
        if (placementStart.HasValue && placementEnd.HasValue &&
            (logDate.Date < placementStart.Value.Date || logDate.Date > placementEnd.Value.Date))
            errors.Add(new TimeLogError("LogDate", ErrorMessages.LogDateOutsidePlacement));

        // E-005 (hours cannot be judged until the times make sense)
        if (timeOut <= timeIn)
        {
            errors.Add(new TimeLogError("TimeOut", ErrorMessages.TimeOutNotAfterTimeIn));
            return errors;
        }

        if (breakMinutes < 0)
        {
            errors.Add(new TimeLogError("BreakMinutes", NegativeBreakMessage));
            return errors;
        }

        var hours = ComputeHours(timeIn, timeOut, breakMinutes);

        if (hours <= 0)
            errors.Add(new TimeLogError("BreakMinutes", BreakTooLongMessage));
        else if (hours > MaxDailyHours)
            errors.Add(new TimeLogError("TimeOut", ErrorMessages.DailyHoursExceeded)); // E-011

        return errors;
    }
}
