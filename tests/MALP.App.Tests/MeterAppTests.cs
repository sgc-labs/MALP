// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MALP.App.Meter;
using MALP.App.Tray;
using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Tests;

/// <summary>The parts put together: the widget, its icon, the menu and what is remembered.</summary>
[Trait("Tier", "Window")]
public sealed class MeterAppTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("malp-app-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItShowsNothingBeforeItStartsAndThenWhatWasLeft(bool shown) => Sta.Run(() =>
    {
        using Running malp = new(_folder, settings => settings.ShowMeter = shown);
        malp.Host.Show();
        Assert.False(malp.App.Window.IsVisible);
        malp.App.Start();
        Assert.Equal(shown, malp.App.Window.IsVisible);
    });

    /// <summary>It is a meter to glance at, so with no place saved it stands out of the way.</summary>
    [Fact]
    public void AMeterWithNoSavedPlaceStandsAtTheBottomRight() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        Looks.Settle(malp.App.Window);

        ScreenArea work = WindowsScreens.WorkArea(malp.App.Window.Handle)!.Value, area = WindowsScreens.AreaOf(malp.App.Window.Handle)!.Value;
        int gap = (int)Math.Round(Corners.Gap * System.Windows.Media.VisualTreeHelper.GetDpi(malp.App.Window).DpiScaleX);
        Assert.Equal((work.Right - gap, work.Bottom - gap), (area.Right, area.Bottom));
    });

    [Fact]
    public void HiddenFromTheMenuItKeepsItsPlaceForTheNextStart() => Sta.Run(() =>
    {
        ScreenArea left;
        using (Running malp = new(_folder))
        {
            malp.App.Start();
            Looks.Settle(malp.App.Window);
            malp.App.Window.MoveTo(Corner.TopLeft);
            left = WindowsScreens.AreaOf(malp.App.Window.Handle)!.Value;

            Choose(malp.App.MakeMenu(malp.App.Close), "Hide the meter");

            Assert.Equal(1, malp.Closings);
            Assert.False(malp.Settings.ShowMeter);
            Assert.True(Sta.Until(() => !malp.App.Window.IsVisible));
            Choose(malp.App.MakeMenu(malp.App.Close), "Show the meter");
            Assert.True(malp.App.Window.IsVisible);
        }

        using Running again = new(_folder);
        again.App.Start();
        Looks.Settle(again.App.Window);
        Assert.Equal(left, WindowsScreens.AreaOf(again.App.Window.Handle)!.Value);
    });

    [Fact]
    public void AReadingReachesTheMeterAndTheIcon() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Take(Reading(1e6, 2.5e5));

        Assert.Equal(("8.00", "Mbps", "2.00", "Mbps"), (malp.App.Window.DownText.Text, malp.App.Window.DownUnit.Text, malp.App.Window.UpText.Text, malp.App.Window.UpUnit.Text));
        Assert.Equal("MALP - ↓ 8.00 ↑ 2.00 Mbps", malp.Icon.Tip);

        malp.App.Take(Reading(0, 0) with { Connected = false });
        malp.App.Take(Reading(0, 0) with { Connected = false });
        Assert.Equal("MALP - Not connected", malp.Icon.Tip);
    });

    /// <summary>Two readings a second would have the tooltip change while it is read.</summary>
    [Fact]
    public void TheIconTakesEverySecondReading() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Take(Reading(1e6, 1e6));
        string first = malp.Icon.Tip;
        malp.App.Take(Reading(5e6, 5e6));
        Assert.Equal(first, malp.Icon.Tip);
        malp.App.Take(Reading(5e6, 5e6));
        Assert.NotEqual(first, malp.Icon.Tip);
    });

    [Fact]
    public void AClickOnTheIconSwitchesTheMeter() => Sta.Run(() =>
    {
        using Running malp = new(_folder, static settings => settings.ShowMeter = false);
        malp.App.Start();
        malp.Icon.Click();
        Assert.True(malp.App.Window.IsVisible);
        Assert.True(malp.Settings.ShowMeter);
    });

    /// <summary>It may be on the screen already, and a click on a message must not take it away.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AClickOnANotificationShowsTheMeterAndNeverHidesIt(bool shown) => Sta.Run(() =>
    {
        using Running malp = new(_folder, settings => settings.ShowMeter = shown);
        malp.App.Start();
        malp.Icon.ClickNotification();
        Assert.True(malp.App.Window.IsVisible);
        Assert.True(malp.Settings.ShowMeter);
    });

    /// <summary>Windows can send one press of Enter twice, which would show the meter and hide it again.</summary>
    [Fact]
    public void AKeyOnTheIconSwitchesTheMeterOnce() => Sta.Run(() =>
    {
        using Running malp = new(_folder, static settings => settings.ShowMeter = false);
        malp.App.Start();
        malp.Icon.Press();
        malp.Icon.Press();
        Assert.True(malp.App.Window.IsVisible);
    });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AMeterLeftOutsideTheScreenComesBack(bool hidden) => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        Looks.Settle(malp.App.Window);
        ScreenArea work = WindowsScreens.WorkArea(malp.App.Window.Handle)!.Value;
        if (hidden) { malp.App.HideMeter(); }
        malp.App.Window.Top = work.Bottom + 500;
        Assert.True(WindowsScreens.AreaOf(malp.App.Window.Handle)!.Value.Top > work.Bottom);

        if (hidden) { malp.App.ShowMeter(); } else { malp.App.KeepInView(); }

        Assert.Equal(work.Bottom, WindowsScreens.AreaOf(malp.App.Window.Handle)!.Value.Bottom);
    });

    [Fact]
    public void AReadingAfterTheEndIsLeft() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Dispose();
        malp.App.Take(Reading(1e6, 1e6));
        Assert.Equal("Checking…", malp.App.Window.AdapterText.Text);
    });

    [Fact]
    public void ASettingsFileThatCannotBeReadIsSaidAndReadOut() => Sta.Run(() =>
    {
        File.WriteAllText(Path.Combine(_folder, "settings.json"), "{ not settings");
        using Running malp = new(_folder);
        malp.App.Start();
        Assert.Contains(MeterApp.SettingsUnread, (string)malp.App.Window.Tip.Content, StringComparison.Ordinal);
        Assert.Contains(MeterApp.SettingsUnread, System.Windows.Automation.AutomationProperties.GetHelpText(malp.App.Window), StringComparison.Ordinal);

        File.Delete(Path.Combine(_folder, "settings.json"));   // with the file gone, changes are saved again
        malp.App.HideMeter();
        Assert.True(File.Exists(Path.Combine(_folder, "settings.json")));
        Assert.DoesNotContain(MeterApp.SettingsUnread, (string)malp.App.Window.Tip.Content, StringComparison.Ordinal);
    });

    [Theory]
    [InlineData(true, "Hide the meter|Settings|About MALP|-|Close MALP")]
    [InlineData(false, "Show the meter|Settings|About MALP|-|Close MALP")]
    public void TheMenuHoldsWhatCanBeDone(bool shown, string items) => Sta.Run(() =>
    {
        int closed = 0, settings = 0, about = 0;
        ContextMenu menu = Menus.ForMeter(shown, static () => { }, () => settings++, () => about++, () => closed++);
        Assert.Equal(items, string.Join("|", menu.Items.Cast<object>().Select(static item => item is MenuItem entry ? (string)entry.Header : "-")));
        Choose(menu, "Settings");
        Choose(menu, "About MALP");
        Choose(menu, "Close MALP");
        Assert.Equal((1, 1, 1), (settings, about, closed));
    });

    /// <summary>WPF closes the windows as an app ends. Taken for the person's own choice, that would leave the meter hidden at the next start.</summary>
    [Fact]
    public void AStartThatFailsLeavesTheMeterShownForTheNextOne() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        using AppShell<MeterHost> shell = new(new ShellParts<MeterHost>(static (_, _) => new MemoryStream(), () => malp.Host, static _ => throw new InvalidOperationException(), static _ => new MemoryStream(), static () => { }, static () => { }, "said"));
        malp.LeaveClosingToTheShell();
        _ = Assert.Throws<InvalidOperationException>(() => shell.Start([]));

        App.Stop(shell, malp.App);
        malp.App.Window.Close();
        Assert.True(malp.Settings.ShowMeter);
    });

    [Fact]
    public void SettingsOpenOnceFromTheMenuAndReachTheMeterAtOnce() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Take(Reading(1e6, 0));
        Assert.Equal("Mbps", malp.App.Window.DownUnit.Text);
        Choose(malp.App.MakeMenu(malp.App.Close), "Settings");
        SettingsWindow opened = malp.App.Settings!;
        Choose(malp.App.MakeMenu(malp.App.Close), "Settings");
        Assert.Same(opened, malp.App.Settings);

        Assert.Single(opened.AUnit.Choices(), static c => c.Words.StartsWith("KB/s", StringComparison.Ordinal)).Choose();
        Assert.Equal("KB/s", malp.App.Window.DownUnit.Text);
        opened.AOnTop.IsChecked = true;
        Assert.True(malp.App.Window.Topmost);

        opened.Close();
        Assert.Null(malp.App.Settings);
        malp.App.OpenSettings();
        Assert.NotSame(opened, malp.App.Settings);
        malp.App.Dispose();
        Assert.Null(malp.App.Settings);
    });

    /// <summary>The number is worked out from what is moving now and what has moved for some seconds, so a choice that counted as another reading would change the unit early.</summary>
    [Fact]
    public void ChoicesDoNotCountAsReadings() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Take(Reading(1e6, 0));
        malp.App.Take(Reading(1e3, 0));
        string unit = malp.App.Window.DownUnit.Text;
        Assert.Equal("Mbps", unit);
        malp.App.OpenSettings();
        for (int i = 0; i < 40; i++) { malp.App.Settings!.ASeparate.IsChecked = i % 2 == 0; }
        Assert.Equal(unit, malp.App.Window.DownUnit.Text);
    });

    [Fact]
    public void TheAdapterChosenIsTheOneMeasured() => Sta.Run(() =>
    {
        using Running malp = new(_folder, counters: new TwoAdapters());
        malp.App.Start();
        malp.App.OpenSettings();
        Assert.True(Sta.Until(() => malp.App.Settings!.AAdapter.Words == SettingsWindow.Busiest && malp.App.Window.AdapterText.Text == "Ethernet"));
        Assert.Single(malp.App.Settings!.AAdapter.Choices(), static c => c.Words == "Wi-Fi").Choose();
        Assert.True(Sta.Until(() => malp.App.Window.AdapterText.Text == "Wi-Fi"));
    });

    [Fact]
    public void AnAdapterThatComesIsOfferedWhileSettingsAreOpen() => Sta.Run(() =>
    {
        using Running malp = new(_folder, static settings => settings.Adapter = "two", new TwoAdapters());
        malp.App.OpenSettings();
        Assert.Equal(SettingsWindow.NotConnected, malp.App.Settings!.AAdapter.Words);
        malp.App.Start();
        Assert.True(Sta.Until(() => malp.App.Settings!.AAdapter.Words == "Wi-Fi"));
    });

    /// <summary>It has no size before it is first shown, so the corner waits for that.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ACornerChosenWhileTheMeterIsHiddenIsWhereItAppears(bool placed) => Sta.Run(() =>
    {
        if (placed)
        {
            using Running before = new(_folder);
            before.App.Start();
            Looks.Settle(before.App.Window);
            before.App.HideMeter();
        }
        using Running malp = new(_folder, static settings => settings.ShowMeter = false);
        malp.App.Start();
        malp.App.OpenSettings();
        Assert.Single(malp.App.Settings!.ACorner.Choices(), static c => c.Words == "Top right").Choose();
        malp.App.ShowMeter();
        Looks.Settle(malp.App.Window);

        ScreenArea work = WindowsScreens.WorkArea(malp.App.Window.Handle)!.Value, area = WindowsScreens.AreaOf(malp.App.Window.Handle)!.Value;
        int gap = (int)Math.Round(Corners.Gap * System.Windows.Media.VisualTreeHelper.GetDpi(malp.App.Window).DpiScaleX);
        Assert.Equal((work.Right - gap, work.Top + gap), (area.Right, area.Top));
    });

    [Fact]
    public void TheMenuOpensOneAboutThatClosesWithTheApp() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        Choose(malp.App.MakeMenu(static () => { }), "About MALP");
        AboutWindow about = malp.App.About!;
        about.WindowState = WindowState.Minimized;
        Choose(malp.App.MakeMenu(static () => { }), "About MALP");
        Assert.Same(about, malp.App.About);
        Assert.Equal(WindowState.Normal, about.WindowState);
        about.Close();
        Assert.Null(malp.App.About);

        malp.App.OpenAbout();
        AboutWindow open = malp.App.About!;
        Assert.NotSame(about, open);
        malp.App.Dispose();
        Assert.False(open.IsVisible);
        malp.App.OpenAbout();
        Assert.Null(malp.App.About);
    });

    [Fact]
    public void AChangeOfLookReachesAnOpenAbout() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.OpenAbout();
        UIElement before = malp.App.About!.AMark.Child;
        malp.App.RefreshLook();
        Assert.NotSame(before, malp.App.About.AMark.Child);
    });

    [Fact]
    public void TheWelcomeIsShownOnceEver() => Sta.Run(() =>
    {
        using (Running first = new(_folder))
        {
            first.App.Start();
            first.App.Greet();
            ConfirmWindow note = first.App.Welcome!;
            Assert.Equal((MeterApp.WelcomeTitle, MeterApp.WelcomeText), (note.Copy.Question, note.Copy.Line));
            Assert.True(note.IsVisible && note.ShowInTaskbar);
            _ = Looks.Press(note, Key.Escape);
            Assert.Null(first.App.Welcome);
            first.App.Greet();
            Assert.Null(first.App.Welcome);
        }
        using Running next = new(_folder);
        next.App.Start();
        next.App.Greet();
        Assert.Null(next.App.Welcome);
    });

    [Fact]
    public void TheWelcomeClosesByItsButtonAndWithTheApp() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Greet();
        Button close = Assert.Single(Looks.Walk(malp.App.Welcome!).OfType<Button>(), static button => button.IsVisible);
        close.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        Assert.Null(malp.App.Welcome);

        malp.Settings.WelcomeShown = false;
        malp.App.Greet();
        malp.App.Welcome!.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, new RepeatButton()));   // the arrow of a scroll bar
        Assert.NotNull(malp.App.Welcome);
        malp.App.Welcome!.Close();

        malp.Settings.WelcomeShown = false;
        malp.App.Greet();
        Assert.NotNull(malp.App.Welcome);
        malp.App.Dispose();
        Assert.Null(malp.App.Welcome);
    });

    /// <summary>The meter opens behind other windows, where the note would speak of something out of sight. A click on the icon hides one in front, and brings forward one behind.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheWelcomeBringsTheMeterForward(bool closed) => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Greet();
        if (closed)
        {
            malp.App.OpenSettings();
            malp.App.Settings!.AOnTop.IsChecked = true;
            malp.App.Settings!.AOnTop.IsChecked = false;   // sends it behind again
            malp.App.Welcome!.Close();
        }
        malp.App.SwitchMeter();
        Assert.False(malp.Settings.ShowMeter);
    });

    [Fact]
    public void AMeterHiddenWhileTheWelcomeIsOpenStaysHidden() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Greet();
        malp.App.HideMeter();
        malp.App.Welcome!.Close();
        Assert.False(malp.Settings.ShowMeter);
        Assert.True(Sta.Until(() => !malp.App.Window.IsVisible));
    });

    /// <summary>WPF closes every window, the meter first, before it tells MALP that it is ending.</summary>
    [Fact]
    public void TheWelcomeCanCloseAfterTheMeter() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.LeaveClosingToTheShell();
        malp.App.Start();
        malp.App.Greet();
        malp.App.Window.Close();
        malp.App.Welcome!.Close();
        Assert.False(malp.App.Window.IsVisible);
    });

    [Fact]
    public void TheWelcomeNamesNoCornerWhenTheMeterHasAPlaceOfItsOwn() => Sta.Run(() =>
    {
        using (Running first = new(_folder))
        {
            first.App.Start();
            Looks.Settle(first.App.Window);
            first.App.Window.MoveTo(Corner.TopLeft);
        }
        using Running next = new(_folder);
        next.App.Start();
        next.App.Greet();
        Assert.Equal(MeterApp.WelcomeTextMoved, next.App.Welcome!.Copy.Line);
    });

    /// <summary>Where the person left it: at the next start, and when it is first shown after a start without it.</summary>
    [Theory]
    [InlineData("TopRight", true)]
    [InlineData("TopRight", false)]
    [InlineData("BottomLeft", true)]
    public void TheMeterComesBackWhereItWasLeft(string corner, bool shown) => Sta.Run(() =>
    {
        ScreenArea left;
        using (Running first = new(_folder))
        {
            first.App.Start();
            Looks.Settle(first.App.Window);
            first.App.Window.MoveTo(Enum.Parse<Corner>(corner));
            left = WindowsScreens.AreaOf(first.App.Window.Handle)!.Value;
        }
        for (int start = 0; start < 2; start++)
        {
            using Running next = new(_folder, settings => settings.ShowMeter = shown);
            next.App.Start();
            if (!shown) { next.App.ShowMeter(); }
            Looks.Settle(next.App.Window);
            Assert.Equal(left, WindowsScreens.AreaOf(next.App.Window.Handle)!.Value);
        }
    });

    [Fact]
    public void AMeterLeftOnAScreenThatIsGoneOpensAtTheBottomRight() => Sta.Run(() =>
    {
        ScreenArea designed;
        string file = Path.Combine(_folder, "windows.json");
        using (Running first = new(_folder))
        {
            first.App.Start();
            Looks.Settle(first.App.Window);
            designed = WindowsScreens.AreaOf(first.App.Window.Handle)!.Value;
        }
        File.WriteAllText(file, """{ "version": 1, "windows": { "meter": { "left": -20000, "top": 100, "right": -19363, "bottom": 310, "maximized": false } } }""");
        using Running next = new(_folder);
        next.App.Start();
        Looks.Settle(next.App.Window);
        Assert.Equal(designed, WindowsScreens.AreaOf(next.App.Window.Handle)!.Value);
        Assert.True(next.App.Window.HadNoPlace);
    });

    [Theory]
    [InlineData("Settings")]
    [InlineData("About")]
    public void TheOtherWindowsComeBackWhereTheyWereLeft(string name) => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        ScreenArea left = Opened(leave: true);
        Assert.Equal(left, Opened(leave: false));

        ScreenArea Opened(bool leave)
        {
            if (name == "Settings") { malp.App.OpenSettings(); } else { malp.App.OpenAbout(); }
            Window window = name == "Settings" ? malp.App.Settings! : malp.App.About!;
            Looks.Settle(window);
            nint handle = new System.Windows.Interop.WindowInteropHelper(window).Handle;
            if (leave) { Corners.Move(handle, 1, Corner.BottomRight); }
            ScreenArea area = WindowsScreens.AreaOf(handle)!.Value;
            window.Close();
            return area;
        }
    });

    [Fact]
    public void TheWelcomeOpensInTheMiddle() => Sta.Run(() =>
    {
        using Running malp = new(_folder);
        malp.App.Start();
        malp.App.Greet();
        ConfirmWindow note = malp.App.Welcome!;
        Looks.Settle(note);
        nint handle = new System.Windows.Interop.WindowInteropHelper(note).Handle;
        (ScreenArea area, ScreenArea work) = (WindowsScreens.AreaOf(handle)!.Value, WindowsScreens.WorkArea(handle)!.Value);
        Assert.InRange(area.Left + area.Right - work.Left - work.Right, -4, 4);
        Assert.InRange(area.Top + area.Bottom - work.Top - work.Bottom, -4, 4);
    });

    [Fact]
    public void TheWelcomeIsDrawn() => Pictures.Draw("welcome", ["note", "note-moved"], static (state, mode, draw) =>
    {
        ConfirmWindow note = ConfirmWindow.Notice("MALP", MeterApp.WelcomeTitle, state == "note" ? MeterApp.WelcomeText : MeterApp.WelcomeTextMoved, null);
        BrandTheme.Use(note, mode);
        Looks.ShowOutOfSight(note);
        draw(note);
        note.Close();
    });

    [Theory]
    [InlineData("the meter is hidden")]
    [InlineData("Settings are open")]
    [InlineData("a full-screen app is in front")]
    [InlineData("the settings file cannot be read")]
    public void TheWelcomeWaitsWhen(string reason) => Sta.Run(() =>
    {
        if (reason == "the settings file cannot be read") { File.WriteAllText(Path.Combine(_folder, "settings.json"), "{ not json"); }
        ScreenArea all = new(0, 0, 1920, 1080);
        using Running malp = new(_folder, settings => settings.ShowMeter = reason != "the meter is hidden",
            front: reason == "a full-screen app is in front" ? new FrontWindow(1, "Game", false, all, 1, all, false) : null);
        malp.App.Start();
        if (reason == "Settings are open") { malp.App.OpenSettings(); }
        malp.App.Greet();
        Assert.Null(malp.App.Welcome);
        Assert.False(malp.Settings.WelcomeShown);   // so the next start shows it
    });

    private static void Choose(ContextMenu menu, string words) =>
        menu.Items.OfType<MenuItem>().Single(item => (string)item.Header == words).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

    private static MeterReading Reading(double down, double up) => new("a", "Ethernet", true, down, up, 5e9, 4e8, [down], [up]);

    /// <summary>MALP without Windows' tray, network or the person's own files.</summary>
    private sealed class Running : IDisposable
    {
        private readonly IDisposable _places, _still, _theme;
        private readonly MeterTray _tray;

        public Running(string folder, Action<MeterSettings>? set = null, IAdapterCounters? counters = null, FrontWindow? front = null)
        {
            (_places, _still, _theme) = (Placement.UseFile(Path.Combine(folder, "windows.json")), MotionPreference.Force(true), BrandTheme.Force(BrandMode.Light));
            Settings = new MeterSettings(folder);
            Settings.Load();
            set?.Invoke(Settings);
            MeterWindow window = new(static () => false);
            BrandTheme.Use(window, BrandMode.Light);
            App = new MeterApp(Settings, window, counters ?? new NoAdapters(), new Screens(front), static (_, _) => { });
            Host = new MeterHost(App);
            Host.Closing += OnClosing;
            App.Tray = _tray = new MeterTray(Icon, App.SwitchMeter, App.ShowMeter, () => App.MakeMenu(App.Close), static () => new TrayLook(false, false, default, default, 16));
        }

        public MeterSettings Settings { get; }

        public MeterApp App { get; }

        public MeterHost Host { get; }

        public FakeIcon Icon { get; } = new();

        public int Closings { get; private set; }

        /// <summary>For a test with a real shell: a close is answered there and not here.</summary>
        public void LeaveClosingToTheShell() => Host.Closing -= OnClosing;

        public void Dispose()
        {
            App.Dispose();
            _tray.Dispose();
            Host.Closing -= OnClosing;
            App.Window.Close();
            _theme.Dispose();
            _still.Dispose();
            _places.Dispose();
        }

        // as the family's shell does it
        private void OnClosing(CancelEventArgs closing)
        {
            Closings++;
            closing.Cancel = true;
            Host.Hide();
        }
    }

    private sealed class NoAdapters : IAdapterCounters
    {
        public IReadOnlyList<Adapter> List() => [];

        public ByteCounts? Read(string id) => null;
    }

    /// <summary>Two that are up, with the traffic on the first.</summary>
    private sealed class TwoAdapters : IAdapterCounters
    {
        private long _bytes;

        public IReadOnlyList<Adapter> List() => [new("one", "Ethernet", true), new("two", "Wi-Fi", true)];

        public ByteCounts? Read(string id) => id == "one" ? new(_bytes += 1_000_000, 0) : new(0, 0);
    }

    private sealed class Screens(FrontWindow? front) : IScreens
    {
        public FrontWindow? Front() => front;

        public nint MonitorOf(nint window) => 1;
    }
}

internal sealed class FakeIcon : ITrayIcon
{
    public event Action? Clicked;

    public event Action? KeyPressed;

    public event Action? NotificationClicked;

    public Func<ContextMenu>? MakeMenu { get; set; }

    public string Tip { get; private set; } = "";

    public string Said { get; private set; } = "";

    public int Pictures { get; private set; }

    public bool There { get; private set; }

    public void Click() => Clicked?.Invoke();

    public void Press() => KeyPressed?.Invoke();

    public void ClickNotification() => NotificationClicked?.Invoke();

    public void Show() => There = true;

    public void SetToolTip(string text) => Tip = text;

    public void SetIcon(System.Drawing.Icon icon) => Pictures++;

    public void Notify(string text) => Said = text;

    public void Dispose() => There = false;
}
