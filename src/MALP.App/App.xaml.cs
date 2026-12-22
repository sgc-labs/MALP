// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using MALP.App.Meter;
using MALP.App.Tray;
using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App;

/// <summary>MALP: one copy for each person, a meter on the desktop and an icon by the clock.</summary>
public partial class App : Application, IDisposable
{
    /// <summary>What the icon says the first time the meter is hidden from its menu.</summary>
    internal const string StillRunning = "MALP is still running. Click its icon by the clock to show the meter.";

    private const string Name = "MALP";

    private UnexpectedErrors? _errors;
    private IDisposable? _look;
    private MeterApp? _meter;
    private AppShell<MeterHost>? _shell;

    /// <inheritdoc/>
    protected override void OnStartup(StartupEventArgs e)
    {
        AppIdentity.Name = Name;
        base.OnStartup(e);
        ErrorLog log = new(ErrorLog.AppDirFor(Name));
        _errors = UnexpectedErrors.Install(Dispatcher, log, text => _shell?.Say(text));
        // half started, it would run unseen and keep the next one from opening
        if (!_errors.Start(() => Open(e.Args, log), text => { Stop(_shell, _meter); ConfirmWindow.Tell(Name, null, text); })) { Shutdown(1); }
    }

    /// <summary>Stops reading, takes the icon away and lets another copy open. From here a window that closes is MALP ending, not the person hiding the meter.</summary>
    internal static void Stop(AppShell<MeterHost>? shell, MeterApp? meter)
    {
        shell?.OnSessionEnding();
        meter?.Dispose();
        shell?.Dispose();
    }

    private void Open(string[] args, ErrorLog log)
    {
        TextScale.Watch();
        Placement.Use(Name);
        MeterSettings settings = new(log.AppDir, log.Write);
        _look = BrandTheme.FollowWhile(Resources, _ => _meter?.RefreshLook());
        _shell = new AppShell<MeterHost>(new ShellParts<MeterHost>(
            (show, close) => SingleInstance.TryAcquire("SGCLabs.MALP", () => Dispatcher.BeginInvoke(show), () => Dispatcher.BeginInvoke(close)),
            () =>
            {
                settings.Load();
                _meter = new MeterApp(settings, new MeterWindow(), new WindowsAdapterCounters(), new WindowsScreens(), log.Write);
                return new MeterHost(_meter);
            },
            shell => _meter!.Tray = new MeterTray(new ShellTrayIcon(), _meter.SwitchMeter, _meter.ShowMeter, () => _meter.MakeMenu(shell.CloseApp)),
            changed => new LookWatcher(Dispatcher, changed + (() => _meter?.KeepInView())),
            () => { },
            Shutdown,
            StillRunning));
        SessionEnding += (_, _) => _shell.OnSessionEnding();
        if (!_shell.Start(args)) { Shutdown(); return; }
        _meter!.Close = _shell.CloseApp;
        _meter.Start();
        if (!AppShell.StartsInTray(args)) { _meter.Greet(); }
    }

    /// <inheritdoc/>
    protected override void OnExit(ExitEventArgs e)
    {
        Dispose();
        base.OnExit(e);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Stop(_shell, _meter);
        _look?.Dispose();
        _errors?.Dispose();
        (_meter, _shell, _look, _errors) = (null, null, null, null);
        GC.SuppressFinalize(this);
    }
}
