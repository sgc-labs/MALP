// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using Sgc.Core;

namespace MALP.App.Tray;

/// <summary>The tray icon's tooltip: the app's name, then what the meter shows.</summary>
internal static class TrayText
{
    /// <summary>The tooltip.</summary>
    /// <param name="connected">Whether the adapter shown is connected, or null before the first reading.</param>
    /// <param name="down">Download as the meter shows it.</param>
    /// <param name="up">Upload as the meter shows it.</param>
    internal static string For(bool? connected, RateShow down, RateShow up) => "MALP - " + connected switch
    {
        null => "Checking",
        false => "Not connected",
        _ when down.Unit == up.Unit => $"↓ {down.Text} ↑ {up.Text} {up.Unit}",
        _ => $"↓ {down.Text} {down.Unit} ↑ {up.Text} {up.Unit}",
    };
}
