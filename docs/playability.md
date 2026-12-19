# Paused menus, text and resizing

The [Harbor watch fixture](../tests/playability-fixture.cs) is a small command game used to verify live play. Its menu has Resume, a disabled Load row, Name and Restart. It shares one set of rules across the CPU runner, the desktop and WebAssembly.

## Keep menus responsive during pause

Leave the simulation clock running. When `PlayerButtons.Pause` appears in `Pressed`, toggle a game-owned pause flag. Route subsequent ticks to the menu instead of advancing the world. Use [Menu](ui.md#navigate-a-menu) to skip disabled items, wrap and confirm. Latch movement until the stick or key returns to neutral. Confirm on an edge so catch-up ticks cannot restart a level twice.

For the default [bindings](bindings.md), the fixture uses Pause, arrows and Space on the keyboard, or Start, the left stick and the south button on a controller. The menu's Restart action resets the world clock. The host's Backspace shortcut restarts the whole live session. Browser playback pause stops the simulation clock entirely.

## Edit one line

Override `CommandGame.WantsTextInput` to return true while an in-game field is active. Render the draft and edit it in `OnCommand`. Include the draft, editing flag, menu focus and any navigation latch in checkpoints if your game uses them. An example with `System.Text` and a draft stored as `List<Rune>` follows.

```csharp
private bool _editing;
private string _name = "";
private readonly List<Rune> _draft = [];
public override bool WantsTextInput => _editing;

private void Edit(PlayerCommand input)
{
    switch (input.Text.Value)
    {
        case 0: return;
        case '\b':
            if (_draft.Count > 0) _draft.RemoveAt(_draft.Count - 1);
            return;
        case '\n':
            _name = string.Concat(_draft);
            break;
        case 27: break; // Escape cancels
        default:
            if (_draft.Count < 24) _draft.Add(input.Text);
            return;
    }
    _draft.Clear();
    _editing = false;
}
```

Call `Edit(input)` and return when editing. Reset these fields in `OnReset`. The hosts suspend gameplay shortcuts and relative mouse control during editing. The desktop host uses committed text events from the platform layer and the browser uses a focused native input. The [queue](../src/Mantis.Game/TextInputQueue.cs) buffers up to 255 Unicode scalars and reserves one position for submission. Escape discards pending input. Backspace removes one scalar in the example. Combining characters can span several scalars. [PixelFont](ui.md#draw-a-hud) supports a limited display alphabet even though input accepts Unicode.

The optional `text` field in a command carries one scalar per tick. For example, a recorded name can use these inputs when an editor is already open.

```json
[
  { "tick": 1, "input": { "text": "A" } },
  { "tick": 2, "input": { "text": "Å" } },
  { "tick": 3, "input": { "text": "\n" } }
]
```

A command without text retains its original JSON shape. Neither a legacy six-action game nor a command game with text entry inactive receives typed characters from the host. A recording can contain entered text, so keep secrets out of game fields. The fixed-size [network packet](network.md) rejects text commands.

## Fit the display

Desktop windows are resizable and render at the display's pixel density. The host updates its render targets and projection using the drawable pixel dimensions after each batch of window events. A game drawing directly through `NativeHost` should use its current `Width` and `Height` after polling. Offscreen captures retain the requested dimensions. Browser players redraw after a resize or a change of device pixel ratio. Use the supplied aspect ratio with `Hud.Begin` to keep square UI elements square.

## Reproduce the check

After a Release build, run `python3 tests/playability-smoke.py` in the [Linux graphics test environment](maintainers.md#select-tests-by-change). Include `xrdb` from `x11-xserver-utils`, Xvfb, a Vulkan driver, Playwright, Pillow and Chromium. Set `CHROMIUM_PATH` for a system Chromium installation.

The test verifies a CPU text recording in both players, then drives each host with keyboard and virtual controller events. It checks single-use menu input, typed shortcut letters, Unicode correction, restart and disconnect while firing. Native checks use X11 at 96 and 144 DPI and switch between landscape, square and portrait targets. Chromium uses a 2× device pixel ratio and measures a rendered square after two viewport changes. These are software and virtual device checks. Physical displays, controllers and mobile keyboards still need qualification.

## Check an embedded player

Use the [visual setup and export commands](testing.md#visual-checks-without-hardware-acceleration) to create a fresh Outpost build. The command test hosts the game under a subpath with a pinned trace. Its second player runs inside a 640 × 400 frame that lacks permission to lock the pointer or read a gamepad.

```sh
python3 -B tests/command-web-smoke.py artifacts/outpost-site
python3 -B tests/project-web-smoke.py
```

The first test checks a real Chromium denial. It starts at tick 68, takes control, drags to look, releases fire outside the frame and switches back to replay. When the browser denies the gamepad API, keyboard and mouse input should remain available. For mouse control, look for **Drag to look** after clicking the canvas. The second test creates a new game, controls the response to a [Web Audio request](audio.md) and checks silent autoplay, retry and offline play.

## Check a physical device

Use the same revision and seed for each pair of desktop and browser observations. Save a separate row per host, device and screen configuration. Attach the replay, build checksum and any relevant [frame record](hardware-references.md). Include the OS build, browser version, controller model and connection, audio output and channel count, display resolution, drawable pixels, scaling factor, input method and embed restrictions. Omit personal identifiers such as device serial numbers.

| Exercise | Expected observation | Observed result and evidence |
| --- | --- | --- |
| Open Outpost at tick 68 and take control | Matches the recorded view before takeover. The first live input advances at tick 69. | Pending |
| Move and aim, hold fire, disconnect the controller, then reconnect at neutral | No uncommanded movement, firing or repeated release. Keyboard input still works. | Pending |
| Deny pointer lock in an embed, then drag and release outside the player | Drag changes view. Re-entering with the button released neither fires nor turns. | Pending |
| Start Duck Patrol with sound blocked and complete a rescue | Gameplay continues without sound. An activation rejection offers a retry. | Pending |
| Allow sound, retry, start another rescue, then toggle mute | Only new effects sound. Mute silences both channels. Check both speakers and headphones when available. | Pending |
| Resize, change display scale and return from background | Canvas fills the available area, the HUD remains legible and held inputs clear. | Pending |

Record an unsupported or untested configuration explicitly. An automated permission test covers fallback behavior. Only a person listening to the output and using the hardware can confirm the physical checks in [PLAY-10](roadmap/02-gameplay.md).
