// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors

namespace MALP.App.Tests;

/// <summary>What MALP's project is as built: it does not reference the installer library, which only an app that has an installer may (Puddle Jumper's, so far).</summary>
public sealed class BuiltProjectsTests
{
    [Fact]
    public void MalpDoesNotReferenceVelopack() => BuiltOutput.AssertReferencesNoVelopack("MALP.App");
}
