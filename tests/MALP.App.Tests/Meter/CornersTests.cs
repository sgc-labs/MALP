// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using System.Windows.Interop;
using MALP.App.Meter;
using Sgc.Shell;

namespace MALP.App.Tests.Meter;

/// <summary>Moving the meter to a corner of its screen. Where a window goes is the shared library's, with its tests.</summary>
public class CornersTests
{
    [Fact]
    [Trait("Tier", "Window")]
    public void TheMeterGoesToTheCornerOfItsScreenInPhysicalPixels() => Sta.Run(() =>
    {
        MeterWindow window = new(static () => false) { WindowStartupLocation = WindowStartupLocation.Manual, Left = 100, Top = 100 };
        window.ShowQuietly();   // as MALP shows it: a corner chosen before that is kept until then
        window.MoveTo(ScreenSpot.BottomRight);

        ScreenArea work = WindowsScreens.WorkArea(new WindowInteropHelper(window).Handle)!.Value;
        Point end = window.PointToScreen(new Point(window.ActualWidth, window.ActualHeight));
        Assert.Equal(work.Right, end.X, 1.5);
        Assert.Equal(work.Bottom, end.Y, 1.5);
        window.Close();
    });
}
