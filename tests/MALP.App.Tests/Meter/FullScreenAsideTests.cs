// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using MALP.App.Meter;

namespace MALP.App.Tests.Meter;

/// <summary>Stepping aside for a full-screen app, and coming back.</summary>
public sealed class FullScreenAsideTests
{
    private const nint Widget = 77;
    private const nint First = 1;
    private const nint Second = 2;
    private static readonly ScreenArea s_screen = new(0, 0, 1920, 1080);
    private static readonly FrontWindow s_film = new(ProcessId: -5, "Player", Maximised: false, s_screen, First, s_screen, Exclusive: false);
    private static readonly FrontWindow s_letter = s_film with { ClassName = "Editor", Area = new ScreenArea(100, 100, 900, 700) };

    [Fact]
    public void ItHidesForAFullScreenAppAndComesBackWhenItGoes()
    {
        Screens screens = new() { Now = s_letter };
        FullScreenAside aside = new(screens);
        Assert.Equal(AsideStep.None, aside.Check(wanted: true, visible: true, Widget));
        screens.Now = s_film;
        Assert.Equal(AsideStep.Hide, aside.Check(wanted: true, visible: true, Widget));
        Assert.True(aside.Aside);
        Assert.Equal(AsideStep.None, aside.Check(wanted: true, visible: false, Widget));
        screens.Now = s_letter;
        Assert.Equal(AsideStep.Return, aside.Check(wanted: true, visible: false, Widget));
        Assert.False(aside.Aside);
        Assert.Equal(AsideStep.None, aside.Check(wanted: true, visible: true, Widget));
    }

    [Fact]
    public void AnAppOnAnotherMonitorDoesNotMatter()
    {
        FullScreenAside aside = new(new Screens { Now = s_film with { Monitor = Second } });
        Assert.Equal(AsideStep.None, aside.Check(wanted: true, visible: true, Widget));
    }

    [Fact]
    public void AWidgetThatIsHiddenAnywayIsLeftAlone()
    {
        FullScreenAside aside = new(new Screens { Now = s_film });
        Assert.Equal(AsideStep.None, aside.Check(wanted: true, visible: false, Widget));
        Assert.False(aside.Aside);
    }

    [Fact]
    public void WithTheSettingOffItStaysAndOneThatIsAsideComesBack()
    {
        FullScreenAside aside = new(new Screens { Now = s_film });
        Assert.Equal(AsideStep.None, aside.Check(wanted: false, visible: true, Widget));
        Assert.Equal(AsideStep.Hide, aside.Check(wanted: true, visible: true, Widget));
        Assert.Equal(AsideStep.Return, aside.Check(wanted: false, visible: false, Widget));
    }

    [Fact]
    public void HidingItWhileItIsAsideKeepsItHidden()
    {
        Screens screens = new() { Now = s_film };
        FullScreenAside aside = new(screens);
        aside.Check(wanted: true, visible: true, Widget);
        aside.Forget();
        screens.Now = s_letter;
        Assert.Equal(AsideStep.None, aside.Check(wanted: true, visible: false, Widget));
    }

    [Fact]
    public void ShownOverAFullScreenAppItStaysUntilTheAppIsInFrontAgain()
    {
        Screens screens = new() { Now = s_film };
        FullScreenAside aside = new(screens);
        aside.Check(wanted: true, visible: true, Widget);
        aside.Forget();
        screens.Now = s_letter with { ProcessId = Environment.ProcessId };   // the widget, brought forward
        Assert.Equal(AsideStep.None, aside.Check(wanted: true, visible: true, Widget));
        screens.Now = s_film;
        Assert.Equal(AsideStep.Hide, aside.Check(wanted: true, visible: true, Widget));
    }

    [Theory]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    [InlineData("Shell_TrayWnd")]
    [InlineData("Shell_SecondaryTrayWnd")]
    public void TheDesktopAndTheTaskbarsAreNotApps(string className) =>
        Assert.Null(FullScreenAside.MonitorTaken(s_film with { ClassName = className, Exclusive = true }, ownProcess: 1));

    [Fact]
    public void OnlyAWindowOverTheWholeMonitorCounts()
    {
        Assert.Equal(First, FullScreenAside.MonitorTaken(s_film, ownProcess: 1));
        Assert.Equal(First, FullScreenAside.MonitorTaken(s_film with { Area = new ScreenArea(-8, -8, 1928, 1088) }, ownProcess: 1));
        Assert.Null(FullScreenAside.MonitorTaken(s_film with { Area = s_screen with { Bottom = 1079 } }, ownProcess: 1));
        Assert.Null(FullScreenAside.MonitorTaken(s_film with { Maximised = true }, ownProcess: 1));
        Assert.Null(FullScreenAside.MonitorTaken(s_film, ownProcess: s_film.ProcessId));
        Assert.Null(FullScreenAside.MonitorTaken(null, ownProcess: 1));
    }

    [Fact]
    public void AnAppWithTheScreenToItselfCountsWhateverItsWindowSays() =>
        Assert.Equal(First, FullScreenAside.MonitorTaken(s_letter with { Exclusive = true }, ownProcess: 1));

    [Fact]
    public void WindowsAnswersForThisPc()
    {
        WindowsScreens screens = new();
        Assert.NotEqual(0, screens.MonitorOf(0));
        if (screens.Front() is { } front)   // none on a locked PC
        {
            Assert.NotEqual(0, front.ProcessId);
            Assert.NotEqual(0, front.Monitor);
            Assert.True(front.MonitorArea.Right > front.MonitorArea.Left && front.MonitorArea.Bottom > front.MonitorArea.Top);
        }
    }

    private sealed class Screens : IScreens
    {
        public FrontWindow? Now { get; set; }

        public FrontWindow? Front() => Now;

        public nint MonitorOf(nint window) => window == Widget ? First : 0;
    }
}
