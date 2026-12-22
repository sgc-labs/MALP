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
}
