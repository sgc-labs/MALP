// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace MALP.App.Meter;

/// <summary>Text a screen reader passes over: the figure beside it has its label and unit in its own name, and a hidden text only holds room.</summary>
internal sealed class QuietText : TextBlock
{
    protected override AutomationPeer? OnCreateAutomationPeer() => null;
}
