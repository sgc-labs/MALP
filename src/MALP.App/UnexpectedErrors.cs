// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows.Threading;
using Sgc.Core;

namespace MALP.App;

/// <summary>The last resort: an error nobody expected goes to the error log and does not end MALP. The person is told once.</summary>
internal sealed class UnexpectedErrors : IDisposable
{
    internal const string Notice = "MALP hit a problem and carried on. If this keeps happening, close it from its menu and open it again.";
    internal const string NotStarted = "MALP could not start. Open it again. If that does not help, restart your PC.";

    private readonly Dispatcher _window;
    private readonly ErrorLog _log;
    private readonly Action<string> _say;
    private int _told;

    private UnexpectedErrors(Dispatcher window, ErrorLog log, Action<string> say)
    {
        (_window, _log, _say) = (window, log, say);
        _window.UnhandledException += OnWindowError;
        TaskScheduler.UnobservedTaskException += OnTaskError;
    }

    /// <summary>Starts catching. <paramref name="say"/> is called on the window's thread.</summary>
    public static UnexpectedErrors Install(Dispatcher window, ErrorLog log, Action<string> say) => new(window, log, say);

    /// <summary>Opens MALP. When that fails, it goes to the error log and the person is told. False says that MALP must end.</summary>
    public bool Start(Action open, Action<string> tell)
    {
        try
        {
            open();
            return true;
        }
        catch (Exception e) when (e is not OutOfMemoryException) { _log.Write("Start", e); }
        try { tell(NotStarted); }
        catch (Exception e) when (e is not OutOfMemoryException) { _log.Write("Start", e); }   // it still ends
        return false;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _window.UnhandledException -= OnWindowError;
        TaskScheduler.UnobservedTaskException -= OnTaskError;
    }

    private void OnWindowError(object? sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (e.Exception is OutOfMemoryException) { return; }   // not recoverable
        e.Handled = true;
        Note("Window", e.Exception);
    }

    private void OnTaskError(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        e.SetObserved();
        Note("Task", e.Exception.InnerException ?? e.Exception);
    }

    private void Note(string where, Exception error)
    {
        _log.Write(where, error);
        if (Interlocked.Exchange(ref _told, 1) == 0) { _ = _window.BeginInvoke(() => _say(Notice)); }
    }
}
