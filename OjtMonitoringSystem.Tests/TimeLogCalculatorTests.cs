using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Services;
using Xunit;

namespace OjtMonitoringSystem.Tests;

public class TimeLogCalculatorTests
{
    private static readonly DateTime Today = new(2026, 12, 21);
    private static readonly DateTime Start = new(2026, 12, 1);
    private static readonly DateTime End = new(2027, 2, 28);

    private static TimeSpan T(int hour, int minute) => new(hour, minute, 0);

    // ---------- ComputeHours ----------

    [Fact]
    public void TS05_EightToFiveWithSixtyMinuteBreak_IsEightHours()
    {
        var hours = TimeLogCalculator.ComputeHours(T(8, 0), T(17, 0), 60);

        Assert.Equal(8.00m, hours);
    }

    // The last number is the expected hours in hundredths (800 = 8.00 hours).
    [Theory]
    [InlineData(8, 0, 12, 0, 0, 400)]     // no break
    [InlineData(9, 0, 18, 30, 45, 875)]   // 9.5 - 0.75
    [InlineData(8, 0, 17, 0, 30, 850)]    // 9 - 0.5
    [InlineData(8, 15, 12, 20, 0, 408)]   // 4h05m = 4.0833 -> 4.08
    [InlineData(8, 0, 8, 20, 0, 33)]      // 0.3333 -> 0.33
    [InlineData(8, 0, 8, 40, 0, 67)]      // 0.6667 -> 0.67
    [InlineData(8, 0, 8, 50, 0, 83)]      // 0.8333 -> 0.83
    [InlineData(8, 0, 8, 1, 0, 2)]        // 0.0167 -> 0.02
    [InlineData(0, 0, 12, 0, 0, 1200)]    // 12 hours
    [InlineData(8, 0, 8, 0, 0, 0)]        // same time in and out
    public void ComputeHours_RoundsToTwoDecimals(int inH, int inM, int outH, int outM, int breakMin, int expectedHundredths)
    {
        var hours = TimeLogCalculator.ComputeHours(T(inH, inM), T(outH, outM), breakMin);

        Assert.Equal(expectedHundredths / 100m, hours);
    }

    [Fact]
    public void ComputeHours_BreakLongerThanShift_IsNegative_NotAnException()
    {
        var hours = TimeLogCalculator.ComputeHours(T(8, 0), T(9, 0), 90);

        Assert.Equal(-0.50m, hours);
    }

    // ---------- Validate ----------

    [Fact]
    public void TS05_ValidLog_HasNoErrors()
    {
        var errors = TimeLogCalculator.Validate(new DateTime(2026, 12, 15), T(8, 0), T(17, 0), 60, Today, Start, End);

        Assert.Empty(errors);
    }

    [Fact]
    public void TS06_FutureDate_IsRejected_E006()
    {
        var tomorrow = Today.AddDays(1);

        var errors = TimeLogCalculator.Validate(tomorrow, T(8, 0), T(17, 0), 60, Today, Start, End);

        var error = Assert.Single(errors);
        Assert.Equal("LogDate", error.Field);
        Assert.Equal(ErrorMessages.FutureLogDate, error.Message);
    }

    [Fact]
    public void Today_IsAllowed()
    {
        var errors = TimeLogCalculator.Validate(Today, T(8, 0), T(17, 0), 60, Today, Start, End);

        Assert.Empty(errors);
    }

    [Fact]
    public void TS18_DateBeforePlacementStart_IsRejected_E012()
    {
        var errors = TimeLogCalculator.Validate(Start.AddDays(-1), T(8, 0), T(17, 0), 60, Today, Start, End);

        var error = Assert.Single(errors);
        Assert.Equal("LogDate", error.Field);
        Assert.Equal(ErrorMessages.LogDateOutsidePlacement, error.Message);
    }

    [Fact]
    public void DateAfterPlacementEnd_IsRejected_E012()
    {
        var placementEnd = new DateTime(2026, 12, 10);

        var errors = TimeLogCalculator.Validate(placementEnd.AddDays(1), T(8, 0), T(17, 0), 60, Today, Start, placementEnd);

        Assert.Contains(errors, e => e.Message == ErrorMessages.LogDateOutsidePlacement);
    }

    [Fact]
    public void FirstAndLastDayOfPlacement_AreAllowed()
    {
        var onStart = TimeLogCalculator.Validate(Start, T(8, 0), T(17, 0), 60, Today, Start, End);
        var onEnd = TimeLogCalculator.Validate(new DateTime(2026, 12, 21), T(8, 0), T(17, 0), 60, Today, Start, new DateTime(2026, 12, 21));

        Assert.Empty(onStart);
        Assert.Empty(onEnd);
    }

    [Fact]
    public void WithoutPlacementDates_PeriodCheckIsSkipped()
    {
        var errors = TimeLogCalculator.Validate(new DateTime(2020, 1, 1), T(8, 0), T(17, 0), 60, Today);

        Assert.Empty(errors);
    }

    [Fact]
    public void TS19_TimeOutEarlierThanTimeIn_IsRejected_E005()
    {
        var errors = TimeLogCalculator.Validate(new DateTime(2026, 12, 15), T(17, 0), T(8, 0), 60, Today, Start, End);

        var error = Assert.Single(errors);   // no extra hours errors on top of it
        Assert.Equal("TimeOut", error.Field);
        Assert.Equal(ErrorMessages.TimeOutNotAfterTimeIn, error.Message);
    }

    [Fact]
    public void TimeOutEqualToTimeIn_IsRejected_E005()
    {
        var errors = TimeLogCalculator.Validate(new DateTime(2026, 12, 15), T(8, 0), T(8, 0), 0, Today, Start, End);

        var error = Assert.Single(errors);
        Assert.Equal(ErrorMessages.TimeOutNotAfterTimeIn, error.Message);
    }

    [Fact]
    public void ExactlyTwelveNetHours_IsAllowed()
    {
        // 07:00 to 20:00 = 13h, minus a 60-minute break = 12.00h
        var errors = TimeLogCalculator.Validate(new DateTime(2026, 12, 15), T(7, 0), T(20, 0), 60, Today, Start, End);

        Assert.Empty(errors);
    }

    [Fact]
    public void MoreThanTwelveNetHours_IsRejected_E011()
    {
        // 07:00 to 21:00 = 14h, minus 60 min = 13.00h
        var errors = TimeLogCalculator.Validate(new DateTime(2026, 12, 15), T(7, 0), T(21, 0), 60, Today, Start, End);

        var error = Assert.Single(errors);
        Assert.Equal(ErrorMessages.DailyHoursExceeded, error.Message);
    }

    [Fact]
    public void BreakLongerThanShift_IsRejected()
    {
        var errors = TimeLogCalculator.Validate(new DateTime(2026, 12, 15), T(8, 0), T(9, 0), 90, Today, Start, End);

        var error = Assert.Single(errors);
        Assert.Equal("BreakMinutes", error.Field);
        Assert.Equal(TimeLogCalculator.BreakTooLongMessage, error.Message);
    }

    [Fact]
    public void NegativeBreak_IsRejected()
    {
        var errors = TimeLogCalculator.Validate(new DateTime(2026, 12, 15), T(8, 0), T(17, 0), -5, Today, Start, End);

        var error = Assert.Single(errors);
        Assert.Equal("BreakMinutes", error.Field);
        Assert.Equal(TimeLogCalculator.NegativeBreakMessage, error.Message);
    }

    [Fact]
    public void SeveralProblems_AreAllReported()
    {
        // future date AND time out before time in
        var errors = TimeLogCalculator.Validate(Today.AddDays(3), T(17, 0), T(8, 0), 60, Today, Start, End);

        Assert.Contains(errors, e => e.Message == ErrorMessages.FutureLogDate);
        Assert.Contains(errors, e => e.Message == ErrorMessages.TimeOutNotAfterTimeIn);
    }
}
