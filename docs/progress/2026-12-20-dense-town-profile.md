**LIT-02 / GFX-08 / SCALE-01 / SCALE-02 / LIT-03 evidence · Profile a dense town.** These items stayed open until a real level showed whether they matter. [Rookery](../../samples/Rookery) is that level: a game-owned host that draws 881 houses, 4,760 props, 211 trees and 915 local lights over 144 blocks, 2.3M triangles at full detail, with LOD groups, mesh occluders, cascaded sun shadows, ambient occlusion and bloom. A 1,500-frame route walks a street, turns in the square, flies over the roofs and holds a high view. Options turn each technique off.

Profiling it on hardware found a bug first. On Apple GPUs a render pass begins while earlier passes still shade, so summing end minus begin counted each wait again: the post-processing chain reported 45–106 ms in 15 ms frames, and one end timestamp in a frame was stale. [`Api.ExclusiveTicks`](../../src/Mantis.Gpu/Api.Timing.cs) now counts only the time after the previous pass ended, so stage times add up to the frame's GPU span. [GpuTimingTests](../../tests/Mantis.Tests/GpuTimingTests.cs) covers overlap, stale and missing timestamps.

## Measurements

Apple M3 Pro (14-core GPU), macOS 27.2.1, wgpu-native 29.0.1.1 on Metal, 1920 × 1080, `standard` quality, offscreen, at e3f3bcd. Means over each shot in milliseconds. The offscreen host waits for the GPU every frame, so the frame time here is CPU work plus the wait. A windowed host overlaps the two.

| Shot | Frame / p95 | Visibility | Submission | Wait | Draws | Triangles (shadow) | GPU: shadow / AO / opaque / total |
| --- | --- | --- | --- | --- | ---: | --- | --- |
| Street | 14.1 / 16.2 | 1.36 | 3.22 | 9.53 | 1,001 | 1.21M (1.05M) | 1.42 / 3.21 / 2.97 / 8.00 |
| Square | 13.2 / 15.5 | 1.15 | 3.45 | 8.62 | 791 | 0.67M (0.49M) | 0.81 / 2.97 / 2.79 / 7.06 |
| Rooftops | 14.8 / 16.4 | 1.42 | 3.88 | 9.51 | 2,188 | 1.91M (1.58M) | 1.59 / 2.82 / 3.07 / 8.02 |
| Overview | 10.6 / 12.3 | 1.30 | 2.83 | 6.44 | 2,074 | 0.50M (0.29M) | 0.89 / 1.69 / 1.92 / 4.93 |

Whole-route frame mean and p95 for each variant, against 13.6 / 16.2 ms for the default:

| Variant | Frame mean / p95 | What changed |
| --- | --- | --- |
| `--lod off` | 17.2 / 23.4 | Overview: 22.1 ms, 5.0M triangles, opaque GPU 9.2 ms |
| `--proxies on` | 13.1 / 16.2 | Overview: 8.8 ms, draws 2,074 → 809 |
| `--occlusion off` | 12.9 / 15.6 | Visibility 1.3 → 0.3 ms. Street camera draws 1,001 → 1,912, same GPU time |
| `--lights 0` | 11.0 / 13.9 | Submission 3.2 → 1.5 ms, shadow CPU 1.8 → 0.4 ms (24 local shadow faces). Opaque GPU 0.5–1.0 ms less |
| `--effects off` | 11.6 / 14.8 | Ambient occlusion is the largest GPU stage, about 3 ms |
| `--casters all` | 15.1 / 17.4 | Shadow GPU 0.2–0.6 ms less, shadow CPU 1.8 → 3.4 ms |
| `--shadow-lod on` | 15.0 / 17.6 | Shadow triangles 1.05M → 0.33M on the street, shadow CPU 1.8 → 3.3 ms |
| `--cull off` (first run, before the timing fix) | 35.2 / 56.2 | About 19,000 shadow draws and 33–35M triangles |

In software Vulkan the shadows dominate: 1.0–1.6M of 1.2–1.9M triangles a frame, because each culled caster entering or leaving a cascade redraws the static cache (1.3 cascades a frame on the street). On the M3 Pro the same work costs 0.8–1.6 ms of GPU time, so it is not worth an engine change yet.

## What this says about the open items

- **`GFX-08` (GPU culling and indirect draws): not needed at this density.** The CPU spends 1.2–1.4 ms choosing groups and 2.8–3.9 ms submitting 800–2,200 draws, about 5 ms of a 16.7 ms budget, and the GPU is idle half the frame. The one variant that leaned on renderer culling, `--casters all`, added 1.6 ms of CPU for 1,500 shadow batches in four cascades. That is the work GPU culling would remove, so revisit `GFX-08` for districts several times denser or for slower CPUs, using `--blocks` and `--casters all`.
- **`SCALE-02` (generated LODs and proxies): LOD matters, proxies help at distance.** Without LOD the overview draws 5M triangles and takes twice as long. Rookery's shells are built by hand, so the open part is generating them: a generated level must reach about the shell's 60–100 triangles per house. Block proxies cut overview draws by 61% and its frame by 17%. Far-cascade shadow proxies saved up to 0.9 ms of GPU but cost more CPU in extra batches, so they only pay where shadows are GPU-bound.
- **`SCALE-01` (occlusion): CPU occluders do not pay here, and a GPU depth pyramid is not needed yet.** Rasterizing 5,286 occluder faces costs 1 ms. It halves street camera draws but saves no GPU time on this device, because the hidden houses were cheap. The test after [#145](2026-12-20-mesh-occluders.md) asked for exactly this measurement.
- **`LIT-02` (clustered lights): cheap on hardware, checked.** In Rookery 277–902 visible lights cost 0.5–1.0 ms of opaque GPU time and 0.2 ms to build the clusters. The CPU cost of lights is the four shadowed lamps: 24 local shadow faces add about 1.4 ms of shadow submission. The [Gaslight route](../../samples/Gaslight) on the same Mac (`mantis benchmark --project samples/Gaslight --quality review --tick 0 --frames 1199 --width 1920 --height 1080`) gave the GPU time the checklist was missing: 854 of 888 lamps visible on average, 31,806 light-cluster pairs, at most 169 lights in one cluster, no overflow frames, 24 shadow faces every frame, 0.21 ms of shadow and 0.30 ms of opaque GPU time, a 0.47 ms cluster build, a 102,400-byte light buffer and a 6.7 ms median frame. The pixel comparison against an uncapped sum already passed on the desktop and in the browser. The browser host still reports no GPU time.
- **`LIT-03` (baked indirect light): a quality item, not a cost.** The town fits in 5–8 ms of GPU time at 1080p, so lightmaps would add memory and bake time, not frame time. Nothing in the profile makes it urgent.

The frame's wait (6–9.5 ms) is larger than the GPU stage total, by about 4.5 ms even with effects off. Timestamps cover render passes only, so the static cascade copy (64 MiB a frame with four 2048² tiles), uploads and queue latency are in the gap. Find out what fills it before blaming the GPU.

## Verification

`dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~GpuTimingTests` passed on Linux. Rookery ran every variant on Linux software Vulkan and on the M3 Pro, where all 10 runs finished with empty stderr and `gpuStatus: timestamps`. A dump of the raw timestamps before the fix showed nine to fourteen post passes beginning within 0.3 ms of the opaque pass and each ending about 7.4 ms later. After the fix the stage totals are 4.5–8 ms against 10–15 ms frames.

`LIT-02` is checked with the Gaslight numbers above. Untested: Windows, Linux hardware and GPU time in the browser. In the Gaslight benchmark's last frame the opaque pass read 0 ms: a pass that begins and ends inside an earlier pass's span counts nothing, so read GPU stages as means over many frames. Next: rerun Rookery on the RTX 5050 and in a window, find what fills the wait, and try `--blocks 24` to find the density at which `GFX-08` starts to pay.
