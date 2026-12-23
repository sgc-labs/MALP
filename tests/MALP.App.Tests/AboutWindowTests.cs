// SPDX-License-Identifier: GPL-3.0-or-later
// Copyright (C) 2026 SGC Labs contributors
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Sgc.Shell;
using Sgc.Shell.Design;
using Path = System.IO.Path;

namespace MALP.App.Tests;

/// <summary>The About window: short, in the family's look, and a page that cannot be opened is said with its address.</summary>
[Trait("Tier", "Window")]
[Trait("Screen", "Size")]
public sealed class AboutWindowTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("malp-about-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void ItSaysTheProjectsOwnVersion() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        Assert.StartsWith(typeof(AboutWindow).Assembly.GetName().Version!.ToString(3), AboutWindow.Version, StringComparison.Ordinal);
        Assert.DoesNotContain('+', AboutWindow.Version);
        Assert.Equal("Version " + AboutWindow.Version, open.Window.AVersion.Text);
    });

    [Fact]
    public void EachButtonOpensItsOwnPage() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        AboutWindow window = open.Window;
        foreach (Button button in (Button[])[window.ALicence, window.ASource, window.ANotices, window.AVersions, window.AReport]) { Click(button); }
        Assert.All(open.Started, static info => Assert.True(info.UseShellExecute));
        Assert.Equal(
            "https://www.gnu.org/licenses/gpl-3.0.html|https://github.com/sgc-labs/MALP|https://github.com/sgc-labs/MALP/blob/main/THIRD-PARTY-NOTICES.md|https://github.com/sgc-labs/MALP/releases|https://github.com/sgc-labs/MALP/issues/new/choose",
            string.Join('|', open.Started.Select(static info => info.FileName)));
        Assert.Equal(Visibility.Collapsed, window.AProblemRow.Visibility);
    });

    [Fact]
    public void TheFilesBesideTheProgramOpenInNotepad() => Sta.Run(() =>
    {
        foreach (string file in (string[])["LICENSE", "THIRD-PARTY-NOTICES.md"]) { File.WriteAllText(Path.Combine(_folder, file), "x"); }
        using Open open = new(_folder);
        Click(open.Window.ALicence);
        Click(open.Window.ANotices);
        Assert.All(open.Started, static info => Assert.Equal((Path.Combine(Environment.SystemDirectory, "notepad.exe"), false), (info.FileName, info.UseShellExecute)));
        Assert.Equal([Path.Combine(_folder, "LICENSE"), Path.Combine(_folder, "THIRD-PARTY-NOTICES.md")], open.Started.SelectMany(static info => info.ArgumentList));
    });

    [Fact]
    public void TheBuildPutsBothFilesBesideTheProgram() =>
        Assert.All((string[])["LICENSE", "THIRD-PARTY-NOTICES.md"], static file => Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, file)), file));

    [Fact]
    public void APageThatCannotBeOpenedIsSaidWithItsAddress() => Sta.Run(() =>
    {
        List<UIElement> told = [];
        using IDisposable watch = LiveRegion.Watch(told);
        using Open open = new(_folder);
        AboutWindow window = open.Window;
        open.Fails = true;
        Click(window.ASource);
        Assert.Equal((Visibility.Visible, AboutWindow.CouldNotOpen + AboutWindow.SourceOnline, true), (window.AProblemRow.Visibility, window.AProblem.Text, window.AProblem.IsReadOnly));
        Click(window.ASource);
        Assert.Equal(2, told.Count(said => said == window.AProblem));   // the same words again are still told
        Assert.Equal(2, open.Logged.Count);

        open.Fails = false;
        Click(window.ALicence);
        Assert.Equal(Visibility.Collapsed, window.AProblemRow.Visibility);
    });

    [Fact]
    public void LegalOpensFromTheKeyboardAndCloseIsNotPressed() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        AboutWindow window = open.Window;
        Assert.False(window.ALegal.IsVisible);
        DisclosureHeader header = Assert.IsType<DisclosureHeader>(window.ASmallPrint.Template.FindName("AHeader", window.ASmallPrint));
        _ = header.Focus();
        Assert.True(Looks.Press(window, Key.Enter));
        window.UpdateLayout();
        Assert.True(window.IsVisible && window.ALegal.IsVisible);
        Assert.Contains("ABSOLUTELY NO WARRANTY", window.ALegal.Text, StringComparison.Ordinal);
    });

    [Fact]
    public void TheMarkIsOneNamedPictureInItsOwnColoursOrInOne() => Sta.Run(() =>
    {
        using (Open open = new(_folder))
        {
            AutomationPeer peer = UIElementAutomationPeer.CreatePeerForElement(open.Window.AMark);
            Assert.Equal((AutomationControlType.Image, "MALP's logo: a probe at the top of a rising graph"), (peer.GetAutomationControlType(), peer.GetName()));
            Assert.Null(peer.GetChildren());
            Assert.True(Colours(open.Window).Count > 5);
        }
        using (Contrast.Force(true))
        using (Open open = new(_folder, BrandMode.HighContrast))
        {
            Color only = Assert.Single(Colours(open.Window));
            Assert.Equal(((SolidColorBrush)open.Window.FindResource("Brand.HeaderText")).Color, only);
        }
    });

    [Fact]
    public void AChangeOfLookRedrawsTheMark() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        using IDisposable contrast = Contrast.Force(true);
        open.Window.RefreshLook();
        _ = Assert.Single(Colours(open.Window));
    });

    /// <summary>A small window to glance through: what it may say is counted.</summary>
    [Fact]
    public void ItStaysShort() => Sta.Run(() =>
    {
        using Open open = new(_folder);
        string said = string.Join(' ', Looks.Walk(open.Window).OfType<FrameworkElement>().Where(static part => part.IsVisible)
            .Select(static part => part switch { TextBlock text => text.Text, Button button => button.Content as string, HeaderedContentControl titled => titled.Header as string, _ => null }));
        Assert.Equal(28, said.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.InRange(open.Window.AWhat.Text.Split(' ').Length, 1, 14);
    });

    [Fact]
    [Trait(Pictures.Trait, Pictures.Drawn)]
    public void ThePicturesAreDrawn() => Pictures.Draw("about", ["plain", "all"], (state, mode, draw) =>
    {
        using Open open = new(_folder, mode);
        if (state == "all")
        {
            open.Fails = true;
            Click(open.Window.ASource);
            open.Window.ASmallPrint.IsExpanded = true;
        }
        draw(open.Window);
    });

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    private static HashSet<Color> Colours(AboutWindow window) =>
        [.. ((Canvas)window.AMark.Child).Children.OfType<Shape>().Select(static shape => ((SolidColorBrush)(shape.Fill ?? shape.Stroke)).Color)];

    private sealed class Open : IDisposable
    {
        private readonly IDisposable _places, _still, _theme;

        public Open(string folder, BrandMode mode = BrandMode.Light)
        {
            (_places, _still, _theme) = (Placement.UseFile(Path.Combine(folder, "windows.json")), MotionPreference.Force(true), BrandTheme.Force(mode));
            Window = new AboutWindow(Start, folder, (what, _) => Logged.Add(what));
            BrandTheme.Use(Window, mode);
            Looks.ShowOutOfSight(Window);
            Looks.Settle(Window);
        }

        public AboutWindow Window { get; }

        public bool Fails { get; set; }

        public List<ProcessStartInfo> Started { get; } = [];

        public List<string> Logged { get; } = [];

        public void Dispose()
        {
            Window.Close();
            _theme.Dispose();
            _still.Dispose();
            _places.Dispose();
        }

        private Process? Start(ProcessStartInfo info)
        {
            if (Fails) { throw new Win32Exception(2, "no browser"); }
            Started.Add(info);
            return null;
        }
    }
}
