**GFX-08 and LIT-01 · Resident shadow draws and cached sun tiles**

[GPU shadow culling](../visibility.md#resident-shadow-casters) is opt-in. Each resident page has an independent list per selected sun projection and shadowed local face. Whole-page rejection precedes allocation, then the GPU selects blocks, detail ranges and instances. The default 64 MiB shadow scratch budget falls back to direct draws for excess lists. Shadow-only resident meshes can intersect several distance intervals.

[Tile reuse](../sun-shadows.md#reuse-unchanged-tiles) is a separate option. It narrows invalidation to the old and new caster volumes, overlays new arrivals while the eye moves, and keeps sampled depth when both frames contain only cached casters. A moved eye invalidates ranged pages and eye-dependent vertex functions. Time-varying geometry remains dynamic. The cache covers sun cascades. Local faces still render every frame.

## Reproduction

Run `dotnet run tests/cascades-smoke.cs`. The 99 frames include 23 pairs comparing the full sun depth texture and colour against uncached direct draws on each host. Cases include 193 poles, a near-only plate edit and removal, a moving overlay, light and camera changes, a single fitted map, point and spot faces, zero scratch, streaming and promotion after motion. Native count readback checks indirect triangles. The browser checks actual atlas copies.

On Apple M3 Pro, native Metal and Chrome WebGPU passed. Within each host the 23 pairs matched exactly. The resident, hierarchy and camera view smoke tests also passed. The parent branch's Linux software Vulkan job [reported an invalid indirect count](https://github.com/TorstenDittmann/mantis/actions/runs/50645939627/job/156276427243) in the resident fixture. Reproduce it before qualifying that backend. Windows remains untested.

## Measurements

Local comparison outside the [candidate record](../roadmap/06-release.md#candidate-record). The [same external district](2026-12-20-hierarchical-visibility.md) used 1600 × 900, standard quality, four 2048² sun tiles, hierarchical depth and detail, and no temporal antialiasing. Each cell is the median of three run means in milliseconds. Each run used 84 offscreen frames after 20 warm-up frames per view. Mode order was forward, reversed and rotated. Capture and diagnostic count readback were separate. The baseline keeps the existing static cache. The CPU pages mode groups tree casters for direct drawing. GPU uses the same pages with light culling. Cache keeps the original batches with stable vertex declarations and tile reuse. The combined mode enables both options.

| View | Baseline | Pages | GPU | Cache | Both | Frame time change |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Spawn | 30.14 | 29.06 | 34.12 | 26.54 | 26.28 | −12.8% |
| Walk | 31.67 | 31.52 | 31.67 | 31.57 | 30.60 | −3.4% |
| Aerial | 45.17 | 44.91 | 44.68 | 43.15 | 42.27 | −6.4% |

The combined path produced the following changes from baseline. Render-pass timestamps omit compute and copies, which are included in the frame times above. Combined colour and shadow debug captures matched the full redraw at all three endpoints. With temporal antialiasing enabled, spawn differed from baseline by one channel step in 20 of 1.44 million pixels. A repeat pair matched exactly. The walk and aerial captures matched in both settings.

| View | Shadow draws | Shadow triangles (M) | GPU shadow pass (ms) | Tiles redrawn | Depth copy (MB) |
| --- | ---: | ---: | ---: | ---: | ---: |
| Spawn | 330 → 0 | 1.857 → 0.000 | 7.38 → 0.00 | 0.00 → 0.00 | 67.1 → 0.0 |
| Walk | 851 → 504 | 3.369 → 2.195 | 6.75 → 4.92 | 1.01 → 0.27 | 58.3 → 67.1 |
| Aerial | 296 → 0 | 2.026 → 0.000 | 5.49 → 0.00 | 0.00 → 0.00 | 67.1 → 0.0 |

At spawn, grouping cut direct draws from 330 to 263 without reducing triangles. GPU culling brought this to 241 draws, keeping 25,212 of 196,317 resident caster candidates across the light views. GPU culling on its own made the spawn frame slower despite reducing the shadow pass. The steady views benefited most from caching. On the walk, moving geometry still needed a full atlas copy on each cache frame. The combined path used about 47 MB more source geometry and 15.5–18.2 MB of extra scratch. Keep these options independent and measure end-to-end cost on the target device. The next optimization to investigate is restoring only the depth touched by moving casters.
