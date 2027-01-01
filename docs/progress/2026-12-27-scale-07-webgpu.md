**SCALE-07 · WebAssembly calls to browser WebGPU**

[Issue #1649](https://github.com/TorstenDittmann/mantis/issues/1649) · [Issue measurements](https://github.com/TorstenDittmann/mantis/issues/1649#issuecomment-8128272355) · [Benchmark](../../benchmarks/webgpu.cs) · [Encoder](../../benchmarks/WebGpu/RenderBatch.cs) · [Replay](../../benchmarks/WebGpu/replay.js)

Normal exports keep the direct imports. The experiment builds a second Release export with a reusable 4 KiB command buffer and serves its decoder only on the benchmark site. It copies dynamic offsets before the caller's stack unwinds. A full buffer, pass change, end, resource release, indirect draw or unbatched state change flushes pending commands synchronously. The decoder reuses the existing pipeline and draw handlers.

## Reproduce

Build with `dotnet build -c Release`, then run `dotnet run -c Release benchmarks/webgpu.cs` with `CHROMIUM_PATH` set to Chromium. Use `-- --quick` for correctness or `-- --aot` to repeat with the wasm-tools workload. The default uses SwiftShader. Pass `-- --hardware` to let Chromium select the adapter and reject a reported software device. Repeat with `-- --hardware --batch-first` to reverse the order. Keep the export mode fixed across each pair.

The [grid](../../tests/low-poly-game.cs) shows 512 objects and 7,168 triangles at both tick 30 and tick 60. [Fir Hollow](../../tests/low-poly-grove.cs) at tick 60 has 27 draws, 65,493 triangles and six passes covering shadows, depth, occlusion, opaque shading and grading.

## Method

Chromium 156.0.8078.79, Debian 13, AMD EPYC 9V74 with four CPUs available, SwiftShader, .NET 11.0.101 Release interpreted WebAssembly, capture mode, review quality at 320 × 180. Each page redraws a fixed tick on animation callbacks with the existing two-frame cap. After 30 submitted warmup frames, the next 120 submitted frames supply nearest-rank median, p95 and p99. Intervals run from one accepted draw start to the next. Skips count callbacks that saw a full queue. CPU time is [submissionMs](../render-profiling.md#browser), including encoding, decoding and submission. Managed bytes cover the recording thread during the draw.

A [separate page](../../benchmarks/WebGpu/probe.js) counts calls to the mantis-gpu module by operation and measures the command payload. Direct imports have no batch payload. After three warmups, timestamp queries measure the span from the start of the first pass to the end of the last for 12 frames. They resolve in the same command buffer and are read after the run. Software timestamps and frame intervals reflect CPU contention on this machine.

## Paired results

Direct first. Times in ms are median / p95 / p99. The last column is the median of the separate timestamp samples. Allocations are median managed bytes. Each batch also creates one JavaScript typed-array view over the payload. The total payload can exceed 4 KiB because the encoder reuses the same storage.

| Scene | Path | Crossings | Batch bytes | Allocations | CPU | Interval | Skips | GPU |
| --- | --- | ---: | ---: | ---: | --- | --- | ---: | ---: |
| Grid, 512 draws | Direct | 533 | 0 | 664 | 5.1 / 10.3 / 14.9 | 16.7 / 24.2 / 82.8 | 9 | 14.42 |
| Grid, 512 draws | Batch | 21 | 12,364 | 664 | 4.5 / 10.5 / 18.9 | 16.7 / 22.6 / 49.0 | 6 | 11.16 |
| Grid, 2 draws | Direct | 23 | 0 | 696 | 1.2 / 4.2 / 9.3 | 16.7 / 25.3 / 32.8 | 6 | 13.21 |
| Grid, 2 draws | Batch | 18 | 124 | 696 | 1.1 / 4.6 / 8.9 | 16.7 / 18.7 / 31.9 | 2 | 5.52 |
| Fir Hollow | Direct | 98 | 0 | 880 | 2.8 / 14.0 / 28.8 | 733.5 / 901.7 / 935.2 | 5,327 | 846.06 |
| Fir Hollow | Batch | 47 | 1,164 | 976 | 2.8 / 9.6 / 21.5 | 699.8 / 833.4 / 950.0 | 4,492 | 781.00 |

Both grid cases set one pipeline and four groups. Those calls plus 512 or two indexed draws became five or two batch calls respectively. Fir Hollow replaced six pipeline changes, 27 group binds, 24 indexed draws and three plain draws with nine batch calls. The remaining imports include vertex and index buffer changes, pass boundaries, resource management and submission. Each measured frame used one queue submission.

The initial export of bf8023c7d measured 7.2, 1.2 and 4.3 ms median CPU respectively. Other work overlapped that exploratory run. The table uses fresh direct and experimental exports with identical profiling, after other builds and tests finished. The 512-draw median improved by 0.6 ms but p99 rose by 4 ms. Grouping geometry had a much larger effect. Fir Hollow's median CPU was unchanged. One pair on software rendering cannot establish a reliable win on hardware. Keep the benchmark and repeat with hardware and AOT before enabling batching.

## Correctness

The full run and the reversed-order `--quick --batch-first` check matched CPU replay snapshots, draw counts, ordered render commands including dynamic offsets, and pixels for each pair. The many-draw grid crossed the chunk boundary several times and recovered the same picture and state after device loss. All nine [resident fixture](../../tests/resident-fixture.cs) frames matched across direct and batched imports, including indexed indirect draws after compute, replacement, removal, eviction and re-entry.

`dotnet run tests/low-poly-smoke.cs` passed on desktop Vulkan and browser WebGPU with SwiftShader. Outpost verified and completed at tick 270. AOT, physical GPUs and other browsers remain untested.

Release built without warnings. All 2,838 tests passed with `MANTIS_TEST_PILLOW=1 dotnet test -c Release --no-build` using a temporary folder under the worktree. The sandbox's default temporary directory had an empty parent Git directory, which caused 11 build-stamp failures on the first run. The roadmap check passed.
