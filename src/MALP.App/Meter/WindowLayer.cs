// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MALP.App.Meter;

/// <summary>Whose a window is.</summary>
internal enum WindowOwner
{
    Another,
    Malp,

    /// <summary>The taskbar, or the panel that holds the icons it has no room for.</summary>
    Taskbar,
}

/// <summary>What <see cref="WindowLayer"/> asks of Windows, for one window.</summary>
internal interface IWindowOrder
{
    /// <summary>Over every other window, or among them.</summary>
    void OnTop(bool always);

    /// <summary>True sends the window behind the others and keeps it there; false lets it move again.</summary>
    void HoldBehind(bool hold);

    /// <summary>In front of the other windows, without the keyboard.</summary>
    void BringForward();

    /// <summary>The window in front, and whose it is.</summary>
    (nint Window, WindowOwner Owner) Front();
}

/// <summary>
/// Where the widget sits among other windows: always on top, or behind them all until the person asks for it.
/// Asked for, it stays in front until another program's window comes forward.
/// </summary>
/// <param name="order">The window's place, as Windows keeps it.</param>
internal sealed class WindowLayer(IWindowOrder order)
{
    private nint _frontThen;

    public bool KeepOnTop { get; private set; }

    public bool Behind { get; private set; }

    /// <summary>The person's choice, at the start and whenever it changes.</summary>
    public void Set(bool keepOnTop)
    {
        KeepOnTop = keepOnTop;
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
        (nint window, WindowOwner owner) = order.Front();
        if (window == 0) { return; }   // Windows is between two windows
        // MALP's own, or the taskbar on the way to the tray icon, where a click hides the widget only while it is in front: the window that was in front then has been left
        if (owner != WindowOwner.Another || _frontThen == 0) { _frontThen = window; }
        else if (window != _frontThen) { Hold(true); }
    }

    private void Hold(bool behind)
    {
        Behind = behind;
        order.HoldBehind(behind);
    }
}

/// <summary>
/// The same, done by Windows, from when the window gets its handle. Never make the handle early for this: the saved place is put back then,
/// and a window that is not being shown yet still has Windows' own large size, so that it would be moved in from the edges.
/// </summary>
internal sealed class WindowOrder : IWindowOrder, IDisposable
{
    private const int PositionChanging = 0x0046;   // WM_WINDOWPOSCHANGING
    private const uint KeepsOrder = 0x0004;   // SWP_NOZORDER
    private const uint OrderOnly = 0x0013;   // SWP_NOSIZE, SWP_NOMOVE, SWP_NOACTIVATE
    private const nint Bottom = 1, Topmost = -1, NotTopmost = -2;

    /// <summary>The taskbar, the one on another monitor, and the panel of hidden icons in Windows 11 and Windows 10.</summary>
    private static readonly string[] s_taskbar = ["Shell_TrayWnd", "Shell_SecondaryTrayWnd", "TopLevelWindowForOverflowXamlIsland", "NotifyIconOverflowWindow"];

    private readonly Window _window;
    private HwndSource? _source;
    private bool _held;

    public WindowOrder(Window window)
    {
        _window = window;
        if (new WindowInteropHelper(window).Handle != 0) { Attach(); } else { window.SourceInitialized += OnMade; }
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

    public (nint Window, WindowOwner Owner) Front()
    {
        nint window = NativeMethods.GetForegroundWindow();
        return (window, OwnerOf(window));
    }

    internal static WindowOwner OwnerOf(nint window)
    {
        if (window != 0 && NativeMethods.GetWindowThreadProcessId(window, out int process) != 0 && process == Environment.ProcessId) { return WindowOwner.Malp; }
        return OwnerOf(WindowsScreens.ClassOf(window));
    }

    /// <summary>Whose a window of another program is, by its class.</summary>
    internal static WindowOwner OwnerOf(string? windowClass) =>
        s_taskbar.Contains(windowClass, StringComparer.Ordinal) ? WindowOwner.Taskbar : WindowOwner.Another;

    public void Dispose()
    {
        _window.SourceInitialized -= OnMade;
        _source?.RemoveHook(OnMessage);
    }

    private void OnMade(object? sender, EventArgs e) => Attach();

    private void Attach()
    {
        _source = HwndSource.FromHwnd(new WindowInteropHelper(_window).Handle);
        _source?.AddHook(OnMessage);
        if (_held) { Place(Bottom); }
    }

    private void Place(nint after)
    {
        if (_source is { IsDisposed: false }) { _ = NativeMethods.SetWindowPos(_source.Handle, after, 0, 0, 0, 0, OrderOnly); }   // refused, the window only stays where it was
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
