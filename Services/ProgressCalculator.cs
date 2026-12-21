using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Services;

// Pure calculation code (MS-007). It does not touch the database,
// so it is easy to test. "static" means you call it directly:
//   ProgressCalculator.GetPercentComplete(300, 120);
public static class ProgressCalculator
{
    // A student is "behind schedule" when approved hours are below
    // 80% of the hours they should have by now.
    private const decimal BehindScheduleFactor = 0.8m;

    // Only Approved logs count toward progress (MS-007). Open, Pending and Rejected logs are ignored.
    // Hours is null while a log is Open, so a missing value counts as 0.
    public static decimal SumApprovedHours(IEnumerable<TimeLog> logs)
    {
        return logs.Where(l => l.Status == LogStatus.Approved).Sum(l => l.Hours ?? 0m);
    }

    // remaining = required - approved (never below 0)
    public static decimal GetRemainingHours(decimal requiredHours, decimal approvedHours)
    {
        decimal remaining = requiredHours - approvedHours;

        if (remaining < 0)
        {
            remaining = 0;
        }

        return remaining;
    }

    // percent = approved / required * 100, capped at 100, rounded to 1 decimal
    public static decimal GetPercentComplete(decimal requiredHours, decimal approvedHours)
    {
        if (requiredHours <= 0)
        {
            return 0;
        }

        decimal percent = approvedHours / requiredHours * 100;

        if (percent > 100)
        {
            percent = 100;
        }

        if (percent < 0)
        {
            percent = 0;
        }

        return Math.Round(percent, 1);
    }

    // expected hours = required * (days elapsed / total days)
    // The ratio is kept between 0 and 1:
    //   before the start date -> 0, after the end date -> 1.
    public static decimal GetExpectedHours(decimal requiredHours, DateTime startDate, DateTime endDate, DateTime today)
    {
        decimal totalDays = (endDate.Date - startDate.Date).Days;

        if (totalDays <= 0)
        {
            return 0;
        }

        decimal elapsedDays = (today.Date - startDate.Date).Days;
        decimal ratio = elapsedDays / totalDays;

        if (ratio < 0)
        {
            ratio = 0;
        }

        if (ratio > 1)
        {
            ratio = 1;
        }

        return requiredHours * ratio;
    }

    // true when approved hours are below 80% of the expected hours.
    // Never flagged before the start date.
    public static bool IsBehindSchedule(decimal requiredHours, decimal approvedHours,
                                        DateTime startDate, DateTime endDate, DateTime today)
    {
        if (today.Date < startDate.Date)
        {
            return false;
        }

        decimal expected = GetExpectedHours(requiredHours, startDate, endDate, today);
        decimal minimumAcceptable = expected * BehindScheduleFactor;

        return approvedHours < minimumAcceptable;
    }
}
