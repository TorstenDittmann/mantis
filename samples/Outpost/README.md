# Outpost

[Play in a browser](https://insightful-moon-891a.yeet.page/index.html) · [Watch the route](https://insightful-moon-891a.yeet.page/index.html?replay=1) · [Inspect the jump](https://insightful-moon-891a.yeet.page/index.html?tick=225)

[![Outpost at tick 137](../../docs/outpost.jpg)](https://insightful-moon-891a.yeet.page/index.html?tick=137)

Recover a medical case from a mountain station. Approach the shutter, face it and press **F** when the prompt appears. Walk through the gold case to collect it. Jump over the striped rail, then land in the blue helipad ring.

| Controls | Action |
| --- | --- |
| WASD or arrows | Move relative to the camera |
| Mouse | Look |
| Shift | Sprint |
| C or Ctrl | Crouch |
| Q / E | Lean left / right |
| F | Open the gate |
| Space | Jump |
| Right mouse | Zoom in |
| Left mouse | Cut ice up to five metres away |

From the repository root, run the built-in route on a CPU and save the trace. Use the last command to play in a native window.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Outpost --verify --expect-complete --save outpost.json
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Outpost
```

## Inspect the route

The replay advances at 60 ticks per second. The player starts at (0, 0, 9), looking along negative Z. The `player` state includes position in metres, yaw and pitch in radians, speed, eye height, lean, crouch, sprint and grounded status.

| Tick | Expected observation |
| --- | --- |
| 60 | `door.inReach` is true. Take control and press F to open the gate early. |
| 69 | `door.open` is true, the shutter starts to lift and jolts the two hanging lanterns. |
| 137 | The player turns and strafes toward the case. |
| 189 | `supplies.collected` is true. |
| 225 | `player.grounded` is false as the player jumps. |
| 270 | `extraction.complete` is true. |

## Try an alternate command

Save this array as `chip.json`. The player aims down to the left and removes a voxel from the first drift, triggering a `chipped` event.

```json
[
  {"tick":1,"input":{"lookX":-0.675,"lookY":-0.18,"absoluteLook":true,"pressed":["fire"]}}
]
```

Run a one-tick regression test against the ice count.

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Outpost --replay chip.json --until 1 --verify --expect ice.removed=1
```

[Game.cs](Game.cs) defines the movement, collision checks, objectives, spatial audio and route. [Drifts.cs](Drifts.cs) uses one editable grid for collision, raycasts and visible geometry. [Station.cs](Station.cs) batches static scenery on first draw. Headless runs skip the rendering work.

[Lanterns.cs](Lanterns.cs) hangs two lanterns from the lintel on [ropes](../../docs/joints.md) in a rigid body world that steps with the game, so a replay swings them the same way. The hangar is a room in an [audio environment](../../docs/audio.md#rooms-portals-and-reverb) and the shutter is its portal. The pad fan is muffled until the shutter lifts.

## Station art

The [Sculta sources](Art) and their compiled GLBs are original Mantis artwork under the [MIT license](../../LICENSE). Normal builds load the [checked-in meshes](Assets/manifest.json). Use the [Sculta guide](../../docs/sculta.md) to regenerate a model after an edit.

[SceneDetails.cs](SceneDetails.cs) rotates the [gate fans](Art/fan.sculta) and [turbine blades](Art/rotor.sculta) around their local origins. The [cutter](Art/cutter.sculta) has a camera-relative pose and a dial that recharges over five ticks after firing. Inspect the gate at tick 0, the [rescue case](Art/medkit.sculta) at tick 137 and the [helipad](Art/helipad.sculta) at tick 234. The mission and collision checks still use the coordinates in Game.cs.
