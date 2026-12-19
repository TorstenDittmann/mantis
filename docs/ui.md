# HUDs and menus

Use [Hud](../src/Mantis.Rendering/Hud.cs) to draw text, gauges and panels over either a 2D or 3D scene. The desktop and browser hosts render the same geometry. Headless runs can navigate a [Menu](../src/Mantis.Rendering/Menu.cs) without drawing anything.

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

## Rendering contract

Each nonempty HUD appends one `RenderPass.Overlay` batch with an identity camera and zero normals. The hosts preserve the world color, clear depth and draw the overlay with the basic shader. Camera motion, lighting and shadows leave the HUD unchanged. Draw later controls over earlier ones. Unchanged HUDs reuse immutable instance buffers. Append overlays directly to the scene after any static world culling.
