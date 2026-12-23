// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;

namespace MALP.App.Tests;

/// <summary>
/// How the program is published for the installer (src\Release.Publish.props of the shared library): one self-contained file for 64-bit Windows that
/// looks for .NET only beside itself, and a runtime that reads no start-up hook from the environment, in every build.
/// </summary>
public sealed class ReleasePublishTests
{
    private const string Project = "src/MALP.App/MALP.App.csproj";

    [Fact]
    public void ReleasePublishIsOneSelfContainedFile()
    {
        Dictionary<string, string> p = Dotnet.Evaluate(Project, releasePublish: true,
            "RuntimeIdentifier", "SelfContained", "PublishSingleFile", "AppHostDotNetSearch", "StartupHookSupport");
        Assert.Equal("win-x64", p["RuntimeIdentifier"]);
        Assert.Equal("true", p["SelfContained"]);
        Assert.Equal("true", p["PublishSingleFile"]);
        Assert.Equal("AppLocal", p["AppHostDotNetSearch"]);
        Assert.Equal("false", p["StartupHookSupport"]);
    }

    [Fact]
    public void PlainBuildReadsNoStartupHookEither()
    {
        Dictionary<string, string> p = Dotnet.Evaluate(Project, releasePublish: false, "StartupHookSupport", "SelfContained");
        Assert.Equal("false", p["StartupHookSupport"]);
        Assert.NotEqual("true", p["SelfContained"]);
    }
}
