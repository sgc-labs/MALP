// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Globalization;
using Sgc.Core;

namespace MALP.App.Meter;

/// <summary>A level offered in Settings: what it is called and the rate it stands for.</summary>
internal readonly record struct AlertChoice(string Label, double BytesPerSecond);

/// <summary>
/// Decides when the widget's edge flashes: the larger of download and upload has been at or above the level for <see cref="Hold"/>, and the last flash was at least <see cref="Rest"/> ago.
/// </summary>
internal sealed class SpeedAlert
{
    /// <summary>How long the rate has to stay up.</summary>
    public static readonly TimeSpan Hold = TimeSpan.FromSeconds(10);

    /// <summary>The shortest time from one flash to the next.</summary>
    public static readonly TimeSpan Rest = TimeSpan.FromSeconds(60);

    private static readonly double[] s_small = [1, 5, 10, 50];
    private static readonly double[] s_medium = [10, 50, 100, 500];
    private static readonly double[] s_large = [100, 500, 1000, 5000];

    private TimeSpan? _last;
    private TimeSpan? _flashed;
    private TimeSpan _above;

    /// <summary>Takes one sample. True when the edge should flash now.</summary>
    /// <param name="down">Download, in bytes a second.</param>
    /// <param name="up">Upload, in bytes a second.</param>
    /// <param name="level">The level, in bytes a second. 0 or less is off.</param>
    /// <param name="seen">Whether the widget is on the screen. A flash nobody could see is not spent.</param>
    /// <param name="now">The time on a clock that only goes forward.</param>
    public bool Sample(double down, double up, double level, bool seen, TimeSpan now)
    {
        TimeSpan since = _last is { } last && now > last ? now - last : TimeSpan.Zero;
        _last = now;
        // a rate that was not measured, over a sleep say, did not stay up
        if (!(level > 0) || !seen || !(Math.Max(down, up) >= level) || since > MeterSampler.LongestGap)
        {
            _above = TimeSpan.Zero;
            return false;
        }
        _above += since;
        if (_above < Hold || (_flashed is { } flashed && now - flashed < Rest)) { return false; }
        _flashed = now;
        return true;
    }

    /// <summary>The levels offered beside Off, in the unit that <paramref name="unit"/> writes a level in.</summary>
    public static IReadOnlyList<AlertChoice> Choices(string unit)
    {
        string label = RateUnits.LabelNow(unit);
        double[] amounts = label switch { "MB/s" => s_small, "KB/s" => s_large, _ => s_medium };
        return [.. amounts.Select(a => new AlertChoice(a.ToString("N0", CultureInfo.CurrentCulture) + " " + label, ToBytes(a, unit)))];
    }

    /// <summary>An amount in the unit that <paramref name="unit"/> writes a level in, as bytes a second.</summary>
    public static double ToBytes(double amount, string unit) => amount / Formats.ConvertRate(1, unit);
}
