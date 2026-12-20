# Mantis

**An open-source C# game engine for 2D and 3D games.** Build in your own editor and ship to Windows, macOS, Linux and the web. Run headless tests in CI, compare deterministic replays and take control at any tick in a browser.

[**Build your first game**](#build-your-first-game) · [Download the developer beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.5) · [C# API](docs/projects.md#api) · [Connect a coding agent](#build-with-an-agent) · [Roadmap](docs/roadmap.md)

![Sunlight filters through fog and casts long shadows across a forest floor in Mantis](docs/first-light.jpg)

*Real-time WebGPU rendering with [cascaded sun shadows](docs/sun-shadows.md), [volumetric fog and light shafts](docs/atmosphere.md) and [HDR bloom](docs/hdr.md).*

## Write gameplay in C#

Put the rules in `OnTick` and the visuals in `Draw`. Mantis advances the simulation **60 times per second**. The renderer can [interpolate between ticks](docs/projects.md#smooth-motion-on-fast-displays) at the display’s refresh rate. Switch between a top-down map and a 3D camera without resetting the world.

- **Movement and physics.** [Character controllers](docs/physics.md) climb steps, follow ramps and carry momentum when jumping from moving platforms. [Editable voxel terrain](docs/voxels.md) shares one grid for rendering, collisions and raycasts.
- **Characters and sound.** Import [glTF models](docs/gltf.md), blend [skeletal animations](docs/animation.md) and position [sounds](docs/audio.md) relative to the listener.
- **Controls and UI.** [Remap controls](docs/bindings.md), build [menus and HUDs](docs/ui.md) and navigate them with a keyboard, mouse or gamepad.
- **Multiplayer.** Run the same rules on an [authoritative server and a predicting client](docs/network.md). Reconcile local movement when server updates arrive.

Already have a simulation? On desktop you can [keep your own main loop](docs/game-loop.md) and use Mantis for windowing, input and rendering.

## Inspect a frame down to the pixel

The desktop and browser players share a WebGPU renderer. Light [physically based materials](docs/materials.md) with an [HDR environment](docs/environment-lighting.md), add [point lights and spotlights](docs/local-lights.md), then isolate individual passes to see why a surface looks wrong.

| World-space normals | Roughness | Final lighting |
| :---: | :---: | :---: |
| ![Surface directions across the body and wings](docs/readme/normals.png) | ![Dark polished metal against rougher surfaces](docs/readme/roughness.png) | ![Reflections on the metal and enamel wings](docs/readme/final.png) |

Look at the dark wings in the roughness pass. The lower the roughness, the sharper the reflections in the final frame. You can [trace a pixel to its draw call](docs/render-debug.md#trace-a-pixel-to-its-file) or [reproduce this capture](#use-the-cli) at tick 30. Use the [frame profiler](docs/render-profiling.md) to measure how much time each pass takes.

## Change a material while the game runs

<p align="center">
  <img src="website/static/images/Reload.jpg" width="39%" alt="Polished copper before the material reload">
  <img src="website/static/images/Patina.jpg" width="39%" alt="The same mesh with a green patina after the reload">
</p>

One mesh, two finishes. Change the patina in a [surface shader](docs/surface-shaders.md) and save. The desktop player [reloads the asset](docs/hot-reload.md) at the current tick, keeping your camera and selection. If the shader fails to compile, the last good version stays on screen.

## Find the first change in a replay

A player hits a closed gate at tick 165. When did the bug start? Replay the same inputs before and after a code change and compare their recordings with `mantis compare before.json after.json`.

```json
{
  "equal": false,
  "difference": {
    "tick": 150, "objectId": "gate", "field": "opensAt",
    "expected": 165, "actual": 180
  }
}
```

**The first difference was 15 ticks earlier.** At tick 150, the game scheduled the gate to open at tick 180 instead of 165. [Reproduce the bug](docs/replay.md#find-the-first-difference) on a CPU in CI, or [open a side-by-side review](docs/replay.md#review-a-change) and take control at the blocked move.

### Build with an agent

The [MCP server](docs/agents.md) lets a coding agent build your project, run seeded replays, inspect objects and export a playable review. The agent edits the same C# files you do. Try asking it to investigate a regression.

> Compare the last two runs. Find the first change to the gate’s opening time, fix it and rerun the same inputs. Show me whether the player gets through at tick 165.

## Build your first game

Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and [verify and extract the developer beta](docs/beta-start.md#install-the-local-tool). Run these commands in the extracted folder.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.5
./tools/mantis new MyGame
./tools/mantis run --project MyGame --verify --expect-complete --save run.json
```

The starter replay finishes at tick 210. Edit `MyGame/Game.cs`, then [connect your agent](docs/beta-start.md#connect-an-agent) or launch the desktop player with asset hot reload.

```sh
./tools/mantis play --project MyGame --watch
```

[Package a desktop build](docs/shipping.md) or [export a static WebAssembly site](docs/projects.md#ship-a-build) for WebGPU browsers. Players need no SDK.

```sh
./tools/mantis export desktop --project MyGame --out desktop
./tools/mantis export web --project MyGame --out web
```

## Use the CLI

From a source checkout with .NET 11, reproduce the normals capture above in a POSIX shell. The replay and inspection run headlessly. The capture needs a graphics device and traces pixel `(390, 180)` to draw call `66`.

```sh
dotnet build -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis run --project samples/Ornithopter --verify --expect-complete --save run.json
mantis inspect run.json crank --tick 30
mantis capture --project samples/Ornithopter --tick 30 --width 780 --height 440 \
  --quality cinematic --pass normals --x 390 --y 180 --out normals.png
```

[Documentation](docs) · [Source examples](samples) · [Beta compatibility](docs/beta-compatibility.md) · [Report a problem](docs/beta-feedback.md) · [Contributing](AGENTS.md) · [Maintainer guide](docs/maintainers.md)

Mantis and its original sample art use the [MIT license](LICENSE). The Crossing also uses [CC0 models](samples/Crossing/ASSETS.md). Preserve the [third-party notices](src/Mantis.Native/README.md#third-party-licenses) and [.NET runtime notices](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) when redistributing builds.
