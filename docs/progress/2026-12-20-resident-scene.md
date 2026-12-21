**GFX-08 · Retain static placements and submit the visible instances on the GPU**

[ResidentScene](../visibility.md#resident-scenes) packs immutable opaque cells into bounded pages. Replacing or removing a cell rebuilds the affected pages. Three compute kernels test distance and frustum, scan the survivor counts and scatter instance records and extra attributes in source order. Indexed indirect commands reuse that list for camera depth, colour and motion. Shadow faces and secondary views retain their own CPU visibility tests. Picking respects distance ranges. Fixed placements can set `Batch.StaticTransforms` to avoid borrowing a previous pose from an unrelated draw in the same slot.

[Native and browser checks](../../tests/resident-smoke.cs) compare ordinary batches, direct resident runs and GPU compaction in the same draw slots. Run `dotnet run tests/resident-smoke.cs` with Chrome or Playwright Chromium. Nine frames matched per platform on macOS Metal and Chrome software WebGPU, including object IDs, sun visibility, TAA, camera motion, replacement, eviction and return. The [unit tests](../../tests/Mantis.Tests/ResidentSceneTests.cs) cover registration, page splitting, picking, ranges, invalidation and motion history.

The district also exposed a shared allocator defect. If a uniform group crossed a 1 MiB boundary, early slots addressed the wrong buffer. The allocation fix in `4144b42` reserves the group together. [Boundary tests](../../tests/Mantis.Tests/UniformGroupTests.cs) cover the layout. With the fix, all three resident CPU and GPU shadow visibility captures matched exactly, including 315 previously different aerial pixels.

## Dense scene measurements

An external 24,641-piece district with 744,237 candidate placements including detail levels used 85 camera pages. No external assets or projects are needed by the engine tests. Apple M3 Pro, macOS 27.2.1, wgpu-native 29.0.1.1 on Metal, 1600 × 900, standard quality, four cascades, effects on and TAA off. Means over two runs of 84 measured offscreen frames per view, with 20 warm-up frames and the final capture excluded. The second run reversed the order. Each row compares ordinary batches, resident CPU and resident GPU, in that order.

| View | Draws | CPU submission (ms) | Offscreen frame (ms) |
| --- | --- | --- | --- |
| Street | 5,644 / 3,570 / 2,190 | 8.63 / 5.48 / 5.18 | 56.41 / 52.58 / 52.09 |
| Aerial | 5,392 / 3,330 / 2,104 | 7.47 / 5.18 / 5.24 | 54.17 / 51.17 / 52.62 |
| Walk | 5,987 / 4,012 / 2,668 | 9.02 / 6.12 / 6.65 | 56.27 / 53.23 / 53.14 |

The table records the paired runs before the allocator fix. In the follow-up, direct and GPU resident draw ID images matched in all three views. Each mode kept the same shadow draw and triangle counts. The packed and ordinary paths can differ at coincident surfaces because grouping changes draw order. On the street, a separate [count readback](../render-profiling.md#resident-draws) found 211,483 survivors and 8.33 million opaque triangles against 8.45 million in the original. Geometry plus scratch rose from 219 MB to 348 MB. The direct path is useful for the aerial camera. Next measure occlusion, coarser district geometry and the cost of storing compacted attributes.

## Verification

`dotnet build -c Release` and `dotnet test -c Release --no-build` passed all 1,022 tests with the en-US locale and optional Pillow test enabled. The existing platform mode test expects a decimal point and failed under a decimal-comma locale. Outpost verified at tick 270. Geometry, skinning, Pelagic, temporal, cascade and view smoke tests passed. The framegraph test passed with a scratch launcher using a native macOS window because Linux Xvfb is unavailable here. These local checks do not qualify a [release candidate](../roadmap/06-release.md#candidate-record). Linux, Windows and hardware browser rendering remain untested here.
