// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Windows.Media;
using Sgc.Core;
using Sgc.Shell;

namespace MALP.App.Tray;

/// <summary>
/// The tray icon, drawn from the hand-made pixel maps (assets\logo-malp\tray-spec.md) for dark taskbars, light taskbars and high contrast,
/// at 16, 20 and 24 pixels and doubled for 32, with the shared health badge from <see cref="TrayIconPainter"/>.
/// </summary>
internal static class TrayIconImage
{
    private static readonly Lazy<TrayMarkSet> Set = new(Load);

    /// <summary>The pixel maps and their colours, read once from the program itself.</summary>
    internal static TrayMarkSet Marks => Set.Value;

    /// <summary>The picture as a Windows icon, because the tray library takes only that. Each icon owns a handle, so make only a few, once.</summary>
    /// <param name="connected">As <see cref="TrayText.For"/> takes it. Only "Not connected" has a badge, because a badge needs its state in words beside it and the other tooltips name none.</param>
    /// <param name="look">The taskbar it is drawn for.</param>
    internal static System.Drawing.Icon RenderIcon(bool? connected, TrayLook look) =>
        connected == false ? TrayIconPainter.RenderIcon(Marks, SummaryLevel.Problem, look) : TrayIconPainter.RenderIcon(Marks, look);

    private static TrayMarkSet Load()
    {
        Dictionary<char, Color> dark = new()
        {
            ['B'] = Color.FromRgb(0x33, 0x8C, 0xED),   // the download wedge
            ['O'] = Color.FromRgb(0xE7, 0x66, 0x24),   // the upload trace
            ['W'] = Color.FromRgb(0xF2, 0xF4, 0xF6),   // the probe
            ['S'] = Color.FromRgb(0xA3, 0xA9, 0xAF),   // its antenna
        };
        Dictionary<char, Color> light = new()   // no W or S: a light map that used them would draw a probe nobody can see, so it must fail
        {
            ['B'] = dark['B'],
            ['O'] = dark['O'],
            ['D'] = Color.FromRgb(0x2B, 0x30, 0x37),
            ['L'] = Color.FromRgb(0x6B, 0x73, 0x7C),
        };
        Dictionary<char, Color> mono = new() { ['#'] = Colors.Black };   // the painter uses the system's text colour
        return new TrayMarkSet(
            new TrayMarkLook(Maps(size => $"map-{size}"), dark),
            new TrayMarkLook(Maps(size => $"map-{size}-light"), light),
            new TrayMarkLook(Maps(size => $"map-mono-{size}"), mono));
    }

    private static List<TrayPixelMap> Maps(Func<int, string> file)
    {
        List<TrayPixelMap> maps = [];
        foreach (int size in new[] { 16, 20, 24 })
        {
            using Stream stream = typeof(TrayIconImage).Assembly.GetManifestResourceStream($"MALP.maps.{file(size)}.txt")
                ?? throw new InvalidOperationException("The tray icon is missing from the app.");
            using StreamReader reader = new(stream);
            maps.Add(TrayPixelMap.Parse(reader.ReadToEnd()));
        }
        return maps;
    }
}
