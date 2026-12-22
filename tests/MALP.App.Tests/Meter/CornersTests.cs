// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using System.Windows.Interop;
using MALP.App.Meter;
using Sgc.Shell;

namespace MALP.App.Tests.Meter;

/// <summary>Moving the meter to a corner of its screen.</summary>
public class CornersTests
{
    private static readonly ScreenArea Work = new(-1920, 40, 0, 1080);

    [Theory]
    [InlineData((int)Corner.TopLeft, -1908, 52)]
    [InlineData((int)Corner.TopRight, -412, 52)]
    [InlineData((int)Corner.BottomLeft, -1908, 928)]
    [InlineData((int)Corner.BottomRight, -412, 928)]
    public void EachCornerKeepsTheGapToTheEdges(int corner, int left, int top) =>
        Assert.Equal((left, top), Corners.Place(Work, 400, 140, 12, (Corner)corner));

    [Fact]
    public void AWindowLargerThanTheScreenStartsAtItsTopLeft() =>
        Assert.Equal((-1920, 40), Corners.Place(Work, 4000, 2000, 12, Corner.BottomRight));

    [Fact]
    [Trait("Tier", "Window")]
    public void TheMeterGoesToTheCornerOfItsScreenInPhysicalPixels() => Sta.Run(() =>
    {
        MeterWindow window = new(static () => false) { WindowStartupLocation = WindowStartupLocation.Manual, Left = 100, Top = 100 };
        window.ShowQuietly();   // as MALP shows it: a corner chosen before that is kept until then
        window.MoveTo(Corner.BottomRight);

        double scale = System.Windows.Media.VisualTreeHelper.GetDpi(window).DpiScaleX;
        ScreenArea work = WindowsScreens.WorkArea(new WindowInteropHelper(window).Handle)!.Value;
        Point end = window.PointToScreen(new Point(window.ActualWidth, window.ActualHeight));
        Assert.Equal(work.Right - (12 * scale), end.X, 1.5);
        Assert.Equal(work.Bottom - (12 * scale), end.Y, 1.5);
        window.Close();
    });

    [Theory]
    [InlineData(100, 100, 100, 100)]
    [InlineData(1800, 1000, 1520, 900)]   // grew past the right and the bottom
    [InlineData(-50, 30, 0, 40)]
    public void AMeterPastTheUsableAreaComesBackInside(int left, int top, int atLeft, int atTop) =>
        Assert.Equal((atLeft, atTop), Corners.Inside(new ScreenArea(0, 40, 1920, 1040), new ScreenArea(left, top, left + 400, top + 140)));

    [Fact]
    public void AMeterTooBigForTheScreenKeepsItsTopLeftInView() =>
        Assert.Equal((0, 40), Corners.Inside(new ScreenArea(0, 40, 300, 100), new ScreenArea(50, 50, 450, 190)));
}
