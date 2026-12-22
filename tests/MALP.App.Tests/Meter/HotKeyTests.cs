// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Runtime.InteropServices;
using System.Windows.Input;
using MALP.App.Meter;

namespace MALP.App.Tests.Meter;

/// <summary>The hotkey, with a combination no program is likely to have: the real one may be in use on this PC.</summary>
public class HotKeyTests
{
    private const ModifierKeys Held = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;

    [Fact]
    public void ACombinationInUseIsReportedAndIsFreeAgainAfterwards() => Sta.Run(() =>
    {
        using (HotKey first = new(Held, Key.F23, () => { }))
        {
            Assert.True(first.Registered);
            using HotKey second = new(Held, Key.F23, () => { });
            Assert.False(second.Registered);
        }
        using HotKey third = new(Held, Key.F23, () => { });
        Assert.True(third.Registered);
    });

    [Fact]
    public void WindowsMessageIsAnsweredOnce() => Sta.Run(() =>
    {
        int pressed = 0;
        using HotKey key = new(Held, Key.F22, () => pressed++);
        _ = SendMessageW(key.Window, HotKey.Message, HotKey.Id + 1, 0);
        Assert.Equal(0, pressed);
        _ = SendMessageW(key.Window, HotKey.Message, HotKey.Id, 0);
        Assert.Equal(1, pressed);
    });

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint SendMessageW(nint window, int message, nint w, nint l);
}
