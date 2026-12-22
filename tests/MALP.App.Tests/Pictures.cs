// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Tests;

/// <summary>Draws a window in each look for a person to see, when MALP_DESIGN_OUT names a folder.</summary>
internal static class Pictures
{
    /// <param name="name">What the files are called.</param>
    /// <param name="states">The states the window is drawn in.</param>
    /// <param name="open">Opens the window in a state and a look, and hands it over to be drawn.</param>
    public static void Draw(string name, string[] states, Action<string, BrandMode, Action<Window>> open)
    {
        if (Environment.GetEnvironmentVariable("MALP_DESIGN_OUT") is not { Length: > 0 } folder) { return; }
        _ = Directory.CreateDirectory(folder);
        foreach (BrandMode mode in Enum.GetValues<BrandMode>())
        {
            Color behind = mode switch { BrandMode.Light => Color.FromRgb(0xF3, 0xF3, 0xF3), BrandMode.Dark => Color.FromRgb(0x20, 0x20, 0x20), _ => Colors.Black };
            foreach ((int text, double scale) in ((int, double)[])[(100, 1), (100, 1.5), (225, 1)])
            {
                foreach (string state in states)
                {
                    Sta.Run(() =>
                    {
                        using IDisposable size = TextScale.Force(text), contrast = Contrast.Force(mode == BrandMode.HighContrast);
                        open(state, mode, window =>
                        {
                            Looks.Settle(window);
                            PngBitmapEncoder png = new() { Frames = { BitmapFrame.Create(Looks.Picture(window, scale, behind)) } };
                            using FileStream file = File.Create(Path.Combine(folder, $"{name}-{state}-{mode}-{scale * 100}-text{text}.png".ToLowerInvariant()));
                            png.Save(file);
                        });
                    });
                }
            }
        }
    }
}
