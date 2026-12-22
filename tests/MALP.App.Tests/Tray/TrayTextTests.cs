// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using MALP.App.Tray;
using Sgc.Core;

namespace MALP.App.Tests.Tray;

/// <summary>The tray icon's tooltip.</summary>
public sealed class TrayTextTests
{
    /// <summary>The most Windows shows of a tray icon's tooltip (NOTIFYICONDATA.szTip holds 128 with its end).</summary>
    private const int Longest = 127;

    [Fact]
    public void AUnitBothShareIsWrittenOnce() =>
        Assert.Equal("MALP - ↓ 12.4 ↑ 1.3 Mbps", TrayText.For(true, Show("12.4", "Mbps"), Show("1.3", "Mbps")));

    [Fact]
    public void DifferentUnitsAreEachWritten() =>
        Assert.Equal("MALP - ↓ 12.4 Mbps ↑ 310 kbps", TrayText.For(true, Show("12.4", "Mbps"), Show("310", "kbps")));

    [Fact]
    public void WithNoConnectionItSaysSoInsteadOfARate() =>
        Assert.Equal("MALP - Not connected", TrayText.For(false, Show("0", "kbps"), Show("0", "kbps")));

    [Fact]
    public void BeforeTheFirstReadingItIsChecking() =>
        Assert.Equal("MALP - Checking", TrayText.For(null, Show("0", "kbps"), Show("0", "kbps")));

    [Fact]
    public void TheHighestRateFitsInEveryUnit()
    {
        const double high = 400e9 / 8;   // 400 Gbps
        foreach (string unit in MeterSettings.Units)
        {
            string text = TrayText.For(true, new RateFigure().Read(high, unit), new RateFigure().Read(high, unit));
            Assert.InRange(text.Length, 1, Longest);
        }
    }

    private static RateShow Show(string text, string unit) => new(text, unit, RateUnits.Words(unit));
}
