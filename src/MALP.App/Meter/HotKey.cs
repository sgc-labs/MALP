// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace MALP.App.Meter;

/// <summary>A key combination that works in every program. It has a window of its own that is never seen, so it works while the widget is hidden.</summary>
internal sealed class HotKey : IDisposable
{
    internal const int Message = 0x0312;   // WM_HOTKEY
    internal const int Id = 1;
    private const uint NoRepeat = 0x4000;   // MOD_NOREPEAT
    private const nint MessageOnly = -3;   // HWND_MESSAGE

    private readonly HwndSource _source;
    private readonly Action _pressed;

    /// <summary>Must be made, and is answered, on a thread with a dispatcher.</summary>
    public HotKey(ModifierKeys modifiers, Key key, Action pressed)
    {
        _pressed = pressed;
        _source = new HwndSource(new HwndSourceParameters("MALP hotkey") { ParentWindow = MessageOnly, WindowStyle = 0 });
        _source.AddHook(OnMessage);
        Registered = NativeMethods.RegisterHotKey(_source.Handle, Id, (uint)modifiers | NoRepeat, (uint)KeyInterop.VirtualKeyFromKey(key));
    }

    /// <summary>False when another program already has the combination.</summary>
    public bool Registered { get; }

    internal nint Window => _source.Handle;

    public void Dispose()
    {
        if (_source.IsDisposed) { return; }
        if (Registered) { _ = NativeMethods.UnregisterHotKey(_source.Handle, Id); }
        _source.Dispose();
    }

    private nint OnMessage(nint window, int message, nint w, nint l, ref bool handled)
    {
        if (message == Message && w == Id)
        {
            handled = true;
            _pressed();
        }
        return 0;
    }

    private static class NativeMethods
    {
        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint key);

        [DllImport("user32.dll", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnregisterHotKey(nint window, int id);
    }
}
