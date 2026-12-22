// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using Sgc.Shell;

namespace MALP.App;

/// <summary>What MALP is, its version, and the pages that belong to it.</summary>
internal sealed partial class AboutWindow : Window
{
    internal const string LicenceOnline = "https://www.gnu.org/licenses/gpl-3.0.html";
    internal const string SourceOnline = "https://github.com/sgc-labs/MALP";
    internal const string NoticesOnline = SourceOnline + "/blob/main/THIRD-PARTY-NOTICES.md";
    internal const string VersionsOnline = SourceOnline + "/releases";
    internal const string ReportOnline = SourceOnline + "/issues/new/choose";

    /// <summary>What it says before the address of a page that could not be opened, which has a line of its own.</summary>
    internal const string CouldNotOpen = "It could not be opened here. You can find it at\n";

    private readonly Func<ProcessStartInfo, Process?> _start;
    private readonly Action<string, Exception> _logError;

    /// <param name="start">Opens a file or an address, never as administrator.</param>
    /// <param name="programDir">Where the licence and the notices are.</param>
    /// <param name="logError">Told why something could not be opened.</param>
    public AboutWindow(Func<ProcessStartInfo, Process?> start, string programDir, Action<string, Exception> logError)
    {
        (_start, _logError) = (start, logError);
        BrandWindow.Prepare(this);
        InitializeComponent();
        RefreshLook();
        ScrollAccess.FitToScreen(this);
        ScrollAccess.KeyboardReachable(AScroll, "About MALP, scrolling text");

        AVersion.Text = "Version " + Version;
        ALicence.Click += (_, _) => Open(StartFor(programDir, "LICENSE", LicenceOnline), LicenceOnline);
        ANotices.Click += (_, _) => Open(StartFor(programDir, "THIRD-PARTY-NOTICES.md", NoticesOnline), NoticesOnline);
        ASource.Click += (_, _) => Open(Online(SourceOnline), SourceOnline);
        AVersions.Click += (_, _) => Open(Online(VersionsOnline), VersionsOnline);
        AReport.Click += (_, _) => Open(Online(ReportOnline), ReportOnline);
        AClose.Click += (_, _) => Close();
    }

    /// <summary>MALP's version, without the commit the build adds after a plus.</summary>
    internal static string Version { get; } =
        typeof(AboutWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    /// <summary>The theme or high contrast changed.</summary>
    public void RefreshLook()
    {
        BrandWindow.ColourTitleBar(this, hideTitle: true);   // the banner says the name
        AMark.Child = MalpMark.Draw();
    }

    /// <summary>The file in Notepad when it is beside the program, or its page in the browser.</summary>
    internal static ProcessStartInfo StartFor(string programDir, string file, string online)
    {
        string path = Path.Combine(programDir, file);
        return File.Exists(path)
            ? new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "notepad.exe")) { UseShellExecute = false, ArgumentList = { path } }
            : Online(online);
    }

    private static ProcessStartInfo Online(string address) => new(address) { UseShellExecute = true };

    private void Open(ProcessStartInfo info, string online)
    {
        try
        {
            using Process? _ = _start(info);
            AProblem.Visibility = Visibility.Collapsed;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            AProblem.Visibility = Visibility.Visible;   // first: a screen reader is not told of a line that is hidden
            LiveRegion.Say(AProblem, CouldNotOpen + online, always: true);
            _logError("opening " + online, e);
        }
    }
}
