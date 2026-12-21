using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;
using OjtMonitoringSystem.Services;
using Xunit;

namespace OjtMonitoringSystem.Tests;

// Each [Fact] is one small test. Assert.Equal(expected, actual)
// fails the test when the two values are different.
public class ProgressCalculatorTests
{
    // ---------- Remaining hours ----------

    [Fact]
    public void Remaining_IsRequiredMinusApproved()
    {
        decimal remaining = ProgressCalculator.GetRemainingHours(300, 120);
        Assert.Equal(180m, remaining);
    }

    [Fact]
    public void Remaining_NeverGoesBelowZero()
    {
        decimal remaining = ProgressCalculator.GetRemainingHours(300, 320);
        Assert.Equal(0m, remaining);
    }

    // ---------- Percent ----------

    [Fact]
    public void Percent_IsApprovedDividedByRequired()
    {
        decimal percent = ProgressCalculator.GetPercentComplete(300, 120);
        Assert.Equal(40m, percent);
    }

    [Fact]
    public void Percent_IsCappedAt100()
    {
        decimal percent = ProgressCalculator.GetPercentComplete(300, 350);
        Assert.Equal(100m, percent);
    }

    [Fact]
    public void Percent_IsZeroWhenRequiredHoursIsZero()
    {
        decimal percent = ProgressCalculator.GetPercentComplete(0, 50);
        Assert.Equal(0m, percent);
    }

    // ---------- Expected hours ----------
    // Placement: Jan 1 to Jan 11 = 10 days, 300 required hours

    [Fact]
    public void Expected_IsHalfWayThroughThePlacement()
    {
        DateTime start = new DateTime(2026, 1, 1);
        DateTime end = new DateTime(2026, 1, 11);
        DateTime today = new DateTime(2026, 1, 6);   // 5 of 10 days

        decimal expected = ProgressCalculator.GetExpectedHours(300, start, end, today);

        Assert.Equal(150m, expected);
    }

    [Fact]
    public void Expected_IsZeroBeforeTheStartDate()
    {
        DateTime start = new DateTime(2026, 1, 10);
        DateTime end = new DateTime(2026, 1, 20);
        DateTime today = new DateTime(2026, 1, 5);

        decimal expected = ProgressCalculator.GetExpectedHours(300, start, end, today);

        Assert.Equal(0m, expected);
    }

    [Fact]
    public void Expected_IsAllRequiredHoursAfterTheEndDate()
    {
        DateTime start = new DateTime(2026, 1, 1);
        DateTime end = new DateTime(2026, 1, 11);
        DateTime today = new DateTime(2026, 3, 1);

        decimal expected = ProgressCalculator.GetExpectedHours(300, start, end, today);

        Assert.Equal(300m, expected);
    }

    // ---------- Behind schedule ----------
    // Half way through: expected = 150, 80% of that = 120

    [Fact]
    public void Behind_WhenApprovedIsBelow80PercentOfExpected()
    {
        DateTime start = new DateTime(2026, 1, 1);
        DateTime end = new DateTime(2026, 1, 11);
        DateTime today = new DateTime(2026, 1, 6);

        bool behind = ProgressCalculator.IsBehindSchedule(300, 119, start, end, today);

        Assert.True(behind);
    }

    [Fact]
    public void NotBehind_WhenApprovedIsExactly80PercentOfExpected()
    {
        DateTime start = new DateTime(2026, 1, 1);
        DateTime end = new DateTime(2026, 1, 11);
        DateTime today = new DateTime(2026, 1, 6);

        bool behind = ProgressCalculator.IsBehindSchedule(300, 120, start, end, today);

        Assert.False(behind);
    }

    [Fact]
    public void NotBehind_WhenOnTrack()
    {
        DateTime start = new DateTime(2026, 1, 1);
        DateTime end = new DateTime(2026, 1, 11);
        DateTime today = new DateTime(2026, 1, 6);

        bool behind = ProgressCalculator.IsBehindSchedule(300, 150, start, end, today);

        Assert.False(behind);
    }

    [Fact]
    public void NotBehind_BeforeThePlacementStarts()
    {
        DateTime start = new DateTime(2026, 1, 10);
        DateTime end = new DateTime(2026, 1, 20);
        DateTime today = new DateTime(2026, 1, 5);

        bool behind = ProgressCalculator.IsBehindSchedule(300, 0, start, end, today);

        Assert.False(behind);
    }

    [Fact]
    public void Behind_AfterTheEndDateIfBelow80PercentOfRequired()
    {
        DateTime start = new DateTime(2026, 1, 1);
        DateTime end = new DateTime(2026, 1, 11);
        DateTime today = new DateTime(2026, 3, 1);

        // 80% of 300 = 240
        Assert.True(ProgressCalculator.IsBehindSchedule(300, 239, start, end, today));
        Assert.False(ProgressCalculator.IsBehindSchedule(300, 240, start, end, today));
    }

    // ---------- Approved hours (MS-007, TS-17) ----------

    [Fact]
    public void SumApproved_CountsOnlyApprovedLogs()
    {
        var logs = new List<TimeLog>
        {
            new() { Status = LogStatus.Approved, Hours = 8m },
            new() { Status = LogStatus.Pending, Hours = 8m },
            new() { Status = LogStatus.Rejected, Hours = 8m }
        };

        Assert.Equal(8m, ProgressCalculator.SumApprovedHours(logs));
    }

    [Fact]
    public void SumApproved_TreatsAMissingHoursValueAsZero()
    {
        var logs = new List<TimeLog>
        {
            new() { Status = LogStatus.Approved, Hours = null },
            new() { Status = LogStatus.Approved, Hours = 7.5m }
        };

        Assert.Equal(7.5m, ProgressCalculator.SumApprovedHours(logs));
    }

}
