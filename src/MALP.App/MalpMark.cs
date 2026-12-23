// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
//
// Additional permission under GNU GPL version 3 section 7
//
// If you modify this Program, or any covered work, by linking or combining it with
// WixToolset.BootstrapperApplicationApi and mbanative.dll from the WiX Toolset (or
// modified versions of those libraries), containing parts covered by the terms of the
// Microsoft Reciprocal License (MS-RL), the licensors of this Program grant you additional
// permission to convey the resulting work. Corresponding Source for a non-source form of
// such a combination shall include the source code for the parts of those libraries used
// as well as that of the covered work.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Sgc.Shell;

namespace MALP.App;

/// <summary>MALP's mark, drawn on its 256 by 256 grid from assets/logo-malp/mark.svg, or mark-mono.svg in high contrast.</summary>
internal static class MalpMark
{
    private const double Grid = 256;
    private const string Trace = "M46 186 L78 154 L94 170 L130 134 L144 148 L178 114";
    private const string Area = "M42 212 L78 176 L94 192 L130 156 L144 170 L180 134 L180 168 Z";
    private const string Body = "M163 74 H183 L200 91 V111 A13 13 0 0 1 187 124 H163 A13 13 0 0 1 150 111 V87 A13 13 0 0 1 163 74 Z";

    private static readonly (double X, double Y, double R, double Strength)[] s_stars =
        [(62, 56, 2.6, .75), (118, 40, 1.6, .45), (38, 118, 1.4, .35), (206, 200, 2, .55), (146, 220, 1.4, .35)];

    /// <summary>The mark in its own colours, or in the text's one colour when high contrast is on.</summary>
    public static Canvas Draw()
    {
        bool one = Contrast.IsHigh;
        Canvas mark = new() { Width = Grid, Height = Grid };
        if (!one)
        {
            Add(mark, new RectangleGeometry(new Rect(16, 16, 224, 224), 52, 52), "#1E2227");
            Path rim = new() { Data = new RectangleGeometry(new Rect(17, 17, 222, 222), 51, 51), StrokeThickness = 2 };
            rim.SetResourceReference(Shape.StrokeProperty, "Brand.HeaderRim");
            _ = mark.Children.Add(rim);
            foreach ((double x, double y, double r, double strength) in s_stars) { Add(mark, new EllipseGeometry(new Point(x, y), r, r), "#A3A9AF").Opacity = strength; }
        }
        Geometry trace = Geometry.Parse(Trace), area = Geometry.Parse(Area);
        Geometry widened = Geometry.Combine(area, area.GetWidenedPathGeometry(Round(6)), GeometryCombineMode.Union, null);
        Add(mark, Geometry.Combine(widened, trace.GetWidenedPathGeometry(Round(26)), GeometryCombineMode.Exclude, null), one ? null : "#338CED");
        Add(mark, trace.GetWidenedPathGeometry(Round(12)), one ? null : "#E76624");
        RotateTransform turned = new(-45, 191.5, 82.5);
        Add(mark, new RectangleGeometry(new Rect(189.5, 78.5, 36, 8), 4, 4, turned), one ? null : "#A3A9AF");
        Add(mark, new RectangleGeometry(new Rect(189.5, 73.5, 9, 18), 2.5, 2.5, turned), one ? null : "#6B737C");
        Add(mark, Geometry.Parse(Body), one ? null : "#F2F4F6");
        if (one) { mark.RenderTransform = new MatrixTransform(1.25, 0, 0, 1.25, -31, -42); }   // no tile to sit in: the art fills its place
        return mark;
    }

    private static Pen Round(double width) => new(null, width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

    /// <param name="mark">Takes the shape.</param>
    /// <param name="shape">The shape.</param>
    /// <param name="colour">Its colour, or null for the band's text colour.</param>
    private static Path Add(Canvas mark, Geometry shape, string? colour)
    {
        shape.Freeze();
        Path path = new() { Data = shape };
        if (colour is null) { path.SetResourceReference(Shape.FillProperty, "Brand.HeaderText"); }
        else { path.Fill = (Brush)new BrushConverter().ConvertFromInvariantString(colour)!; }
        _ = mark.Children.Add(path);
        return path;
    }
}
