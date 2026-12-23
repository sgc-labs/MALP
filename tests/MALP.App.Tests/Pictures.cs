// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Tests;

/// <summary>Draws what MALP shows in each look, for a person to see and for the audit, when MALP_DESIGN_OUT names a folder (tools/Update-AuditScreens.ps1).</summary>
internal static class Pictures
{
    /// <summary>The trait of each test that draws, by which the script finds them.</summary>
    public const string Trait = "Draws", Drawn = "Pictures";

    /// <summary>Draws a window in each look and size.</summary>
    /// <param name="name">What the files are called.</param>
    /// <param name="states">The states the window is drawn in.</param>
    /// <param name="open">Opens the window in a state and a look, and hands it over to be drawn.</param>
    public static void Draw(string name, string[] states, Action<string, BrandMode, Action<Window>> open) => Each(name, states, (state, mode, scale, save) => open(state, mode, window =>
    {
        Dress(window.Resources, mode);
        Looks.Settle(window);
        save(Looks.Picture(window, scale, Behind(mode)));
    }));

    /// <summary>As <see cref="Draw"/>, for what is not a window.</summary>
    /// <param name="name">What the files are called.</param>
    /// <param name="states">The states it is drawn in.</param>
    /// <param name="draw">Draws one state in one look at a scale, and hands the picture over.</param>
    public static void Each(string name, string[] states, Action<string, BrandMode, double, Action<BitmapSource>> draw)
    {
        foreach (BrandMode mode in Enum.GetValues<BrandMode>())
        {
            foreach ((int text, double scale) in ((int, double)[])[(100, 1), (100, 1.5), (225, 1)])
            {
                foreach (string state in states)
                {
                    Save($"{name}-{state}{(text > 100 ? "-225" : "")}-{Look(mode)}{(scale > 1 ? "-150" : "")}", save =>
                    {
                        using IDisposable size = TextScale.Force(text), contrast = Contrast.Force(mode == BrandMode.HighContrast);
                        using IDisposable still = MotionPreference.Force(true);   // what fades in is drawn once it is all there
                        draw(state, mode, scale, save);
                    });
                }
            }
        }
    }

    /// <summary>What the look is called in a file's name: the audit tells the pictures of one state apart by it.</summary>
    private static string Look(BrandMode mode) => mode == BrandMode.HighContrast ? "high-contrast" : mode.ToString();

    /// <summary>Has a picture drawn and writes it, or does nothing when no folder is named.</summary>
    /// <param name="name">What the file is called.</param>
    /// <param name="draw">Draws it, on a thread windows can live on.</param>
    public static void Save(string name, Action<Action<BitmapSource>> draw)
    {
        if (Environment.GetEnvironmentVariable("MALP_DESIGN_OUT") is not { Length: > 0 } folder) { return; }
        _ = Directory.CreateDirectory(folder);
        Sta.Run(() => draw(picture =>
        {
            PngBitmapEncoder png = new() { Frames = { BitmapFrame.Create(picture) } };
            using FileStream file = File.Create(Path.Combine(folder, name.ToLowerInvariant() + ".png"));
            png.Save(file);
        }));
    }

    /// <summary>A contrast theme cannot be switched on from a test, so its colours are stood in for.</summary>
    public static void Dress(ResourceDictionary resources, BrandMode mode) => ContrastStandIn.Set(resources, mode == BrandMode.HighContrast);

    /// <summary>What is behind a window: a light or a dark desktop.</summary>
    public static Color Behind(BrandMode mode) => mode switch { BrandMode.Light => Color.FromRgb(0xF3, 0xF3, 0xF3), BrandMode.Dark => Color.FromRgb(0x20, 0x20, 0x20), _ => Colors.Black };
}
