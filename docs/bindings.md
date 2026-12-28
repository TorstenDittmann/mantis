# Remapping controls

A [command game](commands.md) receives the same logical input on the desktop and in a browser. The player can move a keyboard, mouse or controller assignment without changing game rules or recordings. Simple six-action games and control-free films keep their existing input modes.

## Change controls in a browser

Open **Controls** in the header. Choose **Keyboard & mouse** or **Controller**, then pick a control beside an action. The game pauses while this dialog is open.

- A free control takes over that assignment immediately. The other controls for the action keep working.
- For a control already in use, review the conflicting action. **Swap** exchanges the two assignments. **Cancel** keeps both unchanged.
- In a game for several players, choose whose controls to change at the top. **Reset all** then applies to that player.
- **Reset all** restores the project's keyboard, mouse and controller defaults. **Done** closes the dialog.

The browser saves changes to local storage for this origin. With storage disabled, edits apply to the current page. Touch buttons always perform their labeled actions.

## Change controls on desktop

Use [the CLI](../README.md#use-the-cli) or the exported desktop player. These commands move forward to I, reload to J and exchange the controller buttons for jump and reload. Run the first command once, then launch normally.

```sh
mantis play --project samples/Outpost --bind KeyW=KeyI,KeyR=KeyJ --swap PadSouth=PadWest
mantis play --project samples/Outpost
mantis play --project samples/Outpost --bind reset
```

In a [game for several players](split-screen.md), add `--player 2` to change the second player's controls. Without it the options change the first player's.

For an exported game, invoke `Desktop play` with the same flags and omit `--project`.

Use `--bind OLD=NEW` to move a current assignment to a free position. Use `--swap FIRST=SECOND` to exchange two occupied positions. Each option accepts a comma-separated list. The player applies moves first, then swaps, from left to right. A conflict, unknown code or unsupported device change rejects the entire edit before updating the file. Use `--bind reset` by itself to remove saved preferences.

## Set project defaults

Override these members in a `CommandGame`. The map is immutable, so each operation returns a new map. A conflict raises `ArgumentException` unless you explicitly allow an exchange.

```csharp
public override string BindingId => "studio.ridge";
public override CommandBindings Bindings { get; } = CommandBindings.Default
    .Remap("KeyW", "KeyI")
    .Remap("KeyR", "KeyJ")
    .Remap("PadSouth", "PadWest", swap: true);
```

`BindingId` defaults to `Title`. Give each project a distinct, stable ID to retain preferences across title changes. Both hosts use the key returned by `CommandBindings.StorageKey(BindingId, player)`, where the first player is 0. The desktop host saves the map as a JSON file in `Mantis/Bindings` under the user's local application data directory. Browser and desktop storage are independent. The saved layout takes precedence until reset. Hosts fall back to project defaults for unreadable or invalid maps. Bindings are independent of [save profiles](saves.md).

## Show the right buttons

`CommandGame.OnController` tells whether the last input came from a controller. Both live hosts set it before each tick, so a hint can change from a key to a button while somebody plays. It isn't recorded: use it for what is drawn, never for what happens. [Night Parade](../samples/NightParade/Tale/Ink.cs) draws its keys and buttons this way.

## Physical codes

Codes are case-sensitive. Keyboard positions use the browser's physical key names, regardless of the active text layout. Keyboard and mouse share one control group. A controller assignment can move to another controller button, including a trigger.

| Action | Keyboard and mouse | Standard controller |
| --- | --- | --- |
| Forward / backward | `KeyW`, `ArrowUp` / `KeyS`, `ArrowDown` | Left stick |
| Left / right | `KeyA`, `ArrowLeft` / `KeyD`, `ArrowRight` | Left stick |
| Lean left / right | `KeyQ` / `KeyE` | `PadLeftShoulder` / `PadRightShoulder` |
| Jump | `Space`, and `Enter` in every layout | `PadSouth` |
| Sprint | `ShiftLeft`, `ShiftRight` | `PadLeftStick` |
| Crouch | `KeyC`, `ControlLeft`, `ControlRight` | `PadEast` |
| Prone | `KeyZ` | `PadRightStick` |
| Aim / fire | `Mouse2` / `Mouse0` | `PadLeftTrigger` / `PadRightTrigger` |
| Interact / reload | `KeyF` / `KeyR` | `PadNorth` / `PadWest` |
| Vault / use | `KeyV` / `KeyX` | `PadDPadUp` / `PadDPadDown` |
| Inventory | `Tab` while the canvas has focus | `PadBack` |
| In-game pause command | `Pause` | `PadStart` |

The [supported list](../src/Mantis.Game/CommandBindings.cs) also includes unused letter positions, punctuation keys, `Enter` and `PadDPadLeft` and `PadDPadRight`. M and P stay reserved for sound and playback. Escape, Backspace, browser view and step shortcuts, mouse motion and stick axes stay fixed.

In a single-player command game, a trigger bound to a direction such as `Forward` or `LeanLeft` reports its travel on that axis. The first 5% is a dead zone and the rest scales from zero to one. A key held in the same direction gives full travel. [Redline Rally](../samples/Redline/README.md) uses separate axes to let the driver brake while applying throttle. A trigger bound to a button such as `Fire` still presses at 50% travel.

## Replay checks

A trace records `PlayerCommand` fields such as `moveY` and `pressed: ["jump"]`. Player preferences affect only live input, including takeover. A second physical source holding the same logical action keeps it held when the first source releases. Catch-up ticks receive each edge once.

The [desktop regression](../tests/command-native-smoke.cs) launches new processes with a virtual gamepad. The [browser regression](../tests/command-web-smoke.cs) reloads an exported Outpost game in Chromium. Both verify the original trace after changing the physical controls. See [rendering prerequisites](../tests/native-ci.md).
