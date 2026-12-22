// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Text.Json;

namespace MALP.App.Tests;

/// <summary>MALP's settings file: every key comes back, values out of range are repaired, and a file that will not parse is left alone.</summary>
public sealed class MeterSettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("malp-settings-").FullName;

    private string FilePath => Path.Combine(_folder, "settings.json");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void EveryKeySurvivesASaveAndALoad()
    {
        MeterSettings written = new(_folder);
        written.Load();
        written.Unit = "KB/s";
        written.Adapter = "eth";
        written.ShowMeter = false;
        written.SeparateScales = true;
        written.KeepOnTop = true;
        written.HideOverFullScreen = false;
        written.AlertBytesPerSecond = 12.5;
        written.WelcomeShown = true;
        Assert.True(written.Save());
        using (JsonDocument file = JsonDocument.Parse(File.ReadAllText(FilePath)))
        {
            Assert.Equal(MeterSettings.Defaults.Select(d => d.Key), file.RootElement.EnumerateObject().Select(p => p.Name));   // no property writes a key that is not declared
        }

        MeterSettings read = new(_folder);
        read.Load();
        Assert.All(MeterSettings.Defaults, d => Assert.NotEqual(d.Value, read[d.Key]));
        Assert.Equal(
            ("KB/s", "eth", false, true, true, false, 12.5, true),
            (read.Unit, read.Adapter, read.ShowMeter, read.SeparateScales, read.KeepOnTop, read.HideOverFullScreen, read.AlertBytesPerSecond, read.WelcomeShown));
    }

    [Fact]
    public void WithNoFileTheDefaultsHoldAndNothingIsWritten()
    {
        MeterSettings settings = new(_folder);
        settings.Load();
        Assert.All(MeterSettings.Defaults, d => Assert.Equal(d.Value, settings[d.Key]));
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void TheFirstSaveMakesTheFolder()
    {
        string folder = Path.Combine(_folder, "new");
        Assert.True(new MeterSettings(folder).Save());
        Assert.True(File.Exists(Path.Combine(folder, "settings.json")));
    }

    [Fact]
    public void ASaveThatFailsSaysSoAndDoesNotThrow()
    {
        string file = Path.Combine(_folder, "a file");
        File.WriteAllText(file, "");
        string told = "";
        Assert.False(new MeterSettings(Path.Combine(file, "under it"), (where, _) => told = where).Save());
        Assert.Equal("saving settings", told);
    }

    [Theory]
    [InlineData("AlertBytesPerSecond", "-5", 0.0)]
    [InlineData("AlertBytesPerSecond", "\"NaN\"", 0.0)]
    [InlineData("AlertBytesPerSecond", "1250000", 1_250_000.0)]
    [InlineData("Unit", "\"furlongs\"", "Auto-bits")]
    [InlineData("Unit", "\"mb/s\"", "MB/s")]
    [InlineData("Adapter", "\" \"", "auto")]
    public void AValueOutOfRangeIsRepaired(string key, string inFile, object expected)
    {
        File.WriteAllText(FilePath, $$"""{ "{{key}}": {{inFile}} }""");
        MeterSettings settings = new(_folder);
        settings.Load();
        Assert.Equal(expected, settings[key]);
    }

    [Fact]
    public void AFileThatWillNotParseIsNeverOverwritten()
    {
        const string broken = "{ \"Unit\": \"MB/s\", ";
        File.WriteAllText(FilePath, broken);
        MeterSettings settings = new(_folder);
        settings.Load();
        settings.KeepOnTop = true;
        Assert.NotEqual("", settings.Unreadable);
        Assert.False(settings.Save());
        Assert.Equal(broken, File.ReadAllText(FilePath));
    }

    [Fact]
    public void AFilePutRightAfterItCouldNotBeReadKeepsItsValues()
    {
        File.WriteAllText(FilePath, "{ \"Unit\": \"MB/s\", ");
        MeterSettings settings = new(_folder);
        settings.Load();
        const string mended = "{ \"Unit\": \"MB/s\" }";
        File.WriteAllText(FilePath, mended);
        settings.KeepOnTop = true;
        Assert.False(settings.Save());
        Assert.NotEqual("", settings.Unreadable);
        Assert.Equal(mended, File.ReadAllText(FilePath));

        settings.Load();
        settings.KeepOnTop = true;
        Assert.True(settings.Save());
        Assert.Equal("MB/s", settings.Unit);
    }

    [Fact]
    public void AFileOutOfReachAtOneSaveIsWrittenAtTheNext()
    {
        MeterSettings settings = new(_folder);
        settings.Load();
        Assert.True(settings.Save());
        using (new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.None)) { Assert.False(settings.Save()); }
        settings.KeepOnTop = true;
        Assert.True(settings.Save());
    }
}
