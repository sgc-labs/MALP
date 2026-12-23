// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
extern alias setup;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using MalpPack;
using Sgc.Core;
using Sgc.Setup;
using MalpSetup = setup::MALP.Setup;

namespace MALP.App.Tests;

/// <summary>docs/audit/lifecycle.json, which tells the test in the virtual machines what to press and look for, against the setup program and the app it is about.</summary>
public sealed class InstallerTestSettingsTests
{
    private static readonly JsonElement Settings = JsonElement.Parse(File.ReadAllText(Repo.File("docs/audit/lifecycle.json")));

    private static SetupWords W => MalpSetup.SetupWording.Words;

    private static string[] List(JsonElement from, string name) => [.. from.GetProperty(name).EnumerateArray().Select(static e => e.GetString()!)];

    [Fact]
    public void TheVersionIsTheOneThePackReads()
    {
        JsonElement version = Settings.GetProperty("version");
        string file = File.ReadAllText(Repo.File(version.GetProperty("file").GetString()!));
        Assert.Equal(PackPlan.VersionFromProps(file), Assert.Single(Regex.Matches(file, version.GetProperty("pattern").GetString()!)).Groups[1].Value);
    }

    /// <summary>Each button it presses is on the page it comes to, under the words the setup gives it.</summary>
    [Fact]
    public void TheButtonsAreTheSetupsOwn()
    {
        string close = W.CloseButton;
        Dictionary<string, string[]> pressed = new()
        {
            ["install"] = [W.Install.Primary, close],
            ["repair"] = [W.Repair.Primary, close],
            ["update"] = [W.Update.Primary, close],
            ["remove"] = [W.RemoveButton, W.Remove.Primary, close],
            ["removeFromApps"] = [W.Remove.Primary, close],
        };
        JsonElement window = Settings.GetProperty("window");
        Assert.Equal(pressed.Keys, window.EnumerateObject().Select(static p => p.Name));
        foreach ((string job, string[] words) in pressed)
        {
            string[] rules = List(window, job);
            Assert.Equal(words.Length, rules.Length);
            Assert.All(rules.Zip(words), static pair => Assert.Matches(pair.First[(pair.First.IndexOf('=') + 1)..], pair.Second));
        }
    }

    /// <summary>What it says MALP puts on a PC is what the MSI and the app put there.</summary>
    [Fact]
    public void WhatMalpOwnsIsWhatItPutsThere()
    {
        JsonElement owns = Settings.GetProperty("owns"), app = Settings.GetProperty("app");
        string programs = @"C:\Program Files\", package = File.ReadAllText(Repo.File("installer/Package.wxs"));
        Assert.Equal(MalpSetup.SetupWording.Facts.AppName, Settings.GetProperty("displayName").GetString());
        Assert.Equal(programs + MalpSetup.SetupWording.ProgramPath, app.GetProperty("program").GetString());
        Assert.Contains(MalpSetup.SetupWording.Facts.InstallFolderIn(programs), List(owns, "paths"));
        Assert.Equal(2, List(owns, "paths").Count(static p => p.EndsWith(@"\MALP.lnk", StringComparison.Ordinal)));
        Assert.Equal(2, Regex.Count(package, "<Shortcut Id=\"\\w+\" Name=\"MALP\""));
        Assert.Equal([PackFacts.MsiUpgradeCode], List(owns, "upgradeCodes"));
        Assert.Equal([@"HKEY_LOCAL_MACHINE\SOFTWARE\SGC Labs\MALP"], List(owns, "registry"));
        Assert.Contains(@"Key=""Software\SGC Labs\MALP""", package, StringComparison.Ordinal);
        string places = WindowPlacesFile.PathIn(@"D:\profile\AppData\Local", MalpSetup.SetupWording.Facts.WindowPlacesApp!);
        Assert.Equal([Path.GetRelativePath(@"D:\profile", Path.GetDirectoryName(places)!)], List(owns, "userPaths"));
        Assert.Matches(Settings.GetProperty("setupProcess").GetString()!, Path.GetFileNameWithoutExtension(PackFacts.SetupWindow));
        Assert.Matches(Settings.GetProperty("setupProcess").GetString()!, PackFacts.SetupName("0.1.0"));
        Assert.Matches(owns.GetProperty("processPathPattern").GetString()!, Path.GetFileNameWithoutExtension(PackFacts.MainExe));
    }
}
