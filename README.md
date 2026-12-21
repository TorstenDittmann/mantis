# Mantis

Mantis is an open-source **C# game engine for 2D and 3D games**. You write a game as ordinary C# code, and the same code runs on Windows, macOS, Linux and in the browser. There is no editor to install. Everything works from the command line, for you and for coding agents.

- **Fixed simulation, free frame rate.** Game logic advances at 60 ticks per second. Rendering follows the display.
- **Deterministic by design.** The same seed and inputs replay the same game, so you can rewind to any tick and compare two versions of your code.
- **Runs without a screen.** Simulate, test and inspect a game on a CPU, on your machine or in CI.
- **One renderer.** Desktop and browser share a WebGPU renderer written in C#.

[Features](#features) · [Quickstart](#quickstart) · [How it works](#how-it-works) · [Documentation](docs/README.md) · [Download the beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.7) · [Roadmap](https://github.com/users/TorstenDittmann/projects/2)

## Features

| 3D with editable voxels | 2D sprites |
| :---: | :---: |
| ![First-person view of a snowy outpost built from voxels](docs/outpost.jpg) | ![A spaceship fires at an enemy above a planet](docs/starfall.png) |
| **Point and spot lights with shadows** | **Skeletal animation** |
| ![A lantern lights a courtyard at night](docs/lamplighter.jpg) | ![A manta ray swims over a coral reef](docs/pelagic.jpg) |

- **Physics:** rigid bodies, breakable joints, character movement and climbing
- **Game AI:** behavior trees, sight and hearing, navigation meshes and crowds
- **Worlds:** editable voxels with streaming and saved edits
- **Multiplayer:** server authority, client prediction and reconciliation
- **Rendering:** 2D sprites and 3D meshes, PBR materials, HDR and custom shaders
- **Lighting:** real-time shadows, reflections, baked indirect light, fog and weather
- **Effects:** GPU particles, decals, bloom, depth of field and motion blur
- **Animation:** state machines, blend spaces, full-body IK and retargeting
- **Audio:** spatial sound, room acoustics, reverb and mixer buses
- **Input and UI:** keyboard, mouse, gamepad and touch, with menus and HUDs
- **Assets:** glTF, OBJ and MagicaVoxel import with hot reload on desktop
- **Debugging:** deterministic replay, tick-by-tick comparison and frame profiling

The [documentation](docs/README.md) has a guide for each of these. Joints, full-body IK, retargeting, navigation meshes and baked light are newer than beta.7, so build from source to use them.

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

`mantis review` puts both runs side by side on one timeline.

![Two runs of the starter game at tick 15. The first misses the duck and the second rescues it](docs/tick-review.webp)

`mantis inspect after.json duck-1 --tick 15` shows that object's fields, its last change and the events on that tick. Coding agents get the same tools through the [MCP server](docs/agents.md), so they can build a game, run it and check their own changes. [Connect your client](docs/beta-start.md#connect-an-agent) to try it.

## Use the CLI

To work on the engine itself, build the CLI from the repository root and define a shell function. The guides use this `mantis` command. Run `mantis --help` for every option.

```sh
dotnet build -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis run --project samples/Outpost --verify --expect-complete
```

[Documentation](docs/README.md) · [Samples](samples) · [Beta compatibility](docs/beta-compatibility.md) · [Report a problem](docs/beta-feedback.md) · [Contributing](AGENTS.md) · [Maintainer guide](docs/maintainers.md)

Mantis and its original sample art use the [MIT license](LICENSE). The Crossing also uses [CC0 models](samples/Crossing/ASSETS.md). Preserve the [third-party notices](src/Mantis.Native/README.md#third-party-licenses) and [.NET runtime notices](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) when redistributing builds.
