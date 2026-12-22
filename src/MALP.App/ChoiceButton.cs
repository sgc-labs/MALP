// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Sgc.Shell;

namespace MALP.App;

/// <summary>One line of a <see cref="ChoiceButton"/>'s menu.</summary>
/// <param name="Words">What it says.</param>
/// <param name="Chosen">Whether it is the one in use, which has a tick. Null for a command, which never has one.</param>
/// <param name="Choose">What choosing it does.</param>
internal sealed record Choice(string Words, bool? Chosen, Action Choose);

/// <summary>A button that says what is chosen and opens a menu of the choices. The family has no drop-down list; this is its button and its menu.</summary>
internal sealed class ChoiceButton : Button
{
    private readonly TextBlock _words = new() { TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };

    public ChoiceButton()
    {
        SetResourceReference(StyleProperty, "Brand.Style.Button.Secondary");
        Path chevron = new()
        {
            Data = Geometry.Parse("M0,0 L4.5,4.5 L9,0"),
            StrokeThickness = 1.6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Margin = new Thickness(8, 2, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        _ = chevron.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { Source = this });
        TextScale.SetZoom(chevron, true);
        DockPanel content = new();
        DockPanel.SetDock(chevron, Dock.Right);
        _ = content.Children.Add(chevron);
        _ = content.Children.Add(_words);
        TextScale.SetWidth(content, 148);
        Content = content;
    }

    /// <summary>What the button is for, as its label beside it says.</summary>
    public string Label
    {
        get;
        set { field = value; Rename(); }
    } = "";

    /// <summary>What is chosen, on the button.</summary>
    public string Words
    {
        get => _words.Text;
        set
        {
            if (value == _words.Text) { return; }
            _words.Text = value;
            Rename();
        }
    }

    /// <summary>Lists the choices, anew each time the menu opens.</summary>
    public Func<IReadOnlyList<Choice>> Choices { get; set; } = static () => [];

    /// <summary>The menu, while it is open.</summary>
    internal ContextMenu? Menu { get; private set; }

    /// <inheritdoc/>
    protected override void OnClick()
    {
        base.OnClick();
        Open();
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || (e.Key == Key.System ? e.SystemKey : e.Key) != Key.Down) { return; }   // with Alt it arrives as a system key
        e.Handled = true;
        Open();
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    internal void Open()
    {
        if (Menu is not null || !IsEnabled) { return; }
        ContextMenu menu = Menus.Make(Label);
        foreach (Choice choice in Choices())
        {
            MenuItem item = Menus.Add(menu, choice.Words, choice.Choose);
            if (choice.Chosen is { } chosen) { (item.IsCheckable, item.IsChecked) = (true, chosen); }
        }
        menu.PlacementTarget = this;
        menu.Placement = PlacementMode.Bottom;
        menu.MinWidth = ActualWidth;
        menu.Closed += (_, _) => { Menu = null; Tell(ExpandCollapseState.Expanded, ExpandCollapseState.Collapsed); };
        Menu = menu;
        menu.IsOpen = true;
        Tell(ExpandCollapseState.Collapsed, ExpandCollapseState.Expanded);
    }

    private void Tell(ExpandCollapseState old, ExpandCollapseState now) =>
        UIElementAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, old, now);

    private void Rename() => AutomationProperties.SetName(this, Label + ", " + Words);

    private sealed class Peer(ChoiceButton owner) : ButtonAutomationPeer(owner), IExpandCollapseProvider
    {
        public ExpandCollapseState ExpandCollapseState => owner.Menu is null ? ExpandCollapseState.Collapsed : ExpandCollapseState.Expanded;

        public override object GetPattern(PatternInterface patternInterface) => patternInterface == PatternInterface.ExpandCollapse ? this : base.GetPattern(patternInterface);

        // the press does not wait for the menu to close
        public void Expand() => owner.Dispatcher.BeginInvoke(owner.Open);

        public void Collapse()
        {
            if (owner.Menu is { } menu) { menu.IsOpen = false; }
        }
    }
}
