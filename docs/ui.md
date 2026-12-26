# HUDs and menus

Use [Hud](../src/Mantis.Rendering/Hud.cs) to draw text, gauges and panels over either a 2D or 3D scene. For Unicode text from font files, see [fonts](fonts.md). For widgets, layouts and focus navigation, see [interface screens](#build-an-interface-screen). The desktop and browser hosts render the same geometry. Headless runs can navigate a [Menu](../src/Mantis.Rendering/Menu.cs) without drawing anything.

For an editable name field and a pause menu, see [live play and text input](playability.md). It covers keyboard, controller, scaled windows and the boundary between gameplay and host shortcuts.

## Draw a HUD

Keep a HUD instance in the view and call this helper from `Draw` after building the scene. The example uses `Mantis.Rendering` and `System.Numerics`.

```csharp
private readonly Hud _hud = new(320, 180);
private static readonly Vector4 Panel = new(.04f, .07f, .12f, .9f);
private static readonly Vector4 Accent = new(.16f, .85f, .82f, 1);

private void DrawStatus(Scene scene, float aspect, float energy)
{
    _hud.Begin(aspect);
    _hud.Fill(new(6, 6, 98, 25), Panel);
    _hud.Text(11, 10, "ENERGY", Vector4.One);
    _hud.Meter(new(11, 21, 88, 5), energy, Vector4.UnitW, Accent);
    _hud.Text(_hud.Width - 8, 8, "BAY 07", Accent, 2, TextAlign.Right);
    _hud.AppendTo(scene);
}
```

- Coordinates start at the top left. X increases right and Y increases down. `Begin` clears the list and expands the logical width or height to fit the viewport. A 320 × 180 layout becomes 320 × 320 on a square screen. Use `Width` and `Height` for anchors.
- Colors use straight RGBA in the range 0–1. Rectangles clip at the screen edges. `Meter` clamps its fraction to 0–1.
- `Text` aligns each line to X and places its top at Y. [PixelFont](../src/Mantis.Rendering/PixelFont.cs) draws 5 × 7 capitals, digits and ASCII punctuation. Lowercase maps to capitals. Other symbols use a question mark. At scale 1, characters advance six units and lines advance nine. `PixelFont.Measure(text, scale)` excludes trailing gaps. Use `PixelFont.Runs` to build matching world signs as in [Outpost](../samples/Outpost/Instruments.cs).
- With a custom scene atlas, reserve an opaque white texel in its top left corner, or pass its normalized UV to `new Hud(whiteUv: ...)`. The default scene texture is already white.

## Draw lines and shapes

`Hud` also draws lines, routes, arcs, rings and filled polygons. Points and widths use the same logical units as everything else, and edges stay one pixel soft at any scale.

```csharp
private static readonly Vector4 Route = new(.3f, .8f, 1, .6f);

private void DrawCompass(Vector2 center, float heading, ReadOnlySpan<Vector2> route)
{
    _hud.Ring(center, 24, 1.5f, Vector4.One);
    // Zero points right and positive angles turn clockwise, so this arc is centered on the top.
    _hud.Arc(center, 28, -MathF.PI / 2 - .4f, .8f, 3, Accent, LineCap.Round);
    var way = new Vector2(MathF.Sin(heading), -MathF.Cos(heading));
    var side = new Vector2(-way.Y, way.X);
    _hud.Polygon([center + way * 18, center + side * 4, center - side * 4], Accent);
    _hud.Line(center, center - way * 14, 1, Vector4.One);
    _hud.Polyline(route, 3, Route, cap: LineCap.Round);
}
```

- A `Polyline` has round joins and keeps one opacity through them. Pass `closed: true` to connect the last point to the first. A translucent line blends twice where it crosses itself, or where a sharp turn follows a segment shorter than the line is wide.
- Lines and arcs end flat at their last point, or with half a disc past it with `LineCap.Round`. A round line without length is a dot.
- The radius of a `Ring` or `Arc` runs through the middle of its width. An arc as wide as twice its radius is a filled sector. For a filled circle, use a `Panel` with a corner radius of half its size.
- A `Polygon` may be concave and its points may run in either direction, but its edges must not cross. Concave outlines are cut into triangles on every call, so keep them to a few hundred points.
- Shapes follow `PushClip`, the draw order and the alpha of their color. They share a draw with neighboring panels, text and images. In a custom `UiElement`, draw them from `DrawSelf` and multiply the alpha by the opacity it receives.
- The HUD has no rotation of its own. Turn the points, or the start angle of an arc.

## Navigate a menu

Apply input edges during simulation. This example accepts simple game inputs. In a command game, map the first movement beyond a stick threshold to Previous or Next and a pressed interact button to Confirm. Reset the menu and any input latch in `OnReset` for deterministic seeking.

```csharp
private readonly Menu _menu = new(new("Resume"), new("Load", false), new("Exit"));

private int? Navigate(GameInput input) => input switch
{
    GameInput.North => _menu.Handle(MenuAction.Previous),
    GameInput.South => _menu.Handle(MenuAction.Next),
    GameInput.Use => _menu.Handle(MenuAction.Confirm),
    _ => null
};
```

`Focus` is a zero-based row index. Navigation wraps and skips disabled rows. Call `_menu.SetEnabled(1, true)` to allow loading. Only confirmation returns the selected index. With no enabled rows, focus is -1 and confirmation returns null. Put focus in the game's inspectable state if agents need to assert navigation.

Draw the menu after `Begin` and before `AppendTo`. The rows split the bounds evenly. Labels shrink uniformly when necessary.

```csharp
var bounds = new HudRect((_hud.Width - 140) / 2, (_hud.Height - 72) / 2, 140, 72);
_menu.Draw(_hud, bounds, Panel, Accent, Vector4.One, scale: 2);
```

For a custom pointer adapter, convert a normalized top-left position with `_hud.Point(position)`. Pass that point and the same bounds to `_menu.TryFocusAt(bounds, point)`. Misses and disabled rows return false and preserve focus. Record successful pointer actions as logical row selections so replays work at other resolutions.

## Build an interface screen

For a mostly static inventory, set `screen.CacheMeasurements = true`. Built-in widgets invalidate their own size and the affected ancestors when content changes. Call `InvalidateMeasure()` in custom widgets after changing anything that affects the result of `MeasureContent`. Constraints and theme changes are checked on the next layout. Arrangement, scrolling and input still run on every update. See the [400-cell comparison](engine-systems.md#measurements).

For settings pages, inventories and dialogs, build a tree of widgets and let a [UiScreen](../src/Mantis.Rendering/Ui/UiScreen.cs) lay it out, route input and draw it. Text uses [fonts](fonts.md). Everything except `Draw` runs without a GPU, so a headless test can press keys and assert widget state.

```csharp
private readonly Hud _hud = new(320, 180);
private readonly UiScreen _settings;
private readonly UiInput _input = new();

public SettingsView(Typeface face)
{
    var theme = new UiTheme(new TextStyle(face, 9)) { Heading = new TextStyle(face, 12) { Weight = 700 } };
    var music = new Toggle("Music", true);
    var volume = new Slider(0, 10, 7, 1) { Grow = 1 };
    var language = new Dropdown(["Deutsch", "English", "Русский", "中文"]) { Tooltip = "Restart to apply" };
    var save = new Button("Save");
    var panel = new Column(
        new Label("Settings") { Heading = true },
        music,
        new Row(new Label("Volume"), volume),
        language,
        new TextField { Placeholder = "Village name" },
        new Row(new Box { Grow = 1 }, save))
    {
        Anchor = UiAnchor.Center, Width = 200, Padding = 10, Background = theme.Dialog
    };
    _settings = new UiScreen(theme, new Box(panel));
    save.Clicked += _ => _settings.Open(new Dialog(new Label("Saved.")));
    _settings.Tweens.Fade(panel, 1, .25f);
    panel.Opacity = 0;
}

public void Draw(Scene scene, float aspect, float seconds)
{
    _hud.Begin(aspect);
    _input.DeltaTime = seconds;
    _settings.Update(_input, _hud.Width, _hud.Height);
    _input.Clear();
    _settings.Draw(_hud);
    _hud.AppendTo(scene);
}
```

Fill `_input` from the host before `Update`: `Pointer` in HUD units (convert with `_hud.Point`), `Button(down, at)` for each press and release of the primary button, `Wheel` in lines, `Press(UiKey...)` for keys or controller buttons, and `Type(rune)` for committed text, such as the scalars a [TextInputQueue](playability.md) collects. `Type` turns backspace, newline and escape into keys. Buttons, keys and text apply in the order they arrived, so a click that starts and ends between two updates still counts. A game that only samples the button can set `PointerDown` instead, but loses such clicks. Interfaces are presentation state, so keep their input out of replays and send the resulting choices to the simulation as commands.

**Widgets.** `Label` wraps to its width and takes colored spans. `Button` has hover, pressed, focused and disabled looks from the theme, an optional icon and a `Clicked` event. Its `Style` sets a font, size or weight of its own. `Toggle`, `Slider` and `Dropdown` raise `Changed`. `TextField` edits one line or several, with a caret, `MaxLength`, placeholder text and `Submitted`. `ImageView` draws a `UiTexture`, such as `UiTexture.FromAtlas(assets.Atlas)` with a source rectangle, or [a camera's picture](camera-views.md#show-a-camera-in-the-hud) with `UiTexture.FromView(view)`. `ScrollArea` clips its content, scrolls with the wheel or by dragging its bar, and reveals the focused child. `Dialog` is modal: everything behind it dims and ignores input, and focus stays inside it until it closes. Any element can have a `Tooltip`, which appears after `UiTheme.TooltipDelay` of hover or focus.

**Layout.** `Row` and `Column` stack children with spacing, and `Grow` shares the leftover space. `Flow` wraps children like words. `Grid` places them in equal columns. A `Box` holds children on top of each other. Every element has a margin, padding, minimum size, optional fixed width and height, and horizontal and vertical alignment. An `Anchor` places it relative to its parent's box instead: `UiAnchor.Center` keeps a dialog centered at its natural size, `TopRight` pins a counter to a corner and `Bottom` stretches a bar along the bottom edge. Containers size to their content. The root fills the HUD, so anchored elements follow the window when it resizes.

**Focus and devices.** Arrows or a d-pad (`UiKey.Up` and friends) move focus to the nearest widget in that direction, wrapping at the edges unless `WrapFocus` is false. `Next` and `Previous` cycle in tree order like Tab. `Accept` activates and `Back` closes the top dialog or popup, or raises `BackPressed`. Disabled and hidden widgets are skipped. The screen tracks the last device used: moving the pointer shows hover states, and a direction key shows the focus ring. Focusing a widget from code uses `Focus(element)`.

**Themes and tweens.** A `UiTheme` holds the text styles, spacing, control padding and the `PanelStyle` (fill, border, border width and corner radius) of each widget state. `HoverText`, `FocusText` and `PressedText` of a `WidgetLook` give the text another color under the pointer, under the keys or while pressed. Share one theme between screens, or derive variants with `with`. `Tweens.Fade` and `Tweens.Slide` animate opacity and offset with easing, and `Tweens.Run` drives any property.

The [interface tests](../tests/Mantis.Tests/UiTests.cs) show layout, focus, dialog, dropdown, text field and tween behavior. [fonts-smoke.cs](../tests/fonts-smoke.cs) draws a settings screen with an open dropdown and the focus ring on Vulkan and WebGPU and compares the two captures.

## Change part of an interface image

A `UiTexture` can change between draws, for example a map that reveals as the player explores. `Update` replaces a rectangle, and hosts upload about that area.

```csharp
_map.Update(new ImageRegion(x, y, 32, 32), tile);
```

Call `MarkChanged(region)` instead after writing to `Pixels` yourself, or `MarkChanged()` for the whole image. New glyphs upload the same way, without the rest of their page. For images on surfaces, see [surface maps](surface-maps.md#change-part-of-an-image).

## Rendering contract

A nonempty HUD appends `RenderPass.Overlay` batches with an identity camera and zero normals. Fills, meters and PixelFont text use the basic shader. Panels, font glyphs, images, lines and shapes use the interface program, which finds their coverage per pixel and clips each to its clip rectangle. Consecutive draws share a batch, and a new batch starts only where the texture changes, so a frame usually needs one to three draws. The hosts preserve the world color, clear depth and draw the batches in order. Camera motion, lighting and shadows leave the HUD unchanged. Draw later controls over earlier ones. Unchanged HUDs reuse immutable instance buffers, and glyph pages upload only their new glyphs. Append overlays directly to the scene after any static world culling.
