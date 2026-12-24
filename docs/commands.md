# Continuous input and long recordings

Use [Outpost](../samples/Outpost) as a complete example. The rules receive one command every 1/60 second on the CPU, on the desktop and in WebAssembly. An agent can send a short JSON timeline, record a route and inspect the exact tick of a failed interaction. Tile games can keep using `Game` and its six actions.

## Define a command game

Derive `MantisProject.ProjectGame` from `CommandGame`. Keep `Title`, `OnReset`, `IsComplete`, `State` and `Draw` as in the [project guide](projects.md). Supply a command replay and implement `OnCommand` in place of `Replay` and `OnTick`. For an example that moves forward, turns right and jumps on the second tick, use these members.

```csharp
public override Replay<PlayerCommand> CommandReplay { get; } = new([
    new(1, new(MoveY: 1, LookX: .03, Held: PlayerButtons.Sprint, Pressed: PlayerButtons.Sprint)),
    new(2, new(MoveY: 1, Held: PlayerButtons.Sprint | PlayerButtons.Jump, Pressed: PlayerButtons.Jump)),
    new(3, new(Released: PlayerButtons.Jump | PlayerButtons.Sprint))
]);

private double _yaw, _distance;
protected override void OnCommand(PlayerCommand input)
{
    _yaw = input.AbsoluteLook ? input.LookX : _yaw + input.LookX;
    double speed = (input.Held & PlayerButtons.Sprint) != 0 ? 6 : 3;
    _distance += input.MoveY * speed / TicksPerSecond;
    if ((input.Pressed & PlayerButtons.Jump) != 0) Emit(new("jumped", "player"));
}
```

Reset both fields in `OnReset`. Include them in the `player` object of your `State` for inspection. The example emits the jump event. Outpost also [applies gravity and checks contacts](../samples/Outpost/Game.cs).

| Input | Contract |
| --- | --- |
| `moveX`, `moveY`, `lean` | Each axis is in [−1, 1]. Right, forward and leaning right are positive. The game decides how to normalize diagonals. |
| `lookX`, `lookY` | Yaw right and pitch up in radians. Deltas apply once. Set `absoluteLook` to true for absolute angles. |
| `held` | Buttons down during this tick. Repeat these on every tick they are held. |
| `pressed`, `released` | Edges since the previous tick. A quick tap may set both even when `held` is empty. |

Omitted fields and unscheduled ticks are neutral. Use finite numbers, a Boolean for `absoluteLook`, and lists of unique lower-case button names. The names are `jump`, `sprint`, `crouch`, `prone`, `aim`, `fire`, `interact`, `reload`, `vault`, `use`, `pause` and `inventory`. Input bindings are in [the desktop template](../templates/hosts/desktop/Program.cs) and [the browser adapter](../src/Mantis.Web/wwwroot/commands.js).

A command can also contain `"text":"Å"`. A [line editor](playability.md) accepts one Unicode scalar per tick, including the dedicated Backspace, submit and cancel commands. A committed string spans multiple ticks. Ordinary inputs omit this field. A replay stores submitted characters in plain text, so keep credentials and private messages out of game input. The version 1 network packet rejects commands containing text.

`GameSession.Step()` follows the replay. `StepCommand(input)` overrides exactly one tick. During live play, pass a command on every tick including an empty command for idle time. `Seek(tick)` returns to the authored timeline. [Checkpoints](checkpoints.md) can reduce simulation work for repeated seeks.

## Reproduce an interaction

Save this as `chip.json` at the engine root. Tick 1 aims at a nearby drift while attempting to open a distant door.

```json
[
  {"tick":1,"input":{"lookX":-0.675,"lookY":-0.18,"absoluteLook":true,"pressed":["fire","interact"]}}
]
```

Use the [CLI setup](../README.md#use-the-cli). Choose fresh output paths.

```sh
mantis run --project samples/Outpost --replay chip.json --verify --until 1300 --segments ice-run --expect ice.removed=1
mantis inspect ice-run door --tick 1299
mantis step --from ice-run --tick 0
mantis run --project samples/Outpost --verify --expect-complete --save route.json
mantis inspect route.json player --tick 225
```

The door inspection reports the rejection at tick 1. The final inspection shows the airborne player holding sprint and pressing jump. Project replay files are JSON arrays of strictly increasing positive ticks and one input per entry, up to 64 MiB. A replay file contains inputs only. A trace includes the full state and ordered events for each tick, including the initial tick zero.

## Choose a recording format

| Output | Last tick | Consumers |
| --- | ---: | --- |
| Summary without recording | 216,000 | CLI checks |
| `--save FILE` or `--trace` | 36,000 | CLI, MCP, native player, browser reviews |
| `--segments DIR` | 216,000 | CLI, MCP, native player and capture sequences |

A simple game writes `mantis.game/1` with string inputs. A command game writes `mantis.game/2` with command objects. A [game for several players](split-screen.md#record-and-replay) writes `mantis.game/3` with a command for each. All use the same checks for replay identity, final state and ordered events. The native player verifies all frames against the game before playing an external recording. It keeps the input schedule in memory. Browser comparisons need the single-file format.

An archive contains a `mantis.segments/1` manifest and numbered JSON arrays of up to 600 frames. The writer stages a new directory and publishes it on completion. Each file has a 16 MiB limit. Keep `State` compact. The reader caches one decoded segment and verifies its SHA-256 digest on load. Checksums detect accidental corruption. They do not authenticate the manifest. Inspection may skip quiet segments using the optional object activity index. It cannot certify unread data. Comparing the entire archive with a matching recording reads every segment.

In [MCP](agents.md), call `run` with `{"segmented":true,"verify":true}`. Use the returned `runId` in `inspect`, `step`, `compare`, `capture` or `sequence`. Omit `segmented` for `review`. Recordings are local to the chosen project.
