using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace ClaudeUsage.Services;

/// <summary>
/// Projects where a usage window will end up if usage carries on at its current rate,
/// so the bar colors and notifications can warn early in a window rather than only once
/// the raw percentage is already high. For example 25% used half way through a 5h session
/// projects to 50% (fine), while 50% used at the same point projects to 100% (on course to
/// run out).
/// </summary>
internal static class UsagePace
{
    public static readonly TimeSpan SessionLength = TimeSpan.FromHours(5);
    public static readonly TimeSpan WeeklyLength = TimeSpan.FromDays(7);

    /// <summary>Projected usage at or below this is pure green.</summary>
    public const double GreenAt = 50;

    /// <summary>Projected usage at this point is orange, and crossing it upwards raises a "running high" notification.</summary>
    public const double WarnAt = 80;

    /// <summary>Projected usage at or above this is pure red, and crossing it upwards raises an "on pace to hit the limit" notification.</summary>
    public const double CriticalAt = 100;

    /// <summary>
    /// The smallest share of the window treated as elapsed (15 min of a 5h session, about
    /// 8h of a week). Without it, the first poll or two after a reset divide by almost
    /// nothing and project a few percent into thousands.
    /// </summary>
    public const double MinElapsedFraction = 0.05;

    /// <summary>
    /// Usage projected to the end of the window at the current average rate. Falls back
    /// to the raw utilization when there is no reset time to measure the window against.
    /// Never less than the raw utilization, since elapsed time can't exceed the window.
    /// </summary>
    public static double Project(double utilization, DateTimeOffset? resetsAt, TimeSpan windowLength, DateTimeOffset now)
    {
        var used = Math.Max(0, utilization);
        if (resetsAt is not { } reset)
        {
            return used;
        }

        var elapsedFraction = 1 - (reset - now) / windowLength;
        return used / Math.Clamp(elapsedFraction, MinElapsedFraction, 1);
    }

    /// <summary>
    /// Blends green (at or below <see cref="GreenAt"/>) through orange (at
    /// <see cref="WarnAt"/>) to red (at or above <see cref="CriticalAt"/>).
    /// </summary>
    public static Color Blend(double projected, Color green, Color orange, Color red) => projected switch
    {
        <= GreenAt => green,
        < WarnAt => Lerp(green, orange, (projected - GreenAt) / (WarnAt - GreenAt)),
        < CriticalAt => Lerp(orange, red, (projected - WarnAt) / (CriticalAt - WarnAt)),
        _ => red
    };

    private static Color Lerp(Color from, Color to, double t)
    {
        static byte Mix(byte a, byte b, double t) => (byte)Math.Round(a + (b - a) * t);
        return Color.FromArgb(Mix(from.A, to.A, t), Mix(from.R, to.R, t), Mix(from.G, to.G, t), Mix(from.B, to.B, t));
    }
}

/// <summary>
/// Decides when a projected-usage value has crossed <see cref="UsagePace.WarnAt"/> or
/// <see cref="UsagePace.CriticalAt"/> upwards and is worth a notification. One instance
/// per usage window (session, weekly).
/// </summary>
internal sealed class PaceAlertTracker
{
    public static readonly TimeSpan Cooldown = TimeSpan.FromMinutes(15);

    private static readonly double[] Thresholds = [UsagePace.WarnAt, UsagePace.CriticalAt];

    private readonly Dictionary<double, DateTimeOffset> _lastAlertAt = new();
    private double? _lastProjected;

    /// <summary>
    /// Records the latest projection and returns the threshold to notify about, or null.
    /// Only an upward crossing counts: the first observation (nothing to compare against),
    /// staying above a threshold and dropping below it never alert. Each threshold has its
    /// own <see cref="Cooldown"/>, so crossing 80% and then 100% shortly after alerts for
    /// both, while bobbing back and forth across 80% alerts at most once per cooldown.
    /// When one poll jumps across both thresholds, only the higher one is returned (both
    /// are counted as alerted, so a single jump doesn't leave an 80% toast pending).
    /// </summary>
    public double? Update(double projected, DateTimeOffset now)
    {
        var previous = _lastProjected;
        _lastProjected = projected;
        if (previous is not { } prev)
        {
            return null;
        }

        double? alert = null;
        foreach (var threshold in Thresholds)
        {
            if (prev >= threshold || projected < threshold)
            {
                continue;
            }

            if (_lastAlertAt.TryGetValue(threshold, out var last) && now - last < Cooldown)
            {
                continue;
            }

            _lastAlertAt[threshold] = now;
            alert = threshold;
        }

        return alert;
    }
}
