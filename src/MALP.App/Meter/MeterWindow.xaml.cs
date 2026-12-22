// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App.Meter;

/// <summary>
/// The live meter: the rate each way, its graph and the traffic since MALP started. It only draws; what it shows, when it comes forward and
/// what its menu holds are decided outside.
/// </summary>
internal sealed partial class MeterWindow : Window, IMeterView
{
    /// <summary>One brightening of the edge; it dims in as long, and the whole is done twice.</summary>
    internal static readonly TimeSpan Flash = TimeSpan.FromMilliseconds(600);

    private const double FlashOpacity = 0.9;
    private const double FamilyWidth = 420;     // the width the family's small windows share, so they line up
    private const double MostFamilyGrowth = 1.5;
    private const double SmallestGraph = 113;   // room for its longest label in an automatic unit, "Down max 500 Mbps"
    private const double SmallestGraphInOneUnit = 128;   // and in a unit chosen by the person, "Down max 200,000 KB/s"
    private const string Blank = " ";   // keeps the line's height
    private const string NoFigure = "–";
    private const int MostUnits = 3;

    private readonly TextBlock[] _units;
    private readonly Func<bool> _highContrast;
    private MeterFace _face = new(null, new RateShow("", "", ""), new RateShow("", "", ""), "", false);
    private string _widestUnit = "";
    private bool _stale, _shownOnce;
    private int _fade;
    private Corner? _corner;
    private IDisposable? _seen;

    /// <summary>The meter, empty until a face comes.</summary>
    public MeterWindow()
        : this(static () => Contrast.IsHigh)
    {
    }

    internal MeterWindow(Func<bool> highContrast)
    {
        _highContrast = highContrast;
        InitializeComponent();
        _units = [Unit1, Unit2, Unit3];
        Graph.HighContrast = highContrast;
        ScrollAccess.FitToScreen(this);
        LayOutText();
        RefreshLook();
        Paint();
        SizeChanged += (_, _) => Dispatcher.BeginInvoke(() => Corners.KeepInside(Handle), DispatcherPriority.Loaded);   // one at an edge grows past it
        Deactivated += (_, _) => Dispatcher.BeginInvoke(() => LeftFront?.Invoke());   // the window in front is known only after this
    }

    /// <summary>The meter was pressed.</summary>
    public event Action? Pressed;

    /// <summary>Another window came to the front.</summary>
    public event Action? LeftFront;

    /// <summary>Makes the menu, anew each time it opens.</summary>
    public Func<ContextMenu>? MakeMenu { get; set; }

    /// <summary>A line on something that needs a look, or nothing: in the tooltip, and read out as the meter's help.</summary>
    public string Notice
    {
        get;
        set
        {
            field = value;
            AutomationProperties.SetHelpText(this, value);
            ShowTip();
        }
    } = "";

    /// <inheritdoc/>
    public nint Handle => new WindowInteropHelper(this).Handle;

    /// <summary>Shows a face. While nobody can see the meter it is kept, and drawn when they can.</summary>
    public void Show(MeterFace face)
    {
        _face = face;
        if (BrandMotion.IsSeen(this)) { Paint(); } else { _stale = true; }
    }

    /// <summary>Lights the edge twice, or holds it as long when Windows' animations are off.</summary>
    public void FlashNow()
    {
        if (!BrandMotion.IsSeen(this)) { return; }
        DoubleAnimation flash = MotionPreference.PrefersStill()
            ? new(FlashOpacity, FlashOpacity, 4 * Flash)
            : new(0, FlashOpacity, Flash) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(2) };
        flash.FillBehavior = FillBehavior.Stop;
        FlashEdge.BeginAnimation(OpacityProperty, flash);
    }

    /// <summary>Takes up the look again after high contrast went on or off.</summary>
    public void RefreshLook()
    {
        bool high = _highContrast();
        Edge.BorderThickness = new Thickness(high ? 2 : 1);
        FlashEdge.SetResourceReference(Border.BorderBrushProperty, high ? "Brand.Accent" : "Brand.Warning");
        Graph.SetResourceReference(MeterGraph.UpBrushProperty, high ? "Brand.Text" : "Brand.ChartSecond");
        // high contrast has too few colours to tell the two apart, so upload's mark is hollow and its line dashed
        UpKey.SetBinding(high ? Shape.StrokeProperty : Shape.FillProperty, new System.Windows.Data.Binding(nameof(MeterGraph.UpBrush)) { Source = Graph });
        UpKey.ClearValue(high ? Shape.FillProperty : Shape.StrokeProperty);
        Graph.InvalidateVisual();
    }

    /// <inheritdoc/>
    public void Open()
    {
        StopFade();
        if (!IsVisible)
        {
            Appear();
            FadeIn();
        }
        _ = Activate();
    }

    /// <inheritdoc/>
    public void ShowQuietly()
    {
        StopFade();
        if (IsVisible) { return; }
        ShowActivated = false;
        Appear();
        ShowActivated = true;
        if (!_shownOnce) { FadeIn(); }
    }

    /// <inheritdoc/>
    public void FadeOut()
    {
        if (!IsVisible) { return; }
        CloseMenu();
        if (MotionPreference.PrefersStill()) { HideNow(); return; }
        int fade = ++_fade;
        DoubleAnimationUsingKeyFrames fading = Fading(0, BrandMotion.Fast, BrandMotion.EaseExit);
        fading.Completed += (_, _) =>
        {
            if (fade == _fade) { HideNow(); }
        };
        BeginAnimation(OpacityProperty, fading);
    }

    /// <inheritdoc/>
    public void HideNow()
    {
        CloseMenu();
        Hide();
        StopFade();
    }

    /// <summary>Opens the menu beside the meter, or at the pointer.</summary>
    public void OpenMenu(bool atPointer)
    {
        if (MakeMenu is null) { return; }
        CloseMenu();
        ContextMenu menu = MakeMenu();
        menu.PlacementTarget = this;
        menu.Placement = atPointer ? PlacementMode.MousePoint : PlacementMode.Bottom;
        ContextMenu = menu;
        menu.IsOpen = true;
    }

    /// <summary>Moves the meter to a corner of the screen it is on. One that has not been shown yet has no size, and goes there when it is.</summary>
    public void MoveTo(Corner corner)
    {
        if (_shownOnce) { Place(corner); } else { _corner = corner; }
    }

    private void Place(Corner corner)
    {
        UpdateLayout();
        Corners.Move(Handle, System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX, corner);
    }

    /// <inheritdoc/>
    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _seen = BrandMotion.WatchSeen(this, () =>
        {
            if (_stale && BrandMotion.IsSeen(this)) { Paint(); }
        });
    }

    /// <inheritdoc/>
    protected override void OnClosed(EventArgs e)
    {
        _seen?.Dispose();
        base.OnClosed(e);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == FontSizeProperty && _units is not null) { LayOutText(); }   // the text size changed in Windows
    }

    /// <inheritdoc/>
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Pressed?.Invoke();
        if (e.ButtonState != MouseButtonState.Pressed) { return; }
        try { DragMove(); }
        catch (InvalidOperationException) { }   // the button came up in between
        Corners.KeepInside(Handle);
    }

    /// <inheritdoc/>
    protected override void OnContextMenuOpening(ContextMenuEventArgs e)
    {
        base.OnContextMenuOpening(e);
        e.Handled = true;
        Pressed?.Invoke();
        OpenMenu(atPointer: e.CursorLeft >= 0);   // -1 from the keyboard
    }

    /// <summary>Whether it went to the bottom right of the main screen when it was first shown, because no place was saved.</summary>
    public bool HadNoPlace { get; private set; }

    /// <summary>Whether the menu is open.</summary>
    public bool MenuIsOpen => ContextMenu is { IsOpen: true };

    /// <summary>Closes the menu, if it is open.</summary>
    public void CloseMenu()
    {
        if (ContextMenu is { IsOpen: true } menu) { menu.IsOpen = false; }
    }

    // one with no saved place stands at the bottom right of the main screen; its size is known only once it is shown, and nothing is drawn before this ends
    private void Appear()
    {
        Show();
        bool placed = WindowStartupLocation == WindowStartupLocation.Manual;   // as the saved place leaves it, once it is put back
        WindowStartupLocation = WindowStartupLocation.Manual;
        if (placed && _corner is null)
        {
            Corners.KeepInside(Handle);   // the screens may have changed while it was hidden
            return;
        }
        if (!placed)
        {
            HadNoPlace = _corner is null;
            Corners.ToMainScreen(Handle);
        }
        Place(_corner ?? Corner.BottomRight);
        _corner = null;
    }

    private void FadeIn()
    {
        TimeSpan time = _shownOnce ? BrandMotion.Fast : BrandMotion.Normal;
        _shownOnce = true;
        if (MotionPreference.PrefersStill()) { return; }
        DoubleAnimationUsingKeyFrames fading = Fading(1, time, BrandMotion.EaseEnter);
        fading.KeyFrames.Insert(0, new DiscreteDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        fading.FillBehavior = FillBehavior.Stop;
        BeginAnimation(OpacityProperty, fading);
    }

    private void StopFade()
    {
        _fade++;
        BeginAnimation(OpacityProperty, null);
    }

    private static DoubleAnimationUsingKeyFrames Fading(double to, TimeSpan time, KeySpline ease) => new()
    {
        KeyFrames = { new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(time), ease) },
    };

    // the labels and units stand on the figures' line, and the graph has what the figures leave of the width; only the largest text makes the meter wider than the family's windows
    private void LayOutText()
    {
        double grown = TextScale.Factor, drop = 7 * grown;
        foreach (TextBlock text in (TextBlock[])[DownLabel, UpLabel, DownUnit, UpUnit]) { text.Margin = new Thickness(text.Margin.Left, drop, text.Margin.Right, 0); }
        foreach (Ellipse key in (Ellipse[])[DownKey, UpKey]) { key.Margin = new Thickness(0, drop + (2 * grown), 8, 0); }
        Root.MinWidth = FamilyWidth * Math.Min(grown, MostFamilyGrowth);
        SizeGraph();
    }

    private void SizeGraph() =>
        GraphColumn.MinWidth = TextScale.Factor * (_widestUnit.Length == 0 || RateUnits.IsAutomatic(_widestUnit) ? SmallestGraph : SmallestGraphInOneUnit);

    private void Paint()
    {
        _stale = false;
        HoldRoom();
        MeterReading? reading = _face.Reading;
        bool live = reading is { Connected: true };
        AdapterText.Text = live ? reading!.AdapterName : reading is null ? "Checking…" : "Not connected";
        ShowRate(DownText, DownUnit, "Download rate", live ? _face.Down : null);
        ShowRate(UpText, UpUnit, "Upload rate", live ? _face.Up : null);
        if (live)
        {
            string down = Formats.FormatTotal(reading!.TotalDown), up = Formats.FormatTotal(reading.TotalUp);
            Widen(WidestTotals, TotalsText.Text = Totals(down, up));
            AutomationProperties.SetName(TotalsText, $"Since start, {down} down, {up} up");
            Graph.Show(reading.DownHistory, reading.UpHistory, _face.Unit, _face.Separate);
        }
        else
        {
            TotalsText.Text = Blank;
            AutomationProperties.SetName(TotalsText, "Since start, no figures");
            Graph.Clear();
        }
        ShowTip();
    }

    private void ShowRate(TextBlock figure, TextBlock unit, string name, RateShow? rate)
    {
        figure.Text = rate?.Text ?? NoFigure;
        unit.Text = rate?.Unit ?? "";
        AutomationProperties.SetName(figure, $"{name}, {rate?.Spoken ?? "no figure"}");
        if (rate is not null) { Widen(WidestFigure, rate.Text); }
    }

    private void ShowTip()
    {
        string[] lines = [_face.Reading is { Connected: true } reading ? reading.AdapterName : "", "Graph: the last 40 seconds", "Right-click for the menu", Notice];
        Tip.Content = string.Join(Environment.NewLine, lines.Where(static line => line.Length > 0));
    }

    // room for the widest text of the unit in use
    private void HoldRoom()
    {
        if (_face.Unit.Length == 0 || _face.Unit == _widestUnit) { return; }
        _widestUnit = _face.Unit;
        SizeGraph();
        WidestFigure.Text = _face.Unit == "KB/s" ? "888,888" : RateUnits.WidestFigure;   // a gigabit line in KB/s has six digits
        WidestTotals.Text = Totals("88.8 MB", "88.8 MB");
        IReadOnlyList<string> labels = RateUnits.IsAutomatic(_face.Unit) ? RateUnits.Labels(RateUnits.FamilyOf(_face.Unit) ?? RateFamily.Bits) : [_face.Unit];
        for (int i = 0; i < MostUnits; i++) { _units[i].Text = i < labels.Count ? labels[i] : ""; }
    }

    // a longer text than any before widens its room once, by its widest digits, and the room is then kept
    private static void Widen(TextBlock room, string text)
    {
        if (text.Length > room.Text.Length) { room.Text = string.Concat(text.Select(static c => char.IsAsciiDigit(c) ? '8' : c)); }
    }

    private static string Totals(string down, string up) => $"Since start  ↓ {down}   ↑ {up}";
}
