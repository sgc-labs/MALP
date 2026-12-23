// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using MALP.App.Meter;
using Sgc.Core;
using Sgc.Shell;
using Sgc.Shell.Design;

namespace MALP.App;

/// <summary>MALP's settings. Each choice takes effect, and is saved, as it is made.</summary>
internal sealed partial class SettingsWindow : Window
{
    internal const string NotSaved = "MALP could not save your changes. They last until it closes.";
    internal const string NotASpeed = "Type a number above 0, such as 25.";
    internal const string Busiest = "Busiest (automatic)";
    internal const string NotConnected = "Not connected";

    private static readonly (string Unit, string Words, string Short)[] s_units =
    [
        (RateUnits.AutoBits, "Automatic in bits (kbps to Gbps)", "Automatic in bits"),
        (RateUnits.AutoBytes, "Automatic in bytes (KB/s to GB/s)", "Automatic in bytes"),
        ("Mbps", "Mbps (megabits)", "Mbps"),
        ("MB/s", "MB/s (megabytes)", "MB/s"),
        ("KB/s", "KB/s (kilobytes)", "KB/s"),
    ];

    private readonly MeterSettings _settings;
    private readonly Func<IReadOnlyList<Adapter>> _adapters;
    private readonly Action _changed;
    private IReadOnlyList<Adapter>? _listed;
    private bool _custom, _filling;

    /// <param name="settings">Read, changed and saved here.</param>
    /// <param name="adapters">The adapters that are up.</param>
    /// <param name="changed">Told after each change, to put it into effect.</param>
    /// <param name="moveTo">Moves the meter to a corner of its screen.</param>
    public SettingsWindow(MeterSettings settings, Func<IReadOnlyList<Adapter>> adapters, Action changed, Action<ScreenSpot> moveTo)
    {
        (_settings, _adapters, _changed) = (settings, adapters, changed);
        BrandWindow.Prepare(this);
        InitializeComponent();
        RefreshLook();
        ScrollAccess.FitToScreen(this);
        ScrollAccess.KeyboardReachable(AScroll, "Settings, scrolling");

        _custom = settings.AlertBytesPerSecond > 0 && !IsOffered(settings.AlertBytesPerSecond);
        AAdapter.Choices = AdapterChoices;
        AUnit.Choices = () => [.. s_units.Select(u => new Choice(u.Words, u.Unit == _settings.Unit, () => ChooseUnit(u.Unit)))];
        AAlert.Choices = AlertChoices;
        ACorner.Choices = () =>
        [
            new("Top left", null, () => moveTo(ScreenSpot.TopLeft)),
            new("Top right", null, () => moveTo(ScreenSpot.TopRight)),
            new("Bottom left", null, () => moveTo(ScreenSpot.BottomLeft)),
            new("Bottom right", null, () => moveTo(ScreenSpot.BottomRight)),
        ];
        Fill();
        FillCustom();
        SayWhetherSaved();

        Follow(ASeparate, on => _settings.SeparateScales = on);
        Follow(AOnTop, on => _settings.KeepOnTop = on);
        Follow(AAside, on => _settings.HideOverFullScreen = on);
        ACustom.TextChanged += (_, _) => TakeCustom();
        ACustom.LostKeyboardFocus += (_, _) => FillCustom();   // a number that cannot be used gives way to the one in use
        AClose.Click += (_, _) => Close();
    }

    /// <summary>The theme or high contrast changed.</summary>
    public void RefreshLook() => BrandWindow.ColourTitleBar(this, hideTitle: false);

    /// <summary>An adapter may have come or gone, and hiding or showing the meter saves the settings too.</summary>
    public void Refresh()
    {
        if (!ReferenceEquals(_listed, _adapters())) { FillAdapter(); }
        SayWhetherSaved();
    }

    private void Fill()
    {
        _filling = true;
        FillAdapter();
        AUnit.Words = s_units.First(u => u.Unit == _settings.Unit).Short;
        ASeparate.IsChecked = _settings.SeparateScales;
        double level = _settings.AlertBytesPerSecond;
        AAlert.Words = level <= 0 ? "Off" : _custom ? "Custom" : SpeedAlert.Choices(_settings.Unit).First(c => IsSame(c.BytesPerSecond, level)).Label;
        ACustomRow.Visibility = _custom ? Visibility.Visible : Visibility.Collapsed;
        ACustomUnit.Text = RateUnits.LabelNow(_settings.Unit);
        AOnTop.IsChecked = _settings.KeepOnTop;
        AAside.IsChecked = _settings.HideOverFullScreen;
        AAsideRow.Visibility = _settings.KeepOnTop ? Visibility.Visible : Visibility.Collapsed;
        _filling = false;
    }

    private void FillAdapter()
    {
        _listed = _adapters();
        AAdapter.Words = _settings.Adapter == MeterSettings.BusiestAdapter ? Busiest : _listed.FirstOrDefault(a => a.Id == _settings.Adapter)?.Name ?? NotConnected;
    }

    private List<Choice> AdapterChoices()
    {
        IReadOnlyList<Adapter> adapters = _adapters();
        string chosen = _settings.Adapter;
        List<Choice> choices = [Of(MeterSettings.BusiestAdapter, Busiest), .. adapters.Select(a => Of(a.Id, a.Name))];
        if (!choices.Exists(c => c.Chosen == true)) { choices.Add(Of(chosen, NotConnected)); }   // it is kept, and used again when it is back
        return choices;

        Choice Of(string id, string name) => new(name, id == chosen, () => { _settings.Adapter = id; Changed(); });
    }

    private void ChooseUnit(string unit)
    {
        _settings.Unit = unit;
        _custom = _settings.AlertBytesPerSecond > 0 && !IsOffered(_settings.AlertBytesPerSecond);   // the same speed, which another unit may not offer
        Changed();
        FillCustom();
    }

    private List<Choice> AlertChoices()
    {
        double level = _settings.AlertBytesPerSecond;
        return
        [
            new("Off", level <= 0, () => ChooseAlert(0)),
            .. SpeedAlert.Choices(_settings.Unit).Select(c => new Choice(c.Label, !_custom && IsSame(c.BytesPerSecond, level), () => ChooseAlert(c.BytesPerSecond))),
            new("Custom", _custom, ChooseCustom),
        ];
    }

    private void ChooseAlert(double level)
    {
        (_custom, _settings.AlertBytesPerSecond) = (false, level);
        Changed();
        FillCustom();
    }

    private void ChooseCustom()
    {
        _custom = true;
        if (_settings.AlertBytesPerSecond <= 0) { _settings.AlertBytesPerSecond = SpeedAlert.Choices(_settings.Unit)[1].BytesPerSecond; }
        Changed();
        FillCustom();
        ACustomRow.UpdateLayout();
        ACustomRow.BringIntoView();
        // after the menu has closed and given the focus back
        _ = Dispatcher.BeginInvoke(() => { _ = ACustom.Focus(); ACustom.SelectAll(); }, System.Windows.Threading.DispatcherPriority.Input);
    }

    private void TakeCustom()
    {
        if (_filling) { return; }
        bool good = double.TryParse(ACustom.Text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.CurrentCulture, out double amount) && amount > 0;
        ShowCustomError(!good);
        if (!good) { return; }
        _settings.AlertBytesPerSecond = SpeedAlert.ToBytes(amount, _settings.Unit);
        Changed();
    }

    private void FillCustom()
    {
        _filling = true;
        ACustom.Text = _custom ? Formats.ConvertRate(_settings.AlertBytesPerSecond, _settings.Unit).ToString("0.######", CultureInfo.CurrentCulture) : "";
        _filling = false;
        ShowCustomError(false);
    }

    private void ShowCustomError(bool wrong)
    {
        InputError.SetHasError(ACustom, wrong);
        bool opening = wrong && ACustomError.Visibility != Visibility.Visible;
        ACustomError.Visibility = wrong ? Visibility.Visible : Visibility.Collapsed;   // shown before it is said: a hidden line is not in what a screen reader sees
        if (!opening) { return; }
        ACustomError.UpdateLayout();
        ACustomError.BringIntoView();
        LiveRegion.Say(ACustomErrorText, NotASpeed, always: true);
    }

    private void Follow(ToggleButton box, Action<bool> set)
    {
        box.Checked += (_, _) => Take(true);
        box.Unchecked += (_, _) => Take(false);

        void Take(bool on)
        {
            if (_filling) { return; }
            set(on);
            Changed();
        }
    }

    private void Changed()
    {
        _ = _settings.Save();
        Fill();
        _changed();
        SayWhetherSaved();
    }

    private void SayWhetherSaved()
    {
        bool unread = _settings.Unread, wrong = unread || _settings.Unsaved, opening = wrong && ANotSaved.Visibility != Visibility.Visible;
        ANotSaved.Visibility = wrong ? Visibility.Visible : Visibility.Collapsed;   // shown before it is said, as the wrong number is
        if (!opening) { return; }
        ANotSaved.UpdateLayout();
        LiveRegion.Say(ANotSavedText, unread ? MeterApp.SettingsUnread : NotSaved, always: true);
    }

    private bool IsOffered(double level) => SpeedAlert.Choices(_settings.Unit).Any(c => IsSame(c.BytesPerSecond, level));

    // within a byte a second: the file's own figure went through a conversion
    private static bool IsSame(double one, double other) => Math.Abs(one - other) < 1;
}
