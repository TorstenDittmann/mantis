**GFX-01 and GFX-06 · Opaque geometry and camera depth**

The desktop and browser WebGPU hosts now expose the first vertex uniform to the lit fragment. The fragment reads draw constants there, derives screen coordinates from its render target and projects unmapped single-map shadows only when needed. This removes seven flat vectors on mapped surfaces and eight on unmapped ones, plus interpolated clip coordinates. Previously prepared fragments without a project vertex function select a matching legacy vertex interface. Run `mantis prepare` to get the new programs.

Two [host options](../temporal-antialiasing.md#share-camera-depth) are off by default.

- `ReuseDepthVertices` adds a position-only index stream for static geometry with enough seam duplicates. The color buffers and triangle order stay intact. The largest additional allocation in these runs was 12.42 MB of GPU indices, with a matching CPU index cache keyed weakly by both source arrays.
- `FuseMotion` writes velocity in a full single-sample camera prepass. An additional depth attachment is allocated only if separate motion is needed. The occluder and late draws share one pair of motion targets. Separate motion remains available for MSAA, sky geometry, incompatible material states and older vertex functions. The [profile](../render-profiling.md) reports `depthIndexBytes`, `motionInDepthPass` and `passes.motion`.

### Hardware results

Apple M3 Pro, Metal, macOS, Release, standard quality. The [same external district](2026-12-20-layered-sun-depth.md) uses resident visibility, hierarchical depth, clustered proxies, four 2048² sun cascades, layered shadow reuse and temporal AA. The control is `1b6d5b9`. The candidate uses re-prepared materials and both options. No scene content, render scale or quality setting changed.

| 1600 × 900 offscreen | Frame ms before → after | Opaque GPU ms before → after | Frame p95 ms before → after |
| --- | ---: | ---: | ---: |
| Street | 35.27 → 24.74 | 11.63 → 4.13 | 40.05 → 30.59 |
| Walk A | 38.85 → 27.80 | 11.39 → 5.50 | 44.28 → 31.58 |
| Walk B | 36.65 → 26.76 | 10.51 → 5.07 | 41.43 → 29.74 |
| Rooftops | 52.63 → 34.95 | 19.99 → 9.58 | 55.91 → 37.44 |
| Aerial | 54.30 → 33.79 | 20.41 → 8.37 | 56.67 → 35.35 |

Each entry is the median of three runs with 20 warm-up and 84 timed frames. The final capture is excluded. GPU timestamps assign overlapping work to the earlier render pass. The synchronized offscreen times include the GPU wait. On the aerial view, depth plus motion used 8.97 ms and the separate motion stage submitted zero draws. Total draws fell by 840 per frame. The two passes alone used 17.34 ms.

In a separate uncapped 1600 × 857 window sweep, the GPU queue was drained before and after each 144-frame interval. Across eight fixed views and three moving segments, throughput increased from 35.6 to 62.9 FPS. The repeat reached 63.2 FPS. The two walks reached 54.0 and 56.9 FPS, the rooftop flight 37.9 and the aerial view 41.2. An additional sweep with a drain every 12 frames met 16.67 ms per frame in 83 of 84 ground-view blocks and none of 48 moving or aerial blocks. These are block averages. Sustained 60 FPS remains open.

A separate 84-frame aerial test on the same build measured 43.01 ms with the new shaders alone, 41.47 ms after enabling shared depth vertices and 33.92 ms with both options. The three images matched exactly. Sharing vertices reduced depth and separate motion from 8.23 and 9.28 ms to 7.36 and 8.16 ms. The combined pass took 8.90 ms.

With temporal AA off and equal draw counts, a matched offscreen run reduced aerial depth from 7.62 to 6.75 ms and total frame time from 42.76 to 29.84 ms. Across five captures, 13 pixels changed, by at most 2/255.

Across five 1600 × 900 TAA captures, 51 of 7.2 million pixels changed by more than eight levels in any RGB channel, all in moving views. The largest change was 21/255. The separate pass applies jitter after projection, while the shared pass uses the opaque projection for coverage. Velocity uses unjittered cameras in both paths.

### Reproduction

- Run `sh src/Mantis.Graphics/Shaders/compile.sh` with the pinned tools. Refresh Verdigris and First Light with `mantis prepare` and confirm `prepare --check`.
- Run `dotnet run tests/hierarchy-smoke.cs` for the camera-depth split, MSAA fallback, motion toggling and index byte counts on desktop and browser. Run `dotnet run tests/vertex-smoke.cs` to compare a displaced meadow with separate motion and a CPU bend. Run `dotnet run tests/temporal-smoke.cs` for motion and history resets.
- The external scene is kept out of the repository and the test dependencies. See the [candidate record](../roadmap/06-release.md#candidate-record) for the wider release requirements.

### Verification

The Release build and all 1,041 unit tests passed on macOS. Outpost completed at tick 270 and the sample replays passed. Metal and Chrome checks covered hierarchy, temporal history, displaced vertices, mapped surfaces, geometry updates, skinning, unlit materials, soft edges, camera views, resident draws, debug views, atmosphere and cascades. Cascades also passed without specialization. The pipeline cache restored all 43 native pipelines with identical frames. The standalone export, Verdigris and First Light passed in Chrome. The macOS frame graph and export launchers skipped Xvfb and checked for Metal. Software WebGPU and interpreted browser builds were used only for correctness. Windows and Linux were outside this run.

The standard `resolution-smoke.cs` fixed-scale image checks passed. Its adaptive calibration failed on both builds. The fixture requires the heavy view to cost more than 2.5 times the light view. The control measured 3.68 versus 2.10 ms and this branch measured 3.66 versus 2.05 ms. An earlier concurrent run missed the 45-frame recovery limit at 50 frames. The repository fixture and thresholds are unchanged. In a separate local stress probe with 360 glass sheets across the same depth range and approximately the same total opacity, this branch passed calibration but missed the second crossing’s timing budget. The held median was 6.21 ms against a 4.21 ms target. This test uses adaptive resolution. All district benchmarks above used fixed resolution. The control with the same extra layers also failed on the second crossing, taking 56 frames to return to full scale against a limit of 45.
