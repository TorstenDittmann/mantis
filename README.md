# Mantis

**An open-source game engine for the agentic era.** Build 2D and 3D games in C#, simulate them headlessly and share them in a browser. Your coding agent writes ordinary C# files, runs the game without a screen and checks what happened at any tick. The same game code runs on a CPU, in a native desktop window and in browsers with WebGPU. No editor required.

[Get started](docs/beta-start.md) · [Download the developer beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.4) · [Connect an agent](docs/agents.md) · [Docs](docs) · [Play the arcade](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/index.html) · [Roadmap](docs/roadmap.md)

## From code to playable worlds

| Engine feature | What it does | Learn more |
| --- | --- | --- |
| HDR lighting | Tone mapping, exposure control and real-time shadows. | [Color pipeline](docs/hdr.md) · [Clerestory](samples/Clerestory) |
| PBR materials | Metallic and roughness maps with image-based lighting. | [Materials](docs/materials.md) · [Ornithopter](samples/Ornithopter) |
| Skeletal animation | Blend animation clips on skinned meshes. | [Animation](docs/animation.md) · [Pelagic](samples/Pelagic) |
| Procedural modeling | Generate GLB meshes from Sculta source. | [Sculta](docs/sculta.md) · [Astrolabe](samples/Astrolabe) |
| Local light shadows | Cast dynamic shadows from point lights and spotlights. | [Local lights](docs/local-lights.md) · [Lamplighter](samples/Lamplighter) |
| 2D and 3D cameras | One simulation, two projections. | [Camera views](docs/camera-views.md) · [Projects](docs/projects.md) |
| Cloth simulation | Resolve cape collisions against moving armor. | [First Light](samples/FirstLight) |
| Color grading | Shift the scene from warm to cool in post-processing. | [Post effects](docs/post-effects.md) · [Glasshouse](samples/Glasshouse) |
| Asset hot reload | Swap materials without restarting the scene. | [Hot reload](docs/hot-reload.md) |
| Spatial audio | Equal-power stereo panning and distance attenuation. | [Audio](docs/audio.md) |
| Deployment targets | Web, Windows, macOS and Linux. | [Projects](docs/projects.md) |

| Built for agents | What it does | Learn more |
| --- | --- | --- |
| C# development | Build and run C# games with the .NET 11 CLI. | [Build your first game](#build-your-first-game) |
| Deterministic replay | Compare seeded runs at the first divergent tick. | [Replay](docs/replay.md) |
| Headless simulation | Run fixed-step simulations on the CPU in CI. | [Use the CLI](#use-the-cli) |
| MCP integration | Build, replay and inspect game state from a coding agent. | [Agents](docs/agents.md) |

## Build your first game

Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), download the [0.4.0-beta.4 ZIP and checksum](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.4), then [verify and extract the kit](docs/beta-start.md#install-the-local-tool). Run these commands in the extracted directory.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.4
./tools/mantis new Tidepool
./tools/mantis doctor --project Tidepool --json
./tools/mantis run --project Tidepool --seed 17 --verify --expect-complete --save before.json
./tools/mantis inspect before.json duck-1 --tick 15
```

The starter game finishes at tick 210. Open `Tidepool/Game.cs` and change `RescueRange` from 1 to 2. Run again with the same seed.

```sh
./tools/mantis run --project Tidepool --seed 17 --verify --expect-complete --save after.json
./tools/mantis compare before.json after.json
```

The first difference is `goal.rescued` at tick 15. The wider reach lets you rescue a duck earlier in the run. A difference returns exit code 1, so you can use the same check in CI.

## Build with an agent

[Connect your MCP client](docs/beta-start.md#connect-an-agent) to `./tools/mantis mcp --project Tidepool` over stdio. The generated project includes its own `AGENTS.md`. Give the agent a specific outcome and a way to verify it.

> Read the project guide. Find which duck is rescued first at seed 17. Change its starting position by one tile. Compare the two recordings, show me the first changed tick and export a playable review there.

The agent edits ordinary C# files. The [MCP tools](docs/agents.md) can build, replay, inspect objects, audit geometry and export the project. Only open trusted projects. Builds and game logic execute code.

```sh
./tools/mantis export web --project Tidepool --out web
python3 -m http.server 8080 --bind 127.0.0.1 --directory web
```

[Open tick 15](http://127.0.0.1:8080/?tick=15&seed=17&view=2d), choose **Take control** and press **V** to switch cameras. Web exports are static files. Serve `.wasm` as `application/wasm`.

## Showcase

These scenes play automatically. Select an image to watch the loop or follow a source link to see how the scene works. The screenshots are native Mantis frames rendered with software Vulkan.

| [Pelagic](https://stupid-cat-2435.yeet.page/pelagic-73ba5aa9/index.html) | [Ornithopter](https://bright-storm-a8c9.yeet.page/ornithopter-73ba5aa9/index.html) | [Clerestory](https://warm-sun-b5f8.yeet.page/clerestory-73ba5aa9/index.html) |
| --- | --- | --- |
| [![A spotted manta glides over coral](docs/pelagic.jpg)](https://stupid-cat-2435.yeet.page/pelagic-73ba5aa9/index.html) | [![A brass dragonfly with enamel wings](docs/ornithopter.jpg)](https://bright-storm-a8c9.yeet.page/ornithopter-73ba5aa9/index.html) | [![A rose window lights a vaulted library](docs/clerestory.jpg)](https://warm-sun-b5f8.yeet.page/clerestory-73ba5aa9/index.html) |
| [Blend two skeletal clips](samples/Pelagic) | [Light polished metal](samples/Ornithopter) | [Animate HDR exposure](samples/Clerestory) |
| **[Glasshouse](https://brilliant-fish-5a44.yeet.page/glasshouse-73ba5aa9/index.html)** | **[Lamplighter](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html)** | **[Threshold](https://knowledgeable-bird-1d88.yeet.page/threshold-73ba5aa9/index.html)** |
| [![A brass armillary in a conservatory](docs/glasshouse.jpg)](https://brilliant-fish-5a44.yeet.page/glasshouse-73ba5aa9/index.html) | [![A lantern hangs over a moonlit courtyard](docs/lamplighter.jpg)](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html) | [![A carved blue door with a brass inlay](docs/threshold.jpg)](https://knowledgeable-bird-1d88.yeet.page/threshold-73ba5aa9/index.html) |
| [Trace five render stages](samples/Glasshouse) | [Compare local shadows](samples/Lamplighter) | [Animate an imported hinge](samples/Threshold) |
| **[Astrolabe](https://wise-tree-7c62.yeet.page/astrolabe-73ba5aa9/index.html)** | **[Foundry](https://brilliant-storm-6f8d.yeet.page/foundry-73ba5aa9/index.html)** | **[Breach](samples/Mantis.Breach)** |
| [![A gilded clockwork solar system](docs/astrolabe.jpg)](https://wise-tree-7c62.yeet.page/astrolabe-73ba5aa9/index.html) | [![Nine metal, marble and wood samples](docs/foundry.jpg)](https://brilliant-storm-6f8d.yeet.page/foundry-73ba5aa9/index.html) | [![A breach in a fortified gatehouse](docs/breach.png)](samples/Mantis.Breach) |
| [Turn a named assembly](samples/Astrolabe) | [Compare surface roughness](samples/Foundry) | [Edit one chunk on desktop](samples/Mantis.Breach) |
| **[Verdigris](https://insightful-rain-e7df.yeet.page/verdigris-73ba5aa9/index.html)** | **[Meridian](https://fast-wave-f260.yeet.page/meridian-73ba5aa9/index.html)** | **[Gaslight](https://smart-tree-6976.yeet.page/gaslight-73ba5aa9/index.html)** |
| [![Polished and weathered copper urns from one surface shader](docs/verdigris.jpg)](https://insightful-rain-e7df.yeet.page/verdigris-73ba5aa9/index.html) | [![Pergola slats cast striped noon shadows in a sundial yard](docs/meridian.jpg)](https://fast-wave-f260.yeet.page/meridian-73ba5aa9/index.html) | [![Strings of colored lamps line a night market street under an iron gate](docs/gaslight.jpg)](https://smart-tree-6976.yeet.page/gaslight-73ba5aa9/index.html) |
| [Program a copper patina](docs/surface-shaders.md) | [Stabilize sun shadows](docs/sun-shadows.md) | [Walk past hundreds of lamps](docs/local-lights.md#walk-a-route-past-hundreds-of-lamps) |

The [courier](samples/Crossing/Art/courier.sculta), [mechanical wings](samples/Ornithopter/Art) and [astronomical clock](samples/Astrolabe/Art/astrolabe.sculta) start as text. Agents can edit [Sculta](docs/sculta.md) source and export GLBs. The player runs without modeling software.

[First Light](samples/FirstLight) follows an armoured wanderer through a misty forest to a waterfall at sunrise. It runs on the standard desktop host and in the browser, with procedural surface functions, fog, cloth, hair and spray. The [CPU checks](samples/FirstLight#cpu-checks) run without a GPU.

## Use the CLI

From a source checkout, install the pinned tools with [mise](https://mise.jdx.dev) (`mise install` reads [mise.toml](mise.toml)) or use any .NET 11 SDK. Build once and define a local shell function. These commands verify the entire village route and inspect the courier as the wall breaks.

```sh
dotnet build -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis run --project samples/Crossing --verify --expect-complete --save crossing.json
mantis inspect crossing.json courier --tick 783
```

The run finishes at tick 1920. Try the [replay walkthrough](docs/replay.md) to find a timing bug and build a side-by-side review. The [project guide](docs/projects.md) covers creating, playing and exporting independent games.

| Work on | Guides |
| --- | --- |
| Simulation | [Physics](docs/physics.md) · [Voxel worlds](docs/voxels.md) · [Command recordings](docs/commands.md) · [Networking](docs/network.md) |
| Presentation | [Assets](docs/assets.md) · [Animation](docs/animation.md) · [Rendering](docs/render-graph.md) · [Camera views](docs/camera-views.md) · [Audio](docs/audio.md) · [UI](docs/ui.md) |
| Inspection | [Object picking and camera bookmarks](docs/picking.md) · [Debug captures](docs/render-debug.md) · [Hot reload](docs/hot-reload.md) · [Replay review](docs/replay.md#review-a-change) |
| Performance | [CPU geometry audits](docs/geometry-audit.md) · [Frame profiling](docs/render-profiling.md) · [World budgets](docs/world-budgets.md) |
| Developer beta | [Compatibility and rollback](docs/beta-compatibility.md) · [Report a problem](docs/beta-feedback.md) · [Release process](docs/releases.md) |
| Contributing | [Agent instructions](AGENTS.md) · [Maintainer guide](docs/maintainers.md) · [Tests](docs/testing.md) · [Handoffs](docs/progress/README.md) |

Mantis and its original sample art use the [MIT license](LICENSE). The Crossing also uses [CC0 models](samples/Crossing/ASSETS.md). Preserve the [third-party notices](src/Mantis.Native/README.md#third-party-licenses) and [.NET runtime notices](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) when redistributing builds.
