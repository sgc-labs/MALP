// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MALP.App.Meter;
using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Tests;

/// <summary>The Settings window: each choice takes effect and is saved as it is made, and a wrong number is said and not used.</summary>
[Trait("Tier", "Window")]
public sealed class SettingsWindowTests : IDisposable
{
    private static readonly Adapter[] s_adapters = [new("one", "Ethernet", true), new("two", "Wi-Fi", true)];

    private readonly string _folder = Directory.CreateTempSubdirectory("malp-settings-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void EachChoiceIsSavedAndPutIntoEffectAtOnce() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        SettingsWindow window = open.Window;
        Assert.Equal((SettingsWindow.Busiest, "Automatic in bits", "Off"), (window.AAdapter.Words, window.AUnit.Words, window.AAlert.Words));

        Choose(window.AAdapter, "Wi-Fi");
        Choose(window.AUnit, "Mbps (megabits)");
        Choose(window.AAlert, "100 Mbps");
        window.ASeparate.IsChecked = true;
        window.AOnTop.IsChecked = true;
        window.AAside.IsChecked = false;

        Assert.Equal(6, open.Changes);
        Assert.Equal(("Wi-Fi", "Mbps", "100 Mbps"), (window.AAdapter.Words, window.AUnit.Words, window.AAlert.Words));
        MeterSettings kept = new(_folder);
        kept.Load();
        Assert.Equal(("two", "Mbps", 12.5e6, true, true, false), (kept.Adapter, kept.Unit, kept.AlertBytesPerSecond, kept.SeparateScales, kept.KeepOnTop, kept.HideOverFullScreen));
        Choose(window.AAlert, "Off");
        Assert.Equal(0, open.Settings.AlertBytesPerSecond);
    });

    [Fact]
    public void TheMenusTickWhatIsInUse() => Sta.Run(() =>
    {
        using Open open = new(_folder, static settings => settings.AlertBytesPerSecond = 12.5e6);
        Assert.Equal("Busiest (automatic)*|Ethernet|Wi-Fi", Menu(open.Window.AAdapter));
        Assert.Equal("Automatic in bits (kbps to Gbps)*|Automatic in bytes (KB/s to GB/s)|Mbps (megabits)|MB/s (megabytes)|KB/s (kilobytes)", Menu(open.Window.AUnit));
        Assert.Equal("Off|10 Mbps|50 Mbps|100 Mbps*|500 Mbps|Custom", Menu(open.Window.AAlert));
        Assert.Equal("Top left|Top right|Bottom left|Bottom right", Menu(open.Window.ACorner));
        Assert.All(open.Window.ACorner.Choices(), static c => Assert.Null(c.Chosen));   // a command, with nothing to tick
        foreach (string unit in MeterSettings.Units)
        {
            open.Settings.Unit = unit;
            _ = Assert.Single(open.Window.AUnit.Choices(), static c => c.Chosen == true);
        }
    });

    [Fact]
    public void ACustomSpeedIsTakenAsItIsTyped() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        SettingsWindow window = open.Window;
        Assert.Equal(Visibility.Collapsed, window.ACustomRow.Visibility);
        Choose(window.AAlert, "Custom");
        Assert.Equal(("Custom", "50", "Mbps", Visibility.Visible), (window.AAlert.Words, window.ACustom.Text, window.ACustomUnit.Text, window.ACustomRow.Visibility));

        window.ACustom.Text = (2.5).ToString(CultureInfo.CurrentCulture);
        Assert.Equal(312_500, open.Settings.AlertBytesPerSecond, 3);
        window.ACustom.Text = "100";   // one that is offered too: the box stays while it is being typed in
        Assert.Equal((12.5e6, "Custom"), (open.Settings.AlertBytesPerSecond, window.AAlert.Words));
        Assert.Equal(Visibility.Collapsed, window.ACustomError.Visibility);
    });

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("fast")]
    [InlineData("1e5")]
    public void ANumberThatCannotBeUsedIsSaidAndNotUsed(string typed) => Sta.Run(() =>
    {
        using Open open = new(_folder, static settings => settings.AlertBytesPerSecond = 5e6);
        SettingsWindow window = open.Window;
        Assert.Equal(("Custom", "40"), (window.AAlert.Words, window.ACustom.Text));
        window.ACustom.Text = typed;
        Assert.Equal((Visibility.Visible, SettingsWindow.NotASpeed, true), (window.ACustomError.Visibility, window.ACustomErrorText.Text, InputError.GetHasError(window.ACustom)));
        Assert.Equal(5e6, open.Settings.AlertBytesPerSecond);

        window.ACustom.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, 0, window.ACustom, window.AClose) { RoutedEvent = Keyboard.LostKeyboardFocusEvent });
        Assert.Equal(("40", Visibility.Collapsed, false), (window.ACustom.Text, window.ACustomError.Visibility, InputError.GetHasError(window.ACustom)));
    });

    [Fact]
    public void AnotherUnitKeepsTheSameAlertSpeed() => Sta.Run(() =>
    {
        using Open open = new(_folder, static settings => settings.AlertBytesPerSecond = 12.5e6);
        SettingsWindow window = open.Window;
        Assert.Equal("100 Mbps", window.AAlert.Words);
        Choose(window.AUnit, "MB/s (megabytes)");
        Assert.Equal((12.5e6, "Custom", (12.5).ToString(CultureInfo.CurrentCulture), "MB/s"), (open.Settings.AlertBytesPerSecond, window.AAlert.Words, window.ACustom.Text, window.ACustomUnit.Text));
        Choose(window.AUnit, "Mbps (megabits)");
        Assert.Equal((12.5e6, "100 Mbps", Visibility.Collapsed), (open.Settings.AlertBytesPerSecond, window.AAlert.Words, window.ACustomRow.Visibility));
    });

    [Fact]
    public void AChosenAdapterThatIsAwayIsKeptAndNamedWhenItIsBack() => Sta.Run(() =>
    {
        using Open open = new(_folder, static settings => settings.Adapter = "three");
        Assert.Equal(SettingsWindow.NotConnected, open.Window.AAdapter.Words);
        Assert.Equal("Busiest (automatic)|Ethernet|Wi-Fi|Not connected*", Menu(open.Window.AAdapter));

        open.Adapters = [.. s_adapters, new("three", "Work_VPN", true)];
        open.Window.Refresh();
        Assert.Equal("Work_VPN", open.Window.AAdapter.Words);
        Assert.Equal("Busiest (automatic)|Ethernet|Wi-Fi|Work_VPN*", Menu(open.Window.AAdapter));
    });

    [Fact]
    public void HidingForAFullScreenAppIsOfferedOnlyToAMeterKeptOnTop() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        Assert.Equal(Visibility.Collapsed, open.Window.AAsideRow.Visibility);
        open.Window.AOnTop.IsChecked = true;
        Assert.Equal((Visibility.Visible, true), (open.Window.AAsideRow.Visibility, open.Window.AAside.IsChecked));
    });

    [Fact]
    public void ACornerMovesTheMeterAndChangesNoSetting() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        Choose(open.Window.ACorner, "Top right");
        Assert.Equal((Corner.TopRight, 0, "Choose"), (open.Moved, open.Changes, open.Window.ACorner.Words));
    });

    [Fact]
    public void AChangeThatCannotBeSavedIsSaidUntilOneIs() => Sta.Run(() =>
    {
        List<UIElement> told = [];
        using IDisposable watch = Forced.Told(told);
        using Open open = new(_folder);
        open.Window.ASeparate.IsChecked = true;
        Assert.Equal(Visibility.Collapsed, open.Window.ANotSaved.Visibility);
        using (new FileStream(PrivacySwitch.SettingsPath(_folder), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            open.Window.ASeparate.IsChecked = false;
            Assert.Equal((Visibility.Visible, SettingsWindow.NotSaved), (open.Window.ANotSaved.Visibility, open.Window.ANotSavedText.Text));
            Assert.False(open.Settings.SeparateScales);
            open.Window.ASeparate.IsChecked = true;
            Assert.Equal(1, told.Count(said => said == open.Window.ANotSavedText));   // once, however many choices follow
        }
        open.Window.ASeparate.IsChecked = false;
        Assert.Equal(Visibility.Collapsed, open.Window.ANotSaved.Visibility);

        using (new FileStream(PrivacySwitch.SettingsPath(_folder), FileMode.Open, FileAccess.Read, FileShare.None)) { open.Window.ASeparate.IsChecked = true; }
        Assert.Equal(2, told.Count(said => said == open.Window.ANotSavedText));   // the same words again are still told
    });

    /// <summary>Hiding and showing the meter saves the settings too, with this window open or shut.</summary>
    [Fact]
    public void WhetherTheChoicesAreSavedStaysTrueWhenSomethingElseSaves() => Sta.Run(() =>
    {
        Assert.True(new MeterSettings(_folder).Save());
        using Open open = new(_folder, settings =>
        {
            using FileStream held = new(PrivacySwitch.SettingsPath(_folder), FileMode.Open, FileAccess.Read, FileShare.None);
            Assert.False(settings.Save());
        });
        Assert.Equal((Visibility.Visible, SettingsWindow.NotSaved), (open.Window.ANotSaved.Visibility, open.Window.ANotSavedText.Text));
        Assert.True(open.Settings.Save());
        open.Window.Refresh();
        Assert.Equal(Visibility.Collapsed, open.Window.ANotSaved.Visibility);
    });

    [Fact]
    public void AChoiceIsMadeInTheMenuThatTheDownKeyOpens() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        ChoiceButton button = open.Window.AUnit;
        _ = button.Focus();
        _ = Looks.Press(open.Window, Key.Down);
        MenuItem[] items = [.. button.Menu!.Items.OfType<MenuItem>()];
        Assert.Equal(button.Choices().Select(static c => (c.Words, c.Chosen == true)), items.Select(static item => ((string)item.Header, item.IsChecked)));
        items[^1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(("KB/s", "KB/s"), (open.Settings.Unit, button.Words));

        button.Menu.IsOpen = false;
        Assert.True(Sta.Until(() => button.Menu is null));
        open.Window.ACorner.Open();
        Assert.All(open.Window.ACorner.Menu!.Items.OfType<MenuItem>(), static item => Assert.False(item.IsCheckable));
        open.Window.ACorner.Menu.IsOpen = false;
    });

    [Fact]
    public void AFileThatCannotBeReadIsSaidFromTheStart() => Sta.Run(() =>
    {
        File.WriteAllText(PrivacySwitch.SettingsPath(_folder), "{ not json");
        using Open open = new(_folder);
        Assert.Equal((Visibility.Visible, MeterApp.SettingsUnread), (open.Window.ANotSaved.Visibility, open.Window.ANotSavedText.Text));
        open.Window.ASeparate.IsChecked = true;
        Assert.Equal((Visibility.Visible, MeterApp.SettingsUnread), (open.Window.ANotSaved.Visibility, open.Window.ANotSavedText.Text));
        Assert.Equal("{ not json", File.ReadAllText(PrivacySwitch.SettingsPath(_folder)));
    });

    [Theory]
    [InlineData(Key.Escape)]
    [InlineData(Key.Enter)]
    public void EscapeAndEnterCloseIt(Key key) => Sta.Run(() =>
    {
        using Open open = new(_folder);
        bool closed = false;
        open.Window.Closed += (_, _) => closed = true;
        _ = open.Window.ASeparate.Focus();
        _ = Looks.Press(open.Window, key);
        Assert.True(Sta.Until(() => closed));
    });

    [Fact]
    public void AChoiceIsAButtonThatOpens() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        ChoiceButton button = open.Window.AUnit;
        AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(button);
        IExpandCollapseProvider opens = (IExpandCollapseProvider)peer.GetPattern(PatternInterface.ExpandCollapse);
        Assert.Equal(("Units, Automatic in bits", "Small b is bits, capital B is bytes. 1 byte is 8 bits.", System.Windows.Automation.ExpandCollapseState.Collapsed), (peer.GetName(), peer.GetHelpText(), opens.ExpandCollapseState));
        opens.Expand();
        Assert.True(Sta.Until(() => button.Menu is { IsOpen: true }));
        Assert.Equal(System.Windows.Automation.ExpandCollapseState.Expanded, opens.ExpandCollapseState);
        opens.Collapse();
        Assert.True(Sta.Until(() => button.Menu is null));
    });

    /// <summary>A small window to glance through: what it may say is counted.</summary>
    [Fact]
    public void ItStaysShort() => Sta.Run(() =>
    {
        using Open open = new(_folder, static settings => (settings.KeepOnTop, settings.AlertBytesPerSecond) = (true, 5e6));
        string said = string.Join(' ', Looks.Walk(open.Window).OfType<TextBlock>().Where(static text => text.IsVisible).Select(static text => text.Text));
        int words = said.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        Assert.InRange(words, 40, 75);
        Assert.DoesNotContain("please", said, StringComparison.OrdinalIgnoreCase);
    });

    /// <summary>Draws the window in each look for a person to see, when MALP_DESIGN_OUT names a folder.</summary>
    [Fact]
    public void ThePicturesAreDrawn()
    {
        if (Environment.GetEnvironmentVariable("MALP_DESIGN_OUT") is not { Length: > 0 } folder) { return; }
        _ = Directory.CreateDirectory(folder);
        foreach (BrandMode mode in Enum.GetValues<BrandMode>())
        {
            foreach ((int text, double scale) in ((int, double)[])[(100, 1), (100, 1.5), (225, 1)])
            {
                foreach (string state in (string[])["plain", "all"])
                {
                    Sta.Run(() =>
                    {
                        using IDisposable size = Forced.TextSize(text);
                        using Open open = new(_folder, settings => (settings.KeepOnTop, settings.AlertBytesPerSecond, settings.SeparateScales) = (state == "all", state == "all" ? 5e6 : 0, state == "all"), mode);
                        if (state == "all") { open.Window.ACustom.Text = "0"; }
                        Looks.Settle(open.Window);
                        PngBitmapEncoder png = new() { Frames = { BitmapFrame.Create(Looks.Picture(open.Window, scale, mode == BrandMode.Light ? Color.FromRgb(0xF3, 0xF3, 0xF3) : mode == BrandMode.Dark ? Color.FromRgb(0x20, 0x20, 0x20) : Colors.Black)) } };
                        using FileStream file = File.Create(Path.Combine(folder, $"settings-{state}-{mode}-{scale * 100}-text{text}.png".ToLowerInvariant()));
                        png.Save(file);
                    });
                }
            }
        }
    }

    private static string Menu(ChoiceButton button) => string.Join("|", button.Choices().Select(static c => c.Words + (c.Chosen == true ? "*" : "")));

    private static void Choose(ChoiceButton button, string words) => Assert.Single(button.Choices(), c => c.Words == words).Choose();

    private sealed class Open : IDisposable
    {
        private readonly IDisposable _places, _still, _theme;

        public Open(string folder, Action<MeterSettings>? set = null, BrandMode mode = BrandMode.Light)
        {
            (_places, _still, _theme) = (Forced.Places(Path.Combine(folder, "windows.json")), Forced.Still(true), Forced.Theme(mode));
            Settings = new MeterSettings(folder);
            Settings.Load();
            set?.Invoke(Settings);
            Window = new SettingsWindow(Settings, () => Adapters, () => Changes++, corner => Moved = corner);
            BrandTheme.Use(Window, mode);
            Looks.ShowOutOfSight(Window);
            Looks.Settle(Window);
        }

        public MeterSettings Settings { get; }

        public SettingsWindow Window { get; }

        public IReadOnlyList<Adapter> Adapters { get; set; } = s_adapters;

        public int Changes { get; private set; }

        public Corner? Moved { get; private set; }

        public void Dispose()
        {
            Window.Close();
            _theme.Dispose();
            _still.Dispose();
            _places.Dispose();
        }
    }
}
