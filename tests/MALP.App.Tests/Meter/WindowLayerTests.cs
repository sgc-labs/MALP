// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using MALP.App.Meter;

namespace MALP.App.Tests.Meter;

/// <summary>When the widget is behind other windows, and when it comes forward.</summary>
public class WindowLayerTests
{
    private const nint Browser = 10, Letter = 11, Widget = 12, Taskbar = 13, Icons = 14;

    [Fact]
    public void ItStartsBehindOrOnTopAsChosen()
    {
        Order order = new();
        WindowLayer layer = new(order);
        layer.Set(keepOnTop: false);
        Assert.True(layer.Behind);
        Assert.Equal(["among", "behind"], order.Taken());
        layer.Set(keepOnTop: true);
        Assert.False(layer.Behind);
        Assert.Equal(["free", "on top"], order.Taken());
    }

    [Fact]
    public void AskedForItIsFreeToMoveBeforeItIsShown()
    {
        Order order = new();
        WindowLayer layer = new(order);
        layer.Set(keepOnTop: false);
        order.Taken();
        layer.Forward(() => order.Did.Add("shown"));
        Assert.Equal(["free", "shown", "forward"], order.Taken());
        Assert.False(layer.Behind);
    }

    /// <summary>Windows can leave the keyboard with the program that had it, so that window does not count until it has been left.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ItStaysForwardUntilAnotherWindowComesToTheFront(bool sameAsBefore)
    {
        Order order = new() { Now = (Browser, WindowOwner.Another) };
        WindowLayer layer = new(order);
        layer.Set(keepOnTop: false);
        layer.Forward();
        layer.Check();
        Assert.False(layer.Behind);
        order.Now = (0, WindowOwner.Another);   // between two windows
        layer.Check();
        Assert.False(layer.Behind);
        order.Now = (Widget, WindowOwner.Malp);
        layer.Check();
        Assert.False(layer.Behind);
        order.Now = (sameAsBefore ? Browser : Letter, WindowOwner.Another);
        layer.Check();
        Assert.True(layer.Behind);
        Assert.Equal("behind", order.Taken()[^1]);
        layer.Check();
        Assert.Empty(order.Taken());
    }

    [Fact]
    public void AskedForWithNoWindowInFrontItWaitsForTheFirst()
    {
        Order order = new();
        WindowLayer layer = new(order);
        layer.Set(keepOnTop: false);
        layer.Forward();
        order.Now = (Browser, WindowOwner.Another);
        layer.Check();
        Assert.False(layer.Behind);
        order.Now = (Letter, WindowOwner.Another);
        layer.Check();
        Assert.True(layer.Behind);
    }

    /// <summary>The way to the tray icon leads over the taskbar, and over the panel of hidden icons.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheTaskbarDoesNotSendItBehind(bool openedFromIt)
    {
        Order order = new() { Now = openedFromIt ? (Taskbar, WindowOwner.Taskbar) : (Widget, WindowOwner.Malp) };
        WindowLayer layer = new(order);
        layer.Set(keepOnTop: false);
        layer.Forward();
        order.Now = (Taskbar, WindowOwner.Taskbar);
        layer.Check();
        order.Now = (Icons, WindowOwner.Taskbar);
        layer.Check();
        Assert.False(layer.Behind);
        order.Now = (Browser, WindowOwner.Another);
        layer.Check();
        Assert.True(layer.Behind);
    }

    /// <summary>Back to the window that kept the keyboard, over the taskbar: it now covers the widget.</summary>
    [Fact]
    public void AVisitToTheTaskbarCountsAsLeavingTheWindowBefore()
    {
        Order order = new() { Now = (Browser, WindowOwner.Another) };
        WindowLayer layer = new(order);
        layer.Set(keepOnTop: false);
        layer.Forward();
        order.Now = (Taskbar, WindowOwner.Taskbar);
        layer.Check();
        Assert.False(layer.Behind);
        order.Now = (Browser, WindowOwner.Another);
        layer.Check();
        Assert.True(layer.Behind);
    }

    [Fact]
    public void KeptOnTopItNeverMoves()
    {
        Order order = new() { Now = (Browser, WindowOwner.Another) };
        WindowLayer layer = new(order);
        layer.Set(keepOnTop: true);
        order.Taken();
        layer.Forward(() => order.Did.Add("shown"));
        order.Now = (Letter, WindowOwner.Another);
        layer.Check();
        Assert.Equal(["shown"], order.Taken());
        Assert.False(layer.Behind);
    }

    [Theory]
    [InlineData("Shell_TrayWnd", true)]
    [InlineData("Shell_SecondaryTrayWnd", true)]
    [InlineData("TopLevelWindowForOverflowXamlIsland", true)]
    [InlineData("NotifyIconOverflowWindow", true)]
    [InlineData("Notepad", false)]
    [InlineData("", false)]
    public void TheTaskbarAndItsHiddenIconsAreKnown(string windowClass, bool taskbar) =>
        Assert.Equal(taskbar ? WindowOwner.Taskbar : WindowOwner.Another, WindowOrder.OwnerOf(windowClass));

    /// <summary>The real order of real windows, on the tests' own desktop.</summary>
    [Fact]
    [Trait("Tier", "Window")]
    public void WindowsKeepsItBehindAndBringsItForward() => Sta.Run(() =>
    {
        Window widget = Small(), other = Small();
        try
        {
            widget.Show();
            other.Show();
            using WindowOrder order = new(widget);
            WindowLayer layer = new(order);
            nint mine = Handle(widget), theirs = Handle(other);
            Assert.Equal((WindowOwner.Malp, WindowOwner.Another), (WindowOrder.OwnerOf(mine), WindowOrder.OwnerOf(0)));

            layer.Set(keepOnTop: false);
            Assert.True(IsAbove(theirs, mine));
            _ = SetWindowPos(mine, 0, 0, 0, 0, 0, 0x0013);   // a move to the top, as a click makes
            Assert.True(IsAbove(theirs, mine));

            layer.Forward();
            Assert.True(IsAbove(mine, theirs));
            Assert.False(widget.Topmost);

            layer.Set(keepOnTop: false);
            Assert.True(IsAbove(theirs, mine));

            layer.Set(keepOnTop: true);
            _ = SetWindowPos(theirs, 0, 0, 0, 0, 0, 0x0013);
            Assert.True(IsAbove(mine, theirs));
        }
        finally
        {
            widget.Close();
            other.Close();
        }
    });

    /// <summary>As MALP starts: the choice is made before there is a window.</summary>
    [Fact]
    [Trait("Tier", "Window")]
    public void HeldBehindBeforeItIsShownItOpensBehind() => Sta.Run(() =>
    {
        Window widget = Small(), other = Small();
        try
        {
            using WindowOrder order = new(widget);
            WindowLayer layer = new(order);
            layer.Set(keepOnTop: false);
            Assert.Equal(0, Handle(widget));
            other.Show();
            widget.Show();
            Assert.True(IsAbove(Handle(other), Handle(widget)));
            layer.Forward();
            Assert.True(IsAbove(Handle(widget), Handle(other)));
        }
        finally
        {
            widget.Close();
            other.Close();
        }
    });

    private static Window Small() => new() { Width = 80, Height = 60, ShowInTaskbar = false, ShowActivated = false };

    private static nint Handle(Window window) => new WindowInteropHelper(window).Handle;

    private static bool IsAbove(nint upper, nint lower)
    {
        for (nint next = GetWindow(upper, 2); next != 0; next = GetWindow(next, 2))   // GW_HWNDNEXT: the one below
        {
            if (next == lower) { return true; }
        }
        return false;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern nint GetWindow(nint window, uint which);

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint window, nint after, int left, int top, int width, int height, uint flags);

    private sealed class Order : IWindowOrder
    {
        public List<string> Did { get; } = [];

        public (nint Window, WindowOwner Owner) Now { get; set; }

        public string[] Taken()
        {
            string[] did = [.. Did];
            Did.Clear();
            return did;
        }

        public void OnTop(bool always) => Did.Add(always ? "on top" : "among");

        public void HoldBehind(bool hold) => Did.Add(hold ? "behind" : "free");

        public void BringForward() => Did.Add("forward");

        public (nint Window, WindowOwner Owner) Front() => Now;
    }
}
