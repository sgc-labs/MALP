// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors

namespace MALP.App.Tests;

/// <summary>
/// Issue sgc-labs/Chappaai#175: MALP keeps its logos and icon in its own folder (assets\logo-malp), so splitting the repository per app (sgc-labs/Chappaai#80) takes the folder
/// with the app and untangles nothing. The checks are shared (<see cref="AssetOwnershipRules"/>): a project may only name its own app's folder, and every
/// asset path of this app written anywhere in the repository (a project, a script, a workflow, a test, a document) is a path that exists.
/// </summary>
public sealed class AssetOwnershipTests
{
    // the folders that belong to this app; the one place that says which asset folder is whose
    private static readonly string[] Owners = ["src/MALP.App", "src/MALP.Setup", "tools/MalpPack", "tests/MALP.App.Tests"];

    [Fact]
    public void ProjectsOnlyNameTheirOwnAppsAssets() => AssetOwnershipRules.AssertProjectsOnlyNameTheirOwnAppsAssets("malp", Owners);

    [Fact]
    public void EveryAssetPathOfThisAppInTheRepositoryExists() => AssetOwnershipRules.AssertEveryAssetPathOfTheAppExists("malp");

    [Fact]
    public void NothingNamesTheOldLogoFolder() => AssetOwnershipRules.AssertNothingNamesTheOldLogoFolder();

    [Fact]
    public void TheAppsIconIsInItsOwnFolderAndNotInTheRepositoryRoot() => AssetOwnershipRules.AssertTheIconIsInTheAppsFolderAndNotInTheRepositoryRoot("malp", "MALP.ico");
}
