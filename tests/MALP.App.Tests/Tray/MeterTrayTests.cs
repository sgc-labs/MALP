// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows.Controls;
using MALP.App.Tray;
using Sgc.Core;
using Sgc.Shell;

namespace MALP.App.Tests.Tray;

public sealed class MeterTrayTests : IDisposable
{
    private static readonly RateShow s_down = new("8.00", "Mbps", ""), s_up = new("2.00", "Mbps", "");

    private readonly FakeIcon _icon = new();
    private TrayLook _look = new(false, false, default, default, 16);

    public void Dispose() => _icon.Dispose();

    [Fact]
    public void ItIsThereBeforeTheFirstReading()
    {
        using MeterTray tray = Tray();
        Assert.True(_icon.There);
        Assert.Equal("MALP - Checking", _icon.Tip);
    }

    [Fact]
    public void ThePictureIsDrawnAgainOnlyWhenItWouldChange()
    {
        using MeterTray tray = Tray();
        tray.Show(true, s_down, s_up);
        int drawn = _icon.Pictures;

        tray.Show(true, s_up, s_down);
        tray.RefreshLook();
        Assert.Equal(drawn, _icon.Pictures);

        tray.Show(false, s_down, s_up);
        Assert.Equal(drawn + 1, _icon.Pictures);

        _look = _look with { LightTaskbar = true };
        tray.RefreshLook();
        Assert.Equal(drawn + 2, _icon.Pictures);
    }

    [Fact]
    public void ALookThatCannotBeReadLeavesTheOneItHas()
    {
        bool fails = false;
        using MeterTray tray = new(_icon, static () => { }, static () => { }, static () => new ContextMenu(), () => fails ? throw new UnauthorizedAccessException() : _look);
        int drawn = _icon.Pictures;
        fails = true;
        tray.RefreshLook();
        Assert.Equal(drawn, _icon.Pictures);
    }

    [Fact]
    public void ItEndsWithItsIcon()
    {
        Tray().Dispose();
        Assert.False(_icon.There);
    }

    private MeterTray Tray() => new(_icon, static () => { }, static () => { }, static () => new ContextMenu(), () => _look);
}
