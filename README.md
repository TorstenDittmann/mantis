# Mantis

Mantis is an open-source **C# game engine for 2D and 3D games**. You write a game as ordinary C# code, and the same code runs on Windows, macOS, Linux and in the browser. There is no editor to install. Everything works from the command line, for you and for coding agents.

![A climber with a red scarf walks across snow toward a cliff that glows in the first sunlight](docs/hero.webp)

*Rendered in real time by Mantis.*

- **Fixed simulation, free frame rate.** Game logic advances at 60 ticks per second. Rendering follows the display.
- **Deterministic by design.** The same seed and inputs replay the same game, so you can rewind to any tick and compare two versions of your code.
- **Runs without a screen.** Simulate, test and inspect a game on a CPU, on your machine or in CI.
- **One renderer.** Desktop and browser share a WebGPU renderer written in C#.

[Features](#features) · [Quickstart](#quickstart) · [How it works](#how-it-works) · [Documentation](docs/README.md) · [Download](https://github.com/TorstenDittmann/mantis/releases/latest) · [Roadmap](https://github.com/users/TorstenDittmann/projects/2)

## Features

| 3D with editable voxels | 2D sprites |
| :---: | :---: |
| ![First-person view of a snowy outpost built from voxels](docs/outpost.jpg) | ![A spaceship fires at an enemy above a planet](docs/starfall.png) |
| **Point and spot lights with shadows** | **Skeletal animation** |
| ![A lantern lights a courtyard at night](docs/lamplighter.jpg) | ![A manta ray swims over a coral reef](docs/pelagic.jpg) |

- **Physics:** rigid bodies, trigger areas, breakable joints and structures, solids that can be cut, character movement and climbing

- **Game AI:** behavior trees, sight, hearing around corners, crowds that walk, jump, climb and drop on their routes, and [street traffic](docs/traffic.md) that stops for people

- **Worlds:** heightmap terrain and editable voxels, with streaming and saved edits, [sand, snow and mud](docs/loose-ground.md) that hold ruts, [dungeons and towns from a seed](docs/levels.md), and seas and rivers that things float on

- **Multiplayer:** server authority, client prediction and reconciliation, and [online rooms](docs/online.md) that browsers and desktop players share

- **Rendering:** 2D sprites and 3D meshes, PBR materials, HDR and custom shaders

- **Lighting:** real-time shadows, reflections, baked indirect light, fog and weather

- **Effects:** [fire, smoke and explosions](docs/fire-and-smoke.md), GPU particles, decals, bloom, depth of field and motion blur

- **Animation:** state machines, blend spaces, full-body IK and retargeting

- **Audio:** spatial sound, room acoustics, reverb and mixer buses

- **Input and UI:** keyboard, mouse, gamepad and touch, with menus and HUDs

- **Assets:** glTF, OBJ and MagicaVoxel import with hot reload on desktop, photo scans that load in parts, and [shapes and curves](docs/shapes.md) made in code

- **Debugging:** deterministic replay, tick-by-tick comparison and frame profiling

The [documentation](docs/README.md) has a guide for each of these.

### Whole games made with it

[![A dead city of cones and towers in the snow, seen from a plane that comes through the pass, with a dry river that runs to the horizon](docs/madness.jpg)](samples/Madness)

[At the Mountains of Madness](samples/Madness) is the whole of Lovecraft's story as a first-person horror and action game in fourteen chapters. You row, drill, fly, climb and run from Ross Island to the city behind the mountains and back. Its city, creatures and movement are made by code in this repository, and most of its sounds begin with public domain recordings.

[![A knight in a red cape faces a crowned lord, whose cloak opens like wings under a rose window](docs/oathbreaker.jpg)](samples/Oathbreaker)

[Oathbreaker](samples/Oathbreaker) is a third-person sword fighting game in a vampire's castle, with two ways in, a hall that comes down around you and two endings. Its armour, castle, cloth, movement, sounds and music are all made by code in this repository.

[![A gaunt creature hangs from the ceiling of a dark library and pulls up a man, while a friend with a lantern stands in the door](docs/hush.jpg)](samples/Hush)

[Hush](samples/Hush) is a stealth game in which you are what lives in the dark house. Men break in with lanterns. You crawl over walls and ceilings, put out their lights and take them one by one.

[![A climber in a long coat walks up a stormy ridge, climbs a cliff at sunrise and stands above the clouds](docs/expedition.jpg)](samples/Expedition)

[The Expedition](samples/Expedition) is a climb through a snowstorm, up a scanned cliff and to a flag above the clouds. Her coat, scarf and every hold are simulated.

## Quickstart

Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), then the `mantis` command. On macOS and Linux:

```sh
curl -fsSL https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.sh | sh
```

On Windows, in PowerShell:

```powershell
irm https://raw.githubusercontent.com/TorstenDittmann/mantis/main/install.ps1 | iex
```

Run it again to update. You can also [install with mise](docs/install.md#install-with-mise), or [paste a prompt](docs/install.md#let-an-agent-set-it-up) that lets a coding agent set everything up. Then create a game and play it.

```sh
mantis new MyGame
mantis play --project MyGame --watch
```

`new` creates a small playable game in `MyGame/Game.cs`. `play --watch` opens it in a desktop window and reloads assets as you edit them. When it's ready to share, export it.

```sh
mantis export desktop --project MyGame --out desktop
mantis export web --project MyGame --out web
```

## How it works

A game is one class. `OnTick` changes the world, `State` describes it and `Draw` turns it into a scene.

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

Record a run, change the code and record it again. `compare` finds the first tick where the two differ and exits with code 1. In [Touchdown](samples/Touchdown), for example, two numbers in `Crossing.cs` set how much wind the grain elevator can take.

```sh
mantis run --project MyGame --verify --save before.json
mantis run --project MyGame --verify --save after.json
mantis compare before.json after.json
```

![The same tornado in Touchdown before and after a code change. The grain elevator falls in one run and stands in the other, and mantis compare names tick 243](docs/tick-review.webp)

`mantis review` puts both runs side by side on one timeline. `mantis inspect after.json OBJECT --tick 243` shows an object's fields, its last change and the events on that tick. Coding agents get the same tools through the [MCP server](docs/agents.md), so they can build a game, run it and check their own changes. [Connect your client](docs/install.md#connect-an-agent) to try it.

## Use the CLI

To work on the engine itself, build the CLI from the repository root and define a shell function. The guides use this `mantis` command. Run `mantis --help` for every option.

```sh
dotnet build -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis run --project samples/Outpost --verify --expect-complete
```

[Documentation](docs/README.md) · [Samples](samples) · [Changes](docs/changes.md) · [Report a problem](docs/feedback.md) · [Contributing](AGENTS.md) · [Maintainer guide](docs/maintainers.md)

Mantis and its original sample art use the [MIT license](LICENSE). The Crossing also uses [CC0 models](samples/Crossing/ASSETS.md), and so do [The Storm](samples/Storm/ASSETS.md) and [The Metropolis](samples/Metropolis/ASSETS.md). Preserve the [third-party notices](src/Mantis.Native/README.md#third-party-licenses) and [.NET runtime notices](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) when redistributing builds.
