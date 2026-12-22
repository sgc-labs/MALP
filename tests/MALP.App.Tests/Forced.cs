// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Reflection;
using System.Windows;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Tests;

/// <summary>Stands in for a Windows setting for as long as it is held. The library's own stand-ins are not open to this project, so they are found by name.</summary>
internal static class Forced
{
    /// <summary>Windows' "Text size", in per cent.</summary>
    internal static IDisposable TextSize(int percent) => Held(typeof(TextScale), percent);

    /// <summary>Whether Windows' animations are off.</summary>
    internal static IDisposable Still(bool still) => Held(typeof(MotionPreference), still);

    /// <summary>The theme.</summary>
    internal static IDisposable Theme(BrandMode mode) => Held(typeof(BrandTheme), mode);

    /// <summary>Whether high contrast is on.</summary>
    internal static IDisposable Contrast(bool high) => Held(typeof(Sgc.Shell.Contrast), high);

    /// <summary>The file windows' places are kept in.</summary>
    internal static IDisposable Places(string path) =>
        (IDisposable)typeof(Placement).GetMethod("UseFile", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [path, null])!;

    /// <summary>Records what a screen reader is told.</summary>
    internal static IDisposable Told(List<UIElement> into) =>
        (IDisposable)typeof(LiveRegion).GetMethod("Watch", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [into])!;

    private static IDisposable Held(Type of, object value) =>
        (IDisposable)of.GetMethod("Force", BindingFlags.Static | BindingFlags.NonPublic, [value.GetType()])!.Invoke(null, [value])!;
}
