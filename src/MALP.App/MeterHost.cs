// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.ComponentModel;
using Sgc.Shell;

namespace MALP.App;

/// <summary>The meter as the family's shell sees a window. Before MALP has started, <see cref="Show"/> does nothing: whether the meter shows then is the person's saved choice.</summary>
internal sealed class MeterHost : IShellWindow
{
    private readonly MeterApp _meter;

    public MeterHost(MeterApp meter)
    {
        _meter = meter;
        meter.Window.Closing += (_, closing) => Closing?.Invoke(closing);
    }

    public event Action<CancelEventArgs>? Closing;

    public bool IsVisible => _meter.Window.IsVisible;

    public bool IsMinimised => false;

    public void Show() => _meter.ShowMeter();

    public void Hide() => _meter.HideMeter();

    public void Restore()
    {
    }

    public void Activate()
    {
    }
}
