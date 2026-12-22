// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using MALP.App.Meter;
using Sgc.Core;

namespace MALP.App.Tests.Meter;

/// <summary>When the widget's edge flashes, and the levels offered for it.</summary>
public sealed class SpeedAlertTests
{
    private const double Level = 1_000_000;

    [Fact]
    public void ItFlashesOnceTheRateHasStayedUpForTenSeconds() =>
        Assert.Equal([10.0], Flashes(30, _ => Level));

    [Fact]
    public void ARateThatStaysUpFlashesOnceAMinute() =>
        Assert.Equal([10.0, 70.0, 130.0], Flashes(150, _ => Level * 2));

    [Fact]
    public void ADipStartsTheTenSecondsAgain() =>
        Assert.Equal([19.5], Flashes(25, t => t == 9.5 ? Level - 1 : Level));

    [Fact]
    public void AFlashSoonAfterTheLastWaitsOutTheMinute() =>
        Assert.Equal([10.0, 70.0], Flashes(80, t => t is > 15 and < 20 ? 0 : Level));

    [Fact]
    public void UploadCountsAsDownloadDoes()
    {
        SpeedAlert alert = new();
        bool flashed = false;
        for (double t = 0; t <= 10; t += 0.5) { flashed = alert.Sample(0, Level, Level, seen: true, TimeSpan.FromSeconds(t)); }
        Assert.True(flashed);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    public void WithNoLevelItNeverFlashes(double level) =>
        Assert.Empty(Flashes(120, _ => double.MaxValue, level));

    [Fact]
    public void ARateThatIsNotANumberIsNotAboveTheLevel() =>
        Assert.Empty(Flashes(30, _ => double.NaN));

    [Fact]
    public void AWidgetThatIsHiddenDoesNotFlashAndStartsAfreshWhenItIsBack() =>
        Assert.Equal([30.0], Flashes(35, _ => Level, seen: t => t > 20));

    [Fact]
    public void TimeAsleepDoesNotCount()
    {
        SpeedAlert alert = new();
        Assert.False(alert.Sample(Level, 0, Level, seen: true, TimeSpan.Zero));
        Assert.False(alert.Sample(Level, 0, Level, seen: true, TimeSpan.FromHours(8)));
    }

    [Theory]
    [InlineData("MB/s", "1 MB/s|5 MB/s|10 MB/s|50 MB/s", 1e6, 5e7)]
    [InlineData(RateUnits.AutoBytes, "1 MB/s|5 MB/s|10 MB/s|50 MB/s", 1e6, 5e7)]
    [InlineData("KB/s", "100 KB/s|500 KB/s|1,000 KB/s|5,000 KB/s", 1e5, 5e6)]
    [InlineData("Mbps", "10 Mbps|50 Mbps|100 Mbps|500 Mbps", 1.25e6, 6.25e7)]
    [InlineData(RateUnits.AutoBits, "10 Mbps|50 Mbps|100 Mbps|500 Mbps", 1.25e6, 6.25e7)]
    public void TheLevelsOfferedAreInTheUnitShown(string unit, string labels, double first, double last)
    {
        IReadOnlyList<AlertChoice> choices = SpeedAlert.Choices(unit);
        string written = 1000.ToString("N0", System.Globalization.CultureInfo.CurrentCulture);
        Assert.Equal(labels.Replace("1,000", written, StringComparison.Ordinal).Replace("5,000", "5" + written[1..], StringComparison.Ordinal).Split('|'), choices.Select(c => c.Label));
        Assert.Equal(first, choices[0].BytesPerSecond, 3);
        Assert.Equal(last, choices[^1].BytesPerSecond, 3);
    }

    /// <summary>The seconds at which it flashed, sampled every half second.</summary>
    private static List<double> Flashes(double seconds, Func<double, double> rate, double level = Level, Func<double, bool>? seen = null)
    {
        SpeedAlert alert = new();
        List<double> flashes = [];
        for (double t = 0; t <= seconds; t += 0.5)
        {
            if (alert.Sample(rate(t), 0, level, seen?.Invoke(t) ?? true, TimeSpan.FromSeconds(t))) { flashes.Add(t); }
        }
        return flashes;
    }
}
