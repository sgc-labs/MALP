// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using MALP.App.Meter;
using MALP.App.Tray;
using Sgc.Core;
using Sgc.Shell;

namespace MALP.App;

/// <summary>
/// The running meter: takes each reading to the widget, the icon and the speed alert, and answers the menu, the shortcut and a click on the icon.
/// Everything here runs on the window's thread; only the counters are read elsewhere.
/// </summary>
internal sealed class MeterApp : IDisposable
{
    internal const string ShortcutTaken = "Another app was using Ctrl+Alt+Shift+M when MALP started";
    internal const string WelcomeTitle = "Welcome to MALP";
    internal const string WelcomeText = "Right-click the meter at the bottom right for its menu.";
    internal const string WelcomeTextMoved = "Right-click the meter for its menu.";
    internal const string SettingsUnread = "MALP could not read its settings file. Changes are not saved.";

    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    private readonly MeterSettings _settings;
    private readonly IScreens _screens;
    private readonly WindowOrder _order;
    private readonly MeterPresence _presence;
    private readonly MeterSampler _sampler;
    private readonly MeterTimer _timer;
    private readonly Action<string, Exception> _logError;
    private readonly RateFigure _down = new(), _up = new();
    private readonly SpeedAlert _alert = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private volatile string _adapter;
    private string _unit;
    private MeterReading? _reading;
    private HotKey? _shortcut;
    private bool _started, _ended, _iconTurn;

    public MeterApp(MeterSettings settings, MeterWindow window, IAdapterCounters counters, IScreens screens, Action<string, Exception> logError)
    {
        (_settings, Window, _screens, _logError, _adapter, _unit) = (settings, window, screens, logError, settings.Adapter, settings.Unit);
        Draw();
        _order = new WindowOrder(window);
        _presence = new MeterPresence(window, new WindowLayer(_order), new FullScreenAside(screens), settings);
        _sampler = new MeterSampler(counters);
        _timer = new MeterTimer(_sampler, () => _adapter, logError);
        _timer.Sampled += reading => window.Dispatcher.BeginInvoke(() => Take(reading));
        window.Pressed += _presence.Pressed;
        window.LeftFront += _presence.FrontChanged;
        window.MakeMenu = () => MakeMenu(Close);
    }

    public MeterWindow Window { get; }

    /// <summary>The Settings window, while it is open.</summary>
    public SettingsWindow? Settings { get; private set; }

    /// <summary>The About window, while it is open.</summary>
    public AboutWindow? About { get; private set; }

    /// <summary>The first-run note, while it is open.</summary>
    public ConfirmWindow? Welcome { get; private set; }

    /// <summary>The icon by the clock, once there is one.</summary>
    public MeterTray? Tray { get; set; }

    /// <summary>Closes MALP, for the widget's own menu.</summary>
    public Action Close { get; set; } = static () => { };

    /// <summary>Shows the meter if the person left it shown, starts reading, and takes the shortcut.</summary>
    public void Start()
    {
        _started = true;
        _presence.Start();
        _timer.Start();
        _shortcut = new HotKey(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift, Key.M, OnShortcut);
        _settings.SaveTried += Tell;
        Tell();
    }

    /// <summary>
    /// The first-run note, once ever. It waits for the next start when it would come over something else, and it is not a dialog: that would switch off the meter it speaks of.
    /// The meter comes to the front with it, and again when it closes, because other windows may cover its place.
    /// </summary>
    public void Greet()
    {
        if (_ended || _settings.WelcomeShown || _settings.Unread || !Window.IsVisible || Settings is not null
            || FullScreenAside.MonitorTaken(_screens.Front(), Environment.ProcessId) is not null) { return; }
        _settings.WelcomeShown = true;
        _ = _settings.Save();
        _presence.Show();
        Welcome = ConfirmWindow.Notice("MALP", WelcomeTitle, Window.HadNoPlace ? WelcomeText : WelcomeTextMoved, null);
        Welcome.ShowInTaskbar = true;   // it has no window to stay in front of
        Welcome.WindowStartupLocation = WindowStartupLocation.CenterScreen;   // the shared window asks for this too late, once Windows has placed it
        Welcome.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((_, e) =>
        {
            if (e.OriginalSource is Button) { Welcome?.Close(); }   // its button closes a dialog only; a scroll bar is made of buttons of another kind
        }));
        Welcome.Closed += (_, _) =>
        {
            Welcome = null;
            if (!_ended && _settings.ShowMeter && Window.IsVisible) { _presence.Show(); }   // when MALP closes, the meter has gone before the note
        };
        Welcome.Show();
    }

    public void ShowMeter()
    {
        if (_started) { _presence.Show(); }
    }

    public void HideMeter() => _presence.Hide();

    /// <summary>A click on the icon.</summary>
    public void SwitchMeter() => _presence.Switch();

    public ContextMenu MakeMenu(Action close)
    {
        bool shown = _settings.ShowMeter;
        // hidden through its close, so that its place is saved and the shell can say where it went
        return Menus.ForMeter(shown, shown ? Window.Close : ShowMeter, OpenSettings, OpenAbout, close);
    }

    /// <summary>Opens the settings, or brings them forward when they are open.</summary>
    public void OpenSettings()
    {
        if (_ended) { return; }
        if (Settings is { } open) { BringForward(open); return; }
        Settings = new SettingsWindow(_settings, () => _sampler.Adapters, SettingsChanged, Window.MoveTo);
        Settings.Closed += (_, _) => Settings = null;
        Settings.Show();
    }

    /// <summary>Opens About, or brings it forward when it is open.</summary>
    public void OpenAbout()
    {
        if (_ended) { return; }
        if (About is { } open) { BringForward(open); return; }
        About = new AboutWindow(AsThePerson.Start, AppContext.BaseDirectory, _logError);
        About.Closed += (_, _) => About = null;
        About.Show();
    }

    /// <summary>The theme or high contrast changed.</summary>
    public void RefreshLook()
    {
        Window.RefreshLook();
        Settings?.RefreshLook();
        About?.RefreshLook();
    }

    /// <summary>The screens or the taskbar changed.</summary>
    public void KeepInView() => Corners.KeepInside(Window.Handle);

    /// <summary>One reading, on the window's thread.</summary>
    internal void Take(MeterReading reading)
    {
        if (_ended) { return; }
        _reading = reading;
        double seconds = MeterSampler.Interval.TotalSeconds;
        RateShow down = _down.Read(reading.Down, _settings.Unit, seconds), up = _up.Read(reading.Up, _settings.Unit, seconds);
        Window.Show(new MeterFace(reading, down, up, _settings.Unit, _settings.SeparateScales));
        if (_alert.Sample(reading.Down, reading.Up, _settings.AlertBytesPerSecond, Window.IsVisible, _clock.Elapsed)) { Window.FlashNow(); }
        _presence.Check();
        Settings?.Refresh();
        _iconTurn = !_iconTurn;   // the icon's words change once a second
        if (_iconTurn) { Tray?.Show(reading.Connected, down, up); }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_ended) { return; }
        _ended = true;
        _settings.SaveTried -= Tell;
        Settings?.Close();
        About?.Close();
        Welcome?.Close();
        _ = _timer.DisposeAsync().AsTask().Wait(LongestWait);
        _shortcut?.Dispose();
        _order.Dispose();
    }

    private static void BringForward(Window open)
    {
        if (open.WindowState == WindowState.Minimized) { open.WindowState = WindowState.Normal; }
        _ = open.Activate();
    }

    private void Tell() =>
        Window.Notice = string.Join(Environment.NewLine, ((string[])[_shortcut is { Registered: false } ? ShortcutTaken : "", _settings.Unread ? SettingsUnread : ""]).Where(static line => line.Length > 0));

    private void SettingsChanged()
    {
        _adapter = _settings.Adapter;
        if (_settings.Unit != _unit)
        {
            _unit = _settings.Unit;
            _down.Reset();
            _up.Reset();
        }
        _presence.SettingsChanged();
        Draw();
    }

    // the meter again with the reading it has, which has already counted towards the next unit
    private void Draw()
    {
        RateShow Figure(RateFigure figure, double? rate) => rate is { } now ? figure.Read(now, _settings.Unit, seconds: 0) : figure.ReadAll([], _settings.Unit);
        Window.Show(new MeterFace(_reading, Figure(_down, _reading?.Down), Figure(_up, _reading?.Up), _settings.Unit, _settings.SeparateScales));
    }

    private void OnShortcut()
    {
        if (Window.MenuIsOpen) { Window.CloseMenu(); return; }
        _presence.Show();
        Window.OpenMenu(atPointer: false);
    }
}
