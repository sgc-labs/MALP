// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using MALP.App.Meter;

namespace MALP.App.Tests.Meter;

/// <summary>When the widget is on the screen, and what is remembered.</summary>
public sealed class MeterPresenceTests : IDisposable
{
    private const nint Widget = 7, Monitor = 1;
    private static readonly ScreenArea s_screen = new(0, 0, 1920, 1080);
    private static readonly FrontWindow s_film = new(4242, "Film", false, s_screen, Monitor, s_screen, false);
    private static readonly FrontWindow s_letter = s_film with { ClassName = "Letter", Area = new ScreenArea(100, 100, 900, 700) };

    private readonly string _folder = Directory.CreateTempSubdirectory("malp-presence-").FullName;
    private readonly MeterSettings _settings;
    private readonly View _view = new();
    private readonly Desktop _desktop = new();
    private readonly MeterPresence _presence;

    public MeterPresenceTests()
    {
        _settings = new MeterSettings(_folder);
        _settings.Load();
        _presence = new MeterPresence(_view, new WindowLayer(_desktop), new FullScreenAside(_desktop), _settings);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ItStartsAsItWasLeft(bool shown)
    {
        _settings.ShowMeter = shown;
        _presence.Start();
        Assert.Equal(shown ? ["quiet"] : [], _view.Did);
    }

    /// <summary>It may be covered, and then a click that hid it would look like one that did nothing.</summary>
    [Fact]
    public void AClickBringsAWidgetThatIsBehindForward()
    {
        _presence.Start();
        _presence.Switch();
        Assert.Equal("open", _view.Did[^1]);
        Assert.False(_desktop.Held);
        (_desktop.FrontWindow, _desktop.Owner) = (51, WindowOwner.Taskbar);   // on the way to the icon again
        _presence.FrontChanged();
        _presence.Switch();
        Assert.Equal("fade", _view.Did[^1]);
    }

    [Fact]
    public void HidingIsRememberedAndTheNextClickShows()
    {
        _settings.KeepOnTop = true;
        _presence.Start();
        _presence.Switch();
        Assert.Equal("fade", _view.Did[^1]);
        Assert.False(Saved().ShowMeter);
        _presence.Switch();   // still fading, so still visible
        Assert.Equal("open", _view.Did[^1]);
        Assert.True(Saved().ShowMeter);
    }

    [Fact]
    public void AFullScreenAppSendsItAwayAndBackWithoutChangingTheChoice()
    {
        OnTopWithAFilm();
        Assert.Equal(["quiet", "hide"], _view.Did);
        Assert.True(_settings.ShowMeter);
        _desktop.Now = s_letter;
        _presence.Check();
        Assert.Equal(["quiet", "hide", "quiet"], _view.Did);
    }

    [Fact]
    public void HiddenWhileAwayItStaysHidden()
    {
        OnTopWithAFilm();
        _presence.Hide();
        Assert.False(Saved().ShowMeter);
        _desktop.Now = s_letter;
        _presence.Check();
        Assert.Equal(["quiet", "hide"], _view.Did);
    }

    [Fact]
    public void AClickWhileAwayShowsItOverTheFullScreenApp()
    {
        OnTopWithAFilm();
        _presence.Switch();
        Assert.Equal("open", _view.Did[^1]);
        _desktop.Now = s_letter with { ProcessId = Environment.ProcessId };   // the widget has the keyboard
        _presence.Check();
        Assert.True(_view.IsVisible);
        _desktop.Now = s_film;
        _presence.Check();
        Assert.False(_view.IsVisible);
    }

    [Fact]
    public void WithTheSettingOffItStaysOverAFullScreenApp()
    {
        _settings.HideOverFullScreen = false;
        OnTopWithAFilm();
        Assert.True(_view.IsVisible);
    }

    [Fact]
    public void AskedForItComesForwardAndGoesBackBehind()
    {
        _desktop.Now = s_letter;
        _presence.Start();
        Assert.True(_desktop.Held);
        _presence.Show();
        Assert.False(_desktop.Held);
        _desktop.FrontWindow = 60;
        _presence.FrontChanged();
        Assert.True(_desktop.Held);
        _presence.Pressed();
        Assert.False(_desktop.Held);
        _desktop.FrontWindow = 99;
        _presence.Check();
        Assert.True(_desktop.Held);
        _settings.KeepOnTop = true;
        _presence.SettingsChanged();
        Assert.False(_desktop.Held);
    }

    /// <summary>Another unit chosen while the meter is in front must not send it behind the other windows.</summary>
    [Fact]
    public void OnlyTheSettingForItMovesTheWidgetAmongTheWindows()
    {
        _presence.Start();
        _presence.Show();
        _settings.Unit = "MB/s";
        _presence.SettingsChanged();
        Assert.False(_desktop.Held);

        _settings.KeepOnTop = true;
        _presence.SettingsChanged();
        _settings.KeepOnTop = false;
        _presence.SettingsChanged();
        Assert.True(_desktop.Held);
    }

    private void OnTopWithAFilm()
    {
        _settings.KeepOnTop = true;
        _presence.Start();
        _desktop.Now = s_film;
        _presence.Check();
    }

    private MeterSettings Saved()
    {
        MeterSettings read = new(_folder);
        read.Load();
        return read;
    }

    private sealed class View : IMeterView
    {
        public List<string> Did { get; } = [];

        public bool IsVisible { get; private set; }

        public nint Handle => Widget;

        public void Open() => Do("open", visible: true);

        public void ShowQuietly() => Do("quiet", visible: true);

        public void FadeOut() => Do("fade", visible: true);

        public void HideNow() => Do("hide", visible: false);

        private void Do(string what, bool visible)
        {
            Did.Add(what);
            IsVisible = visible;
        }
    }

    private sealed class Desktop : IScreens, IWindowOrder
    {
        public FrontWindow? Now { get; set; }

        public nint FrontWindow { get; set; } = 50;

        public bool Held { get; private set; }

        FrontWindow? IScreens.Front() => Now;

        public WindowOwner Owner { get; set; }

        (nint Window, WindowOwner Owner) IWindowOrder.Front() => (FrontWindow, Owner);

        public nint MonitorOf(nint window) => Monitor;

        public void OnTop(bool always) { }

        public void HoldBehind(bool hold) => Held = hold;

        public void BringForward() { }
    }
}
