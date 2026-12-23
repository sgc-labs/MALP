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
using System.Windows.Controls;
using System.Windows.Media;
using MALP.App;
using Sgc.Setup;

namespace MALP.Setup;

/// <summary>
/// Every word MALP's setup window shows (DESIGN_SYSTEM.md sections 10 and 11): one statement on a page, a short line, what a person must see before
/// installing on show, the rest behind Learn more. MalpSetupWordingTests holds them to it.
/// </summary>
internal static class SetupWording
{
    /// <summary>The app's program, from the 64-bit Program Files folder: where the MSI puts it (installer\Package.wxs) and what "Open MALP" starts.</summary>
    internal const string ProgramPath = @"MALP\MALP.App.exe";

    /// <summary>What MALP does, in About's own words. Its last sentence stays on one line.</summary>
    internal const string What = "MALP shows how fast your PC is downloading and uploading. It\u00A0sends\u00A0nothing.";

    /// <summary>A shortcut on the desktop, not ticked. The MSI makes it, keeps it over an update or a repair and removes it with the app (installer\Package.wxs).</summary>
    internal static SetupAddition DesktopShortcut { get; } = new()
    {
        Label = "Add a desktop shortcut",
        Variable = "DesktopShortcut",
    };

    private static SetupPage Page(string headline, string line = "", string[]? facts = null, string[]? more = null, string primary = "") =>
        new(headline, line, facts ?? [], more ?? [], primary);

    /// <summary>The words.</summary>
    internal static SetupWords Words { get; } = new()
    {
        Checking = Page("Checking this PC…"),
        Install = Page("Install MALP?", "", [What],
            [
                "It is installed for every account on this PC.",
                "To remove MALP later, use Windows' list of installed apps.",
                "It is free, open-source software. About shows its licence once MALP is installed.",
            ],
            "Install"),
        // the setup closes open copies just before the package runs, and the MSI any that are left; only "Open MALP" on the last page starts it again
        Update = Page("Update MALP?", "MALP closes while it updates.", primary: "Update"),
        Repair = Page("Repair MALP?", "Already installed. Repair puts back missing files.", more: ["MALP closes while it is repaired."], primary: "Repair"),
        Remove = Page("Remove MALP?", "Its files and shortcuts are removed.", [SettingsStay], ["MALP closes while it is removed.", "You can install MALP again later."], "Remove"),
        Working = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Install] = Page("Installing MALP", "Copying MALP's files"),
            [SetupJob.Update] = Page("Updating MALP", "Replacing MALP's files"),
            [SetupJob.Repair] = Page("Repairing MALP", "Putting back MALP's files"),
            [SetupJob.Remove] = Page("Removing MALP", "Removing MALP's files"),
        },
        Done = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Install] = Page("MALP is installed", primary: "Open MALP"),
            [SetupJob.Update] = Page("MALP is updated", primary: "Open MALP"),
            [SetupJob.Repair] = Page("MALP is repaired", "Its files are back in place.", primary: "Open MALP"),
            [SetupJob.Remove] = Page("MALP is removed"),
        },
        // Windows replaces or removes some files only when the PC restarts (exit code 3010), so the job is not done until then
        RestartNeeded = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Install] = Page("Restart this PC to finish the installation", "Then open MALP."),
            [SetupJob.Update] = Page("Restart this PC to finish the update", "Then open MALP."),
            [SetupJob.Repair] = Page("Restart this PC to finish the repair", "Then open MALP."),
            [SetupJob.Remove] = Page("Restart this PC to finish the removal"),
        },
        Failed = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Install] = Page("MALP was not installed", "Nothing on this PC was changed.", [Reason], [Retry]),
            [SetupJob.Update] = Page("MALP was not updated", "The version you had is still installed.", [Reason], [Retry]),
            [SetupJob.Repair] = Page("MALP was not repaired", "It is still installed.", [Reason], [Retry]),
            [SetupJob.Remove] = Page("MALP was not removed", MayBeClosed, [Reason], [Retry], "Open MALP"),
        },
        // once Windows has begun, the MSI may have closed the app, and the setup cannot tell whether it was open
        CancelledMidJob = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Update] = Page("The update was stopped", MayBeClosed, more: [PutBack], primary: "Open MALP"),
            [SetupJob.Repair] = Page("The repair was stopped", MayBeClosed, more: [PutBack], primary: "Open MALP"),
        },
        FailedMidJob = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Update] = Page("MALP was not updated", MayBeClosed, [Reason], [PutBack, Retry], "Open MALP"),
            [SetupJob.Repair] = Page("MALP was not repaired", MayBeClosed, [Reason], [PutBack, Retry], "Open MALP"),
        },
        Cancelled = Page("Nothing was changed"),
        RemoveCancelled = Page("The removal was stopped", MayBeClosed, primary: "Open MALP"),
        RemoveStoppedWithoutApp = "Some of MALP may be missing.",
        // a rule of this PC refused the job before it changed anything, and a restart would not change the rule
        Blocked = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Install] = Page("MALP was not installed", "Nothing on this PC was changed.", [BlockedReason], [Refused("installation", "install")]),
            [SetupJob.Update] = Page("MALP was not updated", "Nothing on this PC was changed.", [BlockedReason], [Refused("update", "update")]),
            [SetupJob.Repair] = Page("MALP was not repaired", "Nothing on this PC was changed.", [BlockedReason], [Refused("repair", "repair")]),
            [SetupJob.Remove] = Page("MALP was not removed", "Nothing on this PC was changed.", [BlockedReason], [Refused("removal", "remove")]),
        },
        Busy = new Dictionary<SetupJob, SetupPage>
        {
            [SetupJob.Install] = Page("MALP was not installed", BusyLine, [BusyReason]),
            [SetupJob.Update] = Page("MALP was not updated", BusyLine, [BusyReason]),
            [SetupJob.Repair] = Page("MALP was not repaired", BusyLine, [BusyReason]),
        },
        WindowFailed = Page("MALP's setup could not open its window", "Nothing was changed."),
        // Windows' own yes-or-no message, before the window; yes opens Microsoft's page for 4.8
        FrameworkNeeded = Page("MALP's setup needs .NET Framework 4.8, a free part of Windows", "Nothing was changed. Open Microsoft's page?"),
        NewerInstalled = Page("A newer MALP is installed", "Nothing was changed.", primary: "Open MALP"),
        WindowsUpdates = Page("Windows needs its updates first", "Install them, then run this again.",
            more: ["MALP needs the latest Windows updates. Install all of them, restart this PC, then run this again."], primary: "Open Windows Update"),
        // below build 14393 (Windows 10 version 1607), the oldest Windows the app's .NET runs on, the app could never start
        WindowsTooOld = Page("MALP needs a newer Windows", "It needs Windows 10 version 1607 or later.", ["Nothing was changed."],
            ["A Windows 10 PC that is not up to date needs all its Windows updates first.", "On an older Windows, use a PC with Windows 10 or later."]),
        Preparing = "Getting ready",
        CancelButton = "Cancel",
        CloseButton = "Close",
        RemoveButton = "Remove MALP…",
        LearnMoreButton = "Learn more",
        GoHelp = "Windows may ask for your permission next.",
        CheckingStatus = "Checking…",
        InstalledIn = "Installed in {folder}",
        NotOpened = "{name} did not open. Open it from the Start menu.",
        // Windows had not answered when the setup stopped waiting: it may have opened or failed, so the line holds either way
        NotOpenedYet = "{name} may open. If not, open it from the Start menu.",
        SettingsName = "Settings",
    };

    // the setup deletes the file of window places only; settings.json and the log of problems stay (PRIVACY.md)
    private const string SettingsStay = "Your settings stay on this PC.";

    private const string MayBeClosed = "MALP may have been closed.";

    // Burn rolls an update or a repair back when it stops after Windows began
    private const string PutBack = "Windows put back what was there before.";

    private const string Reason = "Windows stopped it before it finished (error {code}).";

    private const string BusyLine = "Let the other installation finish, then try again.", BusyReason = "Windows is busy with another installation (error {code}).";

    private const string BlockedReason = "Windows did not let it start (error {code}).";

    private const string Retry = "Restart this PC, then try again.";

    private static string Refused(string job, string verb) =>
        "This PC's settings refused the permission the " + job + " needs. Ask an administrator of this PC to " + verb + " MALP.";

    /// <summary>What the family's setup window is given.</summary>
    internal static SetupFacts Facts { get; } = new("MALP", static () => new Viewbox { Child = MalpMark.Draw(), Stretch = Stretch.Uniform }, Words, ProgramPath)
    {
        WindowPlacesApp = "MALP",   // the name the app gives Placement.Use
        OneCopyName = "SGCLabs.MALP",   // the app's one-copy lock, which it listens on to be asked to close
        Options = new SetupOptions
        {
            Button = "Options",
            Saving = "Saving your choices",
            Additions = [DesktopShortcut],
            PrivacyLabel = "Privacy policy",
            PrivacyPage = "https://github.com/sgc-labs/MALP/blob/main/PRIVACY.md",
        },
    };
}
