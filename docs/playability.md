# Paused menus, text and resizing

The [Harbor watch fixture](../tests/playability-fixture.cs) is a small command game used to verify live play. Its menu has Resume, a disabled Load row, Name and Restart. It shares one set of rules across the CPU runner, the desktop and WebAssembly.

## Keep menus responsive during pause

Leave the simulation clock running. When `PlayerButtons.Pause` appears in `Pressed`, toggle a game-owned pause flag. Route subsequent ticks to the menu instead of advancing the world. Use [Menu](ui.md#navigate-a-menu) to skip disabled items, wrap and confirm. Latch movement until the stick or key returns to neutral. Confirm on an edge so catch-up ticks cannot restart a level twice.

For the default [bindings](bindings.md), the fixture uses Pause, arrows and Space or Enter on the keyboard, or Start, the left stick and the south button on a controller. The menu's Restart action resets the world clock. The host's Backspace shortcut restarts the whole live session. Browser playback pause stops the simulation clock entirely.

Escape closes a desktop window by default. Override `CommandGame.EscapePauses` to return true and the desktop host sends Escape to the game as `PlayerButtons.Pause`, and the browser does the same when the player releases the pointer. Such a game needs its own way out: offer an entry that makes `IsComplete` true, and the window closes. [Oathbreaker](../samples/Oathbreaker/Story/Menus.cs) does this from its title.

To offer full screen in a settings menu, override `CommandGame.Fullscreen` with the player's choice. The desktop host changes the window when the value changes. In a browser, the page fills the screen, for example with `requestFullscreen` on a click, so leave the entry out when `OperatingSystem.IsBrowser()`.

## Play by pointing

A builder, a board game or a card game needs the pointer itself, not how far it moved. Override `CommandGame.FreePointer` to return true. The hosts then leave the pointer visible and never capture it.

| Input | What the command carries |
| --- | --- |
| Mouse over the view | `AbsoluteLook` is true. `LookX` goes to the right and `LookY` up from the middle of the view, both in halves of its height. |
| Mouse outside the view | `AbsoluteLook` is false. |
| One finger | A pointer that holds `Fire`, from touch to lift. |
| Two fingers | `Aim`, with the pointer between them. After a pinch, lift both fingers to press again. |
| Wheel or pinch | `Lean`, at most one step per tick and positive to come closer. |

The numbers mean the same ray at every window size, so a recorded session picks the same things on every screen. Compute the ray from the camera of the tick, not from the drawn one, and place buttons around the middle of the view in the same units. [Pahad](../samples/Pahad/Camera.cs) does both and records its own replay by [steering a pointer](../samples/Pahad/Route.cs).

`FreePointer` can change while the game runs. A map then frees the pointer and a walk takes it back, and the commands carry relative motion again. A browser only hands over the pointer after a key or a click, so tell the player to click if nothing turns. `EscapePauses` is followed in the same way.

## Hear a word

Override `CommandGame.HearsLetters` to return true and the hosts put typed letters into `PlayerCommand.Text`, one per tick and in lower case, while every control keeps working. Collect them in `OnCommand` for a cheat or a secret. The letters follow the player's keyboard layout, while the bindings follow the keys' positions. P then goes to the game instead of the host. [Pahad](../samples/Pahad/Dream.cs) waits for one word.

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

After a Release build, run `dotnet run tests/playability-smoke.cs` in the [Linux graphics test environment](maintainers.md#select-tests-by-change). Include `xrdb` from `x11-xserver-utils`, Xvfb, a Vulkan driver and Chromium. Set `CHROMIUM_PATH` for a system Chromium installation.

The test verifies a CPU text recording in both players, then drives each host with keyboard and virtual controller events. It checks single-use menu input, typed shortcut letters, Unicode correction, restart and disconnect while firing. Native checks use X11 at 96 and 144 DPI and switch between landscape, square and portrait targets. Chromium uses a 2× device pixel ratio and measures a rendered square after two viewport changes. These are software and virtual device checks. Physical displays, controllers and mobile keyboards still need qualification.

## Check an embedded player

Use the [visual setup and export commands](testing.md#visual-checks-without-hardware-acceleration) to create a fresh Outpost build. The command test hosts the game under a subpath with a pinned trace. Its second player runs inside a 640 × 400 frame that lacks permission to lock the pointer or read a gamepad.

```sh
dotnet run tests/command-web-smoke.cs -- artifacts/outpost-site
dotnet run tests/project-web-smoke.cs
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

Record an unsupported or untested configuration explicitly. An automated permission test covers fallback behavior. Only a person listening to the output and using the hardware can confirm the physical checks in [PLAY-10](maintainers.md#playable-games-and-input).

## Check window and controller features

[window-smoke](../tests/window-smoke.cs) covers windows, monitors, the pointer, the clipboard and virtual rumble under Xvfb, a headless Weston and the Windows and macOS CI desktops. It cannot see a picture on a screen, feel a motor or switch a real monitor's mode. Record these on hardware with the same columns as above, adding the monitor models, their modes and the window system.

| Exercise | Expected observation | Observed result and evidence |
| --- | --- | --- |
| Switch windowed → borderless → exclusive → windowed at runtime, on each monitor | Each switch is immediate. Fullscreen covers the chosen monitor without a title bar, menu bar or Dock. Windowed returns to the earlier size. | Pending |
| Exclusive fullscreen at a lower mode, then Alt-Tab or Command-Tab away and back, then quit | The monitor changes mode, returns to the desktop mode while away, switches again on return and is back at the desktop mode after quitting. | Pending |
| Open on a secondary monitor with `WindowOptions.Monitor` | The window opens centered there, or fullscreen there. On Wayland it may open where the compositor chooses. | Pending |
| Set a 64 × 64 icon | It shows in the title bar and taskbar on Windows, the Dock on macOS and the task switcher on X11 and KDE Wayland. | Pending |
| Each `CursorShape`, hidden, confined and warped | The shape matches its name. A confined pointer stays in the window, a hidden one disappears only over the window, and a warp moves it there (not on Wayland). | Pending |
| Copy text between the game and another application in both directions | Unicode text, including emoji and CJK, survives both ways. | Pending |
| Rumble an Xbox pad, a DualShock 4, a DualSense and a Switch Pro Controller, wired and wireless | Strong and weak motors respond separately and stop after the duration. Note which connections cannot rumble. | Pending |
| Press each button of a DualShock 4, DualSense and Switch Pro Controller on Windows without Steam | Face buttons map by position (South is Cross and B), sticks are centered and triggers read 0 at rest. | Pending |
| Type `é`, `ñ` and a Japanese or Chinese name on macOS with an input method | Dead keys compose, and the IME's candidate window appears near the game; only committed text reaches the game. | Pending |
| Run on GNOME, KDE and Sway with `MANTIS_VIDEO_DRIVER=wayland` | The window renders, resizes, goes fullscreen and locks the pointer in relative mode. Note title bars, which GNOME leaves out. | Pending |
| Cap at 30 fps with vsync on and off on a 60 Hz or faster monitor | Frames arrive about every 33 ms. Without vsync and without a cap, the frame rate exceeds the refresh rate where tearing is allowed. | Pending |
