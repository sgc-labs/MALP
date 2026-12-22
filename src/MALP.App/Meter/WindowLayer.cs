// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MALP.App.Meter;

/// <summary>What <see cref="WindowLayer"/> asks of Windows, for one window.</summary>
internal interface IWindowOrder
{
    /// <summary>Over every other window, or among them.</summary>
    void OnTop(bool always);

    /// <summary>True sends the window behind the others and keeps it there; false lets it move again.</summary>
    void HoldBehind(bool hold);

    /// <summary>In front of the other windows, without the keyboard.</summary>
    void BringForward();

    /// <summary>The window in front, and whether it is this program's.</summary>
    (nint Window, bool Ours) Front();
}

/// <summary>
/// Where the widget sits among other windows: always on top, or behind them all until the person asks for it.
/// Asked for, it stays in front until another program's window comes forward.
/// </summary>
/// <param name="order">The window's place, as Windows keeps it.</param>
/// <param name="clock">For tests: a clock that only goes forward. <see cref="Stopwatch"/> if omitted.</param>
internal sealed class WindowLayer(IWindowOrder order, Func<TimeSpan>? clock = null)
{
    /// <summary>A press on the tray icon first gives the taskbar the front, so the widget goes behind just before the click arrives.</summary>
    internal static readonly TimeSpan ClickTime = TimeSpan.FromSeconds(1);

    private readonly Func<TimeSpan> _clock = clock ?? (() => Stopwatch.GetElapsedTime(0));
    private nint _frontThen;
    private TimeSpan? _left;

    public bool KeepOnTop { get; private set; }

    public bool Behind { get; private set; }

    /// <summary>Whether the person had the widget in front of them when they clicked the tray icon.</summary>
    public bool InFront => !Behind || (_left is { } left && _clock() - left < ClickTime);

    /// <summary>The person's choice, at the start and whenever it changes.</summary>
    public void Set(bool keepOnTop)
    {
        KeepOnTop = keepOnTop;
        _left = null;
        if (keepOnTop) { Hold(false); }
        order.OnTop(keepOnTop);
        if (!keepOnTop) { Hold(true); }
    }

    /// <summary>The person asked for the widget, or pressed it.</summary>
    /// <param name="show">Shows and activates it. Run once the window may move, because a window held behind would open behind.</param>
    public void Forward(Action? show = null)
    {
        if (!KeepOnTop) { Hold(false); }
        show?.Invoke();
        if (KeepOnTop) { return; }
        order.BringForward();
        _frontThen = order.Front().Window;   // Windows may refuse the keyboard, so this can be another program's window
    }

    /// <summary>Once a sample, and when the widget loses the keyboard: it goes back behind when another program's window has come to the front.</summary>
    public void Check()
    {
        if (KeepOnTop || Behind) { return; }
        (nint window, bool ours) = order.Front();
        if (window == 0) { return; }   // Windows is between two windows
        if (ours || _frontThen == 0) { _frontThen = window; }   // one of MALP's: the window that was in front then has been left
        else if (window != _frontThen)
        {
            Hold(true);
            _left = _clock();
        }
    }

    private void Hold(bool behind)
    {
        Behind = behind;
        order.HoldBehind(behind);
    }
}

/// <summary>The same, done by Windows. The window must have its handle.</summary>
internal sealed class WindowOrder : IWindowOrder, IDisposable
{
    private const int PositionChanging = 0x0046;   // WM_WINDOWPOSCHANGING
    private const uint KeepsOrder = 0x0004;   // SWP_NOZORDER
    private const uint OrderOnly = 0x0013;   // SWP_NOSIZE, SWP_NOMOVE, SWP_NOACTIVATE
    private const nint Bottom = 1, Topmost = -1, NotTopmost = -2;

    private readonly Window _window;
    private readonly HwndSource _source;
    private bool _held;

    public WindowOrder(Window window)
    {
        _window = window;
        _source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle) ?? throw new InvalidOperationException("The window has no handle yet.");
        _source.AddHook(OnMessage);
    }

    public void OnTop(bool always) => _window.Topmost = always;

    public void HoldBehind(bool hold)
    {
        _held = hold;
        if (hold) { Place(Bottom); }
    }

    /// <summary>On top for a moment, then not: that leaves it above the other windows even while another program has the front, when a plain move to the top does nothing.</summary>
    public void BringForward()
    {
        Place(Topmost);
        Place(NotTopmost);
    }

    public (nint Window, bool Ours) Front()
    {
        nint window = NativeMethods.GetForegroundWindow();
        return (window, window != 0 && NativeMethods.GetWindowThreadProcessId(window, out int process) != 0 && process == Environment.ProcessId);
    }

    public void Dispose() => _source.RemoveHook(OnMessage);

    private void Place(nint after)
    {
        if (!_source.IsDisposed) { _ = NativeMethods.SetWindowPos(_source.Handle, after, 0, 0, 0, 0, OrderOnly); }   // refused, the window only stays where it was
    }

    private nint OnMessage(nint window, int message, nint w, nint l, ref bool handled)
    {
        if (message == PositionChanging && _held)
        {
            WindowPosition wanted = Marshal.PtrToStructure<WindowPosition>(l);
            if ((wanted.Flags & KeepsOrder) == 0)
            {
                wanted.After = Bottom;
                Marshal.StructureToPtr(wanted, l, false);
            }
        }
        return 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPosition
    {
        public nint Window;
        public nint After;
        public int Left;
        public int Top;
        public int Width;
        public int Height;
        public uint Flags;
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern nint GetForegroundWindow();

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetWindowThreadProcessId(nint window, out int process);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetWindowPos(nint window, nint after, int left, int top, int width, int height, uint flags);
    }
}
