// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Sgc.Shell;

namespace MALP.App;

/// <summary>The app's menus, in the family's look.</summary>
internal static class Menus
{
    /// <summary>The one menu of the meter and its icon.</summary>
    /// <param name="shown">Whether the person has the meter shown.</param>
    /// <param name="switchMeter">Shows or hides the meter.</param>
    /// <param name="settings">Opens the settings.</param>
    /// <param name="about">Opens the About window.</param>
    /// <param name="close">Closes MALP.</param>
    public static ContextMenu ForMeter(bool shown, Action switchMeter, Action settings, Action about, Action close)
    {
        ContextMenu menu = Make("MALP");
        _ = Add(menu, shown ? "Hide the meter" : "Show the meter", switchMeter);
        _ = Add(menu, "Settings", settings);
        _ = Add(menu, "About MALP", about);
        Separator line = new();
        line.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Style.MenuSeparator");
        _ = menu.Items.Add(line);
        _ = Add(menu, "Close MALP", close);
        return menu;
    }

    /// <summary>An empty menu.</summary>
    /// <param name="name">What a screen reader calls it.</param>
    public static ContextMenu Make(string name)
    {
        ContextMenu menu = new();
        BrandWindow.Prepare(menu);
        menu.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Style.ContextMenu");
        AutomationProperties.SetName(menu, name);
        TextScale.SetFontSize(menu, 12);
        return menu;
    }

    /// <summary>Adds an item that says <paramref name="words"/> as they are.</summary>
    public static MenuItem Add(ContextMenu menu, string words, Action chosen)
    {
        MenuItem item = new() { Header = words.Replace("_", "__", StringComparison.Ordinal) };   // one underscore would mark an access key
        AutomationProperties.SetName(item, words);
        item.SetResourceReference(FrameworkElement.StyleProperty, "Brand.Style.MenuItem");
        item.Click += (_, _) => chosen();
        _ = menu.Items.Add(item);
        return item;
    }
}
