// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Text.RegularExpressions;

namespace MALP.App.Tests;

/// <summary>.github/workflows/build.yml: the checks a run on GitHub must keep.</summary>
public sealed class BuildWorkflowTests
{
    private static readonly string Workflow = File.ReadAllText(Sgc.TestSupport.Repo.File(".github/workflows/build.yml")).Replace("\r\n", "\n");

    // -Tracked reads git's list by its bytes; a plain "git ls-files |" loses the files whose names have letters outside ASCII
    [Fact]
    public void TheBuildLooksForPersonalDataInEveryTrackedFile()
    {
        Assert.Matches(new Regex("(?m)^          & \\.\\\\lib\\\\sgc-shared\\\\tools\\\\Test-PersonalData\\.ps1 -GenericOnly -Tracked\n          exit \\$LASTEXITCODE$"), Workflow);
        Assert.DoesNotContain("git ls-files |", Workflow, StringComparison.Ordinal);
    }
}
