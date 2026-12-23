// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using MalpPack;
using System.IO;

namespace MALP.App.Tests;

/// <summary>
/// An MSI's tables held in memory, with the rows the real MSI of MALP has (read back from a built one), so a test changes one fact and sees the check that
/// reads it fail. A table is a list of rows; a row names its columns.
/// </summary>
public sealed class FakeMsi : IMsiTables
{
    private readonly Dictionary<string, List<Dictionary<string, string>>> _tables = new(StringComparer.Ordinal);

    internal int Disposals { get; private set; }

    public IReadOnlyList<string[]> Rows(string table, params string[] columns) =>
        _tables.TryGetValue(table, out List<Dictionary<string, string>>? rows)
            ? [.. rows.Select(r => columns.Select(c => r.TryGetValue(c, out string? v) ? v : string.Empty).ToArray())]
            : [];

    public void Dispose() => Disposals++;

    /// <summary>Adds a row: pairs of column and value.</summary>
    internal FakeMsi Add(string table, params string[] columnsAndValues)
    {
        if (!_tables.TryGetValue(table, out List<Dictionary<string, string>>? rows)) { _tables[table] = rows = []; }
        Dictionary<string, string> row = new(StringComparer.Ordinal);
        for (int i = 0; i + 1 < columnsAndValues.Length; i += 2) { row[columnsAndValues[i]] = columnsAndValues[i + 1]; }
        rows.Add(row);
        return this;
    }

    /// <summary>Removes the rows of a table whose column has a value (any, with a null value).</summary>
    internal FakeMsi Without(string table, string column, string? value = null)
    {
        if (_tables.TryGetValue(table, out List<Dictionary<string, string>>? rows))
        {
            rows.RemoveAll(r => r.TryGetValue(column, out string? v) && (value is null || v == value));
        }
        return this;
    }

    /// <summary>Removes a whole table.</summary>
    internal FakeMsi WithoutTable(string table)
    {
        _tables.Remove(table);
        return this;
    }

    /// <summary>Sets a column of the row whose key column has the key.</summary>
    internal FakeMsi Set(string table, string keyColumn, string key, string column, string value)
    {
        Dictionary<string, string> row = _tables[table].Single(r => r[keyColumn] == key);
        row[column] = value;
        return this;
    }

    /// <summary>The MSI MALP's package project builds, as read back from a real one (a version of it, 0.9.0): every row the checks read.</summary>
    internal static FakeMsi Real(string version)
    {
        FakeMsi msi = new();
        foreach ((string name, string value) in new[]
        {
            ("ALLUSERS", "1"), ("Manufacturer", PackFacts.Authors), ("ProductName", PackFacts.Title), ("ProductVersion", version), ("UpgradeCode", PackFacts.MsiUpgradeCode),
        })
        {
            msi.Add("Property", "Property", name, "Value", value);
        }
        msi.Add("Directory", "Directory", "TARGETDIR", "Directory_Parent", "", "DefaultDir", "SourceDir")
            .Add("Directory", "Directory", "ProgramFiles64Folder", "Directory_Parent", "TARGETDIR", "DefaultDir", "PFiles64")
            .Add("Directory", "Directory", "ProgramMenuFolder", "Directory_Parent", "TARGETDIR", "DefaultDir", "PMenu")
            .Add("Directory", "Directory", "DesktopFolder", "Directory_Parent", "TARGETDIR", "DefaultDir", "Desktop")
            .Add("Directory", "Directory", "InstallFolder", "Directory_Parent", "ProgramFiles64Folder", "DefaultDir", "kqx3ew2n|" + PackFacts.FolderName);
        int n = 0;
        foreach (string file in PackFacts.LayoutFiles)
        {
            string component = file == PackFacts.MainExe ? "AppExe" : "fls" + ++n;
            msi.Add("Component", "Component", component, "Directory_", "InstallFolder", "Condition", "")
                .Add("File", "File", file == PackFacts.MainExe ? "AppExe" : "fil" + n, "Component_", component, "FileName", "h" + n + "_td8on|" + file);
        }
        msi.Add("Component", "Component", "StartMenuShortcut", "Directory_", "ProgramMenuFolder", "Condition", "")
            .Add("Component", "Component", "DesktopShortcut", "Directory_", "DesktopFolder", "Condition", "DESKTOPSHORTCUT=\"1\"")
            .Add("Shortcut", "Shortcut", "StartMenu", "Directory_", "ProgramMenuFolder", "Name", "MALP", "Target", "[InstallFolder]" + PackFacts.MainExe, "Component_", "StartMenuShortcut")
            .Add("Shortcut", "Shortcut", "Desktop", "Directory_", "DesktopFolder", "Name", "MALP", "Target", "[InstallFolder]" + PackFacts.MainExe, "Component_", "DesktopShortcut")
            .Add("AppSearch", "Property", "DESKTOPSHORTCUT", "Signature_", "DesktopShortcutKept")
            .Add("RegLocator", "Signature_", "DesktopShortcutKept", "Root", "2", "Key", @"Software\SGC Labs\MALP", "Name", "DesktopShortcut")
            .Add("Upgrade", "UpgradeCode", PackFacts.MsiUpgradeCode, "VersionMax", version, "ActionProperty", "WIX_UPGRADE_DETECTED")
            .Add("Upgrade", "UpgradeCode", PackFacts.MsiUpgradeCode, "VersionMax", "", "ActionProperty", "WIX_DOWNGRADE_DETECTED");
        msi.Add("CustomAction", "Action", AppClose.ActionName, "Type", "1", "Source", AppClose.BinaryName, "Target", AppClose.EntryPoints[AppClose.ActionName])
            .Add("CustomAction", "Action", AppClose.DeferredName, "Type", "3073", "Source", AppClose.BinaryName, "Target", AppClose.EntryPoints[AppClose.DeferredName])
            .Add("CustomAction", "Action", AppClose.RebootCheckName, "Type", "65", "Source", AppClose.BinaryName, "Target", AppClose.EntryPoints[AppClose.RebootCheckName]);
        foreach ((string action, string sequence, string condition) in new[]
        {
            ("InstallInitialize", "1500", ""), ("RemoveExistingProducts", "1501", ""), (AppClose.ActionName, "1502", ""), ("RemoveFiles", "3500", ""),
            ("InstallFiles", "4000", ""), ("InstallFinalize", "6600", ""), (AppClose.RebootCheckName, "6601", "NOT REMOVE~=\"ALL\" AND VersionNT > 400"),
        })
        {
            msi.Add("InstallExecuteSequence", "Action", action, "Sequence", sequence, "Condition", condition);
        }
        return msi.Add(AppClose.Table, "CloseApplication", "MalpCloseOpenApp", "Target", AppClose.Target, "Condition", "", "Attributes", "40", "TerminateExitCode", "1", "Timeout", "5000", "Sequence", "1")
            .Add(AppClose.Table, "CloseApplication", "MalpWaitForClosed", "Target", AppClose.Target, "Condition", "", "Attributes", "16", "TerminateExitCode", "", "Timeout", "10000", "Sequence", "2");
    }
}
