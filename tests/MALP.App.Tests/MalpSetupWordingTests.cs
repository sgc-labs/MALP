// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
extern alias setup;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Sgc.Setup;
using Sgc.TestSupport;
using MalpSetup = setup::MALP.Setup;

namespace MALP.App.Tests;

/// <summary>
/// MALP's setup window: its words keep to a budget of words on show, use none of the words the family's voice forbids, say what the installer does, and every
/// source file compiled into the setup program carries the GPLv3 section 7 permission its link to WiX's MS-RL library needs.
/// </summary>
[Collection("TextScale")]
public sealed partial class MalpSetupWordingTests
{
    private static SetupWords W => MalpSetup.SetupWording.Words;

    /// <summary>The words a person can read in the window as it opens: text that is shown (not collapsed, as a closed disclosure's is), counting only words (not symbols or icons).</summary>
    private static int Words(FrameworkElement root)
    {
        int total = 0;
        void Walk(DependencyObject node)
        {
            if (node is UIElement { Visibility: not Visibility.Visible }) { return; }
            string? text = node switch { TextBlock t => t.Text, TextBox b => b.Text, _ => null };
            if (text is not null) { total += text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Count(w => w.Any(char.IsLetterOrDigit)); }
            if (node is Visual)
            {
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) { Walk(VisualTreeHelper.GetChild(node, i)); }
            }
        }
        Walk(root);
        return total;
    }

    /// <summary>Every screen the window can show, with its budget of words on show as it opens (the band's name and the buttons included).</summary>
    public static TheoryData<SetupStep, SetupJob, SetupRefusal, int> Screens() => new()
    {
        { SetupStep.Checking, SetupJob.Install, SetupRefusal.None, 5 },
        { SetupStep.Ready, SetupJob.Install, SetupRefusal.None, 23 },
        { SetupStep.Ready, SetupJob.Update, SetupRefusal.None, 10 },
        { SetupStep.Ready, SetupJob.Repair, SetupRefusal.None, 16 },
        { SetupStep.Ready, SetupJob.Remove, SetupRefusal.None, 19 },
        { SetupStep.Working, SetupJob.Install, SetupRefusal.None, 7 },
        { SetupStep.Working, SetupJob.Update, SetupRefusal.None, 7 },
        { SetupStep.Working, SetupJob.Repair, SetupRefusal.None, 8 },
        { SetupStep.Working, SetupJob.Remove, SetupRefusal.None, 7 },
        { SetupStep.Done, SetupJob.Install, SetupRefusal.None, 11 },
        { SetupStep.Done, SetupJob.Update, SetupRefusal.None, 11 },
        { SetupStep.Done, SetupJob.Repair, SetupRefusal.None, 17 },
        { SetupStep.Done, SetupJob.Remove, SetupRefusal.None, 5 },
        { SetupStep.Failed, SetupJob.Install, SetupRefusal.None, 24 },
        { SetupStep.Failed, SetupJob.Update, SetupRefusal.None, 25 },
        { SetupStep.Failed, SetupJob.Repair, SetupRefusal.None, 22 },
        { SetupStep.Failed, SetupJob.Remove, SetupRefusal.None, 24 },
        { SetupStep.Cancelled, SetupJob.Install, SetupRefusal.None, 7 },
        { SetupStep.Cancelled, SetupJob.Remove, SetupRefusal.None, 12 },
        { SetupStep.Refused, SetupJob.Install, SetupRefusal.NewerInstalled, 10 },
        { SetupStep.Refused, SetupJob.Install, SetupRefusal.WindowsUpdates, 18 },
        { SetupStep.Refused, SetupJob.Install, SetupRefusal.WindowsTooOld, 20 },
    };

    [Theory]
    [MemberData(nameof(Screens))]
    public void EveryScreenKeepsToItsBudgetOfWordsOnShow(SetupStep step, SetupJob job, SetupRefusal refusal, int budget) => Sta.Run(() =>
    {
        SetupWindow w = new(MalpSetup.SetupWording.Facts);
        try
        {
            // a finished install, update or repair says where the app is, with the folder the real setup gives it
            string folder = step == SetupStep.Done && job != SetupJob.Remove ? MalpSetup.SetupWording.Facts.InstallFolderIn(@"C:\Program Files\") : "";
            w.Offer([]);   // the "Options" link, on show wherever the window offers it, closed
            w.Present(SetupScreens.For(step, job, refusal, W, 1603, installFolder: folder));
            if (step == SetupStep.Working) { w.Progress(40); w.Step(W.Working[job].Line); }
            Looks.ShowOutOfSight(w);
            Looks.Settle(w);
            int shown = Words((FrameworkElement)w.Content);
            Assert.True(shown <= budget, $"{step} {job} {refusal}: {shown} words on show, budget {budget}");
        }
        finally { w.MayClose = true; w.Close(); }
    });

    /// <summary>The pages for an update or a repair stopped once Windows began, with the program there to open.</summary>
    public static TheoryData<SetupStep, SetupJob, int> MidJobScreens() => new()
    {
        { SetupStep.Cancelled, SetupJob.Update, 15 },
        { SetupStep.Cancelled, SetupJob.Repair, 15 },
        { SetupStep.Failed, SetupJob.Update, 25 },
        { SetupStep.Failed, SetupJob.Repair, 25 },
        { SetupStep.Cancelled, SetupJob.Remove, 14 },
        { SetupStep.Failed, SetupJob.Remove, 25 },
    };

    [Theory]
    [MemberData(nameof(MidJobScreens))]
    public void AnUpdateOrRepairStoppedPartwayKeepsToItsBudgetOfWordsOnShow(SetupStep step, SetupJob job, int budget) => Sta.Run(() =>
    {
        SetupWindow w = new(MalpSetup.SetupWording.Facts);
        try
        {
            w.Present(SetupScreens.For(step, job, SetupRefusal.None, W, 1603, begun: true, programThere: true));
            Looks.ShowOutOfSight(w);
            Looks.Settle(w);
            int shown = Words((FrameworkElement)w.Content);
            Assert.True(shown <= budget, $"{step} {job}: {shown} words on show, budget {budget}");
        }
        finally { w.MayClose = true; w.Close(); }
    });

    /// <summary>The mid-job pages say what is true: the app may have been closed, Windows put things back, and Open is the way on; neither says nothing was changed.</summary>
    [Fact]
    public void AnUpdateOrRepairStoppedPartwayNeverSaysNothingWasChanged()
    {
        foreach (SetupJob job in new[] { SetupJob.Update, SetupJob.Repair })
        {
            foreach (SetupPage p in new[] { W.CancelledMidJob[job], W.FailedMidJob[job] })
            {
                Assert.Equal("MALP may have been closed.", p.Line);
                Assert.Equal("Open MALP", p.Primary);
                Assert.DoesNotContain("Nothing", p.Headline + p.Line, StringComparison.Ordinal);
                Assert.Contains("Windows put back what was there before.", p.LearnMore);
            }
        }
        Assert.Equal("The update was stopped", W.CancelledMidJob[SetupJob.Update].Headline);
        Assert.Equal("The repair was stopped", W.CancelledMidJob[SetupJob.Repair].Headline);
        Assert.Equal("MALP was not updated", W.FailedMidJob[SetupJob.Update].Headline);
        Assert.Equal("MALP was not repaired", W.FailedMidJob[SetupJob.Repair].Headline);
    }

    /// <summary>A finished install, update or repair says where MALP is: the folder the MSI installs into (installer\Package.wxs, under ProgramFiles64Folder); a removal says nothing of a folder.</summary>
    [Fact]
    public void TheFinishedPageSaysTheFolderTheInstallerUsed()
    {
        string package = File.ReadAllText(Repo.File("installer/Package.wxs"));
        Assert.Contains("StandardDirectory Id=\"ProgramFiles64Folder\"", package, StringComparison.Ordinal);
        Assert.Contains("Id=\"InstallFolder\" Name=\"MALP\"", package, StringComparison.Ordinal);
        string folder = MalpSetup.SetupWording.Facts.InstallFolderIn(@"C:\Program Files\");
        Assert.Equal(@"C:\Program Files\MALP", folder);
        foreach (SetupJob job in new[] { SetupJob.Install, SetupJob.Update, SetupJob.Repair })
        {
            SetupScreen done = SetupScreens.For(SetupStep.Done, job, SetupRefusal.None, W, installFolder: folder);
            Assert.Equal(@"Installed in C:\Program Files\MALP", done.Page.Facts[0]);
        }
        SetupScreen removed = SetupScreens.For(SetupStep.Done, SetupJob.Remove, SetupRefusal.None, W, installFolder: folder);
        Assert.DoesNotContain(removed.Page.Facts, f => f.Contains("Installed in", StringComparison.Ordinal));
    }

    /// <summary>What the setup and the app both say, or both name, is the same in each.</summary>
    [Fact]
    public void TheSetupAndTheAppAgree()
    {
        string about = File.ReadAllText(Repo.File("src/MALP.App/AboutWindow.xaml")), app = File.ReadAllText(Repo.File("src/MALP.App/App.xaml.cs"));
        Assert.Contains($"Text=\"{MalpSetup.SetupWording.What.Replace('\u00A0', ' ')}\"", about, StringComparison.Ordinal);
        Assert.Contains(MalpSetup.SetupWording.What, W.Install.Facts);
        SetupFacts facts = MalpSetup.SetupWording.Facts;
        Assert.Contains($"SingleInstance.TryAcquire(\"{facts.OneCopyName}\"", app, StringComparison.Ordinal);
        Assert.Contains($"const string Name = \"{facts.WindowPlacesApp}\";", app, StringComparison.Ordinal);
        Assert.Contains("Placement.Use(Name)", app, StringComparison.Ordinal);
    }

    /// <summary>A removal says what it leaves, and PRIVACY.md says it too.</summary>
    [Fact]
    public void ARemovalSaysThatTheSettingsStay()
    {
        Assert.Equal(["Your settings stay on this PC."], W.Remove.Facts);
        Assert.Contains("your settings", File.ReadAllText(Repo.File("PRIVACY.md")).Split("## Removing it")[1], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WindowsBusyWithAnotherInstallationSaysToLetItFinish()
    {
        foreach (SetupJob job in new[] { SetupJob.Install, SetupJob.Update, SetupJob.Repair })
        {
            SetupPage page = SetupScreens.For(SetupStep.Failed, job, SetupRefusal.None, W, SetupFlow.InstallerBusy).Page;
            Assert.Equal((W.Failed[job].Headline, "Let the other installation finish, then try again."), (page.Headline, page.Line));
            Assert.Equal(["Windows is busy with another installation (error 1618)."], page.Facts);
        }
    }

    /// <summary>The program "Open MALP" starts is where the MSI puts it, and MALP has no earlier install to replace.</summary>
    [Fact]
    public void TheProgramTheSetupOpensIsWhereTheMsiPutsIt()
    {
        string package = File.ReadAllText(Repo.File("installer/Package.wxs"));
        Assert.Contains("Id=\"InstallFolder\" Name=\"MALP\"", package, StringComparison.Ordinal);
        Assert.DoesNotContain("Name=\"current\"", package, StringComparison.Ordinal);   // no subfolder: the program sits in the install folder itself
        Assert.Contains("Source=\"$(var.Publish)\\MALP.App.exe\" KeyPath=\"yes\"", package, StringComparison.Ordinal);
        Assert.Equal(@"MALP\MALP.App.exe", MalpSetup.SetupWording.ProgramPath);
        Assert.Empty(MalpSetup.SetupWording.Facts.EarlierUpgradeCodes);
        Assert.Null(W.RemoveEarlier);
    }

    /// <summary>The two messages Windows' own box shows before the window can keep to a budget of words, headline and line together.</summary>
    [Fact]
    public void TheMessagesWindowsShowsForTheSetupKeepToTheirBudget()
    {
        foreach ((SetupPage page, int budget) in new[] { (W.WindowFailed, 10), (W.FrameworkNeeded, 17) })
        {
            int words = (page.Headline + " " + page.Line).Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
            Assert.True(words <= budget, $"\"{page.Headline}\": {words} words, budget {budget}");
            Assert.Empty(page.Facts);
            Assert.Empty(page.LearnMore);
            Assert.Equal(string.Empty, page.Primary);
        }
        Assert.EndsWith("?", W.FrameworkNeeded.Line, StringComparison.Ordinal);
        Assert.Contains(".NET Framework 4.8", W.FrameworkNeeded.Headline, StringComparison.Ordinal);
        // only the setup window runs on 4.8; the app carries its own .NET, so the message says whose need it is
        Assert.StartsWith("MALP's setup ", W.FrameworkNeeded.Headline, StringComparison.Ordinal);
    }

    /// <summary>What a first install offers under "Options": the desktop shortcut the MSI makes, and nothing else; the policy it links to is the one in this repository.</summary>
    [Fact]
    public void TheOptionsAreTheMsisDesktopShortcutOnly()
    {
        SetupOptions options = MalpSetup.SetupWording.Facts.Options!;
        Assert.Equal("Options", options.Button);
        Assert.Empty(options.Choices);
        SetupAddition shortcut = Assert.Single(options.Additions);
        Assert.Equal("Add a desktop shortcut", shortcut.Label);
        string bundle = File.ReadAllText(Repo.File("installer/Bundle.wxs"));
        Assert.Contains("<Variable Name=\"" + shortcut.Variable + "\"", bundle, StringComparison.Ordinal);
        Assert.Contains("<MsiProperty Name=\"DESKTOPSHORTCUT\" Value=\"[" + shortcut.Variable + "]\"", bundle, StringComparison.Ordinal);
        Assert.Equal("https://github.com/sgc-labs/MALP/blob/main/PRIVACY.md", options.PrivacyPage);
        Assert.True(File.Exists(Repo.File("PRIVACY.md")));
    }

    /// <summary>A removal that stopped never says nothing was changed, and with the program gone its line asks for nothing that has no button.</summary>
    [Fact]
    public void AStoppedOrFailedRemovalNeverSaysNothingWasChanged()
    {
        Assert.Equal("The removal was stopped", W.RemoveCancelled.Headline);
        Assert.Equal("MALP was not removed", W.Failed[SetupJob.Remove].Headline);
        foreach (SetupPage p in new[] { W.RemoveCancelled, W.Failed[SetupJob.Remove] })
        {
            Assert.Equal("MALP may have been closed.", p.Line);
            Assert.Equal("Open MALP", p.Primary);
            Assert.DoesNotContain("Nothing", p.Headline + p.Line, StringComparison.Ordinal);
        }
        SetupScreen noApp = SetupScreens.For(SetupStep.Failed, SetupJob.Remove, SetupRefusal.None, W, 1603, begun: true);
        Assert.Equal("Some of MALP may be missing.", noApp.Page.Line);
        Assert.Equal(SetupButton.Close, noApp.Primary);
        Assert.DoesNotContain("Open", noApp.Page.Line + string.Join(" ", noApp.Page.LearnMore), StringComparison.Ordinal);
    }

    /// <summary>A job Windows refused its permission outright (error 1260, before anything ran) changed nothing, so its page says that and never asks for a restart.</summary>
    [Theory]
    [InlineData(SetupJob.Install, "installed", "installation", "install")]
    [InlineData(SetupJob.Update, "updated", "update", "update")]
    [InlineData(SetupJob.Repair, "repaired", "repair", "repair")]
    [InlineData(SetupJob.Remove, "removed", "removal", "remove")]
    public void AJobWindowsRefusedItsPermissionSaysNothingWasChanged(SetupJob job, string done, string noun, string verb)
    {
        SetupPage p = SetupScreens.For(SetupStep.Failed, job, SetupRefusal.None, W, SetupFlow.PermissionBlocked).Page;
        Assert.Equal($"MALP was not {done}", p.Headline);
        Assert.Equal("Nothing on this PC was changed.", p.Line);
        Assert.Equal(["Windows did not let it start (error 1260)."], p.Facts);
        Assert.Equal([$"This PC's settings refused the permission the {noun} needs. Ask an administrator of this PC to {verb} MALP."], p.LearnMore);
        Assert.DoesNotContain("Restart", string.Join(" ", p.LearnMore), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, p.Primary);
    }

    [Theory]
    [InlineData(SetupJob.Install)]
    [InlineData(SetupJob.Update)]
    [InlineData(SetupJob.Repair)]
    [InlineData(SetupJob.Remove)]
    public void AJobWindowsRefusedItsPermissionKeepsToItsBudgetOfWordsOnShow(SetupJob job) => Sta.Run(() =>
    {
        SetupWindow w = new(MalpSetup.SetupWording.Facts);
        try
        {
            w.Present(SetupScreens.For(SetupStep.Failed, job, SetupRefusal.None, W, SetupFlow.PermissionBlocked));
            Looks.ShowOutOfSight(w);
            Looks.Settle(w);
            int shown = Words((FrameworkElement)w.Content);
            Assert.True(shown <= 22, $"{shown} words on show, budget 22");
        }
        finally { w.MayClose = true; w.Close(); }
    });

    /// <summary>A job Windows can finish only when the PC restarts (exit code 3010) is not done yet: its page asks for the restart, never says the job is done, and has only Close.</summary>
    [Theory]
    [InlineData(SetupJob.Install, "installation", "Then open MALP.")]
    [InlineData(SetupJob.Update, "update", "Then open MALP.")]
    [InlineData(SetupJob.Repair, "repair", "Then open MALP.")]
    [InlineData(SetupJob.Remove, "removal", "")]
    public void AJobThatNeedsARestartToFinishAsksForItAndNeverSaysItIsDone(SetupJob job, string noun, string line)
    {
        SetupScreen s = SetupScreens.For(SetupStep.Done, job, SetupRefusal.None, W, SetupFlow.RestartRequired, installFolder: @"C:\Program Files\MALP", restartRequired: true);
        Assert.Equal($"Restart this PC to finish the {noun}", s.Page.Headline);
        Assert.Equal(line, s.Page.Line);
        Assert.Empty(s.Page.Facts);
        Assert.Empty(s.Page.LearnMore);
        Assert.Equal(string.Empty, s.Page.Primary);
        Assert.Equal(SetupButton.Close, s.Primary);
        Assert.Equal(SetupButton.None, s.Secondary);
        Assert.Equal(SetupButton.None, s.Danger);
        Assert.Equal(Sgc.Core.SummaryLevel.Paused, s.Level);
    }

    [Theory]
    [InlineData(SetupJob.Install, 12)]
    [InlineData(SetupJob.Update, 12)]
    [InlineData(SetupJob.Repair, 12)]
    [InlineData(SetupJob.Remove, 9)]
    public void AJobThatNeedsARestartToFinishKeepsToItsBudgetOfWordsOnShow(SetupJob job, int budget) => Sta.Run(() =>
    {
        SetupWindow w = new(MalpSetup.SetupWording.Facts);
        try
        {
            w.Present(SetupScreens.For(SetupStep.Done, job, SetupRefusal.None, W, SetupFlow.RestartRequired, installFolder: @"C:\Program Files\MALP", restartRequired: true));
            Looks.ShowOutOfSight(w);
            Looks.Settle(w);
            int shown = Words((FrameworkElement)w.Content);
            Assert.True(shown <= budget, $"{job}: {shown} words on show, budget {budget}");
        }
        finally { w.MayClose = true; w.Close(); }
    });

    [Fact]
    public void NoScreenUsesAWordTheFamilysVoiceForbids()
    {
        List<string> all = [W.Preparing, W.CancelButton, W.CloseButton, W.RemoveButton, W.LearnMoreButton, W.CheckingStatus, W.GoHelp, W.SettingsName,
            MalpSetup.SetupWording.DesktopShortcut.Label, MalpSetup.SetupWording.Facts.Options!.Button, MalpSetup.SetupWording.Facts.Options.Saving];
        foreach (string name in new[] { MalpSetup.SetupWording.Facts.AppName, W.SettingsName })
        {
            foreach (string line in new[] { W.NotOpened, W.NotOpenedYet })
            {
                string said = line.Replace("{name}", name, StringComparison.Ordinal);
                all.Add(said);
                Assert.True(said.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 11, said);
            }
        }
        foreach (SetupPage p in new[] { W.Checking, W.Install, W.Update, W.Repair, W.Remove, W.Cancelled, W.RemoveCancelled, W.NewerInstalled, W.WindowsUpdates, W.WindowsTooOld, W.WindowFailed, W.FrameworkNeeded }
            .Concat(W.Working.Values).Concat(W.Done.Values).Concat(W.Failed.Values).Concat(W.CancelledMidJob.Values).Concat(W.FailedMidJob.Values).Concat(W.Blocked.Values).Concat(W.Busy.Values).Concat(W.RestartNeeded.Values))
        {
            all.AddRange([p.Headline, p.Line, p.Primary, .. p.Facts, .. p.LearnMore]);
            Assert.True(p.Line.Length == 0 || p.Line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 8, $"\"{p.Line}\": aim for eight words (DESIGN_SYSTEM.md section 11)");
        }
        string text = string.Join("\n", all);
        // what it will do is not claimed until it does it
        foreach (string notYet in new[] { "latency", "ping ", "quality", "outage", "history", "allowance" })
        {
            Assert.DoesNotContain(notYet, text, StringComparison.OrdinalIgnoreCase);
        }
        // DESIGN_SYSTEM.md sections 10 and 11
        foreach (string banned in new[] { "Wizard", "Readme", "Please", "please", "Click Next", "Stargate", "proxy", "service", "broker", "Oops", "!" })
        {
            Assert.DoesNotContain(banned, text, StringComparison.Ordinal);
        }
        Assert.DoesNotMatch(Capitals().ToString(), text.Replace("GNU", "", StringComparison.Ordinal).Replace(".NET Framework", "", StringComparison.Ordinal).Replace("MALP", "", StringComparison.Ordinal));
        Assert.EndsWith("…", W.RemoveButton, StringComparison.Ordinal);   // it asks first
    }

    [Fact]
    public void EverySourceFileOfTheSetupProgramCarriesTheSection7Permission()
    {
        // the setup program links WiX's MS-RL library, so every file compiled into it says so (as sgc-shared's Sgc.Setup does)
        const string Permission = "Additional permission under GNU GPL version 3 section 7";
        string project = File.ReadAllText(Repo.File("src/MALP.Setup/MALP.Setup.csproj"));
        List<string> files = [.. Directory.EnumerateFiles(Repo.File("src/MALP.Setup"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))];
        foreach (Match m in Linked().Matches(project))
        {
            // a file of the library's is named from $(SgcRoot), the library's own folder (Directory.Build.props)
            const string FromLibrary = "$(SgcRoot)";
            string named = m.Groups[1].Value;
            files.Add(named.StartsWith(FromLibrary, StringComparison.Ordinal)
                ? Path.GetFullPath(Repo.LibraryFile(named[FromLibrary.Length..]))
                : Path.GetFullPath(Path.Combine(Repo.File("src/MALP.Setup"), named)));
        }
        Assert.Contains(files, f => f.EndsWith("MalpMark.cs", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("Net48.cs", StringComparison.Ordinal));   // the 4.8 build's stand-ins
        Assert.All(files, f => Assert.True(File.Exists(f), f));
        foreach (string f in files)
        {
            Assert.True(File.ReadAllText(f).Contains(Permission, StringComparison.Ordinal), $"{f} is compiled into the setup program and lacks the section 7 permission");
        }
    }

    [GeneratedRegex("Compile Include=\"([^\"]+)\"")]
    private static partial Regex Linked();

    // words in all capitals of three letters or more, which the voice does not use (sentence case; DESIGN_SYSTEM.md section 3)
    [GeneratedRegex(@"\b[A-Z]{3,}\b")]
    private static partial Regex Capitals();
}
