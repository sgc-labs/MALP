// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MALP.App.Meter;
using Sgc.Core;
using Sgc.Shell;

namespace MALP.App.Tests.Meter;

/// <summary>What the meter's graph draws, read back from its picture: download is pure blue here, upload pure red, the line at nothing green and the labels black, on white.</summary>
public class MeterGraphTests
{
    private const int Wide = 176, High = 116;

    /// <summary>Scale tops, in bits a second.</summary>
    private static readonly double[] Tops = [1e6, 2e6, 5e6];

    private static readonly bool[] OneScaleOrTwo = [false, true];

    [Fact]
    public void TheNewestFigureIsAtTheRightEdge() => Sta.Run(() =>
    {
        double[] rates = new double[MeterSampler.HistoryLength];
        rates[^1] = 1e6;
        Pixels newest = Draw(Graph(), rates, Flat(0));
        rates = new double[MeterSampler.HistoryLength];
        rates[0] = 1e6;
        Pixels oldest = Draw(Graph(), rates, Flat(0));

        Assert.True(newest.Of(IsBlue).Where(p => p.Y < High / 2).All(p => p.X > Wide - 12));
        Assert.Contains(newest.Of(IsBlue), p => p.Y < High / 2);
        Assert.True(oldest.Of(IsBlue).Where(p => p.Y < High / 2).All(p => p.X < 12));
        Assert.Contains(oldest.Of(IsBlue), p => p.Y < High / 2);
    });

    [Fact]
    public void OnOneScaleBothLinesAreMeasuredAgainstTheLargerPeak() => Sta.Run(() =>
    {
        MeterGraph graph = Graph();
        Pixels seen = Draw(graph, Flat(1e6), Flat(5e5));

        Assert.Equal([RateUnits.Scale(1e6, RateFamily.Bits).Label], graph.ScaleLabels);
        Assert.Equal(RateUnits.Scale(1e6, RateFamily.Bits).Max, graph.DownCeiling);
        Assert.Equal(graph.DownCeiling, graph.UpCeiling);
        double foot = seen.Of(IsGreen).Min(p => p.Y), down = foot - Middle(seen, IsBlue), up = foot - Middle(seen, IsRed);
        Assert.InRange(up / down, 0.47, 0.53);
    });

    [Fact]
    public void OnSeparateScalesDownloadHasTheUpperPlotAndUploadTheLower() => Sta.Run(() =>
    {
        MeterGraph graph = Graph();
        Pixels seen = Draw(graph, Flat(1e6), Flat(1e4), separate: true);

        Assert.Equal("Down max 20 Mbps, Up max 200 kbps", string.Join(", ", graph.ScaleLabels));
        Assert.Equal(graph.ScaleLabels[0] + ". " + graph.ScaleLabels[1], AutomationProperties.GetHelpText(graph));
        Assert.True(seen.Of(IsBlue).Max(p => p.Y) < High / 2);
        Assert.True(seen.Of(IsRed).Min(p => p.Y) > High / 2);
        Assert.Equal(2, seen.Of(IsGreen).Select(p => p.Y).Distinct().Count());
    });

    /// <summary>65.5 under "max 100 Mbps" stands at 65.5% of the graph's height.</summary>
    [Theory]
    [InlineData(65.5, 9.3)]
    [InlineData(80, 40)]
    [InlineData(18, 2)]
    [InlineData(4.4, 4)]
    public void ALineStandsAtItsShareOfTheScale(double down, double up) => Sta.Run(() =>
    {
        foreach (bool separate in OneScaleOrTwo)
        {
            MeterGraph graph = Graph();
            Pixels seen = Draw(graph, Flat(down * 1e6 / 8), Flat(up * 1e6 / 8), separate);
            double[] feet = [.. seen.Of(IsGreen).Select(p => p.Y).Distinct().Order()];
            double plot = separate ? (High - 8) / 2.0 : High;

            // the top row of the line at nothing is one pixel under nothing itself, and a pixel's middle is half a pixel into it
            Assert.InRange(feet[0] - 1.5 - Middle(seen, IsBlue), Share(down, graph.DownCeiling, plot) - 1, Share(down, graph.DownCeiling, plot) + 1);
            Assert.InRange(feet[^1] - 1.5 - Middle(seen, IsRed), Share(up, graph.UpCeiling, plot) - 1, Share(up, graph.UpCeiling, plot) + 1);
        }

        static double Share(double megabits, double ceiling, double plot) => megabits * 1e6 / 8 / ceiling * (plot - 2);
    });

    [Fact]
    public void TheScaleOfThePictureThatWasApproved() => Sta.Run(() =>
    {
        MeterGraph graph = Graph();
        Draw(graph, Flat(65.5e6 / 8), Flat(9.3e6 / 8));

        Assert.Equal(["max 100 Mbps"], graph.ScaleLabels);
        Assert.Equal(100e6 / 8, graph.DownCeiling, 1e-3);
    });

    /// <summary>The dot at the right is on the newest point, whatever came just before it.</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(0.1)]
    public void TheDotIsOnTheEndOfTheLine(double before) => Sta.Run(() =>
    {
        double[] rates = Flat(before * 1e6);
        rates[0] = 1e6;   // the peak, so the scale is the same each time
        rates[^1] = 5e5;
        MeterGraph graph = Graph();
        Pixels seen = Draw(graph, rates, Flat(0));

        // right of the newest point there is only the dot
        Point[] dot = [.. seen.Of(IsBlue).Where(p => p.X >= Wide - 3)];
        double foot = seen.Of(IsGreen).Min(p => p.Y), middle = (dot.Min(p => p.Y) + dot.Max(p => p.Y)) / 2;
        Assert.InRange(foot - 1.5 - middle, (5e5 / graph.DownCeiling * (High - 2)) - 1, (5e5 / graph.DownCeiling * (High - 2)) + 1);
    });

    /// <summary>The scale is chosen for the height it is drawn at, also when the figures came first or the text grew after them.</summary>
    [Fact]
    public void TheScaleFollowsTheRoomForItsLabel() => Sta.Run(() =>
    {
        double peak = 1e6 / 8 / 1.1500001;
        MeterGraph graph = Graph();
        graph.Show(Flat(peak), Flat(peak), "Auto-bits", separate: true);
        Assert.Equal(1e6 / 8, graph.DownCeiling, 1e-6);   // no height yet, so no room to find

        Draw(graph);
        Assert.Equal(2e6 / 8, graph.DownCeiling, 1e-6);

        graph.FontSize = 40;   // over half the plot: the label goes, and its room with it
        Assert.Equal(1e6 / 8, graph.DownCeiling, 1e-6);
    });

    [Theory]
    [InlineData("Mbps", 1e6, 10e6 / 8, "max 10 Mbps")]
    [InlineData("MB/s", 1e6, 2e6, "max 2.0 MB/s")]
    [InlineData("KB/s", 1e5, 2e5, "max 200 KB/s")]
    public void AFixedUnitNamesItsOwnScale(string unit, double rate, double ceiling, string label) => Sta.Run(() =>
    {
        MeterGraph graph = Graph();
        graph.Show(Flat(rate), Flat(0), unit, separate: false);

        Assert.Equal([label.Replace(".", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator, StringComparison.Ordinal)], graph.ScaleLabels);
        Assert.Equal(ceiling, graph.DownCeiling, ceiling * 1e-9);
    });

    [Fact]
    public void WithNothingToMeasureOnlyTheLineAtNothingIsLeft() => Sta.Run(() =>
    {
        MeterGraph graph = Graph();
        graph.Show(Flat(1e6), Flat(5e5), "Auto-bits", separate: true);
        graph.Clear();
        Pixels seen = Draw(graph);

        Assert.Empty(graph.ScaleLabels);
        Assert.Equal("", AutomationProperties.GetHelpText(graph));
        Assert.Single(seen.Of(p => p != Colors.White).Select(p => p.Y).Distinct());
    });

    /// <summary>The highest point is at its nearest to the top where 1.15 times the peak is exactly 1, 2 or 5 of the scale.</summary>
    [Theory]
    [InlineData(12, false)]
    [InlineData(12, true)]
    [InlineData(27, false)]
    [InlineData(27, true)]
    public void NoLineRunsThroughALabel(double size, bool separate) => Sta.Run(() =>
    {
        double tall = High * size / 12, wide = Wide * 1.75;
        foreach (double top in Tops)
        {
            double peak = top / 8 / 1.1500001;
            MeterGraph graph = Graph(wide, tall);
            graph.FontSize = size;
            Pixels seen = Draw(graph, Flat(peak), Flat(peak), separate);
            double label = LabelHeight(size);

            Assert.True(Middle(seen, IsBlue) > label, $"the download line is at {Middle(seen, IsBlue)}, the label ends at {label}");
            if (separate) { Assert.True(Middle(seen, IsRed) > ((tall + 8) / 2) + label, $"the upload line is at {Middle(seen, IsRed)}"); }
        }
    });

    [Fact]
    public void InHighContrastUploadIsDashedAndNothingIsTinted() => Sta.Run(() =>
    {
        Pixels plain = Draw(Graph(), Flat(1e6), Flat(5e5)), high = Draw(Graph(highContrast: true), Flat(1e6), Flat(5e5));

        Assert.Equal(0, Gaps(plain, IsRed));
        Assert.True(Gaps(high, IsRed) > 10);
        Assert.Equal(0, Gaps(high, IsBlue));
        Assert.Contains(plain.Of(IsTint), _ => true);
        // what a line's own soft edge leaves is within a few pixels of it
        double down = Middle(high, IsBlue), up = Middle(high, IsRed);
        Assert.DoesNotContain(high.Of(IsTint), p => Math.Abs(p.Y - down) > 6 && Math.Abs(p.Y - up) > 6);
    });

    [Fact]
    public void AFigureThatIsNoNumberIsDrawnAsNothing() => Sta.Run(() =>
    {
        double[] rates = new double[MeterSampler.HistoryLength];
        (rates[10], rates[30], rates[50], rates[^1]) = (double.NaN, double.PositiveInfinity, -1e6, 1e6);
        MeterGraph graph = Graph();
        Pixels seen = Draw(graph, rates, Flat(double.NaN));

        Assert.Equal(RateUnits.Scale(1e6, RateFamily.Bits).Max, graph.DownCeiling);
        Assert.True(seen.Of(IsBlue).Where(p => p.Y < High / 2).All(p => p.X > Wide - 12));
        Assert.Equal(0, Gaps(seen, IsBlue));
    });

    /// <summary>A window being squeezed can leave next to no height.</summary>
    [Fact]
    public void NoHeightIsTooLowToDraw() => Sta.Run(() =>
    {
        for (int tall = 1; tall < 40; tall++)
        {
            Draw(Graph(tall: tall), Flat(1e6), Flat(5e5));
            Draw(Graph(tall: tall), Flat(1e6), Flat(5e5), separate: true);
        }
    });

    /// <summary>A label with no room is left out: it would run into the line, or into the plot below.</summary>
    [Fact]
    public void ALabelThatDoesNotFitIsLeftOut() => Sta.Run(() =>
    {
        int least = (int)Math.Ceiling(LabelHeight(12));
        for (int tall = 12; tall < High; tall++)
        {
            Point[] ink = [.. Draw(Graph(tall: tall), Flat(1e6), Flat(5e5), separate: true).Of(IsInk)];
            if ((tall - 8) / 2 < least) { Assert.Empty(ink); }
            Point[] upper = [.. ink.Where(p => p.Y < tall / 2)];
            if (upper.Length > 0) { Assert.True(upper.Max(p => p.Y) < (tall - 8) / 2); }
        }
        Assert.NotEmpty(Draw(Graph(), Flat(1e6), Flat(5e5), separate: true).Of(IsInk));
    });

    [Fact]
    public void AsManyUploadFiguresAsDownloadOnesAreAskedFor() => Sta.Run(() =>
        Assert.Throws<ArgumentException>(() => Graph().Show(Flat(1), new double[1], "Auto-bits", separate: false)));

    /// <summary>With Windows' animations on, a new scale is eased to and then rests. With them off, or out of sight, it is just there.</summary>
    [Theory]
    [Trait("Tier", "Window")]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void ANewScaleMovesOnlyWhereItMay(bool still, bool shown, bool moves) => Sta.Run(() =>
    {
        using IDisposable held = MotionPreference.Force(still);
        MeterGraph graph = new() { Width = Wide, Height = High };
        Window window = new() { Content = graph, ShowActivated = false, ShowInTaskbar = false, SizeToContent = SizeToContent.WidthAndHeight };
        try
        {
            if (shown) { window.Show(); }
            graph.Show([1e6, 1e6], [0, 0], "Mbps", separate: false);
            Assert.False(graph.HasAnimatedProperties);
            graph.Show([1e6, 9e6], [0, 0], "Mbps", separate: false);
            Assert.Equal(moves, graph.HasAnimatedProperties);
            Assert.True(Sta.Until(() => (double)graph.GetValue(MeterGraph.DownTopProperty) == graph.DownCeiling));
        }
        finally { window.Close(); }
    });

    [Fact]
    public void AScreenReaderFindsAPictureThatSaysItsScale() => Sta.Run(() =>
    {
        MeterGraph graph = Graph();
        graph.Show(Flat(1e6), Flat(5e5), "Auto-bits", separate: false);
        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(graph);

        Assert.Equal(AutomationControlType.Image, peer.GetAutomationControlType());
        Assert.Equal(nameof(MeterGraph), peer.GetClassName());
        Assert.Equal(graph.ScaleLabels[0], peer.GetHelpText());
    });

    private static double[] Flat(double rate) => [.. Enumerable.Repeat(rate, MeterSampler.HistoryLength)];

    private static MeterGraph Graph(double wide = Wide, double tall = High, bool highContrast = false) => new()
    {
        Width = wide,
        Height = tall,
        DownBrush = Brushes.Blue,
        UpBrush = Brushes.Red,
        BaselineBrush = Brushes.Lime,
        SurfaceBrush = Brushes.White,
        HighContrast = () => highContrast,
    };

    private static Pixels Draw(MeterGraph graph, double[] down, double[] up, bool separate = false)
    {
        graph.Show(down, up, "Auto-bits", separate);
        return Draw(graph);
    }

    private static Pixels Draw(MeterGraph graph)
    {
        VisualTreeHelper.SetRootDpi(graph, new DpiScale(1, 1));   // else a control outside a window takes this PC's own scale
        graph.Measure(new Size(graph.Width, graph.Height));
        graph.Arrange(new Rect(0, 0, graph.Width, graph.Height));
        graph.UpdateLayout();
        int wide = (int)graph.Width, tall = (int)graph.Height;
        DrawingVisual paper = new();
        using (DrawingContext c = paper.RenderOpen()) { c.DrawRectangle(Brushes.White, null, new Rect(0, 0, wide, tall)); }
        RenderTargetBitmap picture = new(wide, tall, 96, 96, PixelFormats.Pbgra32);
        picture.Render(paper);
        picture.Render(graph);
        byte[] bytes = new byte[wide * tall * 4];
        picture.CopyPixels(bytes, wide * 4, 0);
        return new Pixels(wide, bytes);
    }

    private static double LabelHeight(double size) =>
        new FormattedText("max", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(SystemFonts.MessageFontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size, Brushes.Black, 1).Height;

    /// <summary>The height of a flat line, away from its end dot.</summary>
    private static double Middle(Pixels seen, Func<Color, bool> colour) => seen.Of(colour).Where(p => p.X is > 40 and < 120).Average(p => p.Y);

    /// <summary>How many columns between the edges hold none of a line.</summary>
    private static int Gaps(Pixels seen, Func<Color, bool> colour)
    {
        HashSet<double> held = [.. seen.Of(colour).Select(p => p.X)];
        return Enumerable.Range(10, Wide - 30).Count(x => !held.Contains(x));
    }

    private static bool IsBlue(Color c) => c is { B: > 200, R: < 130, G: < 130 };

    private static bool IsRed(Color c) => c is { R: > 200, B: < 130, G: < 130 };

    private static bool IsGreen(Color c) => c == Colors.Lime;

    /// <summary>The dark of a letter.</summary>
    private static bool IsInk(Color c) => c is { R: < 100, G: < 100, B: < 100 };

    /// <summary>A pale blue or red: a fill, or the soft edge of a line.</summary>
    private static bool IsTint(Color c) => (c.B == 255 && c.R == c.G && c.R is > 180 and < 250) || (c.R == 255 && c.B == c.G && c.B is > 180 and < 250);

    private sealed record Pixels(int Wide, byte[] Bytes)
    {
        public IEnumerable<Point> Of(Func<Color, bool> wanted)
        {
            for (int i = 0; i < Bytes.Length; i += 4)
            {
                if (wanted(Color.FromRgb(Bytes[i + 2], Bytes[i + 1], Bytes[i]))) { yield return new Point(i / 4 % Wide, i / 4 / Wide); }
            }
        }
    }
}
