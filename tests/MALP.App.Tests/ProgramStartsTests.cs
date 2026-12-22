// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors

namespace MALP.App.Tests;

/// <summary>
/// Every place MALP's code starts a program, or builds what one is started from, with what it is for (the shared library's <see cref="ProgramStarts"/>).
/// A page or a file is opened as the signed-in person, never with administrator rights MALP may have; a new start fails here until it is looked at and listed.
/// </summary>
public sealed class ProgramStartsTests
{
    /// <summary>MALP's starts, by file and kind, with how many of each.</summary>
    private static readonly Dictionary<string, int> Intended = new(StringComparer.Ordinal)
    {
        // About's buttons: a page in the browser, or Notepad by its full path with a file beside the program.
        ["src/MALP.App/MeterApp.cs: AsThePerson"] = 1,
        ["src/MALP.App/AboutWindow.xaml.cs: new ProcessStartInfo"] = 2,
    };

    [Fact]
    public void EveryProgramMalpStartsIsOneItMeansToStart() => ProgramStarts.AssertOnlyTheIntended(Repo.Root, ["src"], Intended);
}
