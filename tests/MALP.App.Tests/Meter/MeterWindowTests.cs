// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using MALP.App.Meter;
using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Tests.Meter;

/// <summary>What the meter shows, says and how large it is.</summary>
[Trait("Tier", "Window")]
public class MeterWindowTests
{
    private const string Auto = "Auto-bits";

    private static readonly RateShow Nothing = new("", "", "");

    [Fact]
    public void TheFiguresAndTheGraphFollowTheReadings() => Sta.Run(() =>
    {
        using Shown meter = new();
        meter.Window.Show(Face(1e6, 2.5e5));

        Assert.Equal("Ethernet|8.00 Mbps|2.00 Mbps|Since start  ↓ 4.82 GB   ↑ 361 MB", meter.Says);
        Assert.Equal("max 10 Mbps", string.Join("|", meter.Window.Graph.ScaleLabels));

        meter.Window.Show(Face(2e5, 1e5));

        Assert.StartsWith("Ethernet|1.60 Mbps|800 kbps|", meter.Says, StringComparison.Ordinal);
    });

    [Fact]
    public void WithNothingToShowItSaysSoAndTheGraphIsEmpty() => Sta.Run(() =>
    {
        using Shown meter = new();
        Assert.Equal("Checking…|– |– | ", meter.Says);

        meter.Window.Show(Face(1e6, 1e6));
        meter.Window.Show(new MeterFace(Reading(0, 0) with { Connected = false }, Nothing, Nothing, Auto, false));

        Assert.Equal("Not connected|– |– | ", meter.Says);
        Assert.Empty(meter.Window.Graph.ScaleLabels);
    });

    [Theory]
    [InlineData(100, Auto)]
    [InlineData(225, Auto)]
    [InlineData(100, "KB/s")]
    public void ItKeepsItsSizeWhateverItShows(int text, string unit) => Sta.Run(() =>
    {
        using IDisposable size = TextScale.Force(text);
        using Shown meter = new();
        meter.Window.Show(new MeterFace(null, Nothing, Nothing, unit, false));
        Size first = meter.Size();
        double graph = meter.Window.Graph.ActualWidth;   // figures that grew would take room from the graph first

        foreach (double rate in (double[])[0, 12, 999e3, 1.24e8, 9.9e8])
        {
            foreach (bool separate in (bool[])[false, true])
            {
                meter.Window.Show(Face(rate, rate, unit, separate, "A network adapter with a name far longer than there is room for in the meter"));
                Assert.Equal(first, meter.Size());
                Assert.Equal(graph, meter.Window.Graph.ActualWidth);
            }
        }

        meter.Window.Show(new MeterFace(Reading(0, 0) with { Connected = false }, Nothing, Nothing, unit, false));
        Assert.Equal(first, meter.Size());
    });

    [Theory]
    [InlineData(100, 420)]
    [InlineData(125, 525)]
    [InlineData(150, 630)]
    public void ItIsAsWideAsTheFamilysWindowsInEveryUnit(int text, double wide) => Sta.Run(() =>
    {
        using IDisposable size = TextScale.Force(text);
        foreach (string unit in MeterSettings.Units)
        {
            using Shown meter = new();
            meter.Window.Show(Face(9.9e8, 9.9e8, unit));

            Assert.InRange(meter.Size().Width, wide - 1, wide + 1);   // rounded to whole pixels of the screen
        }
    });

    [Theory]
    [InlineData(100, Auto, 3e7, "Down max 500 Mbps", 420)]
    [InlineData(175, Auto, 3e7, "Down max 500 Mbps", 630)]
    [InlineData(200, Auto, 3e7, "Down max 500 Mbps", 660)]
    [InlineData(225, Auto, 3e7, "Down max 500 Mbps", 730)]
    [InlineData(100, "KB/s", 1.24e8, "Down max 200,000 KB/s", 420)]
    [InlineData(225, "KB/s", 1.24e8, "Down max 200,000 KB/s", 800)]
    [InlineData(225, "Mbps", 1.24e8, "Down max 2,000 Mbps", 760)]
    public void LargeTextMakesItWiderOnlyToKeepTheGraphsLabelWhole(int text, string unit, double rate, string says, double most) => Sta.Run(() =>
    {
        using IDisposable size = TextScale.Force(text);
        using Shown meter = new();
        meter.Window.Show(Face(rate, rate, unit, separate: true));

        Assert.InRange(meter.Size().Width, 0, most + 1);
        Assert.Contains(says, meter.Window.Graph.ScaleLabels);
        TextBlock label = new() { Text = says, FontFamily = meter.Window.FontFamily, FontSize = 12 * text / 100.0 };
        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Assert.True(meter.Window.Graph.ActualWidth >= label.DesiredSize.Width);
    });

    [Fact]
    public void AScreenReaderMeetsEachFigureOnceWithItsNameAndUnit() => Sta.Run(() =>
    {
        using Shown meter = new();
        meter.Window.Show(Face(1e6, 2.5e5));

        string[] names = [.. Looks.ControlView(meter.Window).Select(static p => p.GetName()).Where(static n => n.Length > 0)];

        Assert.Equal(["Ethernet", "Download rate, 8.00 megabits a second", "Upload rate, 2.00 megabits a second", "Since start, 4.82 GB down, 361 MB up", "Graph of the last 40 seconds"], names);
    });

    [Fact]
    public void InHighContrastUploadIsMarkedByShapeAndTheEdgeIsThicker() => Sta.Run(() =>
    {
        using Shown meter = new(BrandMode.HighContrast);

        Assert.Null(meter.Window.UpKey.Fill);
        Assert.Same(meter.Window.Graph.UpBrush, meter.Window.UpKey.Stroke);
        Assert.Same(meter.Window.Graph.DownBrush, meter.Window.DownKey.Fill);
        Assert.Equal(new Thickness(2), meter.Window.Edge.BorderThickness);

        Size before = meter.Size();
        meter.High = false;
        meter.Window.RefreshLook();

        Assert.Null(meter.Window.UpKey.Stroke);
        Assert.Same(meter.Window.Graph.UpBrush, meter.Window.UpKey.Fill);
        Assert.Equal(before, meter.Size());
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheEdgeLightsUpAndGoesOutAgain(bool still) => Sta.Run(() =>
    {
        using IDisposable motion = MotionPreference.Force(still);
        using Shown meter = new();
        Size before = meter.Size();

        meter.Window.FlashNow();

        Assert.True(Sta.Until(() => meter.Window.FlashEdge.Opacity > 0.8));
        Assert.Equal(before, meter.Size());
        Assert.True(Sta.Until(() => meter.Window.FlashEdge.Opacity == 0, TimeSpan.FromSeconds(10)));
    });

    [Fact]
    public void WhileHiddenItDrawsNothingAndCatchesUpWhenShown() => Sta.Run(() =>
    {
        using IDisposable motion = MotionPreference.Force(true);
        using Shown meter = new();
        meter.Window.Show(Face(1e6, 1e6));
        meter.Window.HideNow();

        meter.Window.Show(Face(2e6, 1e6));
        Assert.Contains("|8.00 Mbps|", meter.Says, StringComparison.Ordinal);

        meter.Window.ShowQuietly();
        Assert.Contains("|16.0 Mbps|", meter.Says, StringComparison.Ordinal);
    });

    [Fact]
    public void WhileThePcIsLockedItDrawsNothing() => Sta.Run(() =>
    {
        using Shown meter = new();
        Func<BrandMotion.SessionNow> windows = BrandMotion.SessionReader;
        try
        {
            BrandMotion.SessionReader = static () => new(Locked: false, Disconnected: false);   // this PC may be locked
            BrandMotion.WatchSessionAgain();
            meter.Window.Show(Face(1e6, 1e6));
            BrandMotion.SessionReader = static () => new(Locked: true, Disconnected: false);
            BrandMotion.WatchSessionAgain();
            meter.Window.Show(Face(2e6, 1e6));
            Assert.Contains("|8.00 Mbps|", meter.Says, StringComparison.Ordinal);

            BrandMotion.SessionReader = static () => new(Locked: false, Disconnected: false);
            BrandMotion.WatchSessionAgain();
            meter.Window.Show(Face(2e6, 1e6));
            Assert.Contains("|16.0 Mbps|", meter.Says, StringComparison.Ordinal);
        }
        finally
        {
            BrandMotion.SessionReader = windows;
            BrandMotion.WatchSessionAgain();
        }
    });

    [Fact]
    public void ShownAgainWhileItFadesOutItStays() => Sta.Run(() =>
    {
        using IDisposable motion = MotionPreference.Force(false);
        using Shown meter = new();
        meter.Window.FadeOut();
        Assert.True(meter.Window.IsVisible);
        meter.Window.ShowQuietly();
        Assert.False(Sta.Until(() => !meter.Window.IsVisible, TimeSpan.FromMilliseconds(500)));
        Assert.Equal(1, meter.Window.Opacity);

        meter.Window.FadeOut();
        Assert.True(Sta.Until(() => !meter.Window.IsVisible));
        Assert.Equal(1, meter.Window.Opacity);
    });

    [Fact]
    public void TheMenuIsMadeAnewEachTimeAndGoesWithTheMeter() => Sta.Run(() =>
    {
        using IDisposable motion = MotionPreference.Force(true);
        using Shown meter = new();
        int made = 0;
        meter.Window.MakeMenu = () => { made++; return new ContextMenu { Items = { new MenuItem { Header = "Settings" } } }; };

        meter.Window.OpenMenu(atPointer: false);
        ContextMenu first = meter.Window.ContextMenu;
        meter.Window.OpenMenu(atPointer: false);

        Assert.Equal(2, made);
        Assert.False(first.IsOpen);
        Assert.True(meter.Window.ContextMenu.IsOpen);
        meter.Window.HideNow();
        Assert.False(meter.Window.ContextMenu.IsOpen);
    });

    [Fact]
    public void TheMenuKeyOpensTheMenu() => Sta.Run(() =>
    {
        using Shown meter = new();
        meter.Window.MakeMenu = static () => new ContextMenu { Items = { new MenuItem { Header = "Settings" } } };
        _ = Keyboard.Focus(meter.Window);

        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(meter.Window), Environment.TickCount, Key.Apps) { RoutedEvent = Keyboard.KeyUpEvent });

        Assert.True(Sta.Until(() => meter.Window.ContextMenu is { IsOpen: true }));
    });

    [Fact]
    public void TheTooltipSaysWhatTheGraphCoversAndAnythingThatNeedsALook() => Sta.Run(() =>
    {
        using Shown meter = new();
        meter.Window.Show(Face(1e6, 1e6));
        meter.Window.Notice = "Something.";

        Assert.Equal("Ethernet|Graph: the last 40 seconds|Right-click for the menu|Something.", ((string)meter.Window.Tip.Content).ReplaceLineEndings("|"));
        Assert.Equal(40, MeterSampler.HistoryLength * MeterSampler.Interval.TotalSeconds);
    });

    /// <summary>Draws the meter in each look for a person to see, when MALP_DESIGN_OUT names a folder.</summary>
    [Fact]
    public void ThePicturesAreDrawn()
    {
        if (Environment.GetEnvironmentVariable("MALP_DESIGN_OUT") is not { Length: > 0 } folder) { return; }
        _ = Directory.CreateDirectory(folder);
        foreach (BrandMode mode in Enum.GetValues<BrandMode>())
        {
            foreach ((int text, double scale) in ((int, double)[])[(100, 1), (100, 1.5), (225, 1)])
            {
                Sta.Run(() =>
                {
                    using IDisposable size = TextScale.Force(text);
                    using Shown meter = new(mode);
                    foreach (string state in (string[])["live", "separate", "checking", "not-connected", "alert"])
                    {
                        meter.Window.Show(state switch
                        {
                            "checking" => new MeterFace(null, Nothing, Nothing, Auto, false),
                            "not-connected" => new MeterFace(Reading(0, 0) with { Connected = false }, Nothing, Nothing, Auto, false),
                            _ => Waves(state == "separate"),
                        });
                        meter.Window.FlashEdge.Opacity = state == "alert" ? 0.9 : 0;
                        _ = meter.Size();
                        BitmapSource picture = Looks.Picture(meter.Window, scale, mode == BrandMode.Light ? Color.FromRgb(0xF3, 0xF3, 0xF3) : mode == BrandMode.Dark ? Color.FromRgb(0x20, 0x20, 0x20) : Colors.Black);
                        PngBitmapEncoder png = new() { Frames = { BitmapFrame.Create(picture) } };
                        using FileStream file = File.Create(System.IO.Path.Combine(folder, $"meter-{state}-{mode}-{scale * 100}-text{text}.png".ToLowerInvariant()));
                        png.Save(file);
                    }
                });
            }
        }
    }

    private static MeterReading Reading(double down, double up, string name = "Ethernet") =>
        new("one", name, true, down, up, 4.82e9, 3.61e8, [.. Enumerable.Repeat(down, MeterSampler.HistoryLength)], [.. Enumerable.Repeat(up, MeterSampler.HistoryLength)]);

    private static MeterFace Face(double down, double up, string unit = Auto, bool separate = false, string name = "Ethernet") =>
        new(Reading(down, up, name), new RateFigure().Read(down, unit, 0), new RateFigure().Read(up, unit, 0), unit, separate);

    private static MeterFace Waves(bool separate)
    {
        double[] down = [.. Enumerable.Range(0, MeterSampler.HistoryLength).Select(static i => 1e6 * Math.Max(0.2, 2.2 + (1.3 * Math.Sin(i / 6.0)) + (i > 38 ? 5.2 * (1 - Math.Exp(-(i - 38) / 5.0)) : 0) + (0.7 * Math.Sin(i * 1.7))))];
        double[] up = [.. Enumerable.Range(0, MeterSampler.HistoryLength).Select(static i => 1e6 * Math.Max(0.05, 0.75 + (0.35 * Math.Sin((i / 9.0) + 1)) + (0.18 * Math.Sin(i * 2.1)) + (i is > 14 and < 24 ? 1.1 : 0)))];
        MeterFace face = Face(down[^1], up[^1], separate: separate);
        return face with { Reading = face.Reading! with { DownHistory = down, UpHistory = up } };
    }

    /// <summary>The meter, shown out of sight in one look.</summary>
    private sealed class Shown : IDisposable
    {
        private readonly IDisposable _theme;

        public Shown(BrandMode mode = BrandMode.Light)
        {
            High = mode == BrandMode.HighContrast;
            _theme = BrandTheme.Force(mode);
            Window = new MeterWindow(() => High);
            BrandTheme.Use(Window, mode);
            Looks.ShowOutOfSight(Window);
            Looks.Settle(Window);
        }

        public MeterWindow Window { get; }

        public bool High { get; set; }

        public string Says => string.Join("|", Window.AdapterText.Text, $"{Window.DownText.Text} {Window.DownUnit.Text}", $"{Window.UpText.Text} {Window.UpUnit.Text}", Window.TotalsText.Text);

        public Size Size()
        {
            Window.UpdateLayout();
            return new Size(Window.ActualWidth, Window.ActualHeight);
        }

        public void Dispose()
        {
            Window.Close();
            _theme.Dispose();
        }
    }
}
