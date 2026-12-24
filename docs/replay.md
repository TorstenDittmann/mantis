# Replay a timing bug in The Locked Gate

[Engine overview](../README.md) · [Project guide](projects.md) · [MCP commands](agents.md)

A gate opens 15 ticks after the player uses a key. Double the delay and the player reaches a locked gate on the same input. Use the recording to find when the game first scheduled the wrong opening, then watch the effect on screen.

The puzzle is an ordinary project in [samples/LockedGate](../samples/LockedGate). Run these commands from the repository root with a .NET 11 SDK.

## Play the puzzle

![The Locked Gate, rendered with Mesa Lavapipe](locked-gate.png)

Build the CLI once and define a shell function for it. On any platform you can also invoke the DLL directly with `dotnet`.

```sh
dotnet build src/Mantis.Cli -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis play --project samples/LockedGate
```

Linux and Windows use Vulkan. macOS uses Metal. See [graphics setup and software rendering](../src/Mantis.Native/README.md). The headless run works without a display, graphics driver or audio device.

```sh
mantis run --project samples/LockedGate --verify --expect-complete
```

Collect the gold key, use it next to the gate and walk through the mint portal.

| Action | Controls |
| --- | --- |
| Move one tile | WASD or arrow keys |
| Use gate | Space |
| Switch 2D and 3D | V |
| Orbit in 3D | Q and E |
| Restart | R |
| Follow the bundled replay | P on desktop, Watch replay in the browser |
| Quit native game | Esc |

The web build adds touch controls, camera dragging, pause, seeking and **Take control**. The simulation advances at 60 ticks per game second. Camera changes never reset the world.

## Use the CLI

`mantis --help` lists the commands. Each one that needs a game builds it from source, so an edit takes effect at the next call. Inside the folder of a game you can leave out `--project`.

### Find the first difference

Record the puzzle and take a picture of tick 165.

```sh
mantis run --project samples/LockedGate --save before.json --verify --expect-complete
mantis capture --project samples/LockedGate --from before.json --tick 165 --out artifacts/before.png
```

Now set `OpeningTicks` in [Game.cs](../samples/LockedGate/Game.cs) to 30 and record it again.

```sh
mantis run --project samples/LockedGate --save after.json
mantis inspect after.json gate --tick 165
mantis compare before.json after.json
```

The comparison intentionally exits with code 1. Doubling the 15-tick delay changes the opening schedule at tick 150. The player first feels the difference at 165.

```json
{"equal":false,"difference":{"tick":150,"objectId":"gate","field":"opensAt","expected":165,"actual":180}}
```

The first run reaches the exit at tick 225. The second is one step short. Add `new(255, GameInput.East)` to the end of `Replay` in the same file to let the slower run finish.

### Review a change

```sh
mantis review before.json after.json --tick 165 --out artifacts/review
```

Open `artifacts/review/index.html` locally to compare every field of the state, inspect events, or jump to the first differing tick. This needs no graphics. Each review has a stable index and an immutable pinned page. Use a new filename for each saved trace or capture.

For a review with native images and a playable build of the slower gate, run the following commands. A capture draws the game as it is now, which is why the picture for `before.json` came before the edit. Software Vulkan works for both captures on CPU-only Linux.

```sh
mantis capture --project samples/LockedGate --from after.json --tick 165 --out artifacts/after.png
mantis export web --project samples/LockedGate --out artifacts/game
mantis review before.json after.json --tick 165 --out artifacts/review \
  --before-png artifacts/before.png --after-png artifacts/after.png --web artifacts/game
python3 -m http.server 8080 --bind 127.0.0.1 --directory artifacts/review
```

Open [the review at tick 165](http://127.0.0.1:8080/index.html?tick=165&view=3d). **Play after** starts the delayed replay at that tick. Take control and finish it. The preview verifies every recorded state and ordered event against the current game before allowing play. A mismatch identifies the first bad tick. Older pinned pages retain their own exported builds.

![A pinned comparison showing the crossing and blocked move at tick 165](review.png)

Project reviews can also include [pick maps](picking.md#compare-before-and-after-in-a-review). Click either view to compare the object, source asset, material and visibility at the same pixel in both runs.

### Export just the game

```sh
mantis export web --project samples/LockedGate --out artifacts/standalone
python3 -m http.server 8080 --bind 127.0.0.1 --directory artifacts/standalone
```

Serve the entire new directory over HTTP with `.wasm` served as `application/wasm`. The site can live under a subpath. It needs WebAssembly and WebGPU, so serve it over HTTPS or from localhost, and contains no MCP server. Open `/?tick=164&view=2d` to start at the instant before the crossing. Omit the query for live play.

## Test features headlessly

- [Starfall](../samples/Starfall) exercises victory, defeat, docking, resume and a saved profile upgrade. Run `dotnet run tests/game-loop-smoke.cs` with the Release CLI.
- [Relay](../samples/Relay) runs a headless authority and two clients on loopback. Run `dotnet run tests/relay-smoke.cs` to restart a client, reject a stale command and compare replay hashes.
- [Character traversal](physics.md) covers moving platforms, steps, ramps and continuous box contacts. [Voxel persistence](voxels.md#keep-edits-across-eviction) preserves edits outside a bounded streaming window.
- [Compatibility](compatibility.md), [SDK upgrades](upgrades.md) and [headless edit timings](iteration.md) cover existing games and changes to the toolchain.
- [SecureRelay](transport.md) checks optional mutual TLS authentication, protocol compatibility and session limits on loopback.
- [Indoor visibility](visibility.md) checks which models remain visible after editing a wall. Run [the world benchmark](world-budgets.md) with software Vulkan to measure the cost of streaming and repairing walls.

## Find costly geometry on a CPU

Run `mantis audit --project samples/Threshold --tick 60 --width 1280 --height 720` or call the project MCP tool `audit`. Read `audit.issues` for broken geometry and textures, then `audit.candidates` for batches with many subpixel triangles. The [audit guide](geometry-audit.md) shows how to verify a change against the original replay, image and memory use. For separate browser and desktop models, use [asset variants](preparation.md#select-assets-for-an-export).

## Profile a rendered game

Use `mantis benchmark --project samples/Outpost --quality review --tick 66 --frames 3` or the MCP `profile` tool. On a browser export, open [the same frame with profiling](https://brilliant-wind-f8de.yeet.page/outpost-973caa09d85c/index.html?tick=69&quality=review&profile=1) and inspect `window.mantisProfile`. The [profiling guide](render-profiling.md) explains the CPU and GPU timing fields and which measurements each device supports.

## Try a larger scene

```sh
mantis play --project samples/Breach
mantis benchmark --project samples/Breach --frames 120
```

Press **Space** to break the wall. Its collision and visible blocks change together. Only the affected chunk needs a new instance buffer. The [breach sample](../samples/Breach/README.md) documents the chunk sizes, frustum culling and scope of collision detection.

![The central wall after the breach](breach.png)

## Engine modules

- [Mantis.Game](../src/Mantis.Game) defines project games, host-independent sessions, assets, audio clips, [multiplayer prediction](network.md) and trace verification. [Mantis.Headless](../src/Mantis.Headless) runs the project on a CPU.
- [Mantis.Core](../src/Mantis.Core) owns tick pacing, replay, reusable event storage, swept collisions and character movement. [The puzzle](../samples/LockedGate/Game.cs) defines movement, collision, timing and inventory.
- [Mantis.Rendering](../src/Mantis.Rendering) defines meshes, cameras, lighting, animation, culled static geometry and the scene atlas. [The room view](../samples/LockedGate/GateView.cs) builds its pixel art and places its Sculta meshes in C#.
- [Mantis.Native](../src/Mantis.Native) submits native draw calls. [Mantis.Web](../src/Mantis.Web) holds the page and the adapter that run the same C# renderer in WebAssembly and draw through the browser's WebGPU. `mantis export web` builds them with a project.
- [Testing and performance](testing.md) covers correctness checks, visual tests and benchmark interpretation.

```sh
dotnet test -c Release
dotnet run -c Release --project benchmarks/Mantis.Benchmarks -- --actors 100
```
