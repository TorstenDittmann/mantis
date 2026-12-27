# Build your own game

Install the .NET 11 SDK. Games can live in their own repositories. The Mantis tool includes the project runtime and templates. Only build trusted C# projects, since a build or run can execute arbitrary project code.

## Install a packaged build

Extract the [developer beta kit](beta-start.md) or place the exact Mantis package in a local directory named `packages`. From a working directory outside the Mantis checkout, install the tool and run a new game.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.14
./tools/mantis --version
./tools/mantis doctor --json
./tools/mantis new Tidepool
./tools/mantis run --project Tidepool --verify --expect-complete
./tools/mantis mcp --project Tidepool
```

Use `tools/mantis.exe` on Windows. The last command starts an MCP server on standard input and output. For the rest of this guide, put the tools directory on your PATH or use the full tool path.

The tool copies its bundled source to a content-specific directory under the game's ignored `obj/mantis` folder. Each project builds its own copy. Deleting generated output is safe between builds. The next `mantis check` restores the SDK. The NuGet cache stays free of build output. An explicit `MANTIS_ROOT` selects a trusted checkout instead. Desktop and web exports still need their .NET runtime packs, and desktop builds download the checksummed wgpu-native libraries.

To create a package from source, run `dotnet pack src/Mantis.Cli -c Release -o artifacts/packages` in the engine repository. This is a local development package. It has no public feed dependency for Mantis itself.

### Choose a starting point

`mantis new` makes the duck rescue below, a small complete game. `--template` makes a plain base for a kind of game instead:

```sh
mantis new MyGame --template third-person
```

| Template | What works from the start |
| --- | --- |
| `duck-rescue` | A small game on a grid, in 2D and 3D. It is the default. |
| `first-person` | Walk, run, jump and look around |
| `third-person` | A character that runs and jumps, with a camera that orbits it and stays out of walls |
| `platformer` | A 2D character that runs and jumps through a level made of letters |
| `top-down` | Walk, aim and shoot, seen from above |
| `driving` | A car with springs, engine and handbrake, with a camera that follows it |

[![The five templates: plain boxes on a grid, and a 2D level](templates.jpg)](../templates)

All but the duck rescue have a title, a pause menu, settings, sound, saving, a sun with shadows in 3D, and controls for keyboard, mouse and controller. There is nothing to win and there are no asset files, only plain shapes to replace. `Game.cs` holds the rules and the picture, and `Menu.cs` the rest. Each README names a first change to try.

### Check setup

`mantis doctor --json` checks SDK selection, template files and the current directory. Use `--project DIR` to select a project explicitly. `ready` covers headless prerequisites. `targets` says what this computer can build. Android needs its .NET workload, and iOS a Mac with Xcode and the workload. `missing` says what to install. The probe runs `dotnet --version` in the launch directory. It does not build, run game code, test package restoration, launch a browser, verify a GPU or invoke a modeler. Use `mantis check` to validate a trusted game. Exit 0 means ready, 1 reports setup problems and 2 means invalid usage. See [feedback and diagnostics](beta-feedback.md).

## Develop against engine source

From the Mantis root, build the command once. This shell function keeps working when you change directories.

```sh
export MANTIS_ROOT="$PWD"
dotnet build src/Mantis.Cli -c Release
mantis() { dotnet "$MANTIS_ROOT/src/Mantis.Cli/bin/Release/net11.0/mantis.dll" "$@"; }
mantis new ../Tidepool --title "Duck Patrol"
cd ../Tidepool
mantis check
mantis run --verify --expect-complete --expect goal.rescued=3 --save before.json
mantis inspect before.json player --tick 15
mantis step --from before.json --tick 15 --by 30
mantis play
```

The starter is a small boat rescue. Move next to each duckling and press Space. Use V to change cameras. The reference replay wins at tick 210. Only the last command needs desktop graphics.

Add `--watch` to `mantis play` to [hot reload](hot-reload.md) edited textures, models, materials and surface shaders without restarting. The game keeps its tick and state. A broken file leaves the last good version on screen.

Use `mantis live` to keep a [browser page](live.md) open that swaps in C# and asset changes while the scene runs, for example while an agent works on the game.

- `Game.cs` defines the game. `Harbor.cs` builds its scene. Replace both to create a different game.
- `Game.csproj` references the C# API and embeds the files in `Assets/`. The generated `Mantis.local.props` points your IDE to the selected SDK. Successful builds with the installed tool refresh unmodified generated hints after an [SDK upgrade](upgrades.md). It is ignored by Git. On another machine, use the installed tool or set `MANTIS_ROOT` to a trusted checkout.
- `mantis` recognizes Game.csproj in the working directory. From another directory use `mantis run --project /path/to/game`. Paths to replays, recordings and exports are relative to the caller. Use `mantis mcp --project /path/to/game` to opt a specific project into the agent server.
- Generated entry points for headless, desktop and browser are under `obj/mantis/`. The CLI refreshes these files and builds the relevant host when needed. Edit the game source. Changes to generated host files are overwritten.

## Review a real change

In Game.cs, change `RescueRange` from 1 to 2. The first press of Space can now rescue the nearest duckling. The diff should be visible at tick 15.

```sh
mantis run --verify --save after.json
mantis compare before.json after.json
mantis capture --from after.json --tick 15 --out rescued.png
mantis export web --out artifacts/current
mantis review before.json after.json --tick 15 --after-png rescued.png --web artifacts/current --out artifacts/review
python3 -m http.server 8080 --bind 127.0.0.1 --directory artifacts/review
```

Exit 1 from compare means behavior changed. The review index always names the latest comparison. Each pinned page carries immutable evidence. The report works without the capture or the web build. For two playable revisions, export the old game before editing and pass its directory as `--before-web`. The player checks the entire recorded state and event stream before you can take over. An incompatible replay stops with the first mismatching tick.

For quick independent trials after a successful build, `mantis run --no-build` reuses that host. Omit this switch after editing.

Without that switch, a command still skips the build when no input or output changed since the last one. It compares the size and time of every game and engine source file, the project files, the environment, the SDK and the Git commit. A project with a custom target, a linked file or a path outside the game folder always runs the build.

`mantis benchmark --headless` measures replay logic, checks the final snapshot after each trial and reports median and 95th percentile times. `mantis benchmark --frames 120 --view 3d` measures native frames. Neither result forecasts performance on other hardware.

## Ship a build

```sh
mantis export desktop --out artifacts/desktop
mantis export desktop --out artifacts/release --target all --archive
mantis export web --out artifacts/site
mantis export android --out artifacts/android
mantis export ios --out artifacts/ios
```

The [phone guide](phones.md) covers the last two.

Without `--target`, a desktop export targets the operating system and architecture running the CLI. It produces a self-contained .NET executable called Desktop (Desktop.exe on Windows), the wgpu-native library and the required notices. With `--target`, one machine exports every listed runtime: `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`, `osx-arm64`, `osx-x64` and `osx`, a universal macOS app for both architectures. `all` exports Windows x64, both Linux targets and all three macOS variants. Each target gets a folder with the matching wgpu-native library, the game's native libraries and its asset packs, and `--archive` adds a `.zip` or `.tar.gz` that keeps executable permissions. macOS targets are `.app` bundles with `Info.plist`, an icon and an ad-hoc signature. The target `xbox-pc` prepares a game for the [Xbox app on PC](shipping.md#xbox-app-on-pc). The [shipping guide](shipping.md) covers names, versions, icons, store SDKs, code signing and notarisation.

The executable is trimmed, so it carries only the parts of the .NET runtime the game uses. The game and engine are also compiled ahead of time, so the first frames do not wait for the JIT compiler. The starter game shows its first frame in about a third of the time, and its executable is about 30 MB instead of 17 MB. Set `<PublishReadyToRun>false</PublishReadyToRun>` in `Game.csproj` for the smaller file. Game code that serializes with reflection, such as `JsonSerializer.Serialize` on an anonymous object, breaks in a trimmed build and in the browser. Use `System.Text.Json.Nodes` or a source-generated `JsonSerializerContext` instead. The build reports such code as a trim warning. Keep the directory together. No SDK or engine checkout is required to play. A compatible graphics driver is still required.

Web exports write [each asset as its own file](assets.md#web-exports), and the scene starts while its sharp textures still load. Desktop exports embed `Assets/` in the game assembly unless the project has [`Assets/packs.json`](assets.md#ship-assets-in-packs). Then the export writes asset packs beside the game instead, and the game starts without decoding every asset first. `--assets embedded`, `--assets packs` or, for the web, `--assets files` overrides the choice. The JSON result reports `assets`.

Web export produces a standalone site with .NET WebAssembly and WebGPU. Add `--player` for [a page that shows only the game](player-page.md), without the replay bar and debug controls. Players need a browser with WebGPU. Serve the folder over HTTPS, or over HTTP from localhost, because browsers only offer WebGPU in a secure context. Add `?replay=1` to watch the reference run or `?tick=45&view=2d` to inspect the first rescue. Each export needs a new output path. The export compiles the game and engine ahead of time to WebAssembly when the `wasm-tools` workload is installed (`dotnet workload install wasm-tools`). On Outpost that made the simulation 7 to 10 times faster and the per-frame scene and submission work several times faster than the IL interpreter. The first compile of a project takes a minute or two, and later exports reuse it. Without the workload the export interprets IL and prints a note on stderr. Pass `--no-aot` for a quick interpreted build, or `--aot` to fail instead of falling back. The JSON result reports `aot`. The page asks the browser for its high-performance GPU on laptops with two. Both targets validate embedded assets and the initial draw lists before publishing. While the page loads, a bar shows the downloaded megabytes of the runtime and game and of the assets that the scene needs to start, then of `core.mpak` for packed exports, and the page checks each file's hash as the runtime would.

A browser can lose the graphics device while a game runs, for example when the driver restarts or its GPU process ends. The page then keeps its last picture, holds the game, opens another device and goes on from the same tick with the same settings and texture levels. This takes as long as building the scene's shaders again. After three losses within a minute it gives up and asks the player to reload. `mantisRenderer.loseDevice()` in the page's console loses the device on purpose. A mesh that [gave up its CPU copy](mesh-memory.md) without a reload function cannot be drawn on the new device. Desktop games cannot do this yet: wgpu-native ends the process at the next submission after a loss.

## API

Use [`mantis audit --project Tidepool --tick 15`](geometry-audit.md) to inspect geometry, diagnose bad normals or find draws with excessive detail without a GPU.

For continuous movement, switch to [CommandGame](commands.md). [Outpost](../samples/Outpost) uses combined analog input, a fixed first-person camera, editable [voxel terrain](voxels.md) and [spatial sound](audio.md). Other optional engine features include [replay checkpoints](checkpoints.md), [profiles and saves](saves.md) and [HUD and menus](ui.md).

The public entry point is `MantisProject.ProjectGame`, a class with a parameterless constructor inheriting `Mantis.Game.Game`. The host constructs and resets the game, reads its authored replay and advances it at 60 ticks per second.

| Member | Responsibility |
| --- | --- |
| `OnReset()` | Initialize all gameplay data, including clocks and random state. `Seed` is available here. |
| `OnTick(GameInput)` | Apply one action and advance the simulation. The first tick is 1. An idle tick receives None. |
| `Emit(new GameEvent(kind, objectId, reason))` | Record an ordered event. Use stable IDs. A non-null reason identifies a rejected action. |
| `State` | Return a new JSON object mapping IDs to their fields. Include everything an agent needs to diagnose a divergence. Keep state construction outside gameplay logic. |
| `IsComplete` and `Succeeded` | Stop the game at a terminal state. Override Succeeded if losing is also terminal. |
| `Replay` | Return a sparse sequence of strictly increasing ticks and actions. The runner supports 36,000 ticks in a single file and 216,000 with `--segments DIR`. |
| `Title` and `ActionLabel` | Name the game and its primary action in the player. |
| `Draw(is3D, aspect, yaw, blend)` | Construct a scene `blend` of the way from the previous tick (0) to the current tick (1). Use radians for yaw. Avoid changing the world. See [smooth motion](#smooth-motion-on-fast-displays). |
| `Output` | Read-only in practice. Hosts set the pixel size of the window, canvas or capture before each `Draw`. Use it for layout, never in `OnTick`. A [lens](screen-shaders.md#size-pixels-by-rows) can size its pixels in rows without it. |
| `Cinematic`, `Orbits` and `ViewerOrbit` | Optional. A cinematic game plays its replay on a loop with no game controls. Set `Orbits` as well to let viewers drag to turn the camera around its target, scroll or pinch to zoom, and double-click or press C to reset. Hosts set `ViewerOrbit` (a `ViewOrbit` of yaw, pitch and zoom) before each `Draw`. Apply it to the camera only, never in `OnTick`. [First Light](../samples/FirstLight) uses it. |
| `SoundFor(GameEvent)` | Optionally return a cached mono clip for a live event. Return null for silence. |

Use arrays and typed fields for hot state. A plain run only asks for a final snapshot. Saving, comparing and verifying runs use full per-tick snapshots. Expose stable object fields for meaningful comparisons across builds. Hidden private state cannot be compared automatically.

A scene contains a camera matrix, clear color, an optional RGBA atlas and ordered mesh batches. Reuse identical mesh and instance arrays for static content. For moving groups, use [a reusable model pose or dynamic instance buffer](gltf.md#reuse-a-pose-for-animation). Replace changed arrays when updating geometry or call `Mesh.MarkVerticesChanged()` after updating vertex data in place. [Skeletal poses](animation.md) do this automatically. See [asset preparation](preparation.md), [asset formats](assets.md), [Breakwater](../samples/Breakwater) and [Starfall](../samples/Starfall).

### Keep ticks the same on every machine

A replay from the desktop repeats in the browser only if every value that a tick keeps has the same bits there. Plain `+`, `-`, `*`, `/` and `MathF.Sqrt` always do. These do not, because they use whatever the processor or the platform's math library offers:

| Avoid in `OnTick` | Use |
| --- | --- |
| `float.Lerp`, `Vector2.Lerp`, `Vector3.Lerp` | `PortableMath.Lerp` |
| `Vector3.Transform` and `TransformNormal` with a `Matrix4x4` | `PortableMath.Transform` and `TransformNormal`. With a `Quaternion` they are fine. |
| `MathF.Sin`, `Cos`, `Atan2`, `Acos`, `Pow`, `Cbrt` and `Quaternion.CreateFromAxisAngle` | [`SeededNoise` or `Easing`](game-feel.md), the angles and poses that [`RigidWorld`](physics.md#rigid-bodies) and [`Perception`](ai.md) report, or a rounded result, such as `MathF.Round(angle * 1024) / 1024`, which rarely lands on two sides of a step |

`Draw` may use any of them, because nothing there reaches the next tick. `mantis run --verify` repeats a run on one machine and cannot find such a difference. Compare a recording with [a run in the browser](testing.md) instead.

### Smooth motion on fast displays

Gameplay always advances at a fixed 60 ticks per second, so replays, recordings and network sessions stay deterministic. Avoid `float.Lerp`, `Vector3.Lerp` and `MultiplyAddEstimate` in `OnTick`: they round once on processors with fused multiply-add and twice in WebAssembly. Write `a + (b - a) * t`, which rounds the same everywhere. The frame rate is separate. While a game runs, desktop play draws at the display's refresh rate and the browser player draws on every `requestAnimationFrame` the device can keep up with. Every frame shows a moment between the last two ticks, so motion is as smooth as the display allows. There is nothing to turn on.

The host passes `blend`, the fraction of a tick elapsed since the last step. A game that ignores it still runs, but its motion only advances 60 times per second. Use it in one of two ways:

- **Motion that follows a clock.** Evaluate it at `TickAt(blend)`, the tick with its fraction. Divide by 60 for seconds. Use this for `Lighting.EyeTime`, animated materials, authored camera tracks, particles and fades. An event that happened on this tick lies up to one tick ahead of the picture, so clamp its age to zero.
- **Simulated motion.** Keep the previous tick's positions, angles or camera in `OnTick`, and blend them with the current ones using `Vector3.Lerp`, `JointPose.Lerp` or, for skeletons, [`SkinPose.Blend`](animation.md#blend-between-ticks). A [`CameraDirector`](cameras.md) does this for you.

```csharp
private Vector3 _boat, _lastBoat;

protected override void OnReset() => _boat = _lastBoat = Start;     // Nothing to blend from yet.

protected override void OnTick(GameInput input)
{
    _lastBoat = _boat;
    // ... move the boat ...
}

public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
{
    var boat = Vector3.Lerp(_lastBoat, _boat, blend);
    float seconds = (float)TickAt(blend) / 60;
    // ... build the scene ...
}
```

Set the previous value to the current one in `OnReset`, and after a teleport, a camera cut or a restored checkpoint, so those jump instead of sliding across the scene. Rules, HUD numbers and anything that appears or disappears can use the current tick.

The picture is up to one tick (16.7 ms) behind the simulation. Paused, finished and pinned views, captures and headless tools draw with a blend of 1, which must show exactly the current tick. `Draw(is3D, aspect, yaw)` is a shorthand for that. Never change gameplay state while drawing. `dotnet run tests/smooth-motion-smoke.cs` checks these rules on the samples in this repository.

For sound, list Ogg Vorbis or WAV recordings in the manifest's `sounds` section and read them with `Assets.Sound(id)`, or generate clips with `SoundClip.Sweep`, `SoundClip.Notes` or mono samples at 24 kHz passed to `new SoundClip(samples)`. Cache them outside the simulation. See [spatial audio](audio.md) for buses, effects and voice priorities. Desktop play uses the operating system's audio service through [Mantis.Platform](../src/Mantis.Platform/README.md) and browser play uses Web Audio after user interaction. Press M to mute. Headless runs, offscreen captures and verification do not require sound output.

## Publish through a shared cache

If a CDN caches files by path across deployments, stage a web export before upload. The helper writes a fresh directory with a root entry page and a content-specific path for the styles, JavaScript and WebAssembly runtime. Pinned tick and replay links stay at the root. So does `assets/`, whose files are named by their content, so builds share those that did not change. Upload just the staged directory. Configure the host to revalidate `index.html` and serve `.wasm` as `application/wasm`.

```sh
dotnet run tools/stage-web.cs -- artifacts/outpost artifacts/outpost-site
```

## Current limits

Sprites share a scene atlas. [Textured glTF scenes](gltf.md) bind separate material images. Check custom .NET dependencies for browser and trimming compatibility. Command games support [remappable bindings](bindings.md). A game with its own simulation and netcode can [own the main loop](game-loop.md) instead. Projects that stream voxel chunks must decide when to make a completed window visible and how to retain local edits. The [multiplayer API](network.md) provides authority, input validation and prediction for projects that implement transport and snapshots. See the [roadmap](https://github.com/users/TorstenDittmann/projects/2) for open work on physics, networking and release qualification.
