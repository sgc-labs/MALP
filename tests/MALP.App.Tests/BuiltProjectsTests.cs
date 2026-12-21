// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Diagnostics;
using System.IO;

namespace MALP.App.Tests;

/// <summary>What MALP's project is as built: it does not reference the installer library, which only an app that has an installer may (Puddle Jumper's, so far),
/// and the files it ships say whose they are.</summary>
public sealed class BuiltProjectsTests
{
    [Fact]
    public void MalpDoesNotReferenceVelopack() => BuiltOutput.AssertReferencesNoVelopack("MALP.App");

    /// <summary>
    /// In MALP's own output folder, MALP's program says MALP is its product and each shared library says SGC Labs (the library's Directory.Build.props sets it,
    /// and MALP's must not change it); every file names SGC Labs as its company.
    /// </summary>
    [Theory]
    [InlineData("MALP.App.exe", "MALP")]
    [InlineData("MALP.App.dll", "MALP")]
    [InlineData("Sgc.Core.dll", "SGC Labs")]
    public void EachShippedFileNamesItsProductAndSgcLabs(string file, string product)
    {
        string path = Path.Combine(BuiltOutput.Folder("MALP.App"), file);
        Assert.True(File.Exists(path), $"{path} was not built");
        FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
        Assert.Equal(product, info.ProductName);
        Assert.Equal("SGC Labs", info.CompanyName);
    }
}
