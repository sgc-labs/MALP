// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using Sgc.Shell.Design;

namespace MALP.App.Tests;

/// <summary>Every name of the shared design that MALP's code asks for is one the library has. WPF says nothing of one that is missing: it draws nothing there.</summary>
public sealed partial class DesignNamesTests
{
    [Theory]
    [InlineData(BrandMode.Light)]
    [InlineData(BrandMode.Dark)]
    [InlineData(BrandMode.HighContrast)]
    public void TheLibraryHasEveryNameMalpUses(BrandMode mode) => Sta.Run(() =>
    {
        FrameworkElement scope = new();
        BrandTheme.Use(scope, mode);
        string[] used = [.. Directory.EnumerateFiles(Path.Combine(Repo.Root, "src", "MALP.App"), "*", SearchOption.AllDirectories)
            .Where(static file => file.EndsWith(".xaml", StringComparison.Ordinal) || file.EndsWith(".cs", StringComparison.Ordinal))
            .SelectMany(static file => Name().Matches(File.ReadAllText(file)).Select(static found => found.Value)).Distinct()];
        Assert.Contains("Brand.ChartUse", used);
        Assert.All(used, name => Assert.True(scope.TryFindResource(name) is not null, name));
    });

    [GeneratedRegex("Brand[.](?!xaml)[A-Z][A-Za-z0-9]*([.][A-Z0-9][A-Za-z0-9]*)*")]
    private static partial Regex Name();
}
