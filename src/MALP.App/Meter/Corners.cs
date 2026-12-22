// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Runtime.InteropServices;

namespace MALP.App.Meter;

/// <summary>A corner of the screen, clear of the taskbar.</summary>
internal enum Corner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

/// <summary>Puts a window in a corner of the screen it is on.</summary>
internal static class Corners
{
    /// <summary>The room left between the window and the edges of the work area, at 100% scaling.</summary>
    internal const double Gap = 12;

    private const uint NoSize = 0x0001, NoOrder = 0x0004, NoActivate = 0x0010;   // SWP_NOSIZE, SWP_NOZORDER, SWP_NOACTIVATE

    /// <summary>Where the top left of a window goes, in physical pixels. A window larger than the area starts at its top left.</summary>
    internal static (int Left, int Top) Place(ScreenArea work, int width, int height, int gap, Corner corner)
    {
        int left = corner is Corner.TopLeft or Corner.BottomLeft ? work.Left + gap : work.Right - gap - width;
        int top = corner is Corner.TopLeft or Corner.TopRight ? work.Top + gap : work.Bottom - gap - height;
        return (Math.Max(work.Left, left), Math.Max(work.Top, top));
    }

    /// <summary>Moves the window, without giving it the keyboard or changing what it is in front of.</summary>
    internal static void Move(nint window, double scale, Corner corner)
    {
        if (WindowsScreens.WorkArea(window) is not { } work || WindowsScreens.AreaOf(window) is not { } area) { return; }
        (int left, int top) = Place(work, area.Right - area.Left, area.Bottom - area.Top, (int)Math.Round(Gap * scale), corner);
        MoveTo(window, left, top);
    }

    /// <summary>Moves a window to the main screen, whose top left is always 0, 0.</summary>
    internal static void ToMainScreen(nint window) => MoveTo(window, 0, 0);

    /// <summary>Moves a window that reaches past its screen's usable area back inside it.</summary>
    internal static void KeepInside(nint window)
    {
        if (window == 0 || WindowsScreens.WorkArea(window) is not { } work || WindowsScreens.AreaOf(window) is not { } area) { return; }
        (int left, int top) = Inside(work, area);
        if (left != area.Left || top != area.Top) { MoveTo(window, left, top); }
    }

    /// <summary>Where an area's top left goes for all of it to be in view; one too big keeps its top left in view.</summary>
    internal static (int Left, int Top) Inside(ScreenArea work, ScreenArea area) =>
        (Math.Max(work.Left, Math.Min(area.Left, work.Right - (area.Right - area.Left))), Math.Max(work.Top, Math.Min(area.Top, work.Bottom - (area.Bottom - area.Top))));

    private static void MoveTo(nint window, int left, int top) => _ = NativeMethods.SetWindowPos(window, 0, left, top, 0, 0, NoSize | NoOrder | NoActivate);

    private static class NativeMethods
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetWindowPos(nint window, nint after, int left, int top, int width, int height, uint flags);
    }
}
