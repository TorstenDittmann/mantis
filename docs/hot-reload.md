# Hot reload assets in a running game

[Prepare assets](preparation.md) · [Surface shaders](surface-shaders.md) · [Checkpoints](checkpoints.md) · [Projects](projects.md)

Edit a texture, model, material or surface shader while the game runs. The desktop player loads the new version at the current tick. The selection, camera and every other piece of game state carry over. If a file is broken, the player keeps the last good version on screen and reports the error with its source line.

## Start a watched session

```sh
mantis play --project MyGame --watch
mantis play --project MyGame --watch --from run.json --reload-captures artifacts/reloads
```

`--watch` builds and starts the desktop player as `play` does. It then checks `Art/` and `Assets/` four times a second. After a change, it waits for one quiet check so a file saved in several writes is read once. With `Art/prepare.json`, it runs `prepare` for the target of the last preparation. Without a recipe, a hand-written `Assets/manifest.json` and its files are reloaded as they are. Only changed outputs reach the player.

The command holds the project lock while it runs. Let it prepare, and don't start a separate `mantis prepare` for the same project. Close the window or press Escape to stop. C# changes still need a new `play`, or [`mantis live`](live.md) in a browser. The next build embeds the prepared assets as usual.

## What a reload keeps

On each change the player:

1. Loads the prepared files from a copy that later edits cannot change. A file that fails to load, such as a missing mesh, rejects the reload.
2. Replaces what `Assets.Load` returns for the game's assembly. It creates a new `ProjectGame` that reads the new assets.
3. Brings the new game to the running tick. A game that implements [`ICheckpointableGame`](checkpoints.md) receives the running game's checkpoint. Otherwise the new game replays the seed and every input since the last reset, live inputs included. Only non-idle ticks are stored.
4. Compares the new snapshot with the running one: tick, last input, `State`, completion and the current tick's ordered events. Any difference rejects the reload.
5. Draws one frame of the new game, first on the CPU and then on the GPU. If either throws, the player restores the previous assets and game.

The host's view, yaw and replay position are unchanged. A camera computed from game state, such as one that follows the selected object, therefore stays in place. Keep presentation caches in instance fields, as the [samples](../samples/Verdigris/Game.cs) do. A `static` field that holds an asset keeps the old data until restart. Profile games close their save profile and open it again for the new instance.

## Read the results

With `--watch`, stdout carries one JSON line for each outcome, followed by the usual `play` receipt when the window closes.

```json
{"event":"reloaded","revision":3,"tick":437,"method":"replay","elapsedMs":0.11,"state":{"selection":{"index":1}},"capture":"artifacts/reloads/0003.png"}
{"event":"rejected","revision":4,"tick":513,"error":"Art/glow.glsl failed to compile for Vulkan. Art/glow.glsl:4: '' :  syntax error, unexpected IDENTIFIER, expecting COMMA or SEMICOLON ...","capture":"artifacts/reloads/0004.png"}
```

| Field | Meaning |
| --- | --- |
| `event` | `reloaded`, or `rejected` when the running version stayed on screen |
| `revision` | Counts preparations in this session, failures included |
| `tick` | The tick of the first frame after the outcome |
| `method` | `checkpoint` or `replay` |
| `elapsedMs` | Time to bring the new game to the tick, excluding preparation and loading |
| `state` | The new game's `State`, equal to the running game's |
| `error` | The first failure. Shader errors name `Art/FILE:LINE` as glslang reports it. |
| `capture` | With `--reload-captures DIR`, the first frame after the outcome as `DIR/NNNN.png` |

A rejected reload also appends `reload failed, showing the last good version` to the window title and writes the error to stderr. The next successful reload restores the title. A repair publishes again even when its outputs match the last good version.

## Limits

- Desktop play only. The browser player, `capture`, `sequence` and MCP do not watch files.
- A [game-owned host](game-loop.md#prepare-and-watch-with-the-cli) gets the same preparation and signal. It installs the new assets through `LoopHost.AssetsReloaded` and keeps its own simulation running, so nothing is replayed or compared.
- Replay time grows with the session. A game with checkpoints restores at once. Pressing R or P resets the history with the game.
- Preparation runs on the CLI thread. Large texture or scene preparations delay the reload without pausing the game.
- Game code that reads assets while simulating must produce the same state with the new files. Otherwise the reload is rejected at that tick. Asset-driven rules need a restart.

## Verify the workflow

`HotReloadTests` cover replay and checkpoint transfer, live simple and command inputs, rejected versions and snapshot publication. On Linux with Lavapipe, glslang, SPIRV-Cross, `xvfb-run`, and `xdotool`, run:

```sh
dotnet build -c Release
dotnet run tests/hot-reload-smoke.cs -- --out artifacts/hot-reload
```

The [script](../tests/hot-reload-smoke.cs) plays an [original fixture](../tests/hot-reload-fixture.cs) from a recording. It edits a texture, a model, a material color and a surface shader, then saves a syntax error and repairs it. Each reload must keep the recorded selection after tick 130 and change the frame. The error must name `Art/glow.glsl:4`, leave the frame unchanged and update the window title. The repaired frame must match a fresh `capture` of the rebuilt project at the same tick pixel for pixel, and the state must match a headless run to that tick.
