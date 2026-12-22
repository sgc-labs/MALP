// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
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
    internal const string SettingsUnread = "MALP could not read its settings file. Changes are not saved.";

    private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(1);

    private readonly MeterSettings _settings;
    private readonly WindowOrder _order;
    private readonly MeterPresence _presence;
    private readonly MeterTimer _timer;
    private readonly RateFigure _down = new(), _up = new();
    private readonly SpeedAlert _alert = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private volatile string _adapter;
    private MeterReading? _reading;
    private HotKey? _shortcut;
    private bool _started, _ended, _iconTurn;

    public MeterApp(MeterSettings settings, MeterWindow window, IAdapterCounters counters, IScreens screens, Action<string, Exception> logError)
    {
        (_settings, Window, _adapter) = (settings, window, settings.Adapter);
        Draw();
        _ = new WindowInteropHelper(window).EnsureHandle();   // its saved place is put back here, before it is ever shown
        _order = new WindowOrder(window);
        _presence = new MeterPresence(window, new WindowLayer(_order), new FullScreenAside(screens), settings);
        _timer = new MeterTimer(new MeterSampler(counters), () => _adapter, logError);
        _timer.Sampled += reading => window.Dispatcher.BeginInvoke(() => Take(reading));
        window.Pressed += _presence.Pressed;
        window.LeftFront += _presence.FrontChanged;
        window.MakeMenu = () => MakeMenu(Close);
    }

    public MeterWindow Window { get; }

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
        Window.Notice = string.Join(Environment.NewLine, ((string[])[_shortcut.Registered ? "" : ShortcutTaken, _settings.Unreadable.Length > 0 ? SettingsUnread : ""]).Where(static line => line.Length > 0));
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
        return MeterMenu.Make(shown, shown ? Window.Close : ShowMeter, close);
    }

    /// <summary>The theme or high contrast changed.</summary>
    public void RefreshLook() => Window.RefreshLook();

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
        _iconTurn = !_iconTurn;   // the icon's words change once a second
        if (_iconTurn) { Tray?.Show(reading.Connected, down, up); }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_ended) { return; }
        _ended = true;
        _ = _timer.DisposeAsync().AsTask().Wait(LongestWait);
        _shortcut?.Dispose();
        _order.Dispose();
    }

    // the meter again with the reading it has, after a setting changed
    private void Draw()
    {
        RateShow Figure(RateFigure figure, double? rate) => rate is { } now ? figure.Read(now, _settings.Unit) : figure.ReadAll([], _settings.Unit);
        Window.Show(new MeterFace(_reading, Figure(_down, _reading?.Down), Figure(_up, _reading?.Up), _settings.Unit, _settings.SeparateScales));
    }

    private void OnShortcut()
    {
        if (Window.MenuIsOpen) { Window.CloseMenu(); return; }
        _presence.Show();
        Window.OpenMenu(atPointer: false);
    }
}
