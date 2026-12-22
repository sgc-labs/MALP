// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Runtime.InteropServices;

namespace MALP.App.Meter;

/// <summary>A rectangle on the desktop, in physical pixels.</summary>
internal readonly record struct ScreenArea(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Whether all of <paramref name="other"/> is inside this one.</summary>
    public bool Covers(ScreenArea other) => Left <= other.Left && Top <= other.Top && Right >= other.Right && Bottom >= other.Bottom;
}

/// <summary>The window in front, as far as telling a full-screen app from any other needs.</summary>
/// <param name="ProcessId">The process it belongs to.</param>
/// <param name="ClassName">Its window class.</param>
/// <param name="Maximised">Whether it is maximised.</param>
/// <param name="Area">Where it is.</param>
/// <param name="Monitor">The monitor it is on, or the nearest one.</param>
/// <param name="MonitorArea">All of that monitor, the taskbar's part included.</param>
/// <param name="Exclusive">Whether Windows says an app has the screen to itself (exclusive Direct3D).</param>
internal sealed record FrontWindow(int ProcessId, string ClassName, bool Maximised, ScreenArea Area, nint Monitor, ScreenArea MonitorArea, bool Exclusive);

/// <summary>What Windows says about the screens.</summary>
internal interface IScreens
{
    /// <summary>The window in front, or null when there is none or it went that moment.</summary>
    FrontWindow? Front();

    /// <summary>The monitor a window is on, or the nearest one.</summary>
    nint MonitorOf(nint window);
}

/// <summary>What the widget should do about a full-screen app.</summary>
internal enum AsideStep
{
    /// <summary>Stay as it is.</summary>
    None,

    /// <summary>Leave the screen.</summary>
    Hide,

    /// <summary>Come back, without taking the focus.</summary>
    Return,
}

/// <summary>
/// Moves a widget that is kept in front out of the way of a full-screen app on its own monitor, and back again. It never touches the person's own choice to show or hide the widget.
/// A widget that is not kept in front needs none of this: the app covers it.
/// </summary>
/// <param name="screens">Where the windows are.</param>
internal sealed class FullScreenAside(IScreens screens)
{
    /// <summary>The desktop covers a monitor too, and a taskbar can be in front while an app has the screen to itself: neither is an app.</summary>
    private static readonly string[] s_shell = ["Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd"];

    /// <summary>Whether the widget is out of the way now.</summary>
    public bool Aside { get; private set; }

    /// <summary>Looks at what is in front. Called at each sample.</summary>
    /// <param name="wanted">Whether the widget is kept in front and is to hide for full-screen apps.</param>
    /// <param name="visible">Whether the widget is on the screen.</param>
    /// <param name="widget">The widget's window.</param>
    public AsideStep Check(bool wanted, bool visible, nint widget)
    {
        bool hit = wanted && (Aside || visible) && MonitorTaken(screens.Front(), Environment.ProcessId) is { } taken && taken == screens.MonitorOf(widget);
        if (hit == Aside || (hit && !visible)) { return AsideStep.None; }
        Aside = hit;
        return hit ? AsideStep.Hide : AsideStep.Return;
    }

    /// <summary>
    /// The person showed or hid the widget themself. Hidden, it stays hidden. Shown, it stays only while the full-screen app is no longer in front,
    /// so whoever shows it must also activate it, or the next <see cref="Check"/> hides it again.
    /// </summary>
    public void Forget() => Aside = false;

    /// <summary>The monitor that a full-screen app has to itself, or null.</summary>
    internal static nint? MonitorTaken(FrontWindow? front, int ownProcess)
    {
        if (front is null || front.ProcessId == ownProcess || s_shell.Contains(front.ClassName, StringComparer.Ordinal)) { return null; }
        if (front.Exclusive) { return front.Monitor; }
        return !front.Maximised && front.Area.Covers(front.MonitorArea) ? front.Monitor : null;
    }
}

/// <summary>The screens of this PC.</summary>
internal sealed class WindowsScreens : IScreens
{
    private const int MonitorDefaultToNearest = 2;
    private const int RunningD3DFullScreen = 3;   // QUNS_RUNNING_D3D_FULL_SCREEN
    private const int LongestClassName = 256;     // the most Windows allows, and the end mark

    public FrontWindow? Front()
    {
        nint window = NativeMethods.GetForegroundWindow();
        if (window == 0 || NativeMethods.GetWindowThreadProcessId(window, out int process) == 0) { return null; }
        nint monitor = MonitorOf(window);
        MonitorInfo info = new() { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!NativeMethods.GetWindowRect(window, out ScreenArea area) || !NativeMethods.GetMonitorInfoW(monitor, ref info)) { return null; }
        bool exclusive = NativeMethods.SHQueryUserNotificationState(out int state) == 0 && state == RunningD3DFullScreen;
        return new FrontWindow(process, ClassOf(window), NativeMethods.IsZoomed(window), area, monitor, info.Monitor, exclusive);
    }

    /// <summary>The name of a window's class, or nothing when the window has gone.</summary>
    internal static string ClassOf(nint window)
    {
        char[] name = new char[LongestClassName + 1];
        return new string(name, 0, NativeMethods.GetClassNameW(window, name, name.Length));
    }

    /// <summary>The part of a window's screen that no taskbar takes, in physical pixels.</summary>
    internal static ScreenArea? WorkArea(nint window)
    {
        MonitorInfo info = new() { Size = Marshal.SizeOf<MonitorInfo>() };
        return NativeMethods.GetMonitorInfoW(NativeMethods.MonitorFromWindow(window, MonitorDefaultToNearest), ref info) ? info.Work : null;
    }

    /// <summary>Where a window is, in physical pixels.</summary>
    internal static ScreenArea? AreaOf(nint window) => NativeMethods.GetWindowRect(window, out ScreenArea area) ? area : null;

    public nint MonitorOf(nint window) => NativeMethods.MonitorFromWindow(window, MonitorDefaultToNearest);

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public ScreenArea Monitor;
        public ScreenArea Work;
        public int Flags;
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern nint GetForegroundWindow();

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetWindowThreadProcessId(nint window, out int process);

        [DllImport("user32.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetClassNameW(nint window, [Out] char[] name, int count);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern nint MonitorFromWindow(nint window, int flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool GetWindowRect(nint window, out ScreenArea area);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsZoomed(nint window);

        [DllImport("shell32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int SHQueryUserNotificationState(out int state);
    }
}
