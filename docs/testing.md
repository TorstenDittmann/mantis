# Testing Mantis

Use the [maintainer guide](maintainers.md#select-tests-by-change) to choose additional checks. To validate links and handoff names in the [roadmap](https://github.com/users/TorstenDittmann/projects/2) documents, run `dotnet run tools/roadmap.cs -- --check`.

## Correctness

Build from the repository root with the .NET 11 SDK. The core simulation has no native dependencies. Building only the CLI works without the optional visual projects.

```sh
dotnet build -c Release
dotnet test -c Release --no-build
```

The unit suite compares the replay of [the Locked Gate](../samples/LockedGate) against an independent expected state at every tick. It exercises presentation clocks at 24, 30, 60, 90, 144 and 240 Hz, delayed opening, takeover, reset, invalid recordings, trace validation, MCP, immutable reviews and local geometry updates. The desktop and browser share the verification code in [GameSession](../src/Mantis.Game/GameSession.cs). It checks every recorded input, resulting state and ordered event before seeking. Comparisons can still inspect two historical recordings even when the current game no longer reproduces one.

### Additional headless checks

Run the following from a Release build. The historical projects compile in temporary directories. Relay starts short-lived processes on loopback. The game-loop test isolates live saves from the MCP session.

```sh
dotnet run tests/compatibility-smoke.cs
dotnet run tests/relay-smoke.cs
dotnet run tests/secure-relay-smoke.cs
dotnet run tests/game-loop-smoke.cs
dotnet run tests/iteration-budget.cs
dotnet run tests/reproducibility.cs
```

Read the [compatibility contracts](compatibility.md), [authority and prediction guide](network.md) and [Starfall replay instructions](../samples/Starfall). The [physics suite](physics.md) also runs against the .NET desktop runtimes in the unit test matrix.

### Private network deployment

The optional [PrivateRelay deployment](../samples/PrivateRelay) requires Linux, a local Docker daemon, .NET 11 and the pinned .NET runtime image. Use `dotnet run tests/private-relay-smoke.cs`. It creates a temporary internal bridge with no published ports. The final JSON line contains the admission, queue, disconnect and certificate rotation results. Single-player tests and ordinary builds have no Docker dependency.

## Installed SDK

```sh
dotnet pack src/Mantis.Cli -c Release --no-build -o artifacts/packages
dotnet run tests/sdk-smoke.cs -- artifacts/packages --desktop --web
```

The test installs the tool from an isolated local feed, removes the feed, creates and edits a game in a fresh directory, and checks which engine the game restored. The export flags also check entry points and license files. Omit both flags for the headless workflow. To exercise an older package and interrupted build on Linux, follow the [upgrade procedure](upgrades.md) and run `dotnet run tests/sdk-upgrade.cs -- artifacts/packages` from a Git clone that includes the previous revision.

## Independent games

```sh
dotnet run tests/project-smoke.cs
dotnet run tests/examples-smoke.cs
dotnet run tests/commands-smoke.cs
dotnet run tests/trace-soak.cs
dotnet run tests/agent-iteration-smoke.cs
dotnet run tests/agent-cancel-smoke.cs  # Linux
```

The first test creates an independent project outside the engine tree, embeds a model, changes the rescue radius in C#, compares two traces and checks that a missing asset prevents export. The second replays the showcase games through their own headless executables. It checks the breach, guard stuns, extraction, power-ups, enemy waves and victory conditions. The command test records Outpost through MCP, checks a jump, compares a single file with an archive, and uses an alternate input to cut ice and trigger a rejection. The soak test generates 216,000 commands, verifies two runs and inspects both an active object and a quiet one near the end. It reports elapsed times and archive size. The iteration test keeps a single MCP process open across a C# compile failure and a repaired game, then checks the previous trace. The Linux cancellation test checks for surviving build processes in `/proc` and races two project-bound agents using different seeds. All six tests run without a display.

Linux, macOS and Windows CI build the solution and run the unit tests. The macOS and Windows jobs also verify a headless Outpost run and package its desktop player. These jobs do not qualify hardware graphics drivers.

## Visual checks without hardware acceleration

Follow the [native smoke test setup](../tests/native-ci.md) for Mesa Lavapipe and Xvfb. Rebuild the complete solution before running visual tests so both the application and test are using the same revision.

```sh
dotnet run tests/native-smoke.cs
dotnet run tests/sequence-smoke.cs
dotnet run tests/commands-smoke.cs -- --visual
dotnet run tests/command-native-smoke.cs
```

Software renderers are slow at anisotropic filtering. A room full of stone with several filtered maps can take minutes per picture. Set `MANTIS_ANISOTROPY=1` to cap the filter for pictures that only judge light and shape. Values from 1 to 16 are valid, and pictures taken with different values differ.

The native check reads back both views, checks the key and gate regions and verifies a repeat capture and its receipt. It also plays the room using keyboard events in a private virtual display and measures the bytes uploaded when the wall in [Breach](../samples/Breach) falls.

To check browser review, provide a Chrome or Chromium executable via `CHROMIUM_PATH`, or let the first run download Playwright's Chromium. On a Linux system with several graphics adapters, explicitly choose Lavapipe as shown in [the graphics guide](../src/Mantis.Native/README.md). The browser tests start Chromium with software WebGPU (SwiftShader) and a Vulkan compositor through the [test support library](../tests/Support). Headless Chromium loses the WebGPU device on a configured canvas without that compositor. Software rendering presents slowly, so tests that need many frames or exact pixels open pages with `capture=1`: the page draws offscreen and `await window.mantisRenderer.png()` returns the last frame.

Browser tests are single-file C# scripts that run with `dotnet run tests/<name>.cs`. They need only the .NET SDK.

```sh
dotnet run tests/web-smoke.cs
dotnet run tests/project-web-smoke.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Crossing --out artifacts/crossing
dotnet run tests/crossing-smoke.cs -- artifacts/crossing
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Outpost --out artifacts/outpost
dotnet run tools/stage-web.cs -- artifacts/outpost artifacts/outpost-site
dotnet run tests/command-web-smoke.cs -- artifacts/outpost-site
dotnet run tests/playability-smoke.cs  # Linux with Xvfb, xauth and xrdb
dotnet run tests/profile-smoke.cs
dotnet run tests/geometry-smoke.cs
dotnet run tests/framegraph-smoke.cs
dotnet run tests/environment-smoke.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Ornithopter --out artifacts/ornithopter
dotnet run tests/ornithopter-smoke.cs -- artifacts/ornithopter
dotnet run tests/local-lights-smoke.cs
dotnet run tests/many-lights-smoke.cs
dotnet run tests/area-lights-smoke.cs
dotnet run tests/coat-pattern-flare-smoke.cs
dotnet run tests/air-shadows-smoke.cs
dotnet run tests/clouds-smoke.cs
dotnet run tests/storm-effects-smoke.cs
dotnet run tests/snow-tracks-smoke.cs
dotnet run tests/shadow-pool-smoke.cs
dotnet run tests/light-route-smoke.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Lamplighter --out artifacts/lamplighter
dotnet run tests/lamplighter-smoke.cs -- artifacts/lamplighter
dotnet run tests/hdr-smoke.cs
dotnet run tests/bloom-smoke.cs
dotnet run tests/temporal-smoke.cs
dotnet run tests/reflections-smoke.cs
dotnet run tests/live-reflections-smoke.cs
dotnet run tests/effects-smoke.cs
dotnet run tests/pipeline-cache-smoke.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Clerestory --out artifacts/clerestory
dotnet run tests/clerestory-smoke.cs -- artifacts/clerestory
dotnet run tests/pbr-smoke.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Foundry --out artifacts/foundry
dotnet run tests/foundry-smoke.cs -- artifacts/foundry
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Glasshouse --out artifacts/glasshouse
dotnet run tests/glasshouse-smoke.cs -- artifacts/glasshouse
dotnet run tests/pelagic-smoke.cs
dotnet run tests/physics-web-smoke.cs
```

To compare fixed desktop frames, see [hardware references](hardware-references.md). To find the first frame or pass a revision changed along a showcase route, see [route checks](route-checks.md). The software job also captures the standalone player twice and checks every RGBA value.

The [HDR fixture](hdr.md#verify-the-result) checks exposure, linear blending, the tone curve, tint, transfer to sRGB, unchanged HUD pixels and the RGBA8 path with HDR off. [Clerestory](../samples/Clerestory) varies exposure through a 16-second camera loop.

The [material probe](materials.md#verify-the-shader) checks two light directions over a grid of twenty material swatches on both backends. The [Foundry browser test](../tests/foundry-smoke.cs) verifies the moving light against the same camera and material layout throughout a 720-tick replay.

The [frame graph fixture](../tests/framegraph-fixture.cs) compares pixels, draw and triangle counts, depth, blending, tint and attachment lifetimes across resizes and feature changes on both hosts. The [Glasshouse test](../tests/glasshouse-smoke.cs) checks a 960-tick CPU replay, pinned frames, the untinted viewfinder and browser playback. Pass `--url https://…/` in place of a directory to verify a published build.

The Pelagic test verifies a 1,440-tick loop and compares three poses rendered in software Vulkan and in the browser. It checks a rewind and a cold capture to detect stale vertices. Use the [animation guide](animation.md) to reproduce individual poses.

The first script runs the real MCP process on a copy of the Locked Gate. It records a trace, doubles the delay of the gate in the source and records another, checks a pinned report with no web build, takes native captures and exports the playable room. A temporary loopback server serves the agent artifacts from a subpath. Chromium uses software WebGPU to inspect tick 165, change camera, take over, reach the exit, play the standalone build and restart. A missing renderer or browser fails the check.

The second script launches an MCP server bound to a generated game, exports it, checks both browser cameras, tests sound and takes over a verified replay in Chromium with the browser offline after loading. It corrupts a previous idle tick to confirm the browser rejects incorrect replay data.

The Outpost checks compare command traces, test takeover and exercise keyboard, mouse and virtual or simulated controller input. The profile and geometry tests use both native and web hosts. They test backup recovery after a corrupt save and buffer retirement after geometry changes.

## Performance

Use Release mode. The [CLI setup](../README.md#use-the-cli) defines the `mantis` shell function used below.

### Editing games

Use [the iteration benchmark](iteration.md) to measure project creation, the first build, a no-op rebuild, a warm C# edit, asset preparation and inspection late in an hour-long recording. Compare runner-compatible reports independently of the simulation timings below.

### Simulation

```sh
dotnet run -c Release --project benchmarks/Mantis.Benchmarks -- --actors 100
dotnet run -c Release --project benchmarks/Mantis.Benchmarks -- --actors 1000
```

The benchmark seeds 10,000 solid tiles across 16 × 16 chunks and moves point actors against the grid. Actors wrap at world edges and ignore each other. A separate 3,600-tick pass checks the ordered collision counts and final positions and headings against known hashes. Quick mode warms up for 0.1 seconds and measures three 0.1-second runs. It is useful for checking that the benchmark works. Shared machines can easily show more than 5% run-to-run variance.

This CPU benchmark identifies the benchmark and core assemblies with `buildId` and `coreBuildId`. It reports the source commit in `sourceRevision` when known. The throughput comparison permits different builds. Process memory is informational. An unavailable `peakWorkingSetBytes` is null with a `peakWorkingSetReason`. For renderer modules and GPU transfers use a [project benchmark](render-profiling.md).

Use a dedicated runner with fixed affinity, power settings and runtime for performance decisions. On Linux, replace CPU 0 in these examples with an available core. Each full run warms up for ten seconds and measures five one-minute trials.

```sh
taskset -c 0 dotnet benchmarks/Mantis.Benchmarks/bin/Release/net11.0/Mantis.Benchmarks.dll --full > baseline.json
taskset -c 0 dotnet benchmarks/Mantis.Benchmarks/bin/Release/net11.0/Mantis.Benchmarks.dll --full --baseline baseline.json > candidate.json
```

Use the same actor count and timing mode in both commands. Baselines require compatible runner details, runtime, configuration and correctness data. A drop in median ticks per second above 5%, or a result below 6,000 ticks per second with 100 actors, exits 1 when comparing. Invalid or incompatible baselines exit 2. Rerun both revisions on the same runner before drawing conclusions. The histogram uses 10 ns bins capped at 1 ms. Allocation counts cover the simulation thread in the timed loop.

### Rendering

```sh
mantis benchmark --project samples/LockedGate --view 2d --frames 240
mantis benchmark --project samples/Breach --frames 120
```

The desktop benchmark renders offscreen, waits for device completion and reports the first frame separately, then warms another five frames before sampling. The result includes p95 and p99 frame times, draw calls, uploaded bytes, peak working set, driver and build. The scene time includes simulation and draw-list preparation. The wall of Breach falls at tick 60 with a fixed camera, so `totalUploadBytes` is the cost of that one edit. Set `Scale` in [its source](../samples/Breach/Game.cs) to measure a larger forest.

A shared Linux VM running Lavapipe produced the following sample observations at 800 × 450 over 12 frames per scale. They demonstrate how the visible set and size of the edit change as the scene grows. Absolute timings include software rendering and VM scheduling.

| Scale | Visible / total chunks | Total instances after breach | Edit upload | Peak process memory |
| ---: | ---: | ---: | ---: | ---: |
| 1 | 7 / 9 | 2,735 | 53,040 B | 110 MiB |
| 2 | 13 / 25 | 6,875 | 53,040 B | 114 MiB |
| 4 | 23 / 81 | 21,521 | 53,040 B | 128 MiB |
| 8 | 23 / 289 | 75,794 | 53,040 B | 138 MiB |

For projects, see [render profiling](render-profiling.md) for named presets, native pass means and browser timer availability. The [world benchmark](world-budgets.md) tracks streaming and repeated edits separately.

The hardware targets remain provisional. For native 1080p, check p95 at 8.33 ms and p99 at 16.67 ms. Use a physical GPU and record the adapter, driver and power settings. Track browser load times and frame pacing separately from desktop timings. The web exporter reports output bytes and publish time. The browser marks `mantis-ready` and the browser smoke test reports decoded resource bytes and elapsed time to readiness.


## Cinematic regression checks

The Crossing has three independent checks. `tests/examples-smoke.cs` verifies the jump, landing, debris motion and final arrival in a headless trace. `tests/sequence-smoke.cs` records through MCP and compares PNGs immediately before and after the flash. `tests/crossing-smoke.py` checks a pinned frame and autoplay, a canvas that fills the viewport, hidden controls, WebGPU errors and WebAssembly response types. It accepts either a static export directory or its public URL.

For timing, run `mantis benchmark --project samples/Crossing --headless` separately from `mantis benchmark --project samples/Crossing --frames 120`. The first measures 51 replays after warmup and excludes asset preflight, graphics and serialization. The second submits actual graphics work and waits on the offscreen device. Report the driver, viewport and sampling settings alongside the result.
