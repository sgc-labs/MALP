// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Text.Json;
using System.Xml.Linq;
using MalpPack;

namespace MALP.App.Tests;

/// <summary>
/// The tool that makes MALP's setup program, and what it checks before and after. Every check here is also proven to fail: a test breaks one thing
/// in a stand-in for what the pack makes and expects the check that reads it to say so, because a check nobody has seen fail proves nothing.
/// </summary>
public sealed class MalpPackTests : IDisposable
{
    private readonly string _temp = Directory.CreateTempSubdirectory("malp-pack-tests-").FullName;

    public void Dispose()
    {
        try { Directory.Delete(_temp, recursive: true); }
        catch (IOException) { /* a stand-in left behind in the temp folder harms nothing */ }
    }

    private static string CurrentVersion => PackPlan.VersionFromProps(File.ReadAllText(Repo.File("Directory.Build.props"))) ?? throw new InvalidOperationException("Directory.Build.props sets no version.");

    private static string AppExe => BuiltOutput.Exe("MALP.App");

    private string Folder(string name)
    {
        string path = Path.Combine(_temp, name);
        _ = Directory.CreateDirectory(path);
        return path;
    }

    // a publish folder as the real publish makes it: the app itself (this build's, so it has our version information) and the other layout files as stand-ins
    private string Publish(string name = "publish")
    {
        string folder = Folder(name);
        foreach (string file in PackFacts.LayoutFiles)
        {
            string path = Path.Combine(folder, file);
            if (file == PackFacts.MainExe) { File.Copy(AppExe, path, overwrite: true); }
            else { File.WriteAllText(path, "stand-in for " + file); }
        }
        return folder;
    }

    // a repository with the files the plan looks for
    private string Repository()
    {
        string root = Folder("repo");
        foreach (string file in new[] { PackFacts.PackageProject, PackFacts.BundleProject, PackFacts.SetupWindowProject, PackFacts.IconPath, @"installer\Package.wxs", @"installer\Bundle.wxs" })
        {
            string path = Path.Combine(root, file);
            _ = Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }
        return root;
    }

    private PackRequest Request(string? publish = null, string? output = null, string? work = null, string? repo = null, string? version = null) =>
        new(version ?? CurrentVersion, publish ?? Publish(), output ?? Path.Combine(_temp, "out"), work ?? Path.Combine(_temp, "work"), repo ?? Repository());

    // ---- the version ----

    [Fact]
    public void TheVersionComesFromDirectoryBuildPropsAndIsOneAnMsiCanHave()
    {
        Assert.Null(PackPlan.VersionProblem(CurrentVersion));
        Assert.Matches(@"^\d+\.\d+\.\d+$", CurrentVersion);
    }

    [Theory]
    [InlineData("0.9")]
    [InlineData("0.9.0.1")]
    [InlineData("0.9.0-beta")]
    [InlineData("01.2.3")]
    [InlineData("a.b.c")]
    [InlineData("")]
    [InlineData("256.0.0")]
    [InlineData("0.256.0")]
    [InlineData("0.0.65536")]
    [InlineData("0.9.0\n")]   // $ would let a trailing line break through
    [InlineData("0.9.0;Other=1")]
    public void AVersionAnMsiCannotHaveIsRefused(string version) => Assert.NotNull(PackPlan.VersionProblem(version));

    [Theory]
    [InlineData("0.0.1")]
    [InlineData("1.2.3")]
    [InlineData("255.255.65535")]
    public void AVersionAnMsiCanHaveIsAccepted(string version) => Assert.Null(PackPlan.VersionProblem(version));

    [Fact]
    public void TheVersionIsReadAsXmlSoAnythingInACommentOrOutsideAPropertyGroupIsNotASetting()
    {
        Assert.Equal("1.2.3", PackPlan.VersionFromProps("<Project><PropertyGroup><Version>1.2.3</Version></PropertyGroup></Project>"));
        Assert.Equal("1.2.3", PackPlan.VersionFromProps("<Project><PropertyGroup><VersionPrefix>1.2.3</VersionPrefix><VersionSuffix>beta</VersionSuffix></PropertyGroup></Project>"));
        Assert.Equal("4.5.6", PackPlan.VersionFromProps("<Project><PropertyGroup><Version>4.5.6</Version><VersionPrefix>1.2.3</VersionPrefix></PropertyGroup></Project>"));
        Assert.Null(PackPlan.VersionFromProps("<Project><!-- <Version>1.2.3</Version> --><PropertyGroup><Other>1</Other></PropertyGroup></Project>"));
        Assert.Null(PackPlan.VersionFromProps("<Project><ItemGroup><Version>1.2.3</Version></ItemGroup></Project>"));
        _ = Assert.ThrowsAny<Exception>(() => PackPlan.VersionFromProps("not xml"));
    }

    [Theory]
    [InlineData("0.9.0", "0.9.0", true)]
    [InlineData("0.9.0.0", "0.9.0", true)]
    [InlineData("0.9.0+abc123", "0.9.0", true)]
    [InlineData("0.9.0-beta", "0.9.0", true)]
    [InlineData("0.9.01", "0.9.0", false)]
    [InlineData("0.9.10", "0.9.1", false)]
    [InlineData("0.9", "0.9.0", false)]
    [InlineData("1.9.0", "0.9.0", false)]
    public void AProgramBuiltAsAVersionIsOneThatStartsWithItAndStopsAtADotPlusOrDash(string built, string version, bool expected) =>
        Assert.Equal(expected, PackPlan.BuiltAs(built, version));

    // ---- before the pack ----

    [Fact]
    public void AGoodRequestHasNoProblems() => Assert.Empty(PackPlan.Problems(Request()));

    [Fact]
    public void ABadVersionStopsThePack() =>
        Assert.Contains(PackPlan.Problems(Request(version: "0.9")), p => p.Contains("not three plain numbers", StringComparison.Ordinal));

    [Theory]
    [InlineData(@"installer\MALP.Package.wixproj")]
    [InlineData(@"installer\MALP.Bundle.wixproj")]
    [InlineData(@"src\MALP.Setup\MALP.Setup.csproj")]
    [InlineData(@"assets\logo-malp\MALP.ico")]
    [InlineData(@"installer\Package.wxs")]
    [InlineData(@"installer\Bundle.wxs")]
    public void AFileTheBuildNeedsThatIsNotInTheRepositoryStopsThePack(string file)
    {
        string repo = Repository();
        File.Delete(Path.Combine(repo, file));
        Assert.Contains($"{file} is not in the repository.", PackPlan.Problems(Request(repo: repo)));
    }

    [Fact]
    public void AnOutputFolderWithAnythingInItStopsThePack()
    {
        string output = Folder("out");
        File.WriteAllText(Path.Combine(output, "MALPSetup-0.8.0.exe"), "an older setup");
        Assert.Contains(PackPlan.Problems(Request(output: output)), p => p.StartsWith("The output folder is not empty", StringComparison.Ordinal));
    }

    [Fact]
    public void AWorkFolderThatIsNotApartFromTheOtherFoldersStopsThePack()
    {
        string publish = Publish();
        Assert.Contains(PackPlan.Problems(Request(publish: publish, work: Path.Combine(publish, "work"))), p => p.StartsWith("The work folder must be apart", StringComparison.Ordinal));
        string output = Path.Combine(_temp, "out");
        Assert.Contains(PackPlan.Problems(Request(output: output, work: Path.Combine(output, "work"))), p => p.StartsWith("The work folder must be apart", StringComparison.Ordinal));
    }

    [Fact]
    public void AWorkFolderThatIsTheRepositoryOrHoldsItStopsThePack()
    {
        string repo = Repository();
        Assert.Contains(PackPlan.Problems(Request(repo: repo, work: repo)), p => p.StartsWith("The work folder must not be the repository", StringComparison.Ordinal));
        Assert.Contains(PackPlan.Problems(Request(repo: repo, work: _temp)), p => p.StartsWith("The work folder must not be the repository", StringComparison.Ordinal));
    }

    [Fact]
    public void AWorkFolderWithFilesThePackDidNotMakeStopsThePackButOneItMadeDoesNot()
    {
        string work = Folder("work");
        File.WriteAllText(Path.Combine(work, "precious.txt"), "someone's file");
        Assert.Contains(PackPlan.Problems(Request(work: work)), p => p.StartsWith("The work folder holds files this program did not make", StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(work, PackPlan.WorkMarker), "made by the packer");
        Assert.Empty(PackPlan.Problems(Request(work: work)));
    }

    // ---- the publish folder ----

    [Fact]
    public void APublishFolderThatIsNotThereIsNamed()
    {
        string[] problems = [.. PackPlan.PublishProblems(Request(publish: Path.Combine(_temp, "nowhere")))];
        _ = Assert.Single(problems);
        Assert.Contains("The publish folder is not there", problems[0], StringComparison.Ordinal);
        Assert.Contains(@"tools\New-Release.ps1", problems[0], StringComparison.Ordinal);
    }

    [Fact]
    public void AGoodPublishFolderHasNoProblems() => Assert.Empty(PackPlan.PublishProblems(Request()));

    [Fact]
    public void EveryFileOfTheLayoutIsRequired()
    {
        foreach (string file in PackFacts.LayoutFiles)
        {
            string publish = Publish("publish-" + file);
            File.Delete(Path.Combine(publish, file));
            Assert.Contains($"The publish folder has no {file}.", PackPlan.PublishProblems(Request(publish: publish)));
        }
    }

    [Theory]
    [InlineData("MALP.pdb", "must not be in the layout")]
    [InlineData("build.ps1", "must not be in the layout")]
    [InlineData("run.vbs", "must not be in the layout")]
    [InlineData("MALP.msi", "must not be in the layout")]
    [InlineData("Update.exe", "must not be in the layout")]
    [InlineData("Squirrel.exe", "must not be in the layout")]
    [InlineData("createdump.exe", "must not be in the layout")]
    [InlineData("notes.txt", "is not part of the layout")]
    public void AFileThatIsNotPartOfTheLayoutIsNamed(string stray, string says)
    {
        string publish = Publish();
        File.WriteAllText(Path.Combine(publish, stray), "x");
        Assert.Contains(PackPlan.PublishProblems(Request(publish: publish)), p => p.StartsWith(stray, StringComparison.Ordinal) && p.Contains(says, StringComparison.Ordinal));
    }

    [Fact]
    public void AFolderInThePublishFolderIsNamed()
    {
        string publish = Publish();
        _ = Directory.CreateDirectory(Path.Combine(publish, "de"));
        Assert.Contains(PackPlan.PublishProblems(Request(publish: publish)), p => p.StartsWith("de is a folder", StringComparison.Ordinal));
    }

    [Fact]
    public void AnAppBuiltWithoutOurVersionInformationOrAsAnotherVersionIsNamed()
    {
        string publish = Publish();
        File.WriteAllText(Path.Combine(publish, PackFacts.MainExe), "not a program");
        Assert.Contains(PackPlan.PublishProblems(Request(publish: publish)), p => p.Contains("has no version information of ours", StringComparison.Ordinal));
        Assert.Contains(PackPlan.PublishProblems(Request(version: "0.0.1")), p => p.StartsWith($"{PackFacts.MainExe} was built as version", StringComparison.Ordinal));
    }

    // ---- the commands ----

    [Fact]
    public void TheThreeCommandsBuildInOrderInReleaseFromNothingWithTheVersionGiven()
    {
        PackRequest request = Request();
        IReadOnlyList<PackStep> steps = PackPlan.Steps(request);
        Assert.Equal(3, steps.Count);
        Assert.Equal(["build", "publish", "build"], steps.Select(s => s.Arguments[0]));
        Assert.Equal(Path.Combine(request.RepoRoot, PackFacts.PackageProject), steps[0].Arguments[1]);
        Assert.Equal(Path.Combine(request.RepoRoot, PackFacts.SetupWindowProject), steps[1].Arguments[1]);
        Assert.Equal(Path.Combine(request.RepoRoot, PackFacts.BundleProject), steps[2].Arguments[1]);
        foreach (PackStep step in steps)
        {
            Assert.Contains("Release", step.Arguments);
            Assert.Contains("--disable-build-servers", step.Arguments);
        }
        foreach (PackStep wix in new[] { steps[0], steps[2] })
        {
            Assert.Contains("--no-incremental", wix.Arguments);
            Assert.Contains("-p:MalpVersion=" + request.Version, wix.Arguments);
        }
        Assert.Contains("-p:MalpPublish=" + request.PublishDir, steps[0].Arguments);
        Assert.Contains("-p:MalpMsi=" + Path.Combine(PackPlan.MsiDir(request), PackFacts.MsiName(request.Version)), steps[2].Arguments);
        Assert.Contains("-p:MalpSetup=" + PackPlan.SetupWindowDir(request), steps[2].Arguments);
        Assert.Contains("-p:ReleasePublish=true", steps[1].Arguments);
        // the setup window is stamped with the version of the pack: the read-back refuses a window built as another (the default 0.9.0 of Directory.Build.props)
        Assert.Contains("-p:MalpVersion=" + request.Version, steps[1].Arguments);
        foreach (PackStep step in steps) { Assert.DoesNotContain(step.Arguments, a => a.StartsWith("-p:Version=", StringComparison.Ordinal)); }   // it would rename the library's projects, which the lock files name
        foreach (PackStep step in steps.Take(2)) { Assert.Contains("-p:RestoreLockedMode=true", step.Arguments); }   // the two that take packages
        Assert.Contains(PackFacts.SetupWindowFramework, steps[1].Arguments);
        Assert.Equal("net48", PackFacts.SetupWindowFramework);
    }

    [Theory]
    [InlineData("src/MALP.App/MALP.App.csproj")]
    [InlineData("src/MALP.Setup/MALP.Setup.csproj")]
    public void AProgramThatShipsTakesTheVersionOfThePack(string path)
    {
        XElement version = XDocument.Load(Repo.File(path)).Descendants("Version").Single();
        Assert.Equal("$(MalpVersion)", version.Value);
        Assert.Equal("'$(MalpVersion)' != ''", (string?)version.Attribute("Condition"));
    }

    [Fact]
    public void EveryProjectsPackagesAreLocked()
    {
        XElement props = XDocument.Load(Repo.File("Directory.Build.props")).Root!;
        Assert.Equal("'$(MSBuildProjectExtension)' == '.csproj'", (string?)props.Descendants("RestorePackagesWithLockFile").Single().Parent!.Attribute("Condition"));
        Assert.Contains("'$(GITHUB_ACTIONS)' == 'true'", (string?)props.Descendants("RestoreLockedMode").Single().Parent!.Attribute("Condition"), StringComparison.Ordinal);
        // it switches the lock off
        Assert.Equal("'$(DEPENDABOT)' == 'true'", (string?)props.Descendants("RestoreForceEvaluate").Single().Parent!.Attribute("Condition"));
        foreach (string project in new[] { "src/MALP.App", "src/MALP.Setup", "tests/MALP.App.Tests", "tools/MalpPack" })
        {
            foreach (JsonProperty p in Locked(project + "/packages.lock.json"))
            {
                if (p.Value.GetProperty("type").GetString() != "Project") { Assert.NotEmpty(p.Value.GetProperty("contentHash").GetString()!); }
            }
        }
    }

    [Fact]
    public void TheMsisPackageIsLockedByItsHash()
    {
        XElement project = XDocument.Load(Repo.File(PackFacts.PackageProject)).Root!;
        const string Name = "packages.MALP.Package.lock.json";
        Assert.Equal("$(MSBuildProjectDirectory)\\" + Name, project.Descendants("NuGetLockFilePath").Single().Value);
        Assert.Equal("true", project.Descendants("RestorePackagesWithLockFile").Single().Value);
        JsonProperty[] packages = Locked("installer/" + Name);
        Assert.All(packages, p => Assert.NotEmpty(p.Value.GetProperty("contentHash").GetString()!));
        XElement[] named = [.. project.Descendants("PackageReference")];
        Assert.NotEmpty(named);
        Assert.Equal(named.Select(p => (string)p.Attribute("Include")! + " " + (string)p.Attribute("Version")!),
            packages.Where(p => p.Value.GetProperty("type").GetString() == "Direct").Select(p => p.Name + " " + p.Value.GetProperty("resolved").GetString()));
        Assert.Empty(XDocument.Load(Repo.File(PackFacts.BundleProject)).Descendants("PackageReference"));   // one that is added needs a lock file too
    }

    private static JsonProperty[] Locked(string path) =>
        [.. JsonElement.Parse(File.ReadAllText(Repo.File(path))).GetProperty("dependencies").EnumerateObject().SelectMany(t => t.Value.EnumerateObject())];

    [Fact]
    public void PackagesComeFromNuGetOrgAlone()
    {
        XElement config = XDocument.Load(Repo.File("nuget.config")).Root!;
        foreach (string part in new[] { "packageSources", "disabledPackageSources", "packageSourceMapping", "fallbackPackageFolders" }) { Assert.Equal("clear", config.Element(part)!.Elements().First().Name.LocalName); }
        Assert.Equal("https://api.nuget.org/v3/index.json", (string?)Assert.Single(config.Descendants("add")).Attribute("value"));
    }

    [Fact]
    public void EveryFolderThePackMakesExceptTheOutputIsInsideTheWorkFolder()
    {
        PackRequest request = Request();
        foreach (string folder in new[] { PackPlan.MsiDir(request), PackPlan.SetupWindowDir(request), PackPlan.BundleDir(request), PackPlan.ReadBackDir(request), PackPlan.IntermediateDir(request, "msi") })
        {
            Assert.StartsWith(request.WorkDir, folder, StringComparison.OrdinalIgnoreCase);
        }
        Assert.NotEqual(PackPlan.IntermediateDir(request, "msi"), PackPlan.IntermediateDir(request, "setup"));
    }

    [Fact]
    public void TheNamesAreTheOnesTheReleaseIsPublishedUnder()
    {
        Assert.Equal("MALP-0.9.0.msi", PackFacts.MsiName("0.9.0"));
        Assert.Equal("MALPSetup-0.9.0.exe", PackFacts.SetupName("0.9.0"));
        Assert.Equal("MALP.Setup.exe", PackFacts.SetupWindow);
    }

    [Fact]
    public void TheUpgradeCodesAreMALPsOwnAndDifferentFromEachOtherAndTheFilesNameThem()
    {
        Assert.NotEqual(PackFacts.MsiUpgradeCode, PackFacts.BundleUpgradeCode, StringComparer.OrdinalIgnoreCase);
        string package = File.ReadAllText(Repo.File("installer/Package.wxs")), bundle = File.ReadAllText(Repo.File("installer/Bundle.wxs"));
        Assert.Contains(PackFacts.MsiUpgradeCode.Trim('{', '}'), package, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(PackFacts.BundleUpgradeCode.Trim('{', '}'), bundle, StringComparison.OrdinalIgnoreCase);
    }

    // ---- the MSI ----

    private static List<string> MsiProblems(FakeMsi msi, string? version = null)
    {
        List<string> problems = [], report = [];
        ReleaseInspector.InspectMsi(msi, version ?? CurrentVersion, report, problems);
        return problems;
    }

    [Fact]
    public void TheMsiMALPsPackageMakesPassesEveryCheck() => Assert.Empty(MsiProblems(FakeMsi.Real(CurrentVersion)));

    public static TheoryData<string, Action<FakeMsi>, string> BrokenMsis() => new()
    {
        { "not per machine", m => m.Without("Property", "Property", "ALLUSERS"), "not a per-machine installer" },
        { "another version", m => m.Set("Property", "Property", "ProductVersion", "Value", "9.9.9"), "The MSI's version is '9.9.9'" },
        { "another name", m => m.Set("Property", "Property", "ProductName", "Value", "Other"), "The MSI's name is 'Other'" },
        { "another publisher", m => m.Set("Property", "Property", "Manufacturer", "Value", "Someone"), "The MSI's publisher is 'Someone'" },
        { "another upgrade code", m => m.Set("Property", "Property", "UpgradeCode", "Value", "{00000000-0000-0000-0000-000000000000}"), "The MSI's upgrade code is" },
        { "another install folder", m => m.Set("Directory", "Directory", "InstallFolder", "DefaultDir", "kqx3ew2n|Other"), "not in Program Files\\MALP" },
        { "install folder under the user", m => m.Set("Directory", "Directory", "InstallFolder", "Directory_Parent", "AppDataFolder"), "not in Program Files\\MALP" },
        { "a public folder id", m => m.Add("Directory", "Directory", "BADFOLDER", "Directory_Parent", "InstallFolder", "DefaultDir", "Bad"), "has a public id" },
        { "a missing layout file", m => m.Without("File", "File", "AppExe"), "does not put MALP.App.exe" },
        { "a stray file", m => m.Add("File", "File", "stray", "Component_", "AppExe", "FileName", "stray.txt"), "puts stray.txt, which is not part of the layout" },
        { "a symbols file", m => m.Add("File", "File", "pdb", "Component_", "AppExe", "FileName", "MALP.pdb"), "installs MALP.pdb" },
        { "the old installer's program", m => m.Add("File", "File", "upd", "Component_", "AppExe", "FileName", "Update.exe"), "installs Update.exe" },
        { "createdump", m => m.Add("File", "File", "dump", "Component_", "AppExe", "FileName", PackFacts.CreateDumpExe), "installs createdump.exe" },
        { "a service", m => m.Add("ServiceInstall", "ServiceInstall", "s"), "ServiceInstall table" },
        { "a service control", m => m.Add("ServiceControl", "ServiceControl", "s"), "ServiceControl table" },
        { "permissions", m => m.Add("LockPermissions", "LockObject", "x"), "LockPermissions table" },
        { "more permissions", m => m.Add("MsiLockPermissionsEx", "MsiLockPermissionsEx", "x"), "MsiLockPermissionsEx table" },
        { "an environment change", m => m.Add("Environment", "Environment", "x"), "Environment table" },
        { "a file type", m => m.Add("Extension", "Extension", "x"), "Extension table" },
        { "a driver", m => m.Add("ODBCDriver", "Driver", "x"), "ODBCDriver table" },
        { "start with Windows", m => m.Add("Registry", "Root", "2", "Key", @"Software\Microsoft\Windows\CurrentVersion\Run"), "start-with-Windows entry" },
        { "no Start menu shortcut", m => m.Without("Shortcut", "Shortcut", "StartMenu"), "exactly two shortcuts" },
        { "no desktop shortcut", m => m.Without("Shortcut", "Shortcut", "Desktop"), "exactly two shortcuts" },
        { "a third shortcut", m => m.Add("Shortcut", "Shortcut", "Third", "Directory_", "ProgramMenuFolder", "Name", "MALP", "Target", "[InstallFolder]MALP.App.exe", "Component_", "StartMenuShortcut"), "exactly two shortcuts" },
        { "a shortcut to another program", m => m.Set("Shortcut", "Shortcut", "StartMenu", "Target", "[InstallFolder]Other.exe"), "exactly two shortcuts" },
        { "a desktop shortcut always made", m => m.Set("Component", "Component", "DesktopShortcut", "Condition", ""), "whether or not it was asked for" },
        { "a desktop shortcut not kept", m => m.WithoutTable("AppSearch"), "would not keep the desktop shortcut" },
        { "the kept choice read from another place", m => m.Set("RegLocator", "Signature_", "DesktopShortcutKept", "Key", @"Software\Other"), "would not keep the desktop shortcut" },
        { "no Upgrade row", m => m.WithoutTable("Upgrade"), "does not replace an older MALP" },
        { "no removal of the old product", m => m.Without("InstallExecuteSequence", "Action", "RemoveExistingProducts"), "does not replace an older MALP" },
        { "another product to replace", m => m.Add("Upgrade", "UpgradeCode", "{11111111-1111-1111-1111-111111111111}", "VersionMax", "1.0.0", "ActionProperty", "OLD"), "has an Upgrade row for" },
        { "an action of our own", m => m.Add("CustomAction", "Action", "StartTheApp", "Type", "1", "Source", "x", "Target", "y"), "custom action StartTheApp" },
        { "no closing of the open app", m => m.WithoutTable("Wix4CloseApplication"), "Wix4" },
        { "another program closed", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpCloseOpenApp", "Target", "Other.exe"), "Wix4" },
        { "the app's window asked to close", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpCloseOpenApp", "Attributes", "41"), "Wix4" },
        { "no ending of a copy that stays open", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpCloseOpenApp", "Attributes", "8"), "Wix4" },
        { "no waiting for the ended copy to be gone", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Attributes", "0"), "does not wait" },
        { "no second row", m => m.Without("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed"), "has 1 rows" },
        { "a third row", m => m.Add("Wix4CloseApplication", "CloseApplication", "Third", "Target", "Other.exe", "Attributes", "32", "Sequence", "3"), "has 3 rows" },
        { "the waiting for another program", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Target", "Other.exe"), "does not wait" },
        { "the waiting for a moment only", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Timeout", "1"), "does not wait" },
        { "the waiting row ends programs too", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Attributes", "48"), "does not wait" },
        { "the waiting row with no place", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Sequence", ""), "in a set order" },
        { "the closing sets a property", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpCloseOpenApp", "Property", "RUNNING"), "sets a property" },
        { "the waiting only sometimes", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Condition", "REINSTALL"), "does not wait" },
        { "the waiting before the ending", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Sequence", "0"), "Wix4" },
        { "no order between the two", m => m.Set("Wix4CloseApplication", "CloseApplication", "MalpWaitForClosed", "Sequence", "1"), "in a set order" },
    };

    [Theory]
    [MemberData(nameof(BrokenMsis))]
    public void AnMsiThatIsBrokenInOneWayIsRefusedAndSaysWhich(string what, Action<FakeMsi> breakIt, string says)
    {
        FakeMsi msi = FakeMsi.Real(CurrentVersion);
        breakIt(msi);
        List<string> problems = MsiProblems(msi);
        Assert.True(problems.Any(p => p.Contains(says, StringComparison.Ordinal)), $"{what}: expected a problem saying '{says}', got: {string.Join(" | ", problems)}");
    }

    // ---- the setup program's manifest ----

    private static readonly XNamespace Burn = "http://wixtoolset.org/schemas/v4/2008/Burn";

    private static XDocument Manifest(string version, Action<XElement>? change = null)
    {
        XElement root = new(Burn + "BurnManifest", new XAttribute("EngineVersion", "7.0.1"), new XAttribute("Win64", "yes"),
            new XElement(Burn + "RelatedBundle", new XAttribute("Code", PackFacts.BundleUpgradeCode), new XAttribute("Action", "Upgrade")),
            new XElement(Burn + "Registration", new XAttribute("Scope", "perMachine"), new XAttribute("Version", version), new XAttribute("PrimaryUpgradeCode", PackFacts.BundleUpgradeCode),
                new XElement(Burn + "Arp", new XAttribute("DisplayName", PackFacts.Title), new XAttribute("Publisher", PackFacts.Authors), new XAttribute("DisplayVersion", version), new XAttribute("DisableModify", "yes"))),
            new XElement(Burn + "UX", new XAttribute("PrimaryPayloadId", "ba"), new XElement(Burn + "Payload", new XAttribute("Id", "ba"), new XAttribute("FilePath", PackFacts.SetupWindow))),
            new XElement(Burn + "Chain",
                new XElement(Burn + "MsiPackage", new XAttribute("Scope", "perMachine"), new XAttribute("Cache", "remove"),
                    new XElement(Burn + "MsiProperty", new XAttribute("Id", "ARPSYSTEMCOMPONENT"), new XAttribute("Value", "1")),
                    new XElement(Burn + "MsiProperty", new XAttribute("Id", "DESKTOPSHORTCUT"), new XAttribute("Value", "[DesktopShortcut]")),
                    new XElement(Burn + "RelatedPackage", new XAttribute("Id", PackFacts.MsiUpgradeCode)))));
        change?.Invoke(root);
        return new XDocument(root);
    }

    private static List<string> ManifestProblems(XDocument manifest, string? version = null)
    {
        List<string> problems = [], report = [];
        ReleaseInspector.InspectManifest(manifest, version ?? CurrentVersion, report, problems);
        return problems;
    }

    private static XElement Find(XElement root, string name) => root.Descendants(Burn + name).First();

    [Fact]
    public void TheManifestOfTheSetupProgramMALPsBundleMakesPassesEveryCheck() => Assert.Empty(ManifestProblems(Manifest(CurrentVersion)));

    public static TheoryData<string, Action<XElement>, string> BrokenManifests() => new()
    {
        { "another upgrade code", r => Find(r, "RelatedBundle").SetAttributeValue("Code", "{00000000-0000-0000-0000-000000000000}"), "upgrade code is not" },
        { "a second bundle replaced", r => Find(r, "RelatedBundle").AddAfterSelf(new XElement(Burn + "RelatedBundle", new XAttribute("Code", "{22222222-2222-2222-2222-222222222222}"), new XAttribute("Action", "Upgrade"))), "upgrade code is not" },
        { "a bundle that only detects", r => Find(r, "RelatedBundle").SetAttributeValue("Action", "Detect"), "upgrade code is not" },
        { "32-bit", r => r.SetAttributeValue("Win64", "no"), "not 64-bit" },
        { "for one person", r => Find(r, "Registration").SetAttributeValue("Scope", "perUser"), "does not install for everyone" },
        { "another version", r => Find(r, "Registration").SetAttributeValue("Version", "9.9.9"), "The setup program's version is '9.9.9'" },
        { "another upgrade code in its entry", r => Find(r, "Registration").SetAttributeValue("PrimaryUpgradeCode", "{00000000-0000-0000-0000-000000000000}"), "entry carries the upgrade code" },
        { "another name in the Apps list", r => Find(r, "Arp").SetAttributeValue("DisplayName", "Other"), "would show 'Other'" },
        { "another publisher in the Apps list", r => Find(r, "Arp").SetAttributeValue("Publisher", "Someone"), "would show the publisher 'Someone'" },
        { "another version in the Apps list", r => Find(r, "Arp").SetAttributeValue("DisplayVersion", "9.9.9"), "would show version '9.9.9'" },
        { "Modify offered", r => Find(r, "Arp").SetAttributeValue("DisableModify", "no"), "would offer Modify" },
        { "two packages", r => Find(r, "MsiPackage").AddAfterSelf(new XElement(Burn + "ExePackage")), "2 package(s)" },
        { "no package", r => Find(r, "MsiPackage").Remove(), "0 package(s)" },
        { "the shortcut choice not passed on", r => r.Descendants(Burn + "MsiProperty").Last().Remove(), "does not pass the desktop shortcut" },
        { "the shortcut choice from another variable", r => r.Descendants(Burn + "MsiProperty").Last().SetAttributeValue("Value", "[Other]"), "does not pass the desktop shortcut" },
        { "the MSI for one person", r => Find(r, "MsiPackage").SetAttributeValue("Scope", "perUser"), "not for everyone on the PC" },
        { "a copy of the MSI kept", r => Find(r, "MsiPackage").SetAttributeValue("Cache", "keep"), "keeps a copy of the MSI" },
        { "a permanent MSI", r => Find(r, "MsiPackage").SetAttributeValue("Permanent", "yes"), "is permanent" },
        { "a second Apps list entry", r => r.Descendants(Burn + "MsiProperty").First().SetAttributeValue("Value", "0"), "its own entry in the Apps list" },
        { "another MSI upgrade code", r => Find(r, "RelatedPackage").SetAttributeValue("Id", "{00000000-0000-0000-0000-000000000000}"), "not known by its upgrade code" },
        { "another window", r => Find(r, "Payload").SetAttributeValue("FilePath", "WixStandardBootstrapperApplication.exe"), "would not show the family's setup window" },
    };

    [Theory]
    [MemberData(nameof(BrokenManifests))]
    public void AManifestThatIsBrokenInOneWayIsRefusedAndSaysWhich(string what, Action<XElement> breakIt, string says)
    {
        List<string> problems = ManifestProblems(Manifest(CurrentVersion, breakIt));
        Assert.True(problems.Any(p => p.Contains(says, StringComparison.Ordinal)), $"{what}: expected a problem saying '{says}', got: {string.Join(" | ", problems)}");
    }

    [Fact]
    public void ATextThatIsNotABurnManifestIsRefused() =>
        Assert.Equal(["The Burn manifest is not one."], ManifestProblems(new XDocument(new XElement("html"))));

    // ---- the MSI's files against the publish folder ----

    private (string Out, string Publish) TakenOutAndPublish()
    {
        string publish = Publish("compare-publish"), taken = Folder("compare-out");
        string installed = Path.Combine(taken, "ProgramFiles64Folder", PackFacts.FolderName);
        _ = Directory.CreateDirectory(installed);
        foreach (string file in Directory.EnumerateFiles(publish)) { File.Copy(file, Path.Combine(installed, Path.GetFileName(file))); }
        return (taken, publish);
    }

    private static List<string> CompareProblems(string taken, string publish)
    {
        List<string> problems = [], report = [];
        ReleaseInspector.CompareWithPublish(taken, publish, report, problems);
        return problems;
    }

    [Fact]
    public void FilesTakenOutOfTheMsiThatAreThePublishedOnesPass()
    {
        (string taken, string publish) = TakenOutAndPublish();
        List<string> problems = [], report = [];
        ReleaseInspector.CompareWithPublish(taken, publish, report, problems);
        Assert.Empty(problems);
        Assert.Contains($"The MSI's {PackFacts.LayoutFiles.Count} files are byte for byte the publish folder's.", report);
    }

    [Fact]
    public void AFileMissingFromTheMsiOrOnlyInItOrChangedIsNamed()
    {
        (string taken, string publish) = TakenOutAndPublish();
        string installed = Path.Combine(taken, "ProgramFiles64Folder", PackFacts.FolderName);
        File.Delete(Path.Combine(installed, "LICENSE"));
        File.WriteAllText(Path.Combine(installed, "extra.txt"), "x");
        File.WriteAllText(Path.Combine(installed, "ijwhost.dll"), "another build");
        List<string> problems = CompareProblems(taken, publish);
        Assert.Contains("LICENSE is in the publish folder but not in the MSI.", problems);
        Assert.Contains("extra.txt is in the MSI but not in the publish folder.", problems);
        Assert.Contains("ijwhost.dll in the MSI is not the published file: the MSI was built from something else.", problems);
    }

    [Fact]
    public void NoFolderMALPOrMoreThanOneIsNamed()
    {
        string publish = Publish("c-publish");
        Assert.Equal([$"The MSI's files, taken out, have 0 folders {PackFacts.FolderName} holding {PackFacts.MainExe}, not one."], CompareProblems(Folder("c-empty"), publish));
        (string taken, _) = TakenOutAndPublish();
        string second = Path.Combine(taken, "Another", PackFacts.FolderName);
        _ = Directory.CreateDirectory(second);
        File.WriteAllText(Path.Combine(second, PackFacts.MainExe), "x");
        Assert.Contains("have 2 folders", Assert.Single(CompareProblems(taken, publish)), StringComparison.Ordinal);
    }

    // ---- the whole release folder ----

    private string Release(string version, bool setup = true, string? other = null)
    {
        string folder = Folder("release-" + Guid.NewGuid().ToString("N")[..6]);
        if (setup) { File.Copy(AppExe, Path.Combine(folder, PackFacts.SetupName(version))); }
        if (other is not null) { File.WriteAllText(Path.Combine(folder, other), "x"); }
        return folder;
    }

    private static Inspection Inspected(string release, string version, string readBackDir, Func<string, string, string?> readBack, Func<string, IMsiTables>? openMsi = null) =>
        ReleaseInspector.Inspect(release, version, readBackDir, readBack, openMsi ?? (_ => FakeMsi.Real(version)));

    [Fact]
    public void AReleaseFolderThatIsNotThereIsNamed() =>
        Assert.Equal([$"The release folder is not there: {Path.Combine(_temp, "gone")}."], Inspected(Path.Combine(_temp, "gone"), CurrentVersion, Path.Combine(_temp, "rb"), (_, _) => null).Problems);

    [Fact]
    public void AReleaseFolderWithoutTheSetupProgramOrWithAnythingElseInItIsRefused()
    {
        Assert.Contains($"{PackFacts.SetupName(CurrentVersion)} is not in the release folder.", Inspected(Release(CurrentVersion, setup: false), CurrentVersion, Path.Combine(_temp, "rb"), (_, _) => null).Problems);
        Assert.Contains(Inspected(Release(CurrentVersion, other: PackFacts.MsiName(CurrentVersion)), CurrentVersion, Path.Combine(_temp, "rb"), (_, _) => "stop").Problems,
            p => p.StartsWith($"{PackFacts.MsiName(CurrentVersion)} is in the release folder: only", StringComparison.Ordinal));
    }

    [Fact]
    public void ASetupProgramThatCannotBeTakenApartOrIsNotOneWixMadeIsRefused()
    {
        Assert.Contains(Inspected(Release(CurrentVersion), CurrentVersion, Path.Combine(_temp, "rb"), (_, _) => "burn said no").Problems, p => p.Contains("could not be read back: burn said no", StringComparison.Ordinal));
        List<string> problems = [.. Inspected(Release(CurrentVersion), CurrentVersion, Path.Combine(_temp, "rb2"), (_, _) => null).Problems];
        Assert.Contains(problems, p => p.Contains("has no Burn manifest", StringComparison.Ordinal));
        Assert.Contains($"The setup program does not carry {PackFacts.SetupWindow}.", problems);
        Assert.Contains($"{PackFacts.SetupName(CurrentVersion)} does not carry {PackFacts.MsiName(CurrentVersion)}.", problems);
    }

    [Fact]
    public void ASetupProgramOfAnotherVersionIsRefused() =>
        Assert.Contains(Inspected(Release("0.0.1"), "0.0.1", Path.Combine(_temp, "rb"), (_, _) => "stop").Problems, p => p.Contains("says it is version", StringComparison.Ordinal));

    [Fact]
    public void ASetupProgramWithoutOurVersionInformationIsRefused()
    {
        string release = Release(CurrentVersion, setup: false);
        File.WriteAllText(Path.Combine(release, PackFacts.SetupName(CurrentVersion)), "not a program");
        Assert.Contains(Inspected(release, CurrentVersion, Path.Combine(_temp, "rb"), (_, _) => "stop").Problems, p => p.Contains("has no version information of ours", StringComparison.Ordinal));
    }

    // ---- the setup window's runtime: checked on the real built window, then broken ----

    private string BuiltWindowFolder()
    {
        string built = Path.GetDirectoryName(BuiltPrograms.Find(Repo.File("src/MALP.Setup/bin"), PackFacts.SetupWindow, "net48"))!;
        string copy = Folder("window-" + Guid.NewGuid().ToString("N")[..6]);
        foreach (string file in Directory.EnumerateFiles(built).Where(f => !f.EndsWith(".pdb", StringComparison.OrdinalIgnoreCase))) { File.Copy(file, Path.Combine(copy, Path.GetFileName(file))); }
        foreach (string burn in ReleaseInspector.BurnFiles) { File.WriteAllText(Path.Combine(copy, burn), "what Burn adds"); }
        return copy;
    }

    private static List<string> RuntimeProblems(string folder)
    {
        List<string> problems = [];
        ReleaseInspector.InspectWindowRuntime(folder, problems);
        return problems;
    }

    [Fact]
    public void TheBuiltSetupWindowRunsOnDotNetFramework48WithTheFamilysConfiguration() => Assert.Empty(RuntimeProblems(BuiltWindowFolder()));

    [Fact]
    public void ASetupWindowMissingAFileOrCarryingAnotherIsRefused()
    {
        string folder = BuiltWindowFolder();
        File.Delete(Path.Combine(folder, "Sgc.Shell.dll"));
        File.WriteAllText(Path.Combine(folder, "Newtonsoft.Json.dll"), "x");
        List<string> problems = RuntimeProblems(folder);
        Assert.Contains("The setup window is missing Sgc.Shell.dll.", problems);
        Assert.Contains(problems, p => p.StartsWith("The setup window carries files it does not run with: Newtonsoft.Json.dll", StringComparison.Ordinal));
    }

    [Fact]
    public void AConfigurationThatNamesASkuOrAnotherRuntimeOrIsNotXmlIsRefused()
    {
        string folder = BuiltWindowFolder(), config = Path.Combine(folder, PackFacts.SetupWindow + ".config");
        File.WriteAllText(config, "<configuration><startup><supportedRuntime version=\"v4.0\" sku=\".NETFramework,Version=v4.8\"/></startup></configuration>");
        Assert.Contains(RuntimeProblems(folder), p => p.Contains("names the sku", StringComparison.Ordinal));
        File.WriteAllText(config, "<configuration><startup><supportedRuntime version=\"v2.0.50727\"/></startup></configuration>");
        Assert.Contains(RuntimeProblems(folder), p => p.Contains("does not name one supportedRuntime", StringComparison.Ordinal));
        File.WriteAllText(config, "<configuration><startup/></configuration>");
        Assert.Contains(RuntimeProblems(folder), p => p.Contains("does not name one supportedRuntime", StringComparison.Ordinal));
        File.WriteAllText(config, "<html/>");
        Assert.Contains(RuntimeProblems(folder), p => p.Contains("is not a configuration", StringComparison.Ordinal));
        File.WriteAllText(config, "not xml");
        Assert.Contains(RuntimeProblems(folder), p => p.Contains("is not XML Windows can read", StringComparison.Ordinal));
    }

    [Fact]
    public void AWindowThatIsNotBuiltForDotNetFramework48IsRefused()
    {
        string folder = BuiltWindowFolder();
        File.Copy(AppExe, Path.Combine(folder, PackFacts.SetupWindow), overwrite: true);   // MALP.App.exe is a modern .NET program
        Assert.Contains(RuntimeProblems(folder), p => p.Contains("not .NET Framework 4.8", StringComparison.Ordinal));
    }

    [Fact]
    public void AManifestMustNameWindows10AndPerMonitorDpiInOrderAndBeXml()
    {
        const string both = """
            <assembly xmlns="urn:schemas-microsoft-com:asm.v1">
              <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1"><application><supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/></application></compatibility>
              <application xmlns="urn:schemas-microsoft-com:asm.v3"><windowsSettings><dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2, PerMonitor</dpiAwareness></windowsSettings></application>
            </assembly>
            """;
        List<string> problems = [];
        Assert.Equal((true, true), ReleaseInspector.WindowManifestSettings(both, problems));
        Assert.Empty(problems);
        Assert.Equal((true, false), ReleaseInspector.WindowManifestSettings(both.Replace("PerMonitorV2, PerMonitor", "PerMonitor, PerMonitorV2", StringComparison.Ordinal), problems));
        Assert.Equal((false, true), ReleaseInspector.WindowManifestSettings(both.Replace("8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a", "00000000-0000-0000-0000-000000000000", StringComparison.Ordinal), problems));
        Assert.Equal((false, false), ReleaseInspector.WindowManifestSettings("<assembly><!-- {8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a} PerMonitorV2 --></assembly>", problems));
        Assert.Empty(problems);
        Assert.Equal((false, false), ReleaseInspector.WindowManifestSettings("not xml", problems));
        _ = Assert.Single(problems);
        Assert.Equal((false, false), ReleaseInspector.WindowManifestSettings(string.Empty, problems));
    }

    // ---- the whole inspection, with everything in place ----

    private Inspection RunWhole(string version, string window, string release, string publishChecked, string publishMsiWasBuiltFrom, FakeMsi msi, string suffix, string? takeOutFails = null) =>
        ReleaseInspector.Inspect(release, version, Path.Combine(_temp, "rb-" + suffix), (unused, into) =>
            {
                string ba = Path.Combine(into, ReleaseInspector.ReadBackWindowFolder), package = Path.Combine(into, ReleaseInspector.ReadBackPackageFolder);
                _ = Directory.CreateDirectory(ba);
                _ = Directory.CreateDirectory(package);
                foreach (string file in Directory.EnumerateFiles(window)) { File.Copy(file, Path.Combine(ba, Path.GetFileName(file))); }
                Manifest(version).Save(Path.Combine(ba, "manifest.xml"));
                File.WriteAllText(Path.Combine(package, PackFacts.MsiName(version)), "a stand-in MSI");
                return null;
            },
            _ => msi, publishChecked,
            (unused, into) =>
            {
                if (takeOutFails is not null) { return takeOutFails; }
                string installed = Path.Combine(into, "ProgramFiles64Folder", PackFacts.FolderName);
                _ = Directory.CreateDirectory(installed);
                foreach (string file in Directory.EnumerateFiles(publishMsiWasBuiltFrom)) { File.Copy(file, Path.Combine(installed, Path.GetFileName(file))); }
                return null;
            });

    [Fact]
    public void AReleaseMadeAsTheDesignSaysPassesAndOneMadeFromAnotherPublishFolderDoesNot()
    {
        string version = CurrentVersion, window = BuiltWindowFolder(), publish = Publish("whole-publish"), release = Release(version);
        Inspection good = RunWhole(version, window, release, publish, publish, FakeMsi.Real(version), "good");
        Assert.Empty(good.Problems);
        Assert.Contains(good.Report, l => l.StartsWith($"The setup program to publish: {PackFacts.SetupName(version)}, SHA-256 ", StringComparison.Ordinal));

        string other = Publish("other-publish");
        File.WriteAllText(Path.Combine(other, "ijwhost.dll"), "built another day");
        Assert.Contains(RunWhole(version, window, release, publish, other, FakeMsi.Real(version), "bad").Problems, p => p.Contains("ijwhost.dll in the MSI is not the published file", StringComparison.Ordinal));
    }

    [Fact]
    public void FilesThatCouldNotBeTakenOutOfTheMsiAreNamed()
    {
        string version = CurrentVersion, publish = Publish("p-out");
        Inspection inspected = RunWhole(version, BuiltWindowFolder(), Release(version), publish, publish, FakeMsi.Real(version), "out", takeOutFails: "msiexec said no");
        Assert.Contains("The MSI's files could not be taken out to compare: msiexec said no", inspected.Problems);
    }

    [Fact]
    public void TheMsiIsClosedAfterItIsRead()
    {
        string version = CurrentVersion, publish = Publish("p-closed");
        FakeMsi msi = FakeMsi.Real(version);
        _ = RunWhole(version, BuiltWindowFolder(), Release(version), publish, publish, msi, "closed");
        Assert.Equal(1, msi.Disposals);
    }

    // ---- what the pack leaves behind, the time limit, the release script ----

    private string BuiltSetup(string version)
    {
        string path = Path.Combine(Folder("built"), PackFacts.SetupName(version));
        File.WriteAllText(path, "a setup program");
        return path;
    }

    [Fact]
    public void ASetupProgramThatPassesIsAnnouncedAsTheOneFileToPublishOnlyAfterTheCheck()
    {
        PackRequest request = Request();
        StringWriter said = new();
        bool announcedBeforeTheCheck = false;
        int exit = PackPlan.PutOut(request, BuiltSetup(request.Version), () =>
        {
            announcedBeforeTheCheck = said.ToString().Contains("it passed the check", StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(request.OutputDir, PackFacts.SetupName(request.Version))));
            return 0;
        }, said);
        Assert.Equal(0, exit);
        Assert.False(announcedBeforeTheCheck);
        Assert.Contains("it passed the check", said.ToString(), StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(request.OutputDir, PackFacts.SetupName(request.Version))));
    }

    [Fact]
    public void ASetupProgramThatFailsTheCheckIsTakenOutAgainAndNeverCalledTheFileToPublish()
    {
        PackRequest request = Request();
        StringWriter said = new();
        int exit = PackPlan.PutOut(request, BuiltSetup(request.Version), () => 2, said);
        Assert.Equal(2, exit);
        Assert.False(Directory.Exists(request.OutputDir));   // this made the folder and nothing else is in it
        Assert.DoesNotContain("it passed the check", said.ToString(), StringComparison.Ordinal);
        Assert.Contains("was removed", said.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ACheckThatCannotRunTakesTheSetupProgramOutAndLetsTheErrorOn()
    {
        PackRequest request = Request();
        _ = Assert.Throws<InvalidOperationException>(() => PackPlan.PutOut(request, BuiltSetup(request.Version), () => throw new InvalidOperationException("no tables"), new StringWriter()));
        Assert.False(Directory.Exists(request.OutputDir));
    }

    [Fact]
    public void AFailedCheckKeepsAnOutputFolderThatThePackDidNotMake()
    {
        string output = Folder("existing-out");
        PackRequest request = Request(output: output);
        _ = PackPlan.PutOut(request, BuiltSetup(request.Version), () => 2, new StringWriter());
        Assert.True(Directory.Exists(output));
        Assert.Empty(Directory.EnumerateFileSystemEntries(output));
    }

    [Fact]
    public void AProcessThatRunsPastItsTimeIsStoppedAndOneThatFinishesIsNot()
    {
        string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        using (System.Diagnostics.Process slow = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(cmd, "/c ping -n 30 127.0.0.1 >nul") { UseShellExecute = false, CreateNoWindow = true })!)
        {
            Assert.False(PackPlan.WaitOrKill(slow, TimeSpan.FromMilliseconds(300)));
            Assert.True(slow.HasExited);
        }
        using (System.Diagnostics.Process quick = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(cmd, "/c exit 0") { UseShellExecute = false, CreateNoWindow = true })!)
        {
            Assert.True(PackPlan.WaitOrKill(quick, TimeSpan.FromSeconds(30)));
            Assert.Equal(0, quick.ExitCode);
        }
    }

    // the release script, run on a stand-in copy of the repository's folders: it must refuse before anything is built
    private (int Exit, string Output, string Repo) RunReleaseScript(string name, Action<string> arrange, params string[] scriptArguments)
    {
        string repo = Folder(name);
        _ = Directory.CreateDirectory(Path.Combine(repo, "tools"));
        File.Copy(Repo.File("tools/New-Release.ps1"), Path.Combine(repo, "tools", "New-Release.ps1"));
        arrange(repo);
        System.Diagnostics.ProcessStartInfo start = new(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        foreach (string a in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(repo, "tools", "New-Release.ps1") }.Concat(scriptArguments)) { start.ArgumentList.Add(a); }
        using System.Diagnostics.Process process = System.Diagnostics.Process.Start(start)!;
        Task<string> err = process.StandardError.ReadToEndAsync(), outp = process.StandardOutput.ReadToEndAsync();
        Assert.True(process.WaitForExit(120_000));
        return (process.ExitCode, outp.Result + err.Result, repo);
    }

    [Fact]
    public void TheReleaseScriptStopsBeforeAnyBuildWhenTheReleasesFolderHoldsSomethingElse()
    {
        (int exit, string output, string repo) = RunReleaseScript("script-stray", r =>
        {
            string releases = Path.Combine(r, "dist", "MALP", "releases");
            _ = Directory.CreateDirectory(releases);
            File.WriteAllText(Path.Combine(releases, "notes.txt"), "somebody's");
            File.WriteAllText(Path.Combine(releases, "MALPSetup-0.8.0.exe"), "an older setup");
        });
        Assert.NotEqual(0, exit);
        Assert.Contains("The releases folder holds more than earlier setup programs (notes.txt)", output, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(repo, "dist", "MALP", "releases", "notes.txt")));
        Assert.True(File.Exists(Path.Combine(repo, "dist", "MALP", "releases", "MALPSetup-0.8.0.exe")));   // nothing is removed when it stops
        Assert.False(Directory.Exists(Path.Combine(repo, "dist", "MALP", "publish")));
        Assert.DoesNotContain("Publishing MALP.", output, StringComparison.Ordinal);
    }

    [Fact]
    public void TheReleaseScriptGivesTheVersionToTheAppsPublishAndTheLongCheckComesBeforeIt()
    {
        string script = File.ReadAllText(Repo.File("tools/New-Release.ps1"));
        int check = script.IndexOf("The releases folder holds more than", StringComparison.Ordinal);
        int publish = script.IndexOf("Publishing MALP.", StringComparison.Ordinal);
        Assert.InRange(check, 1, publish - 1);
        Assert.Contains("\"-p:MalpVersion=$Version\"", script, StringComparison.Ordinal);
        Assert.Contains("'-p:RestoreLockedMode=true'", script[publish..], StringComparison.Ordinal);
        Assert.Contains("'--version', $Version", script, StringComparison.Ordinal);
        // both publish commands carry the version: the app's, from the script, and the setup window's, from the plan (TheThreeCommandsBuild...)
        Assert.Contains("$versionArgs", script[publish..], StringComparison.Ordinal);
    }

    // a stand-in releases folder with an earlier setup program and somebody's file in it, to see what a refused call leaves alone
    private static void ArrangeReleasesWithSomebodysFile(string repo)
    {
        string releases = Path.Combine(repo, "dist", "MALP", "releases");
        _ = Directory.CreateDirectory(releases);
        File.WriteAllText(Path.Combine(releases, "notes.txt"), "somebody's");
        File.WriteAllText(Path.Combine(releases, "MALPSetup-0.8.0.exe"), "an older setup");
    }

    private static void AssertReleasesFolderUntouched(string repo)
    {
        Assert.True(File.Exists(Path.Combine(repo, "dist", "MALP", "releases", "notes.txt")));
        Assert.True(File.Exists(Path.Combine(repo, "dist", "MALP", "releases", "MALPSetup-0.8.0.exe")));
        Assert.False(Directory.Exists(Path.Combine(repo, "dist", "MALP", "publish")));
    }

    /// <summary>The gate answers for a commit, so a final package is never built from files that are not in it: neither ones there before the build nor ones that came during it.</summary>
    [Fact]
    public void AFinalPackageIsNeverBuiltFromFilesThatAreNotCommitted()
    {
        (int exit, string output, string repo) = RunReleaseScript("script-final-uncommitted", static r =>
        {
            ArrangeReleasesWithSomebodysFile(r);
            using System.Diagnostics.Process init = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("git") { ArgumentList = { "-C", r, "init", "-q" }, UseShellExecute = false, CreateNoWindow = true })!;
            init.WaitForExit();
            Assert.Equal(0, init.ExitCode);
        }, "-Final");
        Assert.NotEqual(0, exit);
        Assert.Contains("changes that are not committed", output.ReplaceLineEndings(" "), StringComparison.Ordinal);
        Assert.DoesNotContain("pre-release gate does not pass", output, StringComparison.Ordinal);
        AssertReleasesFolderUntouched(repo);
        string script = File.ReadAllText(Repo.File("tools/New-Release.ps1"));
        Assert.InRange(script.LastIndexOf("(Assert-Committed", StringComparison.Ordinal), script.IndexOf("Invoke-Native 'The pack'", StringComparison.Ordinal), script.Length);
    }

    [Fact]
    public void TheReleaseScriptRefusesAFinalPackageWithAVersionBeforeTheGateOrAnythingElse()
    {
        (int exit, string output, string repo) = RunReleaseScript("script-final-version", ArrangeReleasesWithSomebodysFile, "-Final", "-Version", "0.9.1");
        Assert.NotEqual(0, exit);
        Assert.Contains("-Final cannot be given with -Version", output, StringComparison.Ordinal);
        Assert.DoesNotContain("pre-release gate does not pass", output, StringComparison.Ordinal);   // the gate was never asked
        Assert.DoesNotContain("The releases folder holds more", output, StringComparison.Ordinal);
        AssertReleasesFolderUntouched(repo);
        Assert.Contains("`-Final` cannot be given with `-Version`", File.ReadAllText(Repo.File("docs/packaging-malp.md")), StringComparison.Ordinal);   // the page says so too
    }

    [Theory]
    [InlineData("0.9")]
    [InlineData("0.9.0.1")]
    [InlineData("1.0.0-beta")]
    [InlineData("v0.9.0")]
    [InlineData("01.2.3")]
    [InlineData("256.0.0")]
    [InlineData("0.0.65536")]
    [InlineData("0.9.0;Other=1")]
    [InlineData("0.9.0 -p:Other=1")]
    public void TheReleaseScriptRefusesAVersionAnMsiCannotHaveBeforeItRemovesOrBuildsAnything(string version)
    {
        (int exit, string output, string repo) = RunReleaseScript("script-bad-version", ArrangeReleasesWithSomebodysFile, "-Version", version);
        Assert.NotEqual(0, exit);
        Assert.Contains("is not three plain numbers", output, StringComparison.Ordinal);
        Assert.DoesNotContain("The releases folder holds more", output, StringComparison.Ordinal);   // it stopped before looking at the releases folder
        AssertReleasesFolderUntouched(repo);
    }

    [Theory]
    [InlineData("0.0.1")]
    [InlineData("0.9.1")]
    [InlineData("255.255.65535")]
    public void TheReleaseScriptLetsAVersionAnMsiCanHaveGoOnToTheNextCheck(string version)
    {
        (int exit, string output, string repo) = RunReleaseScript("script-good-version", ArrangeReleasesWithSomebodysFile, "-Version", version);
        Assert.NotEqual(0, exit);
        Assert.DoesNotContain("is not three plain numbers", output, StringComparison.Ordinal);
        Assert.Contains("The releases folder holds more than earlier setup programs", output, StringComparison.Ordinal);   // the next check is the one that stopped it
        AssertReleasesFolderUntouched(repo);
    }

    [Theory]
    [InlineData("MALPSetup-backup.exe")]
    [InlineData("MALPSetup-0.9.0-old.exe")]
    [InlineData("MALPSetup-0.9.0.exe.bak")]
    [InlineData("MALPSetup-0.9.0 (1).exe")]
    [InlineData("MALPSetup-.exe")]
    [InlineData("MALPSetup-0.9.exe")]
    [InlineData("MALPSetup-1.0.0.exe.txt")]
    public void TheReleaseScriptKeepsAndStopsForAFileThatOnlyLooksLikeAnEarlierSetupProgram(string name)
    {
        (int exit, string output, string repo) = RunReleaseScript("script-renamed", r =>
        {
            string releases = Path.Combine(r, "dist", "MALP", "releases");
            _ = Directory.CreateDirectory(releases);
            File.WriteAllText(Path.Combine(releases, name), "somebody's copy");
            File.WriteAllText(Path.Combine(releases, "MALPSetup-0.8.0.exe"), "an older setup");
        });
        Assert.NotEqual(0, exit);
        Assert.Contains($"The releases folder holds more than earlier setup programs ({name})", output, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(repo, "dist", "MALP", "releases", name)));
        Assert.True(File.Exists(Path.Combine(repo, "dist", "MALP", "releases", "MALPSetup-0.8.0.exe")));   // nothing is removed when it stops
    }

    [Fact]
    public void TheReleaseScriptKeepsAndStopsForAFolderInTheReleasesFolderEvenOneNamedLikeASetupProgram()
    {
        (int exit, string output, string repo) = RunReleaseScript("script-subfolder", r =>
        {
            string releases = Path.Combine(r, "dist", "MALP", "releases");
            _ = Directory.CreateDirectory(Path.Combine(releases, "MALPSetup-0.7.0.exe"));
            File.WriteAllText(Path.Combine(releases, "MALPSetup-0.8.0.exe"), "an older setup");
        });
        Assert.NotEqual(0, exit);
        Assert.Contains("The releases folder holds more than earlier setup programs (MALPSetup-0.7.0.exe)", output, StringComparison.Ordinal);
        Assert.True(Directory.Exists(Path.Combine(repo, "dist", "MALP", "releases", "MALPSetup-0.7.0.exe")));
        Assert.True(File.Exists(Path.Combine(repo, "dist", "MALP", "releases", "MALPSetup-0.8.0.exe")));
    }

    [Fact]
    public void TheReleaseScriptRemovesEarlierSetupProgramsOfItsOwnNaming()
    {
        // the stand-in repository has nothing to publish, so the run fails after the clean-up: what it did before that is the point
        (int exit, string output, string repo) = RunReleaseScript("script-earlier", r =>
        {
            string releases = Path.Combine(r, "dist", "MALP", "releases");
            _ = Directory.CreateDirectory(releases);
            File.WriteAllText(Path.Combine(releases, "MALPSetup-0.8.0.exe"), "an older setup");
            File.WriteAllText(Path.Combine(releases, "MALPSetup-0.9.0.exe"), "a newer one");
        });
        Assert.NotEqual(0, exit);
        Assert.DoesNotContain("The releases folder holds more", output, StringComparison.Ordinal);
        Assert.Empty(Directory.EnumerateFileSystemEntries(Path.Combine(repo, "dist", "MALP", "releases")));
    }

    // ---- the output folder: a folder in it counts, and what PutOut leaves behind when something goes wrong ----

    [Fact]
    public void AnOutputFolderHoldingOnlyAFolderStopsThePackToo()
    {
        string output = Folder("out-with-folder");
        _ = Directory.CreateDirectory(Path.Combine(output, "old"));
        Assert.Contains(PackPlan.Problems(Request(output: output)), p => p.StartsWith("The output folder is not empty", StringComparison.Ordinal));
    }

    [Fact]
    public void AFailedCheckKeepsAFolderTheCheckLeftInTheOutputFolderAndTakesOnlyTheSetupProgramOut()
    {
        PackRequest request = Request();
        string stray = Path.Combine(request.OutputDir, "stray");
        int exit = PackPlan.PutOut(request, BuiltSetup(request.Version), () => { _ = Directory.CreateDirectory(stray); return 2; }, new StringWriter());
        Assert.Equal(2, exit);
        Assert.False(File.Exists(Path.Combine(request.OutputDir, PackFacts.SetupName(request.Version))));
        Assert.True(Directory.Exists(stray));   // not this pack's: the folder and what is in it stay
    }

    [Fact]
    public void ACopyThatFailsLeavesNoOutputFolderBehindAndTheErrorOn()
    {
        PackRequest request = Request();
        bool checkedAnything = false;
        _ = Assert.Throws<FileNotFoundException>(() => PackPlan.PutOut(request, Path.Combine(_temp, "no-such-setup.exe"), () => { checkedAnything = true; return 0; }, new StringWriter()));
        Assert.False(checkedAnything);
        Assert.False(Directory.Exists(request.OutputDir));
    }

    [Fact]
    public void ACopyThatFailsKeepsAnOutputFolderThatThePackDidNotMake()
    {
        string output = Folder("existing-out-copy");
        PackRequest request = Request(output: output);
        _ = Assert.Throws<FileNotFoundException>(() => PackPlan.PutOut(request, Path.Combine(_temp, "no-such-setup.exe"), () => 0, new StringWriter()));
        Assert.True(Directory.Exists(output));
        Assert.Empty(Directory.EnumerateFileSystemEntries(output));
    }

    [Fact]
    public void ACleanUpThatCannotRemoveTheSetupProgramDoesNotHideTheErrorThatMatters()
    {
        PackRequest request = Request();
        string placed = Path.Combine(request.OutputDir, PackFacts.SetupName(request.Version));
        FileStream? held = null;
        try
        {
            // the check fails with its own error while something holds the file open, so taking it out fails as well
            InvalidOperationException thrown = Assert.Throws<InvalidOperationException>(() => PackPlan.PutOut(request, BuiltSetup(request.Version), () =>
            {
                held = new FileStream(placed, FileMode.Open, FileAccess.Read, FileShare.None);
                throw new InvalidOperationException("no tables");
            }, new StringWriter()));
            Assert.Equal("no tables", thrown.Message);
            Assert.True(File.Exists(placed));   // it could not be removed, and that did not replace the error
        }
        finally { held?.Dispose(); }
    }

    [Fact]
    public void AFailedCheckThatCannotTakeTheSetupProgramOutSaysItIsStillThereAndStillReturnsTheCheckResult()
    {
        PackRequest request = Request();
        string placed = Path.Combine(request.OutputDir, PackFacts.SetupName(request.Version));
        StringWriter said = new();
        FileStream? held = null;
        try
        {
            int exit = PackPlan.PutOut(request, BuiltSetup(request.Version), () =>
            {
                held = new FileStream(placed, FileMode.Open, FileAccess.Read, FileShare.None);
                return 2;
            }, said);
            Assert.Equal(2, exit);
            Assert.True(File.Exists(placed));
            Assert.Contains("could not be removed", said.ToString(), StringComparison.Ordinal);
            Assert.Contains("remove it by hand", said.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("it passed the check", said.ToString(), StringComparison.Ordinal);
        }
        finally { held?.Dispose(); }
    }

    [Fact]
    public void ATimedOutProcessIsStoppedWithEverythingItStarted()
    {
        // a PowerShell that starts a long ping and writes its id down, then waits for it: the ping is the child that must not be left running
        string idFile = Path.Combine(_temp, "child-id.txt");
        string script = "$p = Start-Process -FilePath ping -ArgumentList '-n','60','127.0.0.1' -WindowStyle Hidden -PassThru; Set-Content -LiteralPath $env:MALP_CHILD_ID_FILE -Value $p.Id; $p.WaitForExit()";
        System.Diagnostics.ProcessStartInfo start = new(Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe")) { UseShellExecute = false, CreateNoWindow = true };
        foreach (string a in new[] { "-NoProfile", "-NonInteractive", "-Command", script }) { start.ArgumentList.Add(a); }
        start.Environment["MALP_CHILD_ID_FILE"] = idFile;
        using System.Diagnostics.Process parent = System.Diagnostics.Process.Start(start)!;
        System.Diagnostics.Process? child = null;
        try
        {
            DateTime until = DateTime.UtcNow.AddSeconds(60);
            string text = "";
            while (DateTime.UtcNow < until && !int.TryParse(text.Trim(), out _))
            {
                Thread.Sleep(100);
                try { text = File.ReadAllText(idFile); }
                catch (IOException) { text = ""; }   // not written yet, or being written
            }
            Assert.True(int.TryParse(text.Trim(), out int childId), "the child's id was never written");
            child = System.Diagnostics.Process.GetProcessById(childId);
            Assert.False(child.HasExited);   // it is running before the time limit is reached
            Assert.False(PackPlan.WaitOrKill(parent, TimeSpan.FromMilliseconds(300)));
            Assert.True(parent.HasExited);
            Assert.True(child.WaitForExit(10_000), "the child the process started was left running");
        }
        finally
        {
            if (child is { HasExited: false }) { child.Kill(); }
            child?.Dispose();
        }
    }
}
