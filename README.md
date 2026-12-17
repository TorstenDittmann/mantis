# Mantis

A C# game engine for developers and coding agents. Run a game on a CPU, inspect a specific tick, and turn the run into a playable browser review. No editor or launcher is required.

[![The Crossing, rendered by Mantis](docs/crossing.jpg)](https://brilliant-fire-b35b.yeet.page/)

[Watch The Crossing](https://brilliant-fire-b35b.yeet.page/) · [Demo source and replay commands](samples/Crossing) · [Engine roadmap](docs/roadmap.md) · [Latest handoff](docs/progress.md)

The 32-second film runs automatically. Follow a courier over a bridge and through a crumbling barricade. The same simulation runs headlessly, with native SDL graphics or in a WebGL 2 browser. Inspect the [vault](https://brilliant-fire-b35b.yeet.page/?tick=450) or the [wall impact](https://brilliant-fire-b35b.yeet.page/?tick=785) at a fixed tick.

## Try the developer beta

[GitHub Releases](https://github.com/TorstenDittmann/mantis/releases) · [Tested build and SHA-256](docs/beta-record.md) · [Build the kit](docs/maintainers.md#developer-beta) · [Install 0.4.0-beta.1](docs/beta-start.md) · [Compatibility and rollback](docs/beta-compatibility.md) · [Report a problem](docs/beta-feedback.md)

Run `mantis doctor --json` before building, then create a project with `mantis new Tidepool`. The generated AGENTS.md walks a coding agent through changing gameplay, comparing recordings and exporting a WebGL review. The [beta checklist](docs/beta.md) records the scope and release evidence.

## Build a model from text

[Watch Astrolabe](https://genius-rain-1b0f.yeet.page/astrolabe-c4071149/index.html) · [Inspect the mechanism](https://genius-rain-1b0f.yeet.page/astrolabe-c4071149/index.html?tick=480&quality=review) · [Model source](samples/Astrolabe/Art/astrolabe.sculta) · [Agent workflow](docs/sculta.md)

Edit a Sculta-Pipe program and call `prepare` through the CLI or MCP. Mantis keeps the names, pivots and materials available in C#. The [sample](samples/Astrolabe) rotates one named assembly across a 960-tick replay. Its browser export needs no modeling software.

## Step through a Blender doorway

[![A blue oak door, stone arch and flowering vines](docs/threshold.jpg)](https://clever-wave-3434.yeet.page/)

[Watch Threshold](https://clever-wave-3434.yeet.page/) · [Fountain garden](https://clever-wave-3434.yeet.page/?tick=480) · [Moving hinge](https://clever-wave-3434.yeet.page/?tick=800) · [Source and Blender generator](samples/Threshold)

The 16-second film uses a [textured glTF scene](docs/gltf.md). The camera passes through the door and returns. The wood, glass and brass keep their original material assignments. The headless tests compare both Blender export formats and the open pose.

## Rotate the studio lights

[![An articulated brass dragonfly with turquoise wings and mirrored eyes](docs/ornithopter.jpg)](https://bright-storm-726c.yeet.page/)

[Watch Ornithopter](https://bright-storm-726c.yeet.page/) · [Starting light](https://bright-storm-726c.yeet.page/?tick=0) · [Half a turn](https://bright-storm-726c.yeet.page/?tick=480) · [Source](samples/Ornithopter)

The crank, wings and camera line up twice during the 16-second loop. Compare those two frames to see [environment lighting](docs/environment-lighting.md) move across the metalwork.

## Follow a swinging lantern

[![A brass lantern above an iron railing casts a moving shadow across the courtyard](docs/lamplighter.jpg)](https://fresh-star-6209.yeet.page/)

[Watch Lamplighter](https://fresh-star-6209.yeet.page/) · [Amber light](https://fresh-star-6209.yeet.page/?tick=240) · [Blue light](https://fresh-star-6209.yeet.page/?tick=480) · [Moonlight](https://fresh-star-6209.yeet.page/?tick=720) · [Source](samples/Lamplighter)

A lantern swings on a chain above a fountain. Look for the shadow of the ironwork moving across the paving as the point light passes. A spotlight lights the blue door. The [local lighting guide](docs/local-lights.md) explains how to inspect each source and its shadow cost.

## Walk through Clerestory

[![A stained-glass rose window above an illuminated manuscript in a vaulted library](docs/clerestory.jpg)](https://stupid-cloud-0bf1.yeet.page/)

[Watch the 16-second loop](https://stupid-cloud-0bf1.yeet.page/) · [Approach the window](https://stupid-cloud-0bf1.yeet.page/?tick=480&quality=review&profile=1) · [Scene source](samples/Clerestory)

The camera lowers exposure by two stops as it approaches the manuscript. The [HDR world pass](docs/hdr.md) preserves the colors of the bright panes. Run `mantis check --project samples/Clerestory` to inspect the requested exposure without a GPU.

## Inspect the materials

[![Brushed copper, veined marble and walnut under one moving light](docs/foundry.jpg)](https://fresh-cat-7217.yeet.page/)

[Watch Foundry](https://fresh-cat-7217.yeet.page/) · [Light from the left](https://fresh-cat-7217.yeet.page/?tick=0) · [Light from the right](https://fresh-cat-7217.yeet.page/?tick=360) · [Sample source](samples/Foundry)

These nine spheres use the same geometry. Each row has a different set of [metallic-roughness maps](docs/materials.md). The columns increase roughness from 0.20 to 0.80. Run `mantis check --project samples/Foundry` to inspect the material settings on a CPU.

## Watch Glasshouse

[![Sunlight through iron arches over the botanical conservatory](docs/glasshouse.jpg)](https://brilliant-wind-c995.yeet.page/)

[Watch Glasshouse](https://brilliant-wind-c995.yeet.page/) · [Inspect a frame](https://brilliant-wind-c995.yeet.page/?tick=480&quality=review&profile=1) · [Source and replay commands](samples/Glasshouse)

The camera follows a tiled path to a rotating brass armillary sphere and back in 16 seconds. The [render graph](docs/render-graph.md) draws shadows, solid geometry and translucent glass, tints the world, then adds the viewfinder. Inspect the same five stages on a CPU with `mantis check --project samples/Glasshouse`. The [frame profiler](docs/render-profiling.md#inspect-one-frame) shows how many draws and triangles each stage submitted.

## Watch Pelagic

[![An animated manta swimming above a coral garden](docs/pelagic.jpg)](https://quick-cat-48e8.yeet.page/)

[Watch the film](https://quick-cat-48e8.yeet.page/) · [Inspect the downstroke](https://quick-cat-48e8.yeet.page/?tick=120) · [Source and replay instructions](samples/Pelagic)

A 14-joint manta glides over a reef in a continuous 24-second shot. The [animation system](docs/animation.md) blends two clips on the CPU. Headless replay, SDL and WebGL follow the same camera path and six wingbeats.

## Play the examples

[![Outpost, the mountain station and medical case](docs/outpost.jpg)](https://knowledgeable-tree-2897.yeet.page/)

[Play Outpost](https://knowledgeable-tree-2897.yeet.page/) · [Watch the route](https://knowledgeable-tree-2897.yeet.page/?replay=1) · [Take over by the shutter](https://knowledgeable-tree-2897.yeet.page/?tick=60)

[Outpost](samples/Outpost) is a first-person rescue mission at a mountain station. Open the shutter, cut through ice, collect medical supplies and jump the barrier to the helipad. [Record commands](docs/commands.md) to reproduce a single interaction or inspect a full hour of simulation.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll run --project samples/Outpost --verify --expect-complete --segments outpost-run
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll inspect outpost-run player --tick 225
```

Use [remappable controls](docs/bindings.md) in a local build. The game uses [editable voxels](docs/voxels.md), [spatial audio](docs/audio.md) and [HUD drawing](docs/ui.md). Projects can also opt into [checkpointed seeking](docs/checkpoints.md) and [versioned saves](docs/saves.md).

![Breakwater, rendered by Mantis on a CPU with SDL_GPU and Mesa Lavapipe](docs/breakwater.png)

[Breakwater](samples/Breakwater) is a stealth raid in a lighthouse harbor. Evade patrols, breach a barricade, steal the intel and reach your extraction boat. [Starfall](samples/Starfall) is an arcade shooter with two waves of drones, power-ups and a boss fight. [Play in the browser](https://cool-dog-128c.yeet.page/?view=2d) or [inspect the victory frame](https://cool-dog-128c.yeet.page/?tick=1290&view=3d). Each game is an independent C# project. Both support 2D and 3D cameras, headless replays, desktop play and static browser export.

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the engine root, try a CPU-only run, a native game or the full web arcade.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll run --project samples/Breakwater --verify --expect-complete
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll play --project samples/Starfall
python3 tools/showcase/build.py --out artifacts/arcade
python3 -m http.server 8080 --bind 127.0.0.1 --directory artifacts/arcade
```

Open [the local arcade](http://127.0.0.1:8080/) to play or watch a replay. Use WASD or the arrow keys, Space for the primary action, V to switch views, R to restart and M to mute the two new games. The arcade also includes The Locked Gate, a short timing puzzle. Serve exported directories over HTTP with WebAssembly and WebGL 2 support.

![Starfall, the second wave](docs/starfall.png)

## Create a game

The [development tool package](docs/projects.md#install-a-packaged-build) includes a project SDK for creating and exporting games outside this repository. If you have the engine checkout, run these commands directly.

```sh
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll new ../Tidepool
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll run --project ../Tidepool --verify --save first.json
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll inspect first.json duck-1 --tick 45
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll audit --project ../Tidepool --from first.json --tick 45 --no-build
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll mcp --project ../Tidepool
```

The last command starts a local stdio server for coding agents. Use it from an MCP client. The [project guide](docs/projects.md) walks through editing the starter, checking a state change at a specific tick and sharing two playable revisions. See [asset preparation](docs/preparation.md), [nested prefabs](docs/prefabs.md), [runtime formats](docs/assets.md) and [skeletal animation](docs/animation.md) for sprites, materials, static meshes and rigged GLB models.

## Learn the replay workflow

![The Locked Gate, rendered with SDL_GPU and Mesa Lavapipe](docs/locked-gate.png)

The Locked Gate is the default game when you run the CLI from the engine root. The headless test works without a display, graphics driver, SDL or audio device.

```sh
dotnet run -c Release --project src/Mantis.Cli -- run --verify --expect-complete
```

For a native window, run the desktop project. NuGet supplies the pinned SDL3 libraries. Linux and Windows use Vulkan. macOS uses Metal. See [graphics setup and software rendering](src/Mantis.Sdl/README.md).

```sh
dotnet run -c Release --project src/Mantis.Desktop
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

Build the CLI once. The examples below use the following shell function. On any platform you can also invoke the DLL directly with `dotnet`.

```sh
dotnet build src/Mantis.Cli -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll "$@"; }
mantis --help
```

The visual commands build the appropriate host from source. Run them from the repository root. After editing shared C# code, rebuild the CLI to refresh its simulation and restart any long-running MCP server.

### Find the first difference

```sh
mantis run --save before.json --verify --expect-complete
mantis run --save after.json --delay 30
mantis inspect after.json gate --tick 165
mantis compare before.json after.json
```

The comparison intentionally exits with code 1. Doubling the 15-tick delay changes the opening schedule at tick 150. The player first feels the difference at 165.

```json
{"equal":false,"difference":{"tick":150,"objectId":"gate","field":"opensAt","expected":165,"actual":180}}
```

In [the reference replay](samples/Mantis.LockedGate/locked-gate.json), the first run reaches the exit at tick 225. The second is one step short. Append `{"tick":255,"input":"east"}` to a copy of the array and pass it via `--replay FILE --delay 30 --expect-complete` to complete the slower run.

### Review a change

```sh
mantis review before.json after.json --tick 165 --out artifacts/review
```

Open `artifacts/review/index.html` locally to compare state diagrams, inspect events, or jump to the first differing tick. This works before either visual host has been built. Each review has a stable index and an immutable pinned page. Use a new filename for each saved trace or capture.

For a review with native images and playable builds, run the following commands. Software Vulkan works for both captures on CPU-only Linux.

```sh
mantis capture --from before.json --tick 165 --out artifacts/before.png
mantis capture --from after.json --tick 165 --out artifacts/after.png
mantis export web --out artifacts/game
mantis review before.json after.json --tick 165 --out artifacts/review \
  --before-png artifacts/before.png --after-png artifacts/after.png --web artifacts/game
python3 -m http.server 8080 --bind 127.0.0.1 --directory artifacts/review
```

Open [the review at tick 165](http://127.0.0.1:8080/index.html?tick=165&view=3d). **Play after** starts the delayed replay at that tick. Take control and finish it. The preview verifies every recorded state and ordered event against the current game before allowing play. A mismatch identifies the first bad tick. Older pinned pages retain their own exported builds.

![A pinned comparison showing the crossing and blocked move at tick 165](docs/review.png)

### Export just the game

```sh
mantis export web --out artifacts/standalone
python3 -m http.server 8080 --bind 127.0.0.1 --directory artifacts/standalone
```

Serve the entire new directory over HTTP with `.wasm` served as `application/wasm`. The site can live under a subpath. It needs WebAssembly and WebGL 2, and contains no MCP server. Open `/?tick=164&view=2d` to start at the instant before the crossing. Omit the query for live play.

## Test features headlessly

- [Starfall](samples/Starfall) exercises victory, defeat, docking, resume and a saved profile upgrade. Run `python3 tests/game-loop-smoke.py` with the Release CLI.
- [Relay](samples/Relay) runs a headless authority and two clients on loopback. Run `python3 tests/relay-smoke.py` to restart a client, reject a stale command and compare replay hashes.
- [Character traversal](docs/physics.md) covers moving platforms, steps, ramps and continuous box contacts. [Voxel persistence](docs/voxels.md#keep-edits-across-eviction) preserves edits outside a bounded streaming window.
- [Compatibility](docs/compatibility.md), [SDK upgrades](docs/upgrades.md) and [headless edit timings](docs/iteration.md) cover existing games and changes to the toolchain.
- [SecureRelay](docs/transport.md) checks optional mutual TLS authentication, protocol compatibility and session limits on loopback.
- [Indoor visibility](docs/visibility.md) checks which models remain visible after editing a wall. Run [the world benchmark](docs/world-budgets.md) with software Vulkan to measure the cost of streaming and repairing walls.

## Find costly geometry on a CPU

Run `mantis audit --project samples/Threshold --tick 60 --width 1280 --height 720` or call the project MCP tool `audit`. Read `audit.issues` for broken geometry and textures, then `audit.candidates` for batches with many subpixel triangles. The [audit guide](docs/geometry-audit.md) shows how to verify a change against the original replay, image and memory use. For separate browser and desktop models, use [asset variants](docs/preparation.md#select-assets-for-an-export).

## Profile a rendered game

Use `mantis benchmark --project samples/Outpost --quality review --tick 66 --frames 3` or the MCP `profile` tool. On a browser export, open [the same frame with profiling](https://knowledgeable-tree-2897.yeet.page/?tick=69&quality=review&profile=1) and inspect `window.mantisProfile`. The [profiling guide](docs/render-profiling.md) explains the CPU and GPU timing fields and which measurements each device supports.

## Continue engine development

Start with [AGENTS.md](AGENTS.md) and the [latest handoff](docs/progress.md). Choose an open task in the [roadmap](docs/roadmap.md). The [maintainer guide](docs/maintainers.md) maps each subsystem to source files, reproduction commands and tests.

[Agent workflow](docs/roadmap/01-agent-workflow.md) · [Playable games](docs/roadmap/02-gameplay.md) · [Worlds and physics](docs/roadmap/03-worlds.md) · [Art and rendering](docs/roadmap/04-assets.md) · [Multiplayer](docs/roadmap/05-networking.md) · [Release checks](docs/roadmap/06-release.md) · [High-end 3D plan](docs/roadmap.md#high-end-3d)

## Build with an agent

Use `mantis mcp --project samples/Breakwater` to target a game or `mantis mcp` for the built-in puzzle. Tools run scenarios, step through recordings, inspect objects, compare behavior, capture frames, build reviews, export games and benchmark replays. In project mode, `check` validates the game and lists object and asset IDs. [Configuration and an end-to-end example](docs/agents.md) cover the protocol, trace format, file locations, build requirements and status codes.

## Try a larger scene

```sh
mantis play breach --scale 2
mantis benchmark breach --scale 4 --frames 120
```

Press **B** to break the wall. Its collision and visible blocks change together. Only the affected chunk needs a new instance buffer. The [breach sample](samples/Mantis.Breach/README.md) documents the chunk sizes, frustum culling and scope of collision detection.

![The central wall after the breach](docs/breach.png)

## Develop

- [Mantis.Game](src/Mantis.Game) defines project games, host-independent sessions, assets, audio clips, [multiplayer prediction](docs/network.md) and trace verification. [Mantis.Headless](src/Mantis.Headless) runs the project on a CPU.
- [Mantis.Core](src/Mantis.Core) owns tick pacing, replay, reusable event storage, swept collisions and character movement. [The sample game](samples/Mantis.LockedGate) defines movement, collision, timing and inventory.
- [Mantis.Rendering](src/Mantis.Rendering) defines meshes, cameras, lighting, animation, culled static geometry and the scene atlas. [The room view](samples/Mantis.LockedGate.View) builds its pixel art and low-poly geometry in C#.
- [Mantis.Sdl](src/Mantis.Sdl) submits native draw calls. [Mantis.Web](src/Mantis.Web) uses the same scene data through WebAssembly and a direct WebGL 2 adapter. The optional web project is published separately from the desktop solution.
- [Testing and performance](docs/testing.md) covers correctness checks, visual tests and benchmark interpretation.

```sh
dotnet test -c Release
dotnet run -c Release --project benchmarks/Mantis.Benchmarks -- --actors 100
```

## License

Mantis is [MIT licensed](LICENSE). [The Crossing models](samples/Crossing/ASSETS.md) are CC0. The native host uses [SDL3-CS and SDL under the zlib license](src/Mantis.Sdl/README.md#third-party-licenses). The web build uses the [.NET runtime](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT). Preserve the applicable runtime and dependency notices when redistributing binaries.
