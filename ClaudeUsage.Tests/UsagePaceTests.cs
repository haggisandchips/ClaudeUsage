using Avalonia.Media;
using ClaudeUsage.Services;

namespace ClaudeUsage.Tests;

public class UsagePaceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(25, 50)]
    [InlineData(50, 100)]
    public void Project_HalfWayThroughSession_DoublesUsage(double used, double expected)
    {
        var resetsAt = Now + TimeSpan.FromHours(2.5);

        Assert.Equal(expected, UsagePace.Project(used, resetsAt, UsagePace.SessionLength, Now), 6);
    }

    [Fact]
    public void Project_WeeklyWindow_UsesSevenDayLength()
    {
        var resetsAt = Now + TimeSpan.FromDays(5.25); // a quarter of the week elapsed

        Assert.Equal(80, UsagePace.Project(20, resetsAt, UsagePace.WeeklyLength, Now), 6);
    }

    [Fact]
    public void Project_JustAfterReset_FloorsElapsedTime()
    {
        var resetsAt = Now + UsagePace.SessionLength - TimeSpan.FromMinutes(1);

        Assert.Equal(2 / UsagePace.MinElapsedFraction, UsagePace.Project(2, resetsAt, UsagePace.SessionLength, Now), 6);
    }

    [Fact]
    public void Project_ResetTimeBeyondWindow_FloorsElapsedTime()
    {
        var resetsAt = Now + UsagePace.SessionLength + TimeSpan.FromMinutes(10);

        Assert.Equal(1 / UsagePace.MinElapsedFraction, UsagePace.Project(1, resetsAt, UsagePace.SessionLength, Now), 6);
    }

    [Fact]
    public void Project_ResetTimePassed_IsRawUsage()
    {
        Assert.Equal(70, UsagePace.Project(70, Now - TimeSpan.FromMinutes(1), UsagePace.SessionLength, Now), 6);
    }

    [Fact]
    public void Project_NoResetTime_IsRawUsage()
    {
        Assert.Equal(42, UsagePace.Project(42, null, UsagePace.SessionLength, Now));
    }

    private static readonly Color Green = Color.FromRgb(0, 200, 0);
    private static readonly Color Orange = Color.FromRgb(255, 150, 0);
    private static readonly Color Red = Color.FromRgb(200, 0, 0);

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    public void Blend_AtOrBelow50_IsGreen(double projected) =>
        Assert.Equal(Green, UsagePace.Blend(projected, Green, Orange, Red));

    [Fact]
    public void Blend_At80_IsOrange() => Assert.Equal(Orange, UsagePace.Blend(80, Green, Orange, Red));

    [Theory]
    [InlineData(100)]
    [InlineData(400)]
    public void Blend_AtOrAbove100_IsRed(double projected) =>
        Assert.Equal(Red, UsagePace.Blend(projected, Green, Orange, Red));

    [Fact]
    public void Blend_Midway_Interpolates()
    {
        Assert.Equal(Color.FromRgb(128, 175, 0), UsagePace.Blend(65, Green, Orange, Red));
        Assert.Equal(Color.FromRgb(228, 75, 0), UsagePace.Blend(90, Green, Orange, Red));
    }
}

public class PaceAlertTrackerTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 7, 12, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset At(double minutes) => T0 + TimeSpan.FromMinutes(minutes);

    [Fact]
    public void FirstObservation_NeverAlerts()
    {
        Assert.Null(new PaceAlertTracker().Update(150, T0));
    }

    [Fact]
    public void UpwardCrossings_AlertForEachThreshold_EvenWithinCooldown()
    {
        var tracker = new PaceAlertTracker();
        tracker.Update(60, At(0));

        Assert.Equal(80, tracker.Update(85, At(1)));
        Assert.Null(tracker.Update(90, At(2)));
        Assert.Equal(100, tracker.Update(105, At(3)));
    }

    [Fact]
    public void DroppingBelow_DoesNotAlert()
    {
        var tracker = new PaceAlertTracker();
        tracker.Update(110, At(0));

        Assert.Null(tracker.Update(90, At(1)));
        Assert.Null(tracker.Update(50, At(2)));
    }

    [Fact]
    public void RecrossingWithinCooldown_IsSuppressed_ThenAlertsAfterIt()
    {
        var tracker = new PaceAlertTracker();
        tracker.Update(70, At(0));

        Assert.Equal(80, tracker.Update(81, At(1)));
        tracker.Update(75, At(5));
        Assert.Null(tracker.Update(82, At(10)));
        tracker.Update(75, At(12));
        Assert.Equal(80, tracker.Update(82, At(16)));
    }

    [Fact]
    public void JumpAcrossBoth_AlertsHigherOnly_AndStartsBothCooldowns()
    {
        var tracker = new PaceAlertTracker();
        tracker.Update(50, At(0));

        Assert.Equal(100, tracker.Update(120, At(1)));
        tracker.Update(60, At(2));
        Assert.Null(tracker.Update(85, At(3)));
    }
}
