// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors

using System.IO;
using System.Text.RegularExpressions;
using MalpPack;

namespace MALP.App.Tests;

/// <summary>
/// THIRD-PARTY-NOTICES.md names what the setup program really holds: the .NET runtime and WPF, and the WiX Toolset's parts under the MS-RL (the engine, the two
/// files beside the setup window and the util extension's custom-action DLL), at the version the projects pin. A part the build gains is named here first,
/// or these tests fail, so the notices cannot fall behind the setup again.
/// </summary>
public sealed class ThirdPartyNoticesTests
{
    private static string Notices => File.ReadAllText(Repo.File("THIRD-PARTY-NOTICES.md"));

    private static string PinnedWixVersion()
    {
        string project = File.ReadAllText(Repo.File("installer/MALP.Package.wixproj"));
        Match pinned = Regex.Match(project, "Include=\"WixToolset.Util.wixext\" Version=\"([0-9.]+)\"");
        Assert.True(pinned.Success, "installer/MALP.Package.wixproj names no version of WixToolset.Util.wixext.");
        return pinned.Groups[1].Value;
    }

    [Fact]
    public void TheNoticesNameEveryLibraryTheAppShips()
    {
        string[] others = [.. Directory.EnumerateFiles(BuiltOutput.Folder("MALP.App"), "*.dll").Select(f => Path.GetFileNameWithoutExtension(f))
            .Where(static name => !name.StartsWith("MALP.", StringComparison.Ordinal) && !name.StartsWith("Sgc.", StringComparison.Ordinal))];
        Assert.NotEmpty(others);
        string text = Notices;
        Assert.All(others, name => Assert.Matches(@"(?<![\w.])" + Regex.Escape(name) + @"(?!\.?\w)", text));   // H.NotifyIcon is not named by H.NotifyIcon.Wpf
    }

    /// <summary>The files of .NET that Microsoft does not give out under MIT (dotnet/core, license-information-windows.md) are named with their own licence.</summary>
    [Fact]
    public void TheNoticesNameTheFilesOfDotNetThatAreNotUnderMit()
    {
        string text = Notices;
        Assert.All(PackFacts.LayoutFiles.Where(static file => file is "D3DCompiler_47_cor3.dll" or "PresentationNative_cor3.dll" or "vcruntime140_cor3.dll" or "wpfgfx_cor3.dll"),
            file => Assert.Contains($"`{file}`", text, StringComparison.Ordinal));
        Assert.Contains(".NET Library License", text, StringComparison.Ordinal);
        Assert.Contains("Windows SDK License", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNoticesNameTheWixPartsTheSetupShips()
    {
        string text = Notices;
        foreach (string part in new[] { "WiX Toolset", "Microsoft Reciprocal License (MS-RL)", "Burn", "WixToolset.BootstrapperApplicationApi.dll", "mbanative.dll", "WixToolset.Util.wixext" })
        {
            Assert.Contains(part, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheNoticesGiveTheWixVersionTheProjectsPin()
    {
        string version = PinnedWixVersion();
        Assert.Contains($"**Version:** {version}, built from the WiX Toolset's source at the tag `v{version}`", Notices, StringComparison.Ordinal);
        foreach (string project in new[] { "installer/MALP.Package.wixproj", "installer/MALP.Bundle.wixproj" })
        {
            Assert.Contains($"Sdk=\"WixToolset.Sdk/{version}\"", File.ReadAllText(Repo.File(project)), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TheNoticesDoNotSayTheSetupsOwnPartsAreNotShipped()
    {
        string text = Notices;
        int notIncluded = text.IndexOf("## Not included", StringComparison.Ordinal);
        Assert.True(notIncluded > 0);
        string section = text[notIncluded..];
        Assert.DoesNotContain("the .NET SDK, xUnit, coverlet", section, StringComparison.Ordinal);
        Assert.Contains("Of the WiX Toolset only the parts named", section, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNoticesNameTheSetupWindowsSourcePathThatCarriesTheSection7Permission()
    {
        Assert.Contains(@"src\MALP.Setup\Program.cs", Notices, StringComparison.Ordinal);
        Assert.True(File.Exists(Repo.File("src/MALP.Setup/Program.cs")));
        Assert.Contains("Additional permission under GNU GPL version 3 section 7", File.ReadAllText(Repo.File("src/MALP.Setup/Program.cs")), StringComparison.Ordinal);
    }
}
