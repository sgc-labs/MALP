// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using MALP.App.Tray;
using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Tests.Tray;

/// <summary>The menu and the icon by the clock, drawn as <see cref="Pictures"/> draws the windows.</summary>
[Trait(Pictures.Trait, Pictures.Drawn)]
public sealed class TrayPicturesTests
{
    private const int Larger = 6;

    [Fact]
    public void TheMenuIsDrawn() => Pictures.Each("menu", ["meter-shown", "meter-hidden"], static (state, mode, scale, save) =>
    {
        using IDisposable theme = BrandTheme.Force(mode);
        ContextMenu menu = Menus.ForMeter(state == "meter-shown", static () => { }, static () => { }, static () => { }, static () => { });
        BrandTheme.Use(menu, mode);
        Pictures.Dress(menu.Resources, mode);
        menu.UseLayoutRounding = true;
        _ = menu.ApplyTemplate();
        menu.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        menu.Arrange(new Rect(menu.DesiredSize));
        menu.UpdateLayout();
        Assert.True(menu.ActualWidth > 100 && menu.ActualHeight > 100, $"the menu is not laid out ({menu.ActualWidth} by {menu.ActualHeight})");
        RenderTargetBitmap picture = new((int)(menu.ActualWidth * scale), (int)(menu.ActualHeight * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        picture.Render(menu);
        save(picture);
    });

    /// <summary>The icon at each size Windows asks for, and beside each the same one six times as large.</summary>
    [Theory]
    [InlineData("dark")]
    [InlineData("light")]
    [InlineData("high-contrast")]
    public void TheIconIsDrawn(string taskbar)
    {
        foreach (string state in (string[])["connected", "not-connected"])
        {
            Pictures.Save($"icon-{state}-{taskbar}", save =>
            {
                TrayLook look = new(taskbar == "light", taskbar == "high-contrast", Colors.White, Colors.Black, 16);
                DrawingVisual sheet = new();
                RenderOptions.SetBitmapScalingMode(sheet, BitmapScalingMode.NearestNeighbor);
                double left = 8;
                using (DrawingContext draw = sheet.RenderOpen())
                {
                    Color behind = taskbar switch { "light" => Color.FromRgb(0xEE, 0xF1, 0xF5), "dark" => Color.FromRgb(0x1C, 0x1F, 0x24), _ => Colors.Black };
                    draw.DrawRectangle(new SolidColorBrush(behind), null, new Rect(0, 0, 720, 208));
                    foreach (int size in (int[])[16, 20, 24, 32])
                    {
                        BitmapSource icon = state == "connected" ? TrayIconPainter.Render(TrayIconImage.Marks, look.At(size)) : TrayIconPainter.Render(TrayIconImage.Marks, SummaryLevel.Problem, look.At(size));
                        draw.DrawImage(icon, new Rect(left, 8, size, size));
                        draw.DrawImage(icon, new Rect(left + size + 4, 8, size * Larger, size * Larger));
                        left += (size * (Larger + 1)) + 12;
                    }
                }
                RenderTargetBitmap picture = new(720, 208, 96, 96, PixelFormats.Pbgra32);
                picture.Render(sheet);
                save(picture);
            });
        }
    }
}
