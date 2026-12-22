// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App;

/// <summary>MALP's one menu, the same on the meter and on its icon. It is made anew each time it opens.</summary>
internal static class MeterMenu
{
    /// <param name="shown">Whether the person has the meter shown.</param>
    /// <param name="switchMeter">Shows or hides the meter.</param>
    /// <param name="close">Closes MALP.</param>
    public static ContextMenu Make(bool shown, Action switchMeter, Action close)
    {
        ContextMenu menu = new();
        BrandWindow.Prepare(menu);
        menu.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Style.ContextMenu");
        AutomationProperties.SetName(menu, "MALP");
        TextScale.SetFontSize(menu, 12);
        Add(menu, shown ? "Hide the meter" : "Show the meter", switchMeter);
        Separator line = new();
        line.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Style.MenuSeparator");
        _ = menu.Items.Add(line);
        Add(menu, "Close MALP", close);
        return menu;
    }

    private static void Add(ContextMenu menu, string words, Action chosen)
    {
        MenuItem item = new() { Header = words };
        item.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Style.MenuItem");
        item.Click += (_, _) => chosen();
        _ = menu.Items.Add(item);
    }
}
