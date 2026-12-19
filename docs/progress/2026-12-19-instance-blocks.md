**Each pass and each sun cascade draws only its own instance blocks**

Both hosts used to cull nothing inside a batch: a batch marked `Shadow` went to every sun cascade and every local shadow face in full, and a visible batch drew all of its instances in the camera and depth passes. [InstanceBlocks](../../src/Mantis.Rendering/InstanceBlocks.cs) now keeps world bounds for every run of 64 instances. `DrawBatches` in [GpuHost.cs](../../src/Mantis.Graphics/GpuHost.cs) tests the blocks against the matrix of the pass it is drawing (camera, depth prepass, each cascade, each local face, or the single sun map) and draws the visible runs with the first instance offset. Instance buffers are not rewritten, so uploads do not change. Sky and overlay batches are not culled. See [instance blocks per pass](../visibility.md#instance-blocks-per-pass).

- Bounds are cached per instance array and refreshed when the dynamic revision, the vertex array or its revision changes. Foliage bounds include the wind sway from `lit.vert` and `shadow.vert`. Refreshing 70,000 changed instances takes about 0.5 ms on the CPU, and testing 1,094 blocks about 0.014 ms.
- The [static cascade cache](2026-12-19-cached-cascades.md) draws through the same `DrawBatches` call, so its static and moving casters are culled against the held cascade matrix. The culled static set only changes when a map moves. `cascades-smoke.py` now bounds each cascade's counts instead of expecting every caster in every cascade, and still requires cached frames to match uncached ones exactly.
- `CulledInstances` and the profile's `culledInstances` count the instances left out. `CullInstances = false` or `MANTIS_CULL_INSTANCES=0` restores the full draws for comparisons.

First Light on the First Light branch (PR 59, c44bd8e, before the static cache merged) with software Vulkan at 1280 × 720, culling off then on. Captures at ticks 0, 1500 and 2100 are byte-identical either way.

| Tick | Triangles | Shadow cascades | Camera colour | Draws |
| --- | --- | --- | --- | --- |
| 0 | 63.8M → 46.9M | 7.00M / 7.00M / 7.00M → 3.66M / 4.95M / 7.00M | 21.4M → 15.7M | 1,864 → 1,683 |
| 1500 | 37.8M → 22.3M | 7.91M / 7.91M / 7.91M → 1.88M / 4.13M / 7.91M | 6.99M → 4.15M | 1,719 → 974 |

The depth prepass falls with the colour pass. The far cascade is unchanged because First Light already hands the engine only casters near the view. Handing it every caster within its 66 m shadow range instead adds 0.2M (tick 0) and 0.95M (tick 1500) to the far cascade and nothing to the nearer ones, and keeps the caster set stable while the camera turns. Software Vulkan frame times are dominated by fragment work and say nothing about hardware.

Verified: `InstanceBlocksTests`, the Release suite, and `cascades-smoke.py`, `local-lights-smoke.py`, `framegraph-smoke.py`, `geometry-smoke.py` and `audit-smoke.py` on desktop and browser.

Open: the TAA motion pass still draws every instance. Hardware frame rates need a run on a GPU. GPU culling with indirect draws remains `GFX-08`.
