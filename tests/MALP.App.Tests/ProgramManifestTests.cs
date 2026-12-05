// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors

namespace MALP.App.Tests;

/// <summary>What MALP's program says about DPI and the level it runs at (issue sgc-labs/Chappaai#195: one shared manifest, per-monitor aware, as the user who starts it).</summary>
public sealed class ProgramManifestTests
{
    [Fact]
    public void TheProgramDeclaresPerMonitorDpiAwarenessVersionTwoInTheProgramItself() => ProgramManifest.AssertDeclaresPerMonitorDpiAwarenessVersionTwo("MALP.App");

    [Fact]
    public void TheProgramStillRunsAsTheUserWhoStartsIt() => ProgramManifest.AssertRunsAsTheUserWhoStartsIt("MALP.App");

    [Fact]
    public void TheProgramUsesTheSharedManifestFile() => ProgramManifest.AssertUsesTheSharedManifestFile("MALP.App");
}
