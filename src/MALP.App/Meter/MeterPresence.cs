// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
namespace MALP.App.Meter;

/// <summary>The widget's window, as <see cref="MeterPresence"/> uses it.</summary>
internal interface IMeterView
{
    /// <summary>Whether it is on the screen, a fade out included.</summary>
    bool IsVisible { get; }

    nint Handle { get; }

    /// <summary>Shows it if it is hidden, ends any fade out, and asks for the keyboard.</summary>
    void Open();

    /// <summary>Shows it and leaves the keyboard where it is.</summary>
    void ShowQuietly();

    /// <summary>Fades it out, then hides it, unless it is shown again first.</summary>
    void FadeOut();

    /// <summary>Hides it at once, with its menu.</summary>
    void HideNow();
}

/// <summary>Whether the widget is on the screen: the person's choice, which is remembered, and full-screen apps, which never change that choice.</summary>
internal sealed class MeterPresence(IMeterView view, WindowLayer layer, FullScreenAside aside, MeterSettings settings)
{
    /// <summary>When MALP starts. A widget that was hidden stays hidden.</summary>
    public void Start()
    {
        layer.Set(settings.KeepOnTop);
        if (settings.ShowMeter) { view.ShowQuietly(); }
    }

    /// <summary>The person asked for the widget: it comes forward, even over a full-screen app.</summary>
    public void Show()
    {
        aside.Forget();
        layer.Forward(view.Open);
        Choose(shown: true);
    }

    public void Hide()
    {
        bool away = aside.Aside;
        aside.Forget();
        Choose(shown: false);
        if (!away && view.IsVisible) { view.FadeOut(); }
    }

    /// <summary>A click on the tray icon hides the widget only when it is in front. One behind other windows comes forward: it may be covered. One that is out of the way of a full-screen app counts as hidden.</summary>
    public void Switch()
    {
        if (view.IsVisible && settings.ShowMeter && !layer.Behind) { Hide(); } else { Show(); }
    }

    /// <summary>A press on the widget, so that dragging it does not take it under other windows.</summary>
    public void Pressed() => layer.Forward();

    /// <summary>The widget has lost the keyboard, and Windows has settled which window is in front.</summary>
    public void FrontChanged() => layer.Check();

    /// <summary>The person changed a setting. Only one that says how the widget sits among other windows moves it.</summary>
    public void SettingsChanged()
    {
        if (layer.KeepOnTop != settings.KeepOnTop) { layer.Set(settings.KeepOnTop); }
    }

    /// <summary>Once a sample.</summary>
    public void Check()
    {
        switch (aside.Check(settings.KeepOnTop && settings.HideOverFullScreen, view.IsVisible, view.Handle))
        {
            case AsideStep.Hide: view.HideNow(); break;
            case AsideStep.Return when settings.ShowMeter && !view.IsVisible: view.ShowQuietly(); break;
            default: break;
        }
        layer.Check();
    }

    private void Choose(bool shown)
    {
        if (settings.ShowMeter == shown) { return; }
        settings.ShowMeter = shown;
        _ = settings.Save();   // not saved, the choice still holds until MALP closes
    }
}
