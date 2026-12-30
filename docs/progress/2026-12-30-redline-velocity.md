# Redline Rally on the browser GPU

[Drive the player](https://calm-dog-d47b.yeet.page/) · [Build guide](../../samples/Redline/README.md#build) · [Previous West Ascent run](2026-12-30-redline-forest.md)

## What changed

1. **Compile the renderer before the drive.** The [opt-in MSBuild target](../../tools/redline-graphics.targets) uses the .NET 11 Mono WebAssembly workload. It compiles Mantis.Gpu, Mantis.Graphics, Mantis.Rendering and System.Private.CoreLib ahead of time. The web host, Redline and other assemblies retain their managed code. The linked module also registers the generated generic instantiations. This keeps a smaller native module than compiling everything. The original full AOT experiment blocked during the first `PrepareLook` in Edge. Compiling just the three graphics assemblies failed to link because the allocation and runtime helpers require CoreLib. The mixed build passed first launch, the three Mount Hood starts and a complete stage.
2. **Send commands together.** The [browser bindings](../../src/Mantis.Gpu/Native/Gpu.cs) copy the render state and direct, indexed and indirect draws into a reusable 16 KiB array. The [WebGPU import](../../src/Mantis.Gpu/Browser/gpu.js) reads a whole run on the JavaScript thread. Immediate viewport and scissor commands, changing passes, capacity limits and releasing referenced handles flush the queue. Pending shaders still suppress draws and mark held frames. After WebAssembly memory grows, the decoder refreshes its typed view. [Resource lookups](../../src/Mantis.Gpu/Api.Objects.cs) use reusable integer slots on the single browser graphics thread. The native device still uses GC handles and calls the native API directly.
3. **Upload fewer trees when one changes detail.** The [distant forest](../../samples/Redline/Timberline.cs) packs stable crowns separately from trees changing between a full model and a silhouette. A moving threshold can now repack a much smaller buffer. This can add one batch. The tree placement, shadow settings, range, material detail, mirrors, audio queue and driving rules are unchanged.

## Investigating the 142.5 ms gap

The previous player recorded that gap at 2,209.94 m in West Ascent. The audio worklet later reported a 24 ms shortage in the same one-second sampling window. The trace from that release recorded elapsed time and position, without the call stack or separate pass timings for that frame. We cannot assign it a single cause retroactively.

- No timing gate or whole 100 m road section normally changes at that position. The driver uses a moving look-ahead window. Replays did not repeat a 142 ms pause at 2,210 m.
- On the previous player, a diagnostic run to 2.55 km found an 82.1 ms gap at 2,184.68 m. That draw took 73.1 ms with 48.8 ms recorded in shadow submission. Simulation and other work before drawing took 1.3 ms. On the optimized interpreter build the slowest draw in the 2,150–2,250 m window was 23.2 ms.
- The old and optimized interpreter builds also showed long draws at profile frames 993 and 1,001 at different road positions. Full and minor collection counts held steady across both in the new trace. Changing the runtime compilation thresholds did not remove the repeat at frame 993. The instrumented page measured no synchronous WebAssembly module or instance construction during either draw. Those settings and temporary probes are excluded from the release.
- A separate 2,550 m mixed AOT run before packaging reached 93.09 observed FPS with a 17.7 ms p95. Its slowest gap in the 2,200–2,300 m section was 23.2 ms. Its worst gap overall was 77.7 ms at 119 m. This was a diagnostic run while other checks were active. Use the isolated complete route below for the main comparison.

The [stage benchmark](../../benchmarks/redline-stage.cs) now accepts `--metres=2550`. The optional `--profile` mode records CPU samples every tenth observation and additionally on gaps above 40 ms. Samples include the time spent inside the game draw, command submission, individual render passes, shadow redraws, upload bytes and cumulative .NET allocation and collection counters. These counters help distinguish ordinary pressure from a collection during a hitch. Profiling adds cost and is disabled in the full timing run.

## Full 13,635 m West Ascent results

Hardware WebGPU in Edge 159.0.4402.78 on NVIDIA Blackwell. Both local tests used High, a fixed 1920 × 1080 scene, Casual, cockpit, Lynx RS and audio. The virtual gamepad followed the route at the game's usual rate. The new player reached the finish in 403.53 s of measured driving. It recorded 0 contacts and 0 recoveries.

| Metric | Previous release | Mixed AOT |
| --- | ---: | ---: |
| Observed frames per second | 49.90 | 87.89 |
| Renderer submissions per second | 49.9 | 87.89 |
| Median gap | 19.2 ms | 8.5 ms |
| 95th percentile gap | 29 ms | 23.9 ms |
| 99th percentile gap | 34.2 ms | 33.1 ms |
| Worst gap | 142.5 ms | 167.7 ms |
| Worst in the 2,200–2,300 m section | 142.5 ms | 51.8 ms |
| Gaps within 16.67 ms | 18.9% | 84.6% |
| Gaps longer than 33.33 ms | 262 | 341 |
| Gaps longer than 100 ms | 3 | 7 |
| Sections with a gap over 50 ms | 12 | 45 |
| Audio underruns | 1 | 4 |
| Local menu ready | 31.57 s | 23.48 s |
| Full-size textures at GO | 46/46 | 44/46 |
| Full-size textures at the finish | 46/46 | 46/46 |

Observed FPS rose 76.1% across these two complete drives. The benchmark counted 35,467 renderer frame observations in the new run. It measures renderer changes sampled by browser callbacks, including scheduling gaps. It cannot establish actual presentation times or GPU execution times. The worst gap in the new run occurred around 13,486 m. In the previously affected section it occurred at 2,240.56 m. There were 0 intervals with a held frame. The average clears 60 FPS, but some frames still exceed the budget. This is one machine, one browser version and one complete run per build.

| Station (m) | Previous interval FPS | New interval FPS | New audio shortages in interval | WASM capacity (MiB) |
| ---: | ---: | ---: | ---: | ---: |
| 1,000 | 49.73 | 88.20 | 0 | 343.5 |
| 2,000 | 51.39 | 92.78 | 0 | 343.5 |
| 3,000 | 51.52 | 88.38 | 0 | 343.5 |
| 4,000 | 49.22 | 87.39 | 0 | 343.5 |
| 5,000 | 47.84 | 85.94 | 0 | 343.5 |
| 6,000 | 50.07 | 88.23 | 0 | 343.5 |
| 7,001 | 51.62 | 86.25 | 2 | 343.5 |
| 8,001 | 50.68 | 88.41 | 0 | 343.5 |
| 9,000 | 49.32 | 89.63 | 0 | 343.5 |
| 10,000 | 49.11 | 88.21 | 1 | 343.5 |
| 11,001 | 49.95 | 89.89 | 0 | 343.5 |
| 12,000 | 49.70 | 86.22 | 0 | 343.5 |
| 13,000 | 49.38 | 85.23 | 0 | 343.5 |
| 13,635 | 48.71 | 84.37 | 1 | 343.5 |

Intervals end at the first observation past a kilometre marker or the finish. Memory is WebAssembly heap capacity at that checkpoint, excluding GPU memory and other browser allocations. The worklet supplied all 3,328 missing frames during the run.

Hitches remain the limiting factor. Gaps over 33.33 ms were less frequent as a proportion of frames (1.30% to 0.96%) but happened more often during a drive of the same length. Seven exceeded 100 ms. The four mixer shortage reports totalled 69.3 ms at 48 kHz, compared to 24 ms previously. They occurred at the 6,511, 6,887, 9,715 and 13,505 m sampling points. The fallback blends recent audio and can be noticeable even when it supplies every sample. The worst hitch, 167.7 ms at 13,486 m, coincided with the last shortage. A high average frame rate alone does not guarantee smooth motion.

## Separate CPU and switch tests

The initial profile through 2.55 km averaged 15.32 ms CPU submission time, about 324 draw calls and 156 kB of uploads per sampled frame. With the browser command queue, object slots and split tree buffer, still running the interpreter, that measured 11.68 ms, about 323 calls and 105 kB. These diagnostic runs used extra instrumentation and overlapped some other work. The figures indicate the scale of the CPU cost. They cannot isolate the exact savings of any one change.

In a separate mixed AOT run to 2,550 m, 615 CPU samples averaged 3.51 ms for submission and 6.04 ms inside the game draw. The shadow pass averaged 0.49 ms. The benchmark includes 33 samples from gaps over 40 ms, so slow frames can be overrepresented. The largest measured gap in the 2,200–2,300 m section was 60 ms in that diagnostic run. In 26 of those 33 long intervals the observed draw took less than half the gap. At 1,545 m the gap was 122.4 ms with an 8.5 ms draw. At 2,249 m it was 60 ms with 55.3 ms inside the draw and 0.3 ms of shadow submission. The managed collection counters were unchanged from the preceding samples at both locations. The next useful trace would separate callback delay, GPU queue backpressure, simulation, audio mixing and scene assembly. Avoid inferring GPU execution time from CPU submission.

The switch test measures main-thread draw duration. Browser scheduling and presentation can add to it. In 45 changes the worst draw took 24 ms, including maxima of 24 ms across 31 camera changes, 17 ms across 5 car changes and 20.2 ms across 9 stage changes. It recorded 0 held draws and 1 underrun. This occurred on a car change. Camera and stage selection had zero shortages. The fallback covered all 512 missing audio frames. The three separate guardrail tests recorded a maximum of 25 ms with 0 held draws and 0 underruns.

## Release and compatibility

The published browser player uses adaptive resolution. A fresh desktop Edge test on yeet.page reached the menu in 29.91 s, compared with 37.48 s for the previous version on this connection. It had 29/46 full-size textures applied at the menu, down from 39/46. All 46 arrived with no misses before the end of the tour. This is one network sample per release. On a slow connection the larger native module can increase startup time.

The desktop test drove the opening of all three Mount Hood routes, switched views, used the garage, inspected the map and paused and resumed. There were no page errors, audio underruns or missing frames at the mixer in this tour. The previous tour needed 72 ms of fallback. The probe checked nonzero samples and the queue counters. It cannot verify output at the speakers. In 844 × 390 landscape touch emulation, the route selector, camera, HUD pause and resume worked. No phone GPU was tested.

The application is 55,848,039 bytes in 188 files, up from 44,896,443. The ZIP grew from 38,014,965 to 41,345,346 bytes. Every extracted file was checked against the export. The extracted player was used for the full benchmark and publication. SHA-256 `AEA611A31D61C41CC207C93C32D44AFABDF6C51458A481CE1A1A358D6D7C6285`.

## Verification

- Release build completed with zero warnings and errors. All 2,839 tests passed with the optional Pillow test enabled.
- [Render command check](../../tests/render-commands-smoke.cs) passed in Edge. It exercises all seven commands, an offset greater than 4 GiB, signed base vertex, zero and four dynamic offsets, pending shader suppression and successful drawing after growing WebAssembly memory.
- [Resident rendering](../../tests/resident-smoke.cs) matched ordinary, CPU and GPU-compacted draws pixel for pixel across nine frames on each of the native and browser paths.
- Redline smoke, audio, worklet, physics and rendering checks passed. The audit covered 210 High views, 30 cockpit mirror views, all five cars, all six stages, 360 matching states under graphics changes and the same 41/39/41 tree positions across detail levels on the three Mount Hood stages.

## Reproduce

Follow the [build guide](../../samples/Redline/README.md#build). The mixed build uses the .NET SDK 11.0.101 Mono browser toolchain and its internal MSBuild items. The plain `--no-aot` player remains available. Check the generated `driver-gen.c` registrations and verify startup before moving the mixed build to another SDK. Keep `WasmStripILAfterAOT=false` and the custom targets scoped to this export. A PowerShell example follows.

```powershell
dotnet build -c Release
& {
    $targets = $env:CustomAfterMicrosoftCommonTargets
    $strip = $env:WasmStripILAfterAOT
    try {
        $env:CustomAfterMicrosoftCommonTargets = (Resolve-Path tools/redline-graphics.targets).Path
        $env:WasmStripILAfterAOT = 'false'
        dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Redline --player --aot --out artifacts/redline-web
        if ($LASTEXITCODE) { throw 'Web export failed' }
    } finally {
        $env:CustomAfterMicrosoftCommonTargets = $targets
        $env:WasmStripILAfterAOT = $strip
    }
}
dotnet run -c Release tools/redline-prewarm.cs -- artifacts/redline-web
dotnet run -c Release tests/render-commands-smoke.cs -- artifacts/redline-web
dotnet run -c Release tests/resident-smoke.cs
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio --west --progress
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete --garage --impacts
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio --west --profile --metres=2550
```
