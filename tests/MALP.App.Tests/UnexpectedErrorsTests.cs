// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Windows.Threading;
using Sgc.Core;

namespace MALP.App.Tests;

public class UnexpectedErrorsTests
{
    [Fact]
    public void AnErrorIsLoggedSaidOnceAndDoesNotEndMalp() => Sta.Run(() =>
    {
        string folder = Directory.CreateTempSubdirectory("malp-errors-").FullName;
        try
        {
            List<string> said = [];
            ErrorLog log = new(folder);
            using (UnexpectedErrors.Install(Dispatcher.CurrentDispatcher, log, said.Add))
            {
                for (int i = 0; i < 2; i++) { _ = Dispatcher.CurrentDispatcher.BeginInvoke(static () => throw new InvalidOperationException("a test's own")); }
                Assert.True(Sta.Until(() => said.Count > 0));
                Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ApplicationIdle);
            }
            Assert.Equal([UnexpectedErrors.Notice], said);
            Assert.Contains("a test's own", File.ReadAllText(log.FilePath), StringComparison.Ordinal);
        }
        finally { Directory.Delete(folder, recursive: true); }
    });

    /// <summary>A MALP that opened only half would run unseen and keep the next one from opening.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStartThatFailsIsLoggedSaidAndEndsMalp(bool cannotSay) => Sta.Run(() =>
    {
        string folder = Directory.CreateTempSubdirectory("malp-errors-").FullName;
        try
        {
            List<string> said = [];
            ErrorLog log = new(folder);
            using UnexpectedErrors errors = UnexpectedErrors.Install(Dispatcher.CurrentDispatcher, log, static _ => { });
            Assert.True(errors.Start(static () => { }, said.Add));
            Assert.Empty(said);

            bool open = errors.Start(static () => throw new InvalidOperationException("no window"), text =>
            {
                said.Add(text);
                if (cannotSay) { throw new InvalidOperationException("no message"); }
            });

            Assert.False(open);
            Assert.Equal([UnexpectedErrors.NotStarted], said);
            Assert.Contains("no window", File.ReadAllText(log.FilePath), StringComparison.Ordinal);
        }
        finally { Directory.Delete(folder, recursive: true); }
    });
}
