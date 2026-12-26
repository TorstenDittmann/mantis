using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class UiTests
{
    private static readonly Lazy<Typeface> Face = new(() => new Typeface(FontTests.Load("NotoSans-Regular.ttf"), FontTests.Load("NotoSansSC-Regular.otf")));
    private static UiTheme Theme => new(new TextStyle(Face.Value, 16));

    private sealed class Cell : UiElement
    {
        public int Count;
        protected override Vector2 MeasureContent(Vector2 available)
        {
            Count++;
            return new(10, 20);
        }
    }

    [Fact]
    public void CachedInventoryRemeasuresOnlyChangedBranchesAndKeepsFocusAndHitsAfterResize()
    {
        var cell = new Cell();
        var button = new Button("Pick");
        var column = new Column(button, cell) { Anchor = UiAnchor.Center };
        var screen = new UiScreen(Theme, new Box(column)) { CacheMeasurements = true };
        screen.Update(Keys(), 400, 300);
        var narrow = button.Bounds;
        button.Text = "Pick all nearby items";
        screen.Update(Keys(), 400, 300);
        Assert.True(button.Bounds.Width > narrow.Width);
        Assert.Equal(1, cell.Count);
        cell.InvalidateMeasure();
        screen.Update(Keys(), 400, 300);
        Assert.Equal(2, cell.Count);
        column.Add(new Label("Inventory"));
        screen.Update(Keys(), 700, 400);
        Assert.Equal(3, cell.Count);
        var bounds = button.Bounds;
        Click(screen, Center(button));
        Assert.Same(button, screen.Focused);
        Assert.Equal(1, button.Clicks);
        screen.Theme = Theme with { Spacing = 12 };
        cell.Visible = false;
        screen.Update(Keys(), 700, 400);
        Assert.NotEqual(bounds, button.Bounds);
        cell.Visible = true;
        screen.Update(Keys(), 700, 400);
        Assert.Equal(4, cell.Count);
        var cached = screen.Root.Descendants().Select(e => e.Bounds).ToArray();
        screen.CacheMeasurements = false;
        screen.Update(Keys(), 700, 400);
        Assert.Equal(cached, screen.Root.Descendants().Select(e => e.Bounds));
    }

    private static UiInput Keys(params UiKey[] keys)
    {
        var input = new UiInput { DeltaTime = 1 / 60f };
        foreach (var key in keys) input.Press(key);
        return input;
    }

    private static void Click(UiScreen screen, Vector2 at)
    {
        screen.Update(new UiInput { Pointer = at, DeltaTime = 1 / 60f }, screen.Width, screen.Height);
        screen.Update(new UiInput { Pointer = at, PointerDown = true, DeltaTime = 1 / 60f }, screen.Width, screen.Height);
        screen.Update(new UiInput { Pointer = at, DeltaTime = 1 / 60f }, screen.Width, screen.Height);
    }

    private static Vector2 Center(UiElement e) => new(e.Bounds.X + e.Bounds.Width / 2, e.Bounds.Y + e.Bounds.Height / 2);

    [Fact]
    public void CachedGridRepacksAfterHidingRemovingAndResizingRows()
    {
        var a = new Box { Height = 30 };
        var b = new Box { Height = 15 };
        var c = new Box { Height = 20 };
        var grid = new Grid(2, a, b, c) { Spacing = 2 };
        var screen = new UiScreen(Theme, grid) { CacheMeasurements = true };
        screen.Update(Keys(), 300, 200);
        Assert.Equal(52, grid.DesiredSize.Y);
        a.Visible = false;
        screen.Update(Keys(), 300, 200);
        Assert.Equal(20, grid.DesiredSize.Y);
        Assert.Equal(151, c.Bounds.X);
        grid.Remove(b);
        c.Height = 11;
        screen.Update(Keys(), 300, 200);
        Assert.Equal(11, grid.DesiredSize.Y);
        Assert.Equal(0, c.Bounds.X);
    }

    [Fact]
    public void ContainersSizeToContentAndAnchorsPlaceInTheWindow()
    {
        var a = new Button("One") { Id = "a" };
        var b = new Button("Two longer") { Id = "b" };
        var column = new Column(a, b) { Anchor = UiAnchor.Center, Padding = 8, Spacing = 4 };
        var corner = new Label("Score") { Anchor = UiAnchor.TopRight, Margin = 10 };
        var bar = new Row(new Label("Left"), new Box { Grow = 1 }, new Label("Right")) { Anchor = UiAnchor.Bottom, Height = 30 };
        var screen = new UiScreen(Theme, new Box(column, corner, bar));
        screen.Update(new UiInput(), 400, 300);

        // The column shrinks to its widest child plus padding and sits in the middle of the window.
        Assert.Equal(b.Bounds.Width, a.Bounds.Width, 3);
        Assert.Equal(b.DesiredSize.X + 16, column.Bounds.Width, 3);
        Assert.Equal(a.Bounds.Height + b.Bounds.Height + 4 + 16, column.Bounds.Height, 3);
        Assert.Equal(200, Center(column).X, 2);
        Assert.Equal(150, Center(column).Y, 2);
        Assert.Equal(a.Bounds.Y + a.Bounds.Height + 4, b.Bounds.Y, 3);

        Assert.Equal(390, corner.Bounds.X + corner.Bounds.Width, 2);
        Assert.Equal(10, corner.Bounds.Y, 2);

        // A row on the bottom edge spans the window; the growing box pushes the last label right.
        Assert.Equal(new HudRect(0, 270, 400, 30), bar.Bounds);
        Assert.Equal(400, bar.Children[2].Bounds.X + bar.Children[2].Bounds.Width, 2);

        // Resizing the window moves anchored children.
        screen.Update(new UiInput(), 800, 600);
        Assert.Equal(400, Center(column).X, 2);
        Assert.Equal(790, corner.Bounds.X + corner.Bounds.Width, 2);
    }

    [Fact]
    public void FlowWrapsAndGridLinesUpCells()
    {
        var chips = Enumerable.Range(0, 6).Select(i => new Button($"Item {i}")).ToArray();
        var flow = new Flow(chips) { Width = 200, Spacing = 5 };
        var cells = Enumerable.Range(0, 5).Select(i => new Label($"{i}") { MinSize = new(10, 20) }).ToArray();
        var grid = new Grid(2, cells) { Width = 200, Spacing = 10 };
        var screen = new UiScreen(Theme, new Column(flow, grid) { HorizontalAlign = UiAlign.Start });
        screen.Update(new UiInput(), 400, 400);

        Assert.True(chips[^1].Bounds.Y > chips[0].Bounds.Y, "the flow wraps onto a second line");
        foreach (var chip in chips) Assert.True(chip.Bounds.X + chip.Bounds.Width <= flow.Bounds.X + 200 + .01f);
        Assert.True(chips.Last().Bounds.Y + chips.Last().Bounds.Height <= flow.Bounds.Y + flow.Bounds.Height + .01f);

        Assert.Equal(cells[0].Bounds.X, cells[2].Bounds.X, 3);
        Assert.Equal(cells[1].Bounds.X, cells[3].Bounds.X, 3);
        Assert.Equal(cells[0].Bounds.Y, cells[1].Bounds.Y, 3);
        Assert.Equal(cells[0].Bounds.Width, cells[1].Bounds.Width, 3);
        Assert.Equal(95, cells[0].Bounds.Width, 2);
        Assert.Equal(cells[0].Bounds.Y + cells[0].Bounds.Height + 10, cells[2].Bounds.Y, 2);
    }

    [Fact]
    public void LabelsWrapToTheirBoxAndMinimumSizesHold()
    {
        var label = new Label("A label that is far too long to fit on one line of this narrow panel") { Width = 120 };
        var small = new Button("x") { MinSize = new(80, 40) };
        var screen = new UiScreen(Theme, new Column(label, small) { HorizontalAlign = UiAlign.Start });
        screen.Update(new UiInput(), 400, 300);
        Assert.True(label.Layout!.Lines.Count >= 3);
        Assert.True(label.Layout.Width <= 120.01f);
        Assert.Equal(label.Layout.Height, label.Bounds.Height, 2);
        Assert.True(small.Bounds.Width >= 80 && small.Bounds.Height >= 40);
    }

    [Fact]
    public void KeysAndDpadMoveFocusSpatiallyAndTabCycles()
    {
        var grid = new Grid(3, Enumerable.Range(0, 6).Select(i => new Button($"B{i}") { Id = $"b{i}" }).ToArray<UiElement>()) { Anchor = UiAnchor.Center, Width = 300 };
        var screen = new UiScreen(Theme, new Box(grid));
        var b = Enumerable.Range(0, 6).Select(i => screen.Find($"b{i}")!).ToArray();
        screen.Update(new UiInput(), 640, 360);
        Assert.Null(screen.Focused);
        Assert.Equal(UiDevice.Pointer, screen.Device);

        screen.Update(Keys(UiKey.Down), 640, 360);
        Assert.Same(b[0], screen.Focused);
        Assert.Equal(UiDevice.Keys, screen.Device);
        screen.Update(Keys(UiKey.Right, UiKey.Right), 640, 360);
        Assert.Same(b[2], screen.Focused);
        screen.Update(Keys(UiKey.Down), 640, 360);
        Assert.Same(b[5], screen.Focused);
        screen.Update(Keys(UiKey.Left), 640, 360);
        Assert.Same(b[4], screen.Focused);
        // Past the edge, focus wraps to the far end of the same row.
        screen.Update(Keys(UiKey.Left, UiKey.Left), 640, 360);
        Assert.Same(b[5], screen.Focused);
        screen.WrapFocus = false;
        screen.Update(Keys(UiKey.Right), 640, 360);
        Assert.Same(b[5], screen.Focused);

        screen.Update(Keys(UiKey.Next), 640, 360);
        Assert.Same(b[0], screen.Focused);
        screen.Update(Keys(UiKey.Previous, UiKey.Previous), 640, 360);
        Assert.Same(b[4], screen.Focused);

        // Disabled and hidden widgets are skipped.
        b[5].Enabled = false;
        b[1].Visible = false;
        screen.Update(Keys(UiKey.Next, UiKey.Next), 640, 360);
        Assert.Same(b[2], screen.Focused);

        var button = (Button)b[2];
        screen.Update(Keys(UiKey.Accept), 640, 360);
        Assert.Equal(1, button.Clicks);
    }

    [Fact]
    public void ButtonEventsBetweenTwoUpdatesApplyInOrder()
    {
        var ok = new Button("OK");
        var name = new TextField();
        var quality = new Dropdown(["Low", "Medium", "High"]) { Id = "quality" };
        var screen = new UiScreen(Theme, new Box(new Column(ok, name, quality) { Anchor = UiAnchor.Center, Width = 200 }));
        screen.Update(new UiInput(), 400, 300);

        // A whole click, two of them, and one that ends elsewhere.
        var at = Center(ok);
        var input = new UiInput().Button(true, at).Button(false, at);
        screen.Update(input, 400, 300);
        Assert.Equal(1, ok.Clicks);
        input.Clear();
        screen.Update(input, 400, 300);
        Assert.Equal(1, ok.Clicks);
        screen.Update(new UiInput().Button(true, at).Button(false, at).Button(true, at).Button(false, at), 400, 300);
        Assert.Equal(3, ok.Clicks);
        screen.Update(new UiInput().Button(true, at).Button(false, new(1, 299)), 400, 300);
        Assert.Equal(3, ok.Clicks);

        // A click that spans two updates still counts once, also when the release and a new press share the second.
        screen.Update(new UiInput().Button(true, at), 400, 300);
        Assert.Same(ok, screen.Pressed);
        screen.Update(new UiInput().Button(false, at).Button(true, at), 400, 300);
        Assert.Equal(4, ok.Clicks);
        Assert.Same(ok, screen.Pressed);
        screen.Update(new UiInput { Pointer = at }, 400, 300);
        Assert.Equal(5, ok.Clicks);

        // Text goes to the field that was clicked before it, and Enter to the button clicked after that.
        screen.Update(new UiInput().Button(true, Center(name)).Button(false, Center(name)).Type("Ana")
            .Button(true, at).Button(false, at).Press(UiKey.Accept), 400, 300);
        Assert.Equal("Ana", name.Text);
        Assert.Equal(7, ok.Clicks);

        // The second click meets the list that the first one opened.
        screen.Update(new UiInput().Button(true, Center(quality)).Button(false, Center(quality)), 400, 300);
        var high = Center(screen.Find("quality.option2")!);
        screen.Update(new UiInput().Button(true, new(1, 1)).Button(false, new(1, 1)), 400, 300);
        Assert.False(quality.IsOpen);
        screen.Update(new UiInput().Button(true, Center(quality)).Button(false, Center(quality)).Button(true, high).Button(false, high), 400, 300);
        Assert.Equal(2, quality.Selected);
    }

    [Fact]
    public void PointerHoversPressesAndClicksAndSwitchesTheActiveDevice()
    {
        int clicked = 0;
        var ok = new Button("OK", () => clicked++) { Anchor = UiAnchor.Center };
        var off = new Button("Off") { Anchor = UiAnchor.TopLeft, Enabled = false };
        var screen = new UiScreen(Theme, new Box(ok, off));
        screen.Update(Keys(UiKey.Down), 400, 300);
        Assert.Equal(UiDevice.Keys, screen.Device);

        var at = Center(ok);
        screen.Update(new UiInput { Pointer = at - new Vector2(1, 0) }, 400, 300);
        screen.Update(new UiInput { Pointer = at }, 400, 300);
        Assert.Equal(UiDevice.Pointer, screen.Device);
        Assert.True(ok.Hovered);
        screen.Update(new UiInput { Pointer = at, PointerDown = true }, 400, 300);
        Assert.True(ok.Pressed);
        Assert.True(ok.Focused);
        // Releasing outside the button cancels the click.
        screen.Update(new UiInput { Pointer = new(1, 299) }, 400, 300);
        Assert.Equal(0, clicked);
        Assert.False(ok.Hovered);
        Click(screen, at);
        Assert.Equal(1, clicked);
        Assert.Equal(1, ok.Clicks);

        Click(screen, Center(off));
        Assert.Equal(0, off.Clicks);
        Assert.False(off.Focused);
    }

    [Fact]
    public void ButtonTextHasItsOwnStyleAndAColorForEachState()
    {
        Vector4 plain = new(1, 1, 1, 1), hover = new(1, 0, 0, 1), focus = new(0, 1, 0, 1), pressed = new(0, 0, 1, 1), off = new(.5f, .5f, .5f, 1);
        var clear = new PanelStyle(default);
        var look = new WidgetLook(clear, clear, clear, clear, plain, off) { HoverText = hover, FocusText = focus, PressedText = pressed };
        var small = new Button("Play") { Look = look };
        var large = new Button("Play") { Look = look, Style = Theme.Text with { Size = 32, Color = new(0, 0, 0, 1) } };
        var screen = new UiScreen(Theme, new Column(small, large) { Anchor = UiAnchor.TopLeft });
        var hud = new Hud(400, 300, glyphs: new GlyphAtlas(256));
        void Update(Action<UiInput>? fill = null)
        {
            var input = new UiInput();
            fill?.Invoke(input);
            screen.Update(input, 400, 300);
            hud.Begin(4 / 3f);
            screen.Draw(hud);
        }
        Vector4 Color(Button b) => ((Label)b.Children[0]).Color!.Value;
        Update();
        float smallText = small.Children[0].Bounds.Height, largeText = large.Children[0].Bounds.Height;
        Assert.InRange(largeText, 1.9f * smallText, 2.1f * smallText);
        Assert.Equal((plain, plain), (Color(small), Color(large)));

        Vector2 at = new(small.Bounds.X + 4, small.Bounds.Y + 4);
        Update(i => i.Pointer = at);
        Assert.Equal((hover, plain), (Color(small), Color(large)));
        Update(i => i.Button(true, at));
        Assert.Equal(pressed, Color(small));
        Update(i => i.Button(false, at));
        Update(i => i.Press(UiKey.Down));
        screen.Focus(large);
        Update();
        Assert.Equal((plain, focus), (Color(small), Color(large)));
        large.Enabled = false;
        Update();
        Assert.Equal(off, Color(large));

        // Without colors of their own, the states keep the one of the text.
        small.Look = look with { HoverText = null, FocusText = null, PressedText = null };
        Update(i => i.Button(true, at));
        Assert.Equal(plain, Color(small));
    }

    [Fact]
    public void TogglesSlidersAndTextFieldsTakeKeysAndPointer()
    {
        var toggle = new Toggle("Music", true);
        var slider = new Slider(0, 10, 5, 1) { Width = 200 };
        var name = new TextField { Width = 200, Placeholder = "Name" };
        string? submitted = null;
        name.Submitted += f => submitted = f.Text;
        var screen = new UiScreen(Theme, new Column(toggle, slider, name) { Anchor = UiAnchor.TopLeft });
        screen.Update(new UiInput(), 400, 300);

        screen.Update(Keys(UiKey.Next, UiKey.Accept), 400, 300);
        Assert.False(toggle.Value);
        Click(screen, Center(toggle));
        Assert.True(toggle.Value);

        screen.Update(Keys(UiKey.Down, UiKey.Right, UiKey.Right), 400, 300);
        Assert.Same(slider, screen.Focused);
        Assert.Equal(7, slider.Value);
        screen.Update(Keys(UiKey.Home), 400, 300);
        Assert.Equal(0, slider.Value);
        Click(screen, new(slider.Bounds.X + slider.Bounds.Width * .75f, Center(slider).Y));
        Assert.InRange(slider.Value, 7, 8);

        Click(screen, Center(name));
        Assert.Same(name, screen.Focused);
        screen.Update(new UiInput().Type("Grüße, 村庄"), 400, 300);
        Assert.Equal("Grüße, 村庄", name.Text);
        screen.Update(new UiInput().Type("ab\bc"), 400, 300);
        Assert.Equal("Grüße, 村庄ac", name.Text);
        screen.Update(Keys(UiKey.Home, UiKey.Delete, UiKey.End, UiKey.Left, UiKey.Backspace), 400, 300);
        Assert.Equal("rüße, 村庄c", name.Text);
        Assert.Equal(name.Text.Length - 1, name.Caret);
        screen.Update(new UiInput().Type("\n"), 400, 300);
        Assert.Equal("rüße, 村庄c", submitted);

        name.MaxLength = 12;
        screen.Update(new UiInput().Type("0123456789"), 400, 300);
        Assert.Equal(12, name.Text.Length);
    }

    [Fact]
    public void MultilineFieldsKeepNewlinesAndMoveBetweenLines()
    {
        var notes = new TextField("", multiline: true) { Width = 240 };
        var screen = new UiScreen(Theme, new Column(notes) { Anchor = UiAnchor.TopLeft });
        screen.Update(new UiInput(), 400, 300);
        screen.Focus(notes);
        screen.Update(new UiInput().Type("first\nsecond"), 400, 300);
        Assert.Equal("first\nsecond", notes.Text);
        screen.Update(Keys(UiKey.Up), 400, 300);
        Assert.InRange(notes.Caret, 0, 5);
        Assert.True(notes.Bounds.Height > Theme.Text.Size * 3);
    }

    [Fact]
    public void ScrollAreasScrollByWheelAndRevealTheFocusedChild()
    {
        var items = Enumerable.Range(0, 30).Select(i => new Button($"Row {i}") { Id = $"row{i}" }).ToArray<UiElement>();
        var scroll = new ScrollArea(new Column(items)) { Height = 120, Width = 200, Anchor = UiAnchor.TopLeft };
        var screen = new UiScreen(Theme, new Box(scroll));
        screen.Update(new UiInput(), 400, 300);
        Assert.True(scroll.MaxScroll > 0);
        Assert.Equal(0, scroll.ScrollY);

        screen.Update(new UiInput { Pointer = Center(scroll), Wheel = -3 }, 400, 300);
        Assert.True(scroll.ScrollY > 0);
        screen.Update(new UiInput { Pointer = Center(scroll), Wheel = -1000 }, 400, 300);
        Assert.Equal(scroll.MaxScroll, scroll.ScrollY, 3);

        // Hidden rows cannot be clicked through the clip.
        var hiddenTop = (Button)items[0];
        Click(screen, new(Center(scroll).X, scroll.Bounds.Y - 5));
        Assert.Equal(0, hiddenTop.Clicks);

        screen.Update(Keys(UiKey.Next), 400, 300);
        Assert.Same(items[0], screen.Focused);
        Assert.Equal(0, scroll.ScrollY, 3);
        for (int i = 0; i < 20; i++) screen.Update(Keys(UiKey.Down), 400, 300);
        Assert.Same(items[20], screen.Focused);
        var row = items[20].Bounds;
        Assert.True(row.Y >= scroll.Bounds.Y - .01f && row.Y + row.Height <= scroll.Bounds.Y + scroll.Bounds.Height + .01f);
    }

    [Fact]
    public void DropdownsOpenAListChooseAndClose()
    {
        var quality = new Dropdown(["Low", "Medium", "High", "Ultra"], 1) { Id = "quality", Width = 160, Anchor = UiAnchor.TopLeft };
        int changes = 0;
        quality.Changed += _ => changes++;
        var below = new Button("Below") { Anchor = UiAnchor.Center };
        var screen = new UiScreen(Theme, new Box(quality, below));
        screen.Update(new UiInput(), 400, 300);

        screen.Update(Keys(UiKey.Next, UiKey.Accept), 400, 300);
        Assert.True(quality.IsOpen);
        Assert.Equal("quality.option1", screen.Focused!.Id);
        screen.Update(Keys(UiKey.Down, UiKey.Accept), 400, 300);
        Assert.False(quality.IsOpen);
        Assert.Equal(2, quality.Selected);
        Assert.Equal(1, changes);
        Assert.Same(quality, screen.Focused);

        // A click on an option picks it; Back or a click outside closes without a change.
        Click(screen, Center(quality));
        Assert.True(quality.IsOpen);
        Click(screen, Center(screen.Find("quality.option3")!));
        Assert.Equal(3, quality.Selected);
        Click(screen, Center(quality));
        screen.Update(Keys(UiKey.Back), 400, 300);
        Assert.False(quality.IsOpen);
        Click(screen, Center(quality));
        Click(screen, Center(below));
        Assert.False(quality.IsOpen);
        Assert.Equal(0, ((Button)below).Clicks);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void ModalDialogsTrapFocusAndInputAndReturnFocusWhenClosed()
    {
        var behind = new Button("Behind") { Anchor = UiAnchor.TopLeft };
        var open = new Button("Open") { Anchor = UiAnchor.BottomRight };
        var screen = new UiScreen(Theme, new Box(behind, open));
        int backs = 0;
        screen.BackPressed += _ => backs++;
        var yes = new Button("Yes");
        var no = new Button("No");
        var dialog = new Dialog(new Column(new Label("Leave the village?"), new Row(yes, no))) { Dismissable = false, DefaultFocus = no };
        int closed = 0;
        dialog.Closed += _ => closed++;
        yes.Clicked += _ => screen.Close(dialog);
        screen.Update(new UiInput(), 400, 300);
        screen.Focus(open);
        screen.Open(dialog);
        screen.Update(new UiInput(), 400, 300);

        Assert.Same(no, screen.Focused);
        Assert.Equal(200, Center(dialog).X, 2);
        for (int i = 0; i < 4; i++)
        {
            screen.Update(Keys(UiKey.Next), 400, 300);
            Assert.True(screen.Focused == yes || screen.Focused == no);
        }
        Click(screen, Center(behind));
        Assert.Equal(0, behind.Clicks);
        Assert.Single(screen.Layers);
        // Not dismissable: Back does nothing and does not reach the screen.
        screen.Update(Keys(UiKey.Back), 400, 300);
        Assert.Single(screen.Layers);
        Assert.Equal(0, backs);
        Assert.False(screen.Focus(behind));

        Click(screen, Center(yes));
        Assert.Empty(screen.Layers);
        Assert.Equal(1, closed);
        Assert.Same(open, screen.Focused);
        screen.Update(Keys(UiKey.Back), 400, 300);
        Assert.Equal(1, backs);

        var info = new Dialog(new Label("Saved"));
        screen.Open(info);
        screen.Update(Keys(UiKey.Back), 400, 300);
        Assert.Empty(screen.Layers);
    }

    [Fact]
    public void TooltipsAppearAfterTheDelayOnHoverOrFocus()
    {
        var help = new Button("?") { Tooltip = "Opens the village map", Anchor = UiAnchor.Center };
        var screen = new UiScreen(Theme with { TooltipDelay = .5f }, new Box(help));
        screen.Update(new UiInput(), 400, 300);
        var at = Center(help);
        screen.Update(new UiInput { Pointer = at, DeltaTime = .3f }, 400, 300);
        Assert.Null(screen.ActiveTooltip);
        screen.Update(new UiInput { Pointer = at, DeltaTime = .3f }, 400, 300);
        Assert.Equal("Opens the village map", screen.ActiveTooltip);
        screen.Update(new UiInput { Pointer = new(5, 5), DeltaTime = 1 }, 400, 300);
        Assert.Null(screen.ActiveTooltip);

        screen.Update(Keys(UiKey.Next), 400, 300);
        screen.Update(new UiInput { Pointer = new(5, 5), DeltaTime = .6f }, 400, 300);
        Assert.Equal("Opens the village map", screen.ActiveTooltip);
    }

    [Fact]
    public void TweensFadeAndSlideWithEasing()
    {
        var panel = new Box { Opacity = 0, Anchor = UiAnchor.Center, MinSize = new(50, 50) };
        var screen = new UiScreen(Theme, new Box(panel));
        bool done = false;
        screen.Tweens.Fade(panel, 1, .5f, Ease.Linear).Completed += () => done = true;
        screen.Tweens.Slide(panel, new(0, 40), 1, Ease.OutQuad, delay: .25f);
        screen.Update(new UiInput { DeltaTime = .25f }, 400, 300);
        Assert.Equal(.5f, panel.Opacity, 3);
        Assert.Equal(0, panel.Offset.Y, 3);
        var rest = panel.Bounds;
        screen.Update(new UiInput { DeltaTime = .5f }, 400, 300);
        Assert.Equal(1, panel.Opacity, 3);
        Assert.True(done);
        Assert.Equal(40 * Tween.Apply(Ease.OutQuad, .5f), panel.Offset.Y, 3);
        Assert.Equal(rest.Y + panel.Offset.Y, panel.Bounds.Y, 3);
        screen.Update(new UiInput { DeltaTime = 2 }, 400, 300);
        Assert.Equal(new Vector2(0, 40), panel.Offset);
        Assert.Equal(0, screen.Tweens.Count);

        Assert.Equal(0, Tween.Apply(Ease.OutBack, 0), 4);
        Assert.Equal(1, Tween.Apply(Ease.OutBack, 1), 4);
        Assert.True(Tween.Apply(Ease.OutBack, .8f) > 1);
    }

    [Fact]
    public void ScreensDrawPanelsTextAndTheFocusRingIntoTheHud()
    {
        var atlas = new GlyphAtlas(256);
        var hud = new Hud(400, 300, glyphs: atlas);
        var ok = new Button("OK") { Anchor = UiAnchor.Center };
        var screen = new UiScreen(Theme, new Box(ok) { Background = new PanelStyle(new(.1f, .1f, .1f, 1)) });
        screen.Update(Keys(UiKey.Next), 400, 300);
        hud.Begin(4 / 3f);
        Assert.Equal(400, hud.Width);
        screen.Draw(hud);
        var scene = new Scene { Lighting = new Lighting() };
        hud.AppendTo(scene);
        var batches = scene.Batches;
        Assert.NotEmpty(batches);
        Assert.Contains(batches, b => b.Mesh.Ui is { Format: UiTextureFormat.Distance });
        // Background, button and focus ring, then two glyphs.
        int instances = batches.Sum(b => b.Instances.Length);
        Assert.Equal(5, instances);
        Assert.Equal(2, atlas.Count);
    }
}
