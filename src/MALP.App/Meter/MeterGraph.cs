// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Meter;

/// <summary>
/// The last 40 seconds of download and upload, newest at the right. On one scale both lines share a plot; on separate scales each has its own, download above upload, because two scales on one plot would mislead.
/// It draws only when it is given figures: nothing on it moves by itself, so a quiet meter costs nothing between samples.
/// </summary>
internal sealed class MeterGraph : FrameworkElement
{
    /// <summary>The colour of the download line.</summary>
    public static readonly DependencyProperty DownBrushProperty = Brushed(nameof(DownBrush));

    /// <summary>The colour of the upload line.</summary>
    public static readonly DependencyProperty UpBrushProperty = Brushed(nameof(UpBrush));

    /// <summary>The colour of the line at nothing.</summary>
    public static readonly DependencyProperty BaselineBrushProperty = Brushed(nameof(BaselineBrush));

    /// <summary>What the graph stands on: the inside of a hollow dot.</summary>
    public static readonly DependencyProperty SurfaceBrushProperty = Brushed(nameof(SurfaceBrush));

    /// <summary>The colour of the scale labels.</summary>
    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(typeof(MeterGraph), new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>The typeface of the scale labels.</summary>
    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(typeof(MeterGraph), new FrameworkPropertyMetadata(SystemFonts.MessageFontFamily, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>The size of the scale labels.</summary>
    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(typeof(MeterGraph), new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits));

    private static readonly DependencyProperty DownTopProperty = Top("DownTop");
    private static readonly DependencyProperty UpTopProperty = Top("UpTop");

    /// <summary>Room at the right for half a dot.</summary>
    private const double DotRoom = 4;

    /// <summary>The gap between two plots.</summary>
    private const double PlotGap = 8;

    /// <summary>The lowest plot that is drawn at all. A window being squeezed can ask for less.</summary>
    private const double LowestPlot = 6;

    /// <summary>What a plot loses at its foot: the line at nothing, and the gap over it.</summary>
    private const double FootRoom = 3;

    /// <summary>The scale's top is at least this many times the peak (<see cref="Formats.NiceMax"/>).</summary>
    private const double Headroom = 1.15;

    private IReadOnlyList<double> _down = [];
    private IReadOnlyList<double> _up = [];
    private bool _separate;
    private string _unit = "";
    private string _downLabel = "";
    private string _upLabel = "";

    /// <summary>Makes an empty graph: a line at nothing, until <see cref="Show"/> gives it figures.</summary>
    public MeterGraph()
    {
        SnapsToDevicePixels = true;
        Clear();
    }

    /// <inheritdoc cref="DownBrushProperty"/>
    public Brush? DownBrush { get => (Brush?)GetValue(DownBrushProperty); set => SetValue(DownBrushProperty, value); }

    /// <inheritdoc cref="UpBrushProperty"/>
    public Brush? UpBrush { get => (Brush?)GetValue(UpBrushProperty); set => SetValue(UpBrushProperty, value); }

    /// <inheritdoc cref="BaselineBrushProperty"/>
    public Brush? BaselineBrush { get => (Brush?)GetValue(BaselineBrushProperty); set => SetValue(BaselineBrushProperty, value); }

    /// <inheritdoc cref="SurfaceBrushProperty"/>
    public Brush? SurfaceBrush { get => (Brush?)GetValue(SurfaceBrushProperty); set => SetValue(SurfaceBrushProperty, value); }

    /// <inheritdoc cref="ForegroundProperty"/>
    public Brush Foreground { get => (Brush)GetValue(ForegroundProperty); set => SetValue(ForegroundProperty, value); }

    /// <inheritdoc cref="FontFamilyProperty"/>
    public FontFamily FontFamily { get => (FontFamily)GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }

    /// <inheritdoc cref="FontSizeProperty"/>
    public double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }

    /// <summary>Whether a high contrast theme is on, asked at each drawing. A test may answer instead.</summary>
    internal Func<bool> HighContrast { get; init; } = static () => Contrast.IsHigh;

    /// <summary>The scale in words: one label on a shared scale, two on separate ones, none when empty. Written in the corners where there is room.</summary>
    public IReadOnlyList<string> ScaleLabels => _down.Count == 0 ? [] : _separate ? [_downLabel, _upLabel] : [_downLabel];

    /// <summary>The top of the download plot in bytes a second, once any change of scale has settled.</summary>
    internal double DownCeiling { get; private set; }

    /// <summary>The top of the upload plot in bytes a second; the same as <see cref="DownCeiling"/> on a shared scale.</summary>
    internal double UpCeiling { get; private set; }

    /// <summary>Draws these figures.</summary>
    /// <param name="down">Download rates in bytes a second, oldest first. Kept, not copied.</param>
    /// <param name="up">Upload rates, as many.</param>
    /// <param name="unit">The Units setting.</param>
    /// <param name="separate">Whether each direction has its own scale.</param>
    public void Show(IReadOnlyList<double> down, IReadOnlyList<double> up, string unit, bool separate)
    {
        ArgumentNullException.ThrowIfNull(down);
        ArgumentNullException.ThrowIfNull(up);
        if (down.Count != up.Count) { throw new ArgumentException("As many upload figures as download ones.", nameof(up)); }
        if (down.Count == 0) { Clear(); return; }
        bool ease = _down.Count > 0 && _separate == separate && !MotionPreference.PrefersStill() && BrandMotion.IsSeen(this);
        (_down, _up, _separate, _unit) = (down, up, separate, unit);
        Rescale(ease);
        InvalidateVisual();
    }

    /// <summary>Empties the graph: there is nothing to measure, and an old line would look like traffic.</summary>
    public void Clear()
    {
        (_down, _up) = ([], []);
        AutomationProperties.SetHelpText(this, "");
        InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        Rescale(ease: false);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty) { Rescale(ease: false); }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new GraphPeer(this);

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        ArgumentNullException.ThrowIfNull(drawingContext);
        base.OnRender(drawingContext);
        bool two = _down.Count > 0 && _separate, labelled = LabelFits;
        double each = PlotHeight;
        if (ActualWidth <= DotRoom || each < LowestPlot) { return; }
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        bool high = HighContrast();
        double downTop = (double)GetValue(DownTopProperty), upTop = (double)GetValue(UpTopProperty);
        if (two)
        {
            Plot(new Rect(0, 0, ActualWidth, each), _downLabel, (_down, downTop, DownBrush, false));
            Plot(new Rect(0, each + PlotGap, ActualWidth, each), _upLabel, (_up, upTop, UpBrush, high));
        }
        else
        {
            Plot(new Rect(0, 0, ActualWidth, each), _down.Count > 0 ? _downLabel : "", (_up, upTop, UpBrush, high), (_down, downTop, DownBrush, false));   // download last, so it lies on top
        }

        void Plot(Rect at, string label, params (IReadOnlyList<double> Rates, double Top, Brush? Brush, bool Dashed)[] series)
        {
            double pixel = 1 / dpi.DpiScaleY, foot = Math.Floor((at.Bottom - pixel) / pixel) * pixel;
            drawingContext.DrawRectangle(BaselineBrush, null, new Rect(at.Left, foot, at.Width, pixel));
            Rect plot = new(at.Left, at.Top, at.Width - DotRoom, foot - 1 - at.Top);
            foreach ((IReadOnlyList<double> rates, double top, Brush? brush, bool dashed) in series) { Line(plot, foot, rates, top, brush, dashed); }
            if (!labelled || label.Length == 0) { return; }
            FormattedText text = Text(label);
            (text.MaxTextWidth, text.MaxLineCount, text.Trimming) = (at.Width, 1, TextTrimming.CharacterEllipsis);
            drawingContext.DrawText(text, at.TopLeft);
        }

        void Line(Rect plot, double foot, IReadOnlyList<double> rates, double top, Brush? brush, bool dashed)
        {
            if (rates.Count < 2 || brush is null || !(top > 0)) { return; }
            Point[] points = [.. rates.Select((rate, i) => new Point(plot.Left + (plot.Width * i / (rates.Count - 1)), plot.Bottom - (plot.Height * Part(rate, top))))];
            StreamGeometry line = new(), area = new();
            using (StreamGeometryContext c = line.Open())
            {
                c.BeginFigure(points[0], isFilled: false, isClosed: false);
                c.PolyLineTo(points[1..], isStroked: true, isSmoothJoin: true);
            }
            using (StreamGeometryContext c = area.Open())
            {
                c.BeginFigure(new Point(points[0].X, foot), isFilled: true, isClosed: true);
                c.PolyLineTo(points, isStroked: false, isSmoothJoin: false);
                c.LineTo(new Point(points[^1].X, foot), isStroked: false, isSmoothJoin: false);
            }
            line.Freeze();
            area.Freeze();
            if (!high)
            {
                drawingContext.PushOpacity(0.14);
                drawingContext.DrawGeometry(brush, null, area);
                drawingContext.Pop();
            }
            // high contrast may give both lines one colour, so upload is dashed there and its dot is hollow
            drawingContext.DrawGeometry(null, new Pen(brush, 2) { LineJoin = PenLineJoin.Round, DashStyle = dashed ? new DashStyle([2, 2], 0) : DashStyles.Solid }, line);
            if (dashed) { drawingContext.DrawEllipse(SurfaceBrush, new Pen(brush, 2), points[^1], 2.5, 2.5); }
            else { drawingContext.DrawEllipse(brush, null, points[^1], 3.5, 3.5); }
        }
    }

    /// <summary>The height of a plot: all of the graph, or half of it less the gap.</summary>
    private double PlotHeight => _down.Count > 0 && _separate ? (ActualHeight - PlotGap) / 2 : ActualHeight;

    /// <summary>What a label takes at the top of a plot.</summary>
    private double LabelRoom => Text("max").Height + 2;

    /// <summary>A label that would take over half its plot is left out.</summary>
    private bool LabelFits => LabelRoom <= (PlotHeight - FootRoom) / 2;

    private FormattedText Text(string words) =>
        new(words, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), FontSize, Foreground, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    /// <summary>Chooses the scale and its label. A point always stands at its share of the scale, so room for the label comes from a higher scale, never from a lower plot.</summary>
    private void Rescale(bool ease)
    {
        if (_down.Count == 0) { return; }
        double full = PlotHeight - FootRoom, clear = LabelFits ? Math.Max(1, full / (full - LabelRoom) / Headroom) : 1;
        double downPeak = Peak(_down) * clear, upPeak = Peak(_up) * clear;
        (double downTop, string downMax) = ScaleOf(_separate ? downPeak : Math.Max(downPeak, upPeak), _unit);
        (double upTop, string upMax) = _separate ? ScaleOf(upPeak, _unit) : (downTop, downMax);
        (_downLabel, _upLabel) = _separate ? ("Down " + downMax, "Up " + upMax) : (downMax, "");
        DownCeiling = Settle(DownTopProperty, downTop, ease);
        UpCeiling = Settle(UpTopProperty, upTop, ease);
        AutomationProperties.SetHelpText(this, _separate ? _downLabel + ". " + _upLabel : _downLabel);
    }

    private static double Peak(IReadOnlyList<double> rates) => rates.Where(double.IsFinite).DefaultIfEmpty(0).Max();

    private static double Part(double rate, double top) => rate > 0 && double.IsFinite(rate) ? Math.Min(1, rate / top) : 0;

    /// <summary>The top of a plot in bytes a second, and its label.</summary>
    private static (double Top, string Label) ScaleOf(double peak, string unit)
    {
        if (RateUnits.FamilyOf(unit) is RateFamily family)
        {
            RateScale scale = RateUnits.Scale(peak, family);
            return (scale.Max, scale.Label);
        }
        double one = Formats.ConvertRate(1, unit), top = Formats.NiceMax(peak * one);
        return (top / one, "max " + Formats.FormatScale(top) + " " + RateUnits.LabelNow(unit));
    }

    /// <summary>Moves a plot's top to where it belongs: at once, or eased from where it is drawn now.</summary>
    private double Settle(DependencyProperty property, double to, bool ease)
    {
        double from = (double)GetValue(property);
        SetValue(property, to);
        if (!ease) { BeginAnimation(property, null); }
        else if (from != to)
        {
            BeginAnimation(property, new DoubleAnimationUsingKeyFrames
            {
                Duration = BrandMotion.Normal,
                FillBehavior = FillBehavior.Stop,
                KeyFrames = { new DiscreteDoubleKeyFrame(from, KeyTime.FromPercent(0)), new SplineDoubleKeyFrame(to, KeyTime.FromPercent(1), BrandMotion.EaseMove) },
            });
        }
        return to;
    }

    private static DependencyProperty Brushed(string name) => DependencyProperty.Register(name, typeof(Brush), typeof(MeterGraph), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    private static DependencyProperty Top(string name) => DependencyProperty.Register(name, typeof(double), typeof(MeterGraph), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private sealed class GraphPeer(MeterGraph owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

        protected override string GetClassNameCore() => nameof(MeterGraph);
    }
}
