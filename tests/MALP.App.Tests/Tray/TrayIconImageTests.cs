// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MALP.App.Tray;
using Sgc.Core;
using Sgc.Shell;

namespace MALP.App.Tests.Tray;

/// <summary>MALP's mark in the tray: its pixel maps, drawn as they are, with room for the badge. The painter itself is tested in the shared library.</summary>
public sealed class TrayIconImageTests
{
    private static readonly int[] Sizes = [16, 20, 24, 32];
    private static readonly SummaryLevel?[] Levels = [null, .. Enum.GetValues<SummaryLevel>().Select(l => (SummaryLevel?)l)];

    [Theory]
    [InlineData(16, false)]
    [InlineData(20, false)]
    [InlineData(24, false)]
    [InlineData(32, false)]
    [InlineData(16, true)]
    [InlineData(20, true)]
    [InlineData(24, true)]
    [InlineData(32, true)]
    public void TheMarkIsItsPixelMapWithNoBlur(int size, bool light) => Sta.Run(() =>
    {
        TrayMarkLook look = light ? TrayIconImage.Marks.Light : TrayIconImage.Marks.Dark;
        TrayPixelMap map = look.MapFor(size);
        int by = size / map.Size;
        Color[] pixels = Pixels(TrayIconPainter.Render(TrayIconImage.Marks, Look(size, light: light)));
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                char c = map.At(x / by, y / by);
                Assert.Equal(c == '.' ? Color.FromArgb(0, 0, 0, 0) : look.ColourOf(c), pixels[(y * size) + x]);
            }
        }
    });

    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(32)]
    public void ABadgeTakesNothingFromTheMark(int size) => Sta.Run(() =>
    {
        TrayPixelMap map = TrayIconImage.Marks.Dark.MapFor(size);
        int by = size / map.Size;
        Color[] alone = Pixels(TrayIconPainter.Render(TrayIconImage.Marks, Look(size)));
        foreach (SummaryLevel level in Enum.GetValues<SummaryLevel>())
        {
            Color[] badged = Pixels(TrayIconPainter.Render(TrayIconImage.Marks, level, Look(size)));
            Assert.NotEqual(alone, badged);
            for (int i = 0; i < alone.Length; i++)
            {
                if (map.At(i % size / by, i / size / by) != '.') { Assert.Equal(alone[i], badged[i]); }
            }
        }
    });

    [Fact]
    public void HighContrastDrawsTheMarkInTheSystemsTextColour() => Sta.Run(() =>
    {
        foreach (int size in Sizes)
        {
            Color[] pixels = Pixels(TrayIconPainter.Render(TrayIconImage.Marks, Look(size, highContrast: true)));
            Assert.Equal([Colors.Yellow], pixels.Where(p => p.A != 0).Distinct());
        }
    });

    [Fact]
    public void TheHighContrastMarkHasTheSamePixels()
    {
        foreach (int size in TrayIconImage.Marks.Dark.Sizes)
        {
            TrayPixelMap colour = TrayIconImage.Marks.Dark.MapFor(size);
            TrayPixelMap light = TrayIconImage.Marks.Light.MapFor(size);
            TrayPixelMap mono = TrayIconImage.Marks.HighContrast.MapFor(size);
            for (int i = 0; i < size * size; i++)
            {
                bool inked = colour.At(i % size, i / size) != '.';
                Assert.Equal(inked, light.At(i % size, i / size) != '.');
                Assert.Equal(inked, mono.At(i % size, i / size) != '.');
            }
        }
    }

    [Fact]
    public void TheTrayGetsAWindowsIconOfTheSizeAskedFor() => Sta.Run(() =>
    {
        foreach (SummaryLevel? level in Levels)
        {
            using System.Drawing.Icon icon = TrayIconImage.RenderIcon(level, Look(20));
            Assert.Equal(20, icon.Width);
            Assert.Equal(20, icon.Height);
        }
    });

    private static TrayLook Look(int size, bool light = false, bool highContrast = false) => new(light, highContrast, Colors.Yellow, Colors.Black, size);

    private static Color[] Pixels(BitmapSource image)
    {
        byte[] bgra = new byte[image.PixelWidth * image.PixelHeight * 4];
        image.CopyPixels(bgra, image.PixelWidth * 4, 0);
        return [.. bgra.Chunk(4).Select(p => Color.FromArgb(p[3], p[2], p[1], p[0]))];
    }
}
