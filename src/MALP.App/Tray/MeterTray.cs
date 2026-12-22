// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.IO;
using System.Security;
using System.Windows.Controls;
using Sgc.Core;
using Sgc.Shell;

namespace MALP.App.Tray;

/// <summary>MALP's icon by the clock: the mark, with a badge while there is no connection, and the rate in its tooltip.</summary>
internal sealed class MeterTray : IShellTray
{
    private const long OnePress = 300;   // milliseconds

    private readonly ITrayIcon _icon;
    private readonly Func<TrayLook> _readLook;
    private System.Drawing.Icon? _picture;
    private TrayLook _look;
    private bool? _connected;
    private string _tip = "";
    private long _pressed = -OnePress;

    /// <param name="icon">The icon; it is this tray's from here on.</param>
    /// <param name="clicked">What a click does, and Space or Enter.</param>
    /// <param name="notificationClicked">What a click on a notification does.</param>
    /// <param name="makeMenu">Makes the menu, each time it opens.</param>
    /// <param name="look">What the icon is drawn for; Windows is asked when left out.</param>
    public MeterTray(ITrayIcon icon, Action clicked, Action notificationClicked, Func<ContextMenu> makeMenu, Func<TrayLook>? look = null)
    {
        (_icon, _readLook) = (icon, look ?? TrayLook.Current);
        _look = _readLook();
        _icon.Clicked += clicked;
        _icon.KeyPressed += () =>
        {
            long now = Environment.TickCount64;
            if (now - _pressed < OnePress) { return; }
            _pressed = now;
            clicked();
        };
        _icon.NotificationClicked += notificationClicked;
        _icon.MakeMenu = makeMenu;
        RateShow none = new("", "", "");
        Draw();
        Say(null, none, none);
        _icon.Show();
    }

    /// <summary>The state now. Nothing is sent to Windows when it is the same as before.</summary>
    public void Show(bool connected, RateShow down, RateShow up)
    {
        if (_connected != connected)
        {
            _connected = connected;
            Draw();
        }
        Say(connected, down, up);
    }

    /// <inheritdoc/>
    public void Say(string text) => _icon.Notify(text);

    /// <inheritdoc/>
    public void RefreshLook()
    {
        TrayLook look;
        try { look = _readLook(); }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or IOException) { return; }   // the look it has stays
        if (look == _look) { return; }
        _look = look;
        Draw();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _icon.Dispose();
        _picture?.Dispose();
    }

    private void Say(bool? connected, RateShow down, RateShow up)
    {
        string tip = TrayText.For(connected, down, up);
        if (tip == _tip) { return; }
        _icon.SetToolTip(_tip = tip);
    }

    private void Draw()
    {
        System.Drawing.Icon? before = _picture;
        _picture = TrayIconImage.RenderIcon(_connected, _look);
        _icon.SetIcon(_picture);
        before?.Dispose();
    }
}
