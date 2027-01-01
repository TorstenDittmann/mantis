**Profiling and replay checks across the open Mantis roadmap**

The checkout started at `4f5b2786d`. These checks cover work in development. SwiftShader can check behavior here. No minimum device or hardware frame budget follows from these runs.

## Measurements

For [#115](https://github.com/TorstenDittmann/mantis/issues/115), [#128](https://github.com/TorstenDittmann/mantis/issues/128), [#129](https://github.com/TorstenDittmann/mantis/issues/129) and [#130](https://github.com/TorstenDittmann/mantis/issues/130), [desktop profiling](../render-profiling.md) now records the original trace frame, tick, planned stages and submitted queries. Missing timestamps no longer reuse earlier stage times. The benchmark counts distinct source frames after warmup, records the worst tick and separates local light traffic. The hardware reference check rejects mismatched renderer modules. Run `dotnet run tests/hardware-reference.cs` and `dotnet run tests/route-check.cs`. Both passed with synthetic records. Queue writes, physical residency and optional browser timestamps still need separate instrumentation.

For [#118](https://github.com/TorstenDittmann/mantis/issues/118) and [#124](https://github.com/TorstenDittmann/mantis/issues/124), the [First Light route](../../tools/routes/first-light.json) includes the benchmark from tick 1500 through 1740. Run `dotnet run -c Release --project samples/FirstLight/Checks -- tally`. At 1920 × 1080 the sampled CPU estimate was 10,789,597 triangles per frame across passes. A vertex rebuild produces 1,548,288 bytes of hair and 108,192 of cape. Hair guide positions alone take 32,256 bytes. Compare full geometry to GPU expansion on close-ups before changing the default. Measure opaque shading and cascade work separately on hardware.

For [#125](https://github.com/TorstenDittmann/mantis/issues/125), particle scans stop at the written prefix before the pool wraps. The sorted draw clears the previous tail when it shrinks. The new rewind test passed. For [#126](https://github.com/TorstenDittmann/mantis/issues/126), desktop benchmarks now also report deformation counts, culled parts and skin storage. `dotnet run -c Release benchmarks/skin-scaling.cs -- check` produced all 12 CPU digests. Palette upload and reveal costs need a GPU comparison.

## Playback and rendering

Run `mantis run --project samples/NAME --verify` for each sample below. All nine verified on the CPU. First Light intentionally holds on the sunrise.

| Work | Evidence and remaining checks |
| --- | --- |
| SHOW-02 [#312](https://github.com/TorstenDittmann/mantis/issues/312), SHOW-03 [#313](https://github.com/TorstenDittmann/mantis/issues/313), SHOW-07 [#317](https://github.com/TorstenDittmann/mantis/issues/317) | AfterTheRain, Wilderness and Metropolis verified. Record the [three routes](../route-checks.md) on the same adapter and investigate shadow and motion costs. |
| LAND-03 [#283](https://github.com/TorstenDittmann/mantis/issues/283), LAND-06 [#1647](https://github.com/TorstenDittmann/mantis/issues/1647) | Ridgeway verified. `dotnet run -c Release benchmarks/foliage-budget.cs` completed. Check seasonal stalls and browser collection pauses on real devices. |
| WORLD-10 [#554](https://github.com/TorstenDittmann/mantis/issues/554) | Emberdeep verified. The existing [sculpted ground tests](../../tests/Mantis.Tests/SculptedGroundTests.cs) passed, including seams and saved edits. Compare the same edits on WebAssembly. |
| MAT-05 [#560](https://github.com/TorstenDittmann/mantis/issues/560) | `dotnet run -c Release benchmarks/clear-coat.cs` checked 36 combinations of view, roughness and coverage. This is an energy reference for future shader work. Patterned lamps and occluded flares remain open. |
| NEXT-03 [#266](https://github.com/TorstenDittmann/mantis/issues/266), [#123](https://github.com/TorstenDittmann/mantis/issues/123) | `dotnet run tests/temporal-upscale.cs` passed on SwiftShader. [Queue depth](../render-profiling.md#comparing-browser-queue-limits) is selectable for comparison. Keep two as default pending AOT hardware measurements. |
| SCALE-06 [#1648](https://github.com/TorstenDittmann/mantis/issues/1648), [#132](https://github.com/TorstenDittmann/mantis/issues/132) | Spanbreaker and Outpost verified. Compare cold and warm launches through first usable presentation. Offscreen startup excludes presentation. |
| GFX-10 [#1646](https://github.com/TorstenDittmann/mantis/issues/1646), SCALE-07 [#1649](https://github.com/TorstenDittmann/mantis/issues/1649) | Keep secondary camera culling and browser batching opt-in until direct and batched hardware results are paired. Use [resident views](../../benchmarks/resident-views.cs) and [browser WebGPU](../../benchmarks/webgpu.cs). |
| LIT-06 [#1650](https://github.com/TorstenDittmann/mantis/issues/1650), [#128](https://github.com/TorstenDittmann/mantis/issues/128) | Gaslight verified. All three SwiftShader cases passed at 96 × 54 with three measured draws per case. Use [fog cases](../../tests/fog-lights.cs) to check sparse, dense and overflow behavior separately from [Gaslight](../../tests/light-route-smoke.cs). |
| [#131](https://github.com/TorstenDittmann/mantis/issues/131) | The drawable loss check could not open X11. Repeat with a real window, minimize and restore it, then test device loss. |

## Release evidence still needed

The offline `dotnet run tests/release.cs` workflow check passed. For PLAY-10 [#202](https://github.com/TorstenDittmann/mantis/issues/202) and REL-06 [#237](https://github.com/TorstenDittmann/mantis/issues/237), follow the [device procedure](../playability.md#check-a-physical-device) and record agreed performance budgets. For REL-10 [#241](https://github.com/TorstenDittmann/mantis/issues/241), launch signed builds on each Windows and macOS target and verify notarization on macOS. REL-08 [#239](https://github.com/TorstenDittmann/mantis/issues/239) requires the [candidate record](../releases.md#candidate-record) on one revision and release approval. No publication took place.

## Reproduction notes

`dotnet build -c Release --no-restore` and `dotnet test -c Release --no-build` passed on Linux x64 with SDK 11.0.101. The suite passed 2,971 tests and skipped the optional image conversion. That test passed separately with `MANTIS_TEST_PILLOW=1` and the project virtual environment on PATH. The initial build stamp fixtures found an empty sandbox Git directory above the system temporary folder. A writable `TMPDIR` under the checkout's ignored `obj` directory fixed the test environment.

`dotnet run -c Release tests/commands-smoke.cs` verified Outpost commands and archived MCP traces with baked finishes. `mantis benchmark --project samples/Outpost --width 320 --height 180 --quality review --tick 66 --frames 3` ended at tick 69. The newest GPU result belonged to tick 68, with two measured samples each for shadows, opaque geometry and the HUD. No compute sample was present. The renderer ran on SwiftShader.

With Chromium and SwiftShader, `dotnet run tests/resident-views-smoke.cs` matched 17 frames per host. `dotnet run -c Release benchmarks/webgpu.cs -- --quick` matched replay, commands, pixels, recovery and nine resident frames. On Facets at tick 30 the probe counted 533 direct crossings and 21 batched for 512 draws. This short non-AOT run measures call counts only for the purpose of the comparison.

`dotnet run tests/light-route-smoke.cs` matched desktop and browser pixels at all 10,230 floor probes on the nine route frames. Eight of ten draws including the overflow case had desktop GPU samples, with each returned tick checked against its source. The browser had no GPU timestamps. The intentional overflow dropped 1,419,008 light-cluster pairs.

`dotnet run -c Release tests/shader-stalls.cs` passed. Menus, prepared weather, camera turns and antialiasing changes built no shaders during play. The deferred warm-up covered 20 pipelines.
