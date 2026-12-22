// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows.Controls;
using H.NotifyIcon;
using H.NotifyIcon.Core;

namespace MALP.App.Tray;

/// <summary>An icon by the clock, so that <see cref="MeterTray"/> is tested without one.</summary>
internal interface ITrayIcon : IDisposable
{
    event Action? Clicked;

    /// <summary>Space or Enter on the icon. Windows can send it twice for one press.</summary>
    event Action? KeyPressed;

    /// <summary>A click on what <see cref="Notify"/> said.</summary>
    event Action? NotificationClicked;

    /// <summary>Makes the menu, each time it opens.</summary>
    Func<ContextMenu>? MakeMenu { get; set; }

    void Show();

    void SetToolTip(string text);

    /// <summary>The picture stays the caller's to dispose of.</summary>
    void SetIcon(System.Drawing.Icon icon);

    void Notify(string text);
}

/// <summary>The real icon.</summary>
internal sealed class ShellTrayIcon : ITrayIcon
{
    private readonly TaskbarIcon _icon = new();
    private string _tip = "";
    private bool _there;

    public ShellTrayIcon()
    {
        _icon.TrayLeftMouseUp += (_, _) => Clicked?.Invoke();
        _icon.TrayKeyboardKeySelect += (_, _) => KeyPressed?.Invoke();
        _icon.TrayBalloonTipClicked += (_, _) => NotificationClicked?.Invoke();
        _icon.PreviewTrayContextMenuOpen += (_, _) => _icon.ContextMenu = MakeMenu?.Invoke();
    }

    public event Action? Clicked;

    public event Action? KeyPressed;

    public event Action? NotificationClicked;

    public Func<ContextMenu>? MakeMenu { get; set; }

    public void Show()
    {
        _icon.ForceCreate(enablesEfficiencyMode: false);
        _there = true;
        _icon.ToolTipText = _tip;   // one set before the icon is there does not reach Windows
    }

    public void SetToolTip(string text)
    {
        _tip = text;
        if (_there) { _icon.ToolTipText = text; }
    }

    public void SetIcon(System.Drawing.Icon icon)
    {
        System.Drawing.Icon? before = _icon.Icon;
        _icon.Icon = (System.Drawing.Icon)icon.Clone();
        before?.Dispose();
    }

    public void Notify(string text) => _icon.ShowNotification("", text, NotificationIcon.None);

    public void Dispose()
    {
        System.Drawing.Icon? last = _icon.Icon;
        _icon.Dispose();
        last?.Dispose();
    }
}
