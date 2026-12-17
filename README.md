# Mantis

**A headless-first C# game engine for people and coding agents.** Run a game at 60 ticks per simulated second, ask what changed at a specific tick, then take control in a browser. The same game code runs on a CPU, on SDL3 and in WebGL 2. No editor required.

[Download the developer beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.2) · [Get started](docs/beta-start.md) · [Connect an agent](docs/agents.md) · [Play the arcade](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/index.html) · [Roadmap](docs/roadmap.md)

[![A courier running past a field truck in the village square](docs/crossing.jpg)](https://clever-tree-13ae.yeet.page/crossing-f63246fdf301/index.html)

**[Watch The Crossing](https://clever-tree-13ae.yeet.page/crossing-f63246fdf301/index.html)** · [Vault the barricade](https://clever-tree-13ae.yeet.page/crossing-f63246fdf301/index.html?tick=450) · [Break through the wall](https://clever-tree-13ae.yeet.page/crossing-f63246fdf301/index.html?tick=783) · [Fly over the village](https://clever-tree-13ae.yeet.page/crossing-f63246fdf301/index.html?tick=1856) · [Source](samples/Crossing)

This 32-second shot follows one simulation through acceleration, a jump, a vault and a wall breaking into 144 pieces. Each link runs the game at the specified tick. You can verify the entire route without a display, graphics driver or audio device.

## Build your first game

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), download the [0.4.0-beta.2 ZIP and checksum](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.2), then [verify and extract the kit](docs/beta-start.md#install-the-local-tool). Run these commands in the extracted directory.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.2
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

## Play the samples

| [Breakwater](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/breakwater/index.html?view=3d) | [Starfall](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/starfall/index.html?view=3d) |
| --- | --- |
| [![A searchlight sweeps a lighthouse harbor](docs/breakwater.png)](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/breakwater/index.html?view=3d) | [![The Crown fires a volley above a planet](docs/starfall.png)](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/starfall/index.html?tick=1175&view=3d) |
| Steal the case and slip past the patrols. [Source](samples/Breakwater) | Dodge two waves and face the Crown. [Source](samples/Starfall) |
| **[Outpost](https://brilliant-wind-f8de.yeet.page/outpost-973caa09d85c/index.html)** | **[The Locked Gate](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/locked-gate/index.html?view=3d)** |
| [![A first-person rescue at a mountain station](docs/outpost.jpg)](https://brilliant-wind-f8de.yeet.page/outpost-973caa09d85c/index.html?tick=137) | [![A masked keeper, a key and a portal on a floating garden](docs/locked-gate.png)](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/locked-gate/index.html?view=3d) |
| Cut through ice and deliver the supplies. [Source](samples/Outpost) | Collect the key and time your crossing. [Source](samples/Mantis.LockedGate.View) |

## Study a scene

These scenes play automatically. Select an image to watch the loop or follow a source link to see how the scene works. The screenshots are native Mantis frames rendered with software Vulkan.

| [Pelagic](https://wise-sun-d2e7.yeet.page/pelagic-7dcfe1c9e2fa/index.html) | [Ornithopter](https://bright-fish-669f.yeet.page/ornithopter-78bce282c524/index.html) | [Clerestory](https://genius-cat-a829.yeet.page/clerestory-386063043b4e/index.html) |
| --- | --- | --- |
| [![A spotted manta glides over coral](docs/pelagic.jpg)](https://wise-sun-d2e7.yeet.page/pelagic-7dcfe1c9e2fa/index.html) | [![A brass dragonfly with enamel wings](docs/ornithopter.jpg)](https://bright-fish-669f.yeet.page/ornithopter-78bce282c524/index.html) | [![A rose window lights a vaulted library](docs/clerestory.jpg)](https://genius-cat-a829.yeet.page/clerestory-386063043b4e/index.html) |
| [Blend two skeletal clips](samples/Pelagic) | [Light polished metal](samples/Ornithopter) | [Animate HDR exposure](samples/Clerestory) |
| **[Glasshouse](https://brilliant-fish-bffc.yeet.page/glasshouse-83a713e3236c/index.html)** | **[Lamplighter](https://wise-moon-9793.yeet.page/lamplighter-9a90fe96a7e4/index.html)** | **[Threshold](https://learned-dog-9eee.yeet.page/threshold-dae13d7343c2/index.html)** |
| [![A brass armillary in a conservatory](docs/glasshouse.jpg)](https://brilliant-fish-bffc.yeet.page/glasshouse-83a713e3236c/index.html) | [![A lantern hangs over a moonlit courtyard](docs/lamplighter.jpg)](https://wise-moon-9793.yeet.page/lamplighter-9a90fe96a7e4/index.html) | [![A carved blue door with a brass inlay](docs/threshold.jpg)](https://learned-dog-9eee.yeet.page/threshold-dae13d7343c2/index.html) |
| [Trace five render stages](samples/Glasshouse) | [Compare local shadows](samples/Lamplighter) | [Animate an imported hinge](samples/Threshold) |
| **[Astrolabe](https://quick-wave-4d16.yeet.page/astrolabe-019bbfbaebaa/index.html)** | **[Foundry](https://intelligent-storm-d402.yeet.page/foundry-797683985be2/index.html)** | **[Breach](samples/Mantis.Breach)** |
| [![A gilded clockwork solar system](docs/astrolabe.jpg)](https://quick-wave-4d16.yeet.page/astrolabe-019bbfbaebaa/index.html) | [![Nine metal, marble and wood samples](docs/foundry.jpg)](https://intelligent-storm-d402.yeet.page/foundry-797683985be2/index.html) | [![A breach in a fortified gatehouse](docs/breach.png)](samples/Mantis.Breach) |
| [Turn a named assembly](samples/Astrolabe) | [Compare surface roughness](samples/Foundry) | [Edit one chunk on desktop](samples/Mantis.Breach) |

The [courier](samples/Crossing/Art/courier.sculta), [mechanical wings](samples/Ornithopter/Art) and [astronomical clock](samples/Astrolabe/Art/astrolabe.sculta) start as text. Agents can edit [Sculta](docs/sculta.md) source and export GLBs. The player runs without modeling software.

[First Light](samples/FirstLight) is a standalone Apple Silicon example. Follow an armoured wanderer to a waterfall, then press **6** to inspect the spray where the current hits the ledges. The [CPU checks](samples/FirstLight#verification) run without Metal.

## Use the CLI

From a source checkout, build once and define a local shell function. These commands verify the entire village route and inspect the courier as the wall breaks.

```sh
dotnet build -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll "$@"; }
mantis run --project samples/Crossing --verify --expect-complete --save crossing.json
mantis inspect crossing.json courier --tick 783
```

The run finishes at tick 1920. Try the [replay walkthrough](docs/replay.md) to find a timing bug and build a side-by-side review. The [project guide](docs/projects.md) covers creating, playing and exporting independent games.

| Work on | Guides |
| --- | --- |
| Simulation | [Physics](docs/physics.md) · [Voxel worlds](docs/voxels.md) · [Command recordings](docs/commands.md) · [Networking](docs/network.md) |
| Presentation | [Assets](docs/assets.md) · [Animation](docs/animation.md) · [Rendering](docs/render-graph.md) · [Audio](docs/audio.md) · [UI](docs/ui.md) |
| Performance | [CPU geometry audits](docs/geometry-audit.md) · [Frame profiling](docs/render-profiling.md) · [World budgets](docs/world-budgets.md) |
| Developer beta | [Compatibility and rollback](docs/beta-compatibility.md) · [Report a problem](docs/beta-feedback.md) · [Release process](docs/releases.md) |
| Contributing | [Agent instructions](AGENTS.md) · [Maintainer guide](docs/maintainers.md) · [Tests](docs/testing.md) · [Current handoff](docs/progress.md) |

Mantis and its original sample art use the [MIT license](LICENSE). The Crossing also uses [CC0 models](samples/Crossing/ASSETS.md). Preserve the [SDL notices](src/Mantis.Sdl/README.md#third-party-licenses) and [.NET runtime notices](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) when redistributing builds.
