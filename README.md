# Mantis

Mantis is an open-source **C# game engine for 2D and 3D games**. You write a game as ordinary C# code, and the same code runs on Windows, macOS, Linux and in the browser. There is no editor to install. Everything works from the command line, for you and for coding agents.

- **Fixed simulation, free frame rate.** Game logic advances at 60 ticks per second. Rendering follows the display.
- **Deterministic by design.** The same seed and inputs replay the same game, so you can rewind to any tick and compare two versions of your code.
- **Runs without a screen.** Simulate, test and inspect a game on a CPU, on your machine or in CI.
- **One renderer.** Desktop and browser share a WebGPU renderer written in C#.

[Quickstart](#quickstart) · [How it works](#how-it-works) · [Features](#features) · [Documentation](docs) · [Download the beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.7) · [Roadmap](https://github.com/users/TorstenDittmann/projects/2)

## Quickstart

Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). [Download the developer beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.7), [verify the ZIP](docs/beta-start.md#install-the-local-tool) and run these commands in the extracted folder.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.7
./tools/mantis new MyGame
./tools/mantis play --project MyGame --watch
```

`new` creates a small playable game in `MyGame/Game.cs`. `play --watch` opens it in a desktop window and reloads assets as you edit them. When it's ready to share, export it.

```sh
./tools/mantis export desktop --project MyGame --out desktop
./tools/mantis export web --project MyGame --out web
```

## How it works

A game is one class. `OnTick` changes the world, `State` describes it and `Draw` turns it into a scene. This complete example drops a crate onto a platform and pushes it off at tick 60.

```csharp
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    private readonly Scene _scene = new();
    private RigidWorld _world = new();
    private int _crate;

    public override string Title => "Crate drop";
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.Use), new(180, GameInput.None)]);
    public override bool IsComplete => _world[_crate].Position.Y < -5;

    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(3, .5f, 3))], new(0, -.5f, 0));
        _crate = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, 4, 0));
    }

    protected override void OnTick(GameInput input)
    {
        if (input == GameInput.Use)
        {
            _world.ApplyImpulse(_crate, new(8, 0, 0), _world[_crate].CenterOfMass);
            Emit(new("pushed", "crate"));
        }
        _world.Step();
    }

    public override JsonObject State => new()
    {
        ["crate"] = new JsonObject { ["x"] = _world[_crate].Position.X, ["y"] = _world[_crate].Position.Y }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw)
    {
        var crate = _world[_crate];
        var camera = Matrix4x4.CreateLookAt(is3D ? new(6, 5, 8) : new(0, 1, 10), Vector3.Zero, Vector3.UnitY);
        _scene.ViewProjection = camera * Matrix4x4.CreateOrthographic(12 * aspect, 12, .1f, 40);
        _scene.Batches.Clear();
        _scene.Add(Geometry.Cube, Matrix4x4.CreateScale(6, 1, 6) * Matrix4x4.CreateTranslation(0, -.5f, 0), new(.3f, .5f, .4f, 1));
        _scene.Add(Geometry.Cube, Matrix4x4.CreateFromQuaternion(crate.Orientation) * Matrix4x4.CreateTranslation(crate.Position), new(.9f, .6f, .2f, 1));
        return _scene;
    }
}
```

Hosts drive that class. The desktop and browser players feed it live input, and the headless host feeds it a recorded replay. Because drawing never changes the game, all of them reach the same state at the same tick. The [API guide](docs/projects.md#api) lists every member. A game with its own simulation or netcode can [own the main loop](docs/game-loop.md) instead.

| Module | Responsibility |
| --- | --- |
| [Mantis.Core](src/Mantis.Core) | Ticks, replay, physics, character movement, navigation, AI and voxels |
| [Mantis.Game](src/Mantis.Game) | The `Game` class, sessions, assets, audio, saves and multiplayer |
| [Mantis.Rendering](src/Mantis.Rendering) | Scenes, cameras, materials, lighting, animation, particles and UI |
| [Mantis.Graphics](src/Mantis.Graphics) | The WebGPU renderer shared by desktop and browser |
| [Mantis.Platform](src/Mantis.Platform) | Desktop windows, input, gamepads and audio output |
| [Mantis.Headless](src/Mantis.Headless), [Native](src/Mantis.Native), [Web](src/Mantis.Web) | The hosts that run a game on a CPU, on the desktop and in the browser |
| [Mantis.Cli](src/Mantis.Cli) | The `mantis` command and its MCP server |

## Test and debug by tick

Record a run, change the code and record it again. `compare` finds the first tick where the two differ and exits with code 1. For example, change `RescueRange` from 1 to 2 in the starter game between these two runs.

```sh
./tools/mantis run --project MyGame --verify --save before.json
./tools/mantis run --project MyGame --verify --save after.json
./tools/mantis compare before.json after.json
```

```json
{"equal":false,"difference":{"tick":15,"objectId":"goal","field":"rescued","expected":0,"actual":1}}
```

`mantis inspect after.json duck-1 --tick 15` then shows that object's fields, its last change and the events on that tick. Coding agents get the same tools through the [MCP server](docs/agents.md), so they can build a game, run it and check their own changes. [Connect your client](docs/beta-start.md#connect-an-agent) to try it.

## Features

This list follows the main branch. Joints, full-body IK, retargeting, root motion, navigation meshes and baked light are newer than beta.7, so build from source to use them.

### Gameplay and simulation

- [Game loop](docs/projects.md#api) with a fixed 60 ticks per second, independent of the frame rate, and optional interpolation for smooth motion on faster displays
- [Custom desktop loop](docs/game-loop.md) with raw platform events and a configurable tick rate
- [Rigid-body physics](docs/physics.md#rigid-bodies) with spheres, convex hulls and compound shapes, plus [hinges, springs and ropes](docs/physics.md#joints) that can break. The same inputs give bit-identical results on desktop and in WebAssembly
- [Character movement](docs/physics.md) over steps, ramps and moving platforms, with [climbing, hanging and mantling](docs/physics.md#climb-hang-and-mantle)
- [Game AI](docs/ai.md) with behavior trees, sight and hearing checks, and decision traces that explain each change of action on a replay
- [Navigation meshes and crowds](docs/navigation.md) with shortest paths, local updates when walls break or doors close, and agents that avoid each other
- [Editable voxel worlds](docs/voxels.md) with raycasts, collision queries, chunk streaming and persistent edits
- [Multiplayer](docs/network.md) with server authority, input validation, client prediction and reconciliation
- Optional [TCP transport](docs/transport.md) with mutual TLS for native clients and headless servers
- [Player profiles](docs/saves.md) with save migration and recovery from a backup

### Rendering

- Shared [WebGPU renderer](docs/render-graph.md) for desktop and browser, with 2D sprites, 3D meshes and instancing
- [Camera rigs](docs/cameras.md) with follow and aim constraints, wall avoidance, blends and cuts
- [Multiple cameras](docs/camera-views.md), render textures, picture-in-picture views and lens effects
- [Cascaded sun shadows](docs/sun-shadows.md), contact shadows and shadow maps for [point lights and spotlights](docs/local-lights.md)
- [Image-based lighting](docs/environment-lighting.md), [reflection probes](docs/reflections.md), screen-space reflections and ambient occlusion
- [Baked indirect light](docs/baked-light.md) with lightmaps for static surfaces and probes for moving objects
- [Fog](docs/atmosphere.md), clouds, light shafts and [weather](docs/weather.md) including rain, puddles, snow and lightning
- [GPU particles](docs/particles.md), [impact and destruction effects](docs/impacts.md), [projected decals](docs/decals.md) and [accumulation layers](docs/accumulation.md) for water and smoke
- [HDR](docs/hdr.md), tone mapping, bloom, auto exposure, [color grading](docs/post-effects.md), depth of field and motion blur
- MSAA, [temporal anti-aliasing](docs/temporal-antialiasing.md) and [dynamic resolution](docs/dynamic-resolution.md)
- [Level of detail and occlusion culling](docs/visibility.md), static shadow caching and [pipeline caching](docs/pipeline-cache.md)

### Assets, materials and animation

- [Asset import](docs/assets.md#format-limits) for glTF 2.0 (GLB), OBJ, MagicaVoxel (VOX) and PNG sprite atlases
- [Nested prefabs](docs/prefabs.md), named model parts, [Blender reimport](docs/reimport.md) and [procedural modeling with Sculta](docs/sculta.md)
- [Skeletal animation](docs/animation.md) on the CPU or GPU, with layered [state machines and blend spaces](docs/animation.md#state-machines)
- [Full-body IK](docs/animation.md#full-body-ik) with foot placement, [retargeting](docs/animation.md#retarget-clips) between skeletons and [root motion](docs/animation.md#root-motion)
- [Physically based materials](docs/materials.md) with metallic, roughness, normal and emissive maps, [transparency and refraction](docs/surface-maps.md)
- Custom GLSL [vertex and surface shaders](docs/surface-shaders.md), [screen effects](docs/screen-shaders.md) and per-instance material parameters
- [Texture compression](docs/preparation.md), [procedural texture baking](docs/finishes.md), [mesh simplification and ray colliders](docs/mesh-details.md)
- Desktop [hot reload](docs/hot-reload.md) for meshes, textures, materials and shaders without losing the current tick or camera

### Input, UI and audio

- [Remappable controls](docs/bindings.md) for keyboard, mouse and gamepad, plus controller rumble and browser touch controls
- [Desktop windows](src/Mantis.Platform/README.md) with monitor selection, fullscreen modes, mouse capture, clipboard and text input
- [HUDs and menus](docs/ui.md) with layouts, themes, form controls, dialogs and keyboard or gamepad navigation
- [TTF, OTF, WOFF and WOFF2 fonts](docs/fonts.md) with fallback faces, text wrapping and CJK line breaking
- [Spatial audio](docs/audio.md) with WAV and Ogg Vorbis streaming, distance attenuation, occlusion and Doppler shift
- [Rooms, portals and reverb](docs/audio.md#rooms-portals-and-reverb) that change how sounds carry through a level
- [Mixer buses](docs/audio.md#buses-and-effects) with reverb, delay, filters, compression and limiting

### Replay, testing and debugging

- [Deterministic replay](docs/replay.md) with seeded runs, [recorded inputs](docs/commands.md), [checkpoints](docs/checkpoints.md) and live takeover
- [Headless tests](docs/testing.md) with state assertions, replay verification and an option to stop on a named event
- [Recording comparisons](docs/replay.md#find-the-first-difference) that report the first changed tick, object, field and values
- [Side-by-side reviews](docs/replay.md#review-a-change) with a shared timeline, event history and playable browser builds
- [Object picking and camera bookmarks](docs/picking.md), [render pass captures and pixel inspection](docs/render-debug.md)
- [CPU geometry audits](docs/geometry-audit.md) and [frame profiling](docs/render-profiling.md) with per-pass GPU timings on supported hardware
- [MCP server](docs/agents.md) for coding agents to build, run, inspect, compare and export projects

### Distribution

- [Self-contained desktop builds](docs/shipping.md) for Windows, macOS and Linux, with cross-platform packaging
- [Static web exports](docs/projects.md#ship-a-build) with WebAssembly, WebGPU and optional ahead-of-time compilation
- [Embedded assets or external packs](docs/assets.md#ship-assets-in-packs) with background loading

## Use the CLI

To work on the engine itself, build the CLI from the repository root and define a shell function. The guides use this `mantis` command. Run `mantis --help` for every option.

```sh
dotnet build -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis run --project samples/Outpost --verify --expect-complete
```

[Documentation](docs) · [Samples](samples) · [Beta compatibility](docs/beta-compatibility.md) · [Report a problem](docs/beta-feedback.md) · [Contributing](AGENTS.md) · [Maintainer guide](docs/maintainers.md)

Mantis and its original sample art use the [MIT license](LICENSE). The Crossing also uses [CC0 models](samples/Crossing/ASSETS.md). Preserve the [third-party notices](src/Mantis.Native/README.md#third-party-licenses) and [.NET runtime notices](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) when redistributing builds.
