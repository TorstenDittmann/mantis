**Redline Rally — wet glass, section streaming and browser pacing**

User-directed sample continuation on `codex/redline-performance-realism`, no roadmap issue. The [rendering changes](https://github.com/TorstenDittmann/mantis/commit/5cb1c29d4f19c26c69f57ed770f36c1a2ec638e6) follow [the first performance pass](2026-12-28-redline-performance.md). These are local observations for the [candidate record](../releases.md#candidate-record). Stable 60 Hz at native 1080p still needs work.

## What changed

- Six CC0 scenes now use 30 prepared maps. Nineteen loose maps include offline terrain normals, small spectator atlases and tiled finishes. Runtime files fell from 50,982,577 to 40,880,171 bytes in the player export. Keep the source images and original scenes in Art. See [regeneration instructions](../../samples/Redline/ASSETS.md).
- Build each seeded 100 m section in steps on approach and complete immediately on a seek. Share terrain topology, simplify distant foliage, reuse gate text and restrict near shadow casters. The opening geometry audit fell from 199 batches and 840,521 triangles to 171 and 685,919. The tick 297 cockpit fell from 218 and 797,345 to 191 and 645,467.
- Copper Ridge has two instanced batches for windscreen and side-window water. The blade phase controls the arrivals and outer arcs. Motion and normal-mapped glints suggest refraction without copying the scene. High uses up to 2,308 cards, previously 2,450. Browser mirrors reuse the last image between updates at up to 30 Hz through High. Ultra and desktop redraw every frame. The cockpit builds on first use.
- The previous 2.51 s gap had no GPU trace. In new WebGPU traces of `e935248`, near dust and shadow changes, the host held a frame while a transparent pipeline compiled. Intel fixed scale showed a 2,614 ms gap across 2,588 ms of asynchronous compilation. Adaptive scale showed 3,560 ms across 3,535 ms. Dust and treads now use the same winding and culling as the prepared glass pipeline. Web shadows copy cached depth in place of using two depth arrays, avoiding a second family of shaders at a bandwidth cost. Prepare weather, motion blur and a rear camera during loading.
- A second pause in a wet barrier impact was a plain lit transparent fracture material. Mapping it like the windows removed the 3,934 ms compile. A repeat hit on NVIDIA had no post-ready compilation or held draws, with a maximum observed gap of 99 ms. The diagnostic run deliberately steered the Timber Pass path on Copper Ridge. The new benchmark follows the correct route instead.

## Browser results

Windows, headless Edge 159 WebGPU, Release player, loopback HTTP. A virtual gamepad follows the road in real time. Measure from the first advancing race-clock frame. Counts come from animation callbacks observing new renderer frames, which can miss frames and cannot measure display presentation. `--fixed` changes only the resolution input of the served script in memory, requesting 1.0 scale and disabling the budget. Normal players scale internally.

High, fixed 1920 × 1080. The GeForce RTX 5050 Laptop GPU reports as NVIDIA Blackwell. Edge selects Intel Gen-12LP on this laptop by default. The dedicated adapter request is per test process.

| Adapter and run | Ready, s | Observed frames/s | Median gap, ms | P95, ms | Worst, ms |
|---|---:|---:|---:|---:|---:|
| NVIDIA, previous full Timber Pass | 65.0 | 24.60 | 37.6 | 63.0 | 146.0 |
| NVIDIA, new full Timber Pass | 28.3 | 34.44 | 28.3 | 37.6 | 109.7 |
| NVIDIA, new short wet cockpit | 28.4 | 23.76 | 40.3 | 55.6 | 99.2 |
| Intel, new short Timber Pass | 28.9 | 7.85 | 128.0 | 154.5 | 216.1 |
| NVIDIA, previous short Timber Pass under load | 70.3 | 20.33 | 47.3 | 67.2 | 264.8 |
| NVIDIA, new short Timber Pass under load | 36.0 | 20.35 | 46.9 | 73.9 | 229.7 |
| NVIDIA, repeat full Timber Pass | 32.8 | 31.33 | 30.5 | 46.5 | 122.8 |
| NVIDIA, repeat short wet cockpit | 37.5 | 14.89 | 64.1 | 85.7 | 202.4 |

Background work and memory pressure varied substantially. Each initial full drive reached 1,800 m without contact. The slower first run overlapped heavy system activity. Do not attribute the entire difference to the patch. The two short runs under high CPU load had nearly identical averages and a worse P95 in the new build. A separate wet baseline under memory pressure had an 18.7 s outlier and is unsuitable for an FPS comparison. A development build reached 60.9 observations/s for 19 seconds, which does not establish sustained performance.

On the unmodified adaptive player the earlier Intel smoke took 33.7 s to ready and 28.5 s to reload, with 215 renderer changes in 12 seconds. Two loaded runs on the new package showed 28.2 / 24.1 s and 34.5 / 31.0 s, with 134 and 103 changes. The second overlapped a separate CPU-heavy process with under 1 GB of memory available. These results show that the smaller package and absence of a multi-second hold alone do not guarantee better throughput.

Repeat measurements with the same commands and the extracted ZIP followed. Both new full drives finished without contact and neither recorded a renderer hold in any gap over 50 ms. The short wet tests covered the first 269 m, not the whole stage. Their 14.89–23.76 observations/s still miss the target. On Intel the final adaptive first load and reload were 28.6 and 24.1 s. During the collision smoke it produced 122 observations, a median gap of 50.0 ms and a maximum of 382.6 ms. The previous player, retested afterwards, produced 63 observations, a 54.8 ms median and a 4.85 s maximum with considerably slower startup. The load on the machine did not stay constant. The updated player still had 22 gaps over 250 ms, clustered during collisions. Time the cage and mesh updates separately before attributing those gaps to GPU work.

The [public player](https://cool-star-de11.yeet.page/) serves the same 170 player files as the ZIP. Only deploy a clean player directory. The `yeet.page` CLI 1.0.4 uses `Bun.file` for the upload. Run it with Bun. The hosted main script, asset manifest and native WASM binary matched their exported hashes. The host inserted a Cloudflare Insights beacon in the HTML. The hosted Edge check exercised both vehicles, all three stages, the wet cockpit, orbit, throttle, brake, controller disconnection and recovery with no page errors.

## Verification and next work

```sh
dotnet build -c Release
dotnet test -c Release --no-build
dotnet run tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release benchmarks/redline-physics.cs
dotnet run tools/sample_models.cs -- --check
dotnet run -c Release tools/redline-textures.cs -- --check
dotnet run -c Release tools/redline-scans.cs -- --check
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Redline --player --no-aot --out artifacts/redline-rain
dotnet run benchmarks/redline-web.cs -- artifacts/redline-rain
dotnet run benchmarks/redline-stage.cs -- artifacts/redline-rain --discrete --fixed
dotnet run benchmarks/redline-stage.cs -- artifacts/redline-rain --discrete --fixed --rain --short
dotnet run benchmarks/redline-stage.cs -- artifacts/redline-rain --fixed --short
```

All 2,839 Release tests passed with Pillow enabled. Both cars finished all stages. All 42 High camera checks, 360 state comparisons, the rain, dust, tyre and fracture checks, the Redline smoke, 120 model checks and both texture checks passed. Native audits at ticks 0, 385, 297, 456 and 3550 had zero errors and warnings. The extracted ZIP passed Edge keyboard and virtual gamepad checks including disconnection, both vehicles and all stages.

Next, time the CPU work per pass and the GPU separately on an idle, plugged-in machine. Prioritize the cockpit’s extra view, the first visit to the instruments and the cost of copying 12 MiB of cached depth per fully reused High frame. Repeat full-stage runs and compare low percentiles before making a 60 FPS claim.
