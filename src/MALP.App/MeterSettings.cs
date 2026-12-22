// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using Sgc.Core;

namespace MALP.App;

/// <summary>
/// MALP's settings, kept in <c>settings.json</c> in its own data folder. Every key is declared here: <see cref="SettingsStore"/> drops an undeclared one at the next save.
/// The widget's place does not belong here: <c>Sgc.Shell.Placement</c> is for that, as for every window of the family.
/// </summary>
internal sealed class MeterSettings
{
    /// <summary>The adapter choice that follows the busiest one.</summary>
    public const string BusiestAdapter = "auto";

    private static readonly KeyValuePair<string, object>[] s_defaults =
    [
        new("Unit", RateUnits.AutoBits),
        new("Adapter", BusiestAdapter),
        new("ShowMeter", true),
        new("SeparateScales", false),
        new("KeepOnTop", false),
        new("HideOverFullScreen", true),
        new("AlertBytesPerSecond", 0.0),
        new("WelcomeShown", false),
    ];

    private readonly SettingsStore _store;

    /// <param name="dataFolder">MALP's data folder.</param>
    /// <param name="logError">Told where and why when a read or a save fails.</param>
    public MeterSettings(string dataFolder, Action<string, Exception>? logError = null) =>
        _store = new SettingsStore(PrivacySwitch.SettingsPath(dataFolder), s_defaults, logError: logError);

    /// <summary>The units a rate can be shown in, as kept in the file.</summary>
    public static IReadOnlyList<string> Units { get; } = [RateUnits.AutoBits, RateUnits.AutoBytes, "Mbps", "MB/s", "KB/s"];

    /// <summary>Each key and its default, in the order written.</summary>
    internal static IReadOnlyList<KeyValuePair<string, object>> Defaults => s_defaults;

    /// <summary>
    /// Whether there is a file that is not the one in use, because <see cref="Load"/> could not read it or it came later: the standard settings are in use, and nothing is saved over it.
    /// Known anew at each <see cref="Load"/> and <see cref="Save"/>: once the file is gone, saving works again.
    /// A file that another program holds for a moment later on is only <see cref="Unsaved"/>.
    /// </summary>
    public bool Unread => _store.Unreadable == SettingsStore.StandardInUse;

    /// <summary>Whether the last <see cref="Save"/> failed, so that what is held here is not in the file.</summary>
    public bool Unsaved { get; private set; }

    /// <summary>A <see cref="Save"/> was tried, so <see cref="Unread"/> and <see cref="Unsaved"/> may have changed.</summary>
    public event Action? SaveTried;

    /// <summary>The unit rates are shown in: one of <see cref="Units"/>.</summary>
    public string Unit { get => Text("Unit"); set => _store["Unit"] = value; }

    /// <summary>The id of the adapter to measure, or <see cref="BusiestAdapter"/>.</summary>
    public string Adapter { get => Text("Adapter"); set => _store["Adapter"] = value; }

    /// <summary>Whether the widget is on the desktop. Off, only the tray icon is there.</summary>
    public bool ShowMeter { get => Flag("ShowMeter"); set => _store["ShowMeter"] = value; }

    /// <summary>Whether download and upload each have their own graph scale.</summary>
    public bool SeparateScales { get => Flag("SeparateScales"); set => _store["SeparateScales"] = value; }

    /// <summary>Whether the widget stays in front of other windows.</summary>
    public bool KeepOnTop { get => Flag("KeepOnTop"); set => _store["KeepOnTop"] = value; }

    /// <summary>Whether a widget kept in front steps aside for a full-screen app.</summary>
    public bool HideOverFullScreen { get => Flag("HideOverFullScreen"); set => _store["HideOverFullScreen"] = value; }

    /// <summary>The rate that makes the widget's edge flash, in bytes a second. 0 is off.</summary>
    public double AlertBytesPerSecond { get => Number("AlertBytesPerSecond"); set => _store["AlertBytesPerSecond"] = value; }

    /// <summary>Whether the first-run note has been shown.</summary>
    public bool WelcomeShown { get => Flag("WelcomeShown"); set => _store["WelcomeShown"] = value; }

    /// <summary>Any setting by its key, for tests.</summary>
    internal object? this[string key] { get => _store[key]; set => _store[key] = value; }

    /// <summary>Reads the file and repairs what is out of range. The repairs reach the file at the next save.</summary>
    public void Load()
    {
        _store.Load();
        Repair();
    }

    /// <summary>Writes the file. False when it could not be written, and when <see cref="SettingsStore.Save"/> keeps a file that could not be read.</summary>
    public bool Save()
    {
        Unsaved = !_store.Save();
        SaveTried?.Invoke();
        return !Unsaved;
    }

    private void Repair()
    {
        if (Units.FirstOrDefault(u => string.Equals(u, Unit, StringComparison.OrdinalIgnoreCase)) is { } unit) { Unit = unit; }
        else { Unit = RateUnits.AutoBits; }
        if (string.IsNullOrWhiteSpace(Adapter)) { Adapter = BusiestAdapter; }
        if (_store["AlertBytesPerSecond"] is not (double and >= 0)) { AlertBytesPerSecond = 0; }
    }

    private string Text(string key) => _store.Get(key, "");

    private bool Flag(string key) => _store.Get(key, false);

    private double Number(string key) => _store.Get(key, 0.0);
}
