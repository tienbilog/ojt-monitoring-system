using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;
using Xunit;

namespace OjtMonitoringSystem.Tests;

public class TimeLogCalculatorTests
{
    private static readonly DateTime Start = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void NineHoursLessBreak_IsEight() =>
        Assert.Equal(8m, TimeLogCalculator.ComputeHours(Start, Start.AddHours(9), 60));

    [Fact]
    public void ShiftOver12Hours_IsFlagged()
    {
        var log = TimeLogCalculator.NewOpenLog(1, Start);
        TimeLogCalculator.ClockOut(log, Start.AddHours(13), "Work");
        Assert.Equal(FlagReasons.LongShift, log.FlagReason);
    }

    [Fact]
    public void OpenOver24Hours_IsAutoClosed()
    {
        var log = TimeLogCalculator.NewOpenLog(1, Start);
        Assert.True(TimeLogCalculator.ApplyPageLoadChecks(log, Start.AddHours(25)));
        Assert.Equal(LogStatus.Pending, log.Status);
        Assert.Equal(Start.AddHours(24), log.TimeOut);
    }
}