# Mantis

A C# game engine for developers and coding agents. Run a game on a CPU, inspect a specific tick, and turn the run into a playable browser review. No editor or launcher is required.

![The Locked Gate, rendered with SDL_GPU and Mesa Lavapipe](docs/locked-gate.png)

The prototype includes a fixed-step simulation, native 2D and 3D rendering, WebGL 2 export, a CLI, and a local MCP server. **The Locked Gate** exercises the same game rules in all three hosts. **The Breach** tests a local edit in a larger native 3D scene. These are built-in samples. There is no general project importer or editor yet.

## Play or test

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the repository root, run the headless test without a display, graphics driver, SDL or audio device.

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

## Build with an agent

Start `mantis mcp` from a trusted checkout and connect an MCP client over stdio. The server exposes seven tools for simulation, inspection, comparison, capture, review, export and benchmarking. [Configuration and an end-to-end example](docs/agents.md) cover the protocol, trace format, file locations, build requirements and status codes.

## Try a larger scene

```sh
mantis play breach --scale 2
mantis benchmark breach --scale 4 --frames 120
```

Press **B** to break the wall. Its collision and visible blocks change together. Only the affected chunk needs a new instance buffer. The [breach sample](samples/Mantis.Breach/README.md) documents the chunk sizes, frustum culling and scope of collision detection.

![The central wall after the breach](docs/breach.png)

## Develop

- [Mantis.Core](src/Mantis.Core) owns tick pacing, replay and reusable event storage. [The sample game](samples/Mantis.LockedGate) defines movement, collision, timing and inventory.
- [Mantis.Rendering](src/Mantis.Rendering) defines indexed meshes, transforms, batches and an RGBA atlas. [The room view](samples/Mantis.LockedGate.View) builds its pixel art and low-poly geometry in C#.
- [Mantis.Sdl](src/Mantis.Sdl) submits native draw calls. [Mantis.Web](src/Mantis.Web) uses the same scene data through WebAssembly and a direct WebGL 2 adapter. The optional web project is published separately from the desktop solution.
- [Testing and performance](docs/testing.md) covers correctness checks, visual tests and benchmark interpretation.

```sh
dotnet test -c Release
dotnet run -c Release --project benchmarks/Mantis.Benchmarks -- --actors 100
```

## License

Mantis is [MIT licensed](LICENSE). The native host uses [SDL3-CS and SDL under the zlib license](src/Mantis.Sdl/README.md#third-party-licenses). The web build uses the [.NET runtime](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT). Preserve the applicable runtime and dependency notices when redistributing binaries.
