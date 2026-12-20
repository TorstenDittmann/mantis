**LIT-01 · Layered sun shadow depth**

[Tile reuse](../sun-shadows.md#reuse-unchanged-tiles) now keeps cached sun depth in layer zero and clears only layer one for moving casters. Each lighting and fog tap takes the nearer depth before comparison. A 2D view of layer zero handles static frames, cache misses and bypass. Removing an overlay requires no restore. The two-layer allocation costs as much as two warm atlases, but reserves both layers up front.

Enable `SunShadows.ReuseTiles` with the default `CacheStatic` and `LayeredDepth` to use it. Tile reuse remains opt-in. Set `LayeredDepth = false` to measure the copy path. In the [profile](../render-profiling.md), `layeredSunDepth` identifies the allocation and `movingSunDepth` identifies two-layer sampling. Watch `staticCascadeCopyBytes` for requested bytes.

## Measurements

Local results on an Apple M3 Pro, outside the [candidate record](../roadmap/06-release.md#candidate-record). The [same external district](2026-12-20-resident-shadows.md) used Metal, 1600 × 900 offscreen, standard quality, four 2048² cascades, GPU-driven camera and shadow draws, hierarchical depth and detail, and temporal antialiasing off. The two modes differ only in `LayeredDepth`. Each row uses the median of three run means with 20 warm-up and 84 measured frames per mode per view. The copy path ran first in rounds one and three and second in round two. Capture and count readback were excluded.

| View | Copy (ms) | Layers (ms) | Change | Layers (FPS) | Sun copy (MiB/frame) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Spawn street | 27.30 | 27.17 | −0.5% | 36.8 | 0 → 0 |
| Street walk A | 31.27 | 30.62 | −2.1% | 32.7 | 64 → 0 |
| Street walk B | 29.85 | 29.52 | −1.1% | 33.9 | 64 → 0 |
| Rooftop flight | 42.64 | 42.69 | +0.1% | 23.4 | 64 → 0 |
| Aerial overview | 43.04 | 42.42 | −1.4% | 23.6 | 0 → 0 |

Average shadow draw counts matched between modes on every route. Across 756 measured frames in motion per mode, the copy path requested 47.25 GiB of atlas copies. The new path requested zero. It still clears a layer and samples two depths per tap on mixed frames. The first walk improved in all rounds, the second in two. The rooftop result varied in both directions. Both static cameras skipped sun drawing and copying in both modes. Their variations show why small timing differences need repeated trials. The aerial opaque and depth passes still took 22.85 ms and 7.75 ms respectively. Profile these next.

The 15 standard colour pairs and five shadow debug pairs matched exactly. With temporal antialiasing on, the spawn capture differed by one channel step in eight pixels out of 1,440,000. The walk and aerial captures matched.

## Verification

Run `dotnet run tests/cascades-smoke.cs`. The 115 frames include 31 pairs comparing colour and full effective sun depth with an uncached redraw. Each host reads both contributing layers independently and checks their minimum. Cases include overlay removal, stable and moving cameras, fog, a layout switch at identical dimensions and the copy fallback. The browser intercepts texture copies independently of the profile counters. Native Metal and Chrome WebGPU on macOS passed with exact matches within each host.

Run `dotnet run tests/pipeline-cache-smoke.cs` to exercise array bindings in fog and a prepared surface on a retained scene. The browser waits for its IndexedDB driver edit to commit before reloading. The final run restored 43 native and 41 browser pipelines with zero new compilations at first use. Shader edits, pruning and driver invalidation passed on both hosts. Earlier trials that recreated the scene missed the native first-use timing ratio and sometimes bypassed the layered path. The retained fixture checks that both layers contribute when the prepared material draws. The timing threshold is unchanged.

The Release build, 1,037 tests and sample replays passed on macOS. The resident, hierarchy, camera and atmosphere checks passed. The frame graph and standalone browser export checks passed with local launchers for macOS that omit Xvfb and expect Metal in native captures. Chrome used software WebGPU for correctness. Windows and Linux were outside this measurement. The [previous software Vulkan failure](2026-12-20-resident-shadows.md#reproduction) is still unverified here.
