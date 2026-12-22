# LAND-02 · Scattered foliage

[Issue #282](https://github.com/TorstenDittmann/mantis/issues/282). `TerrainScatter` places plants from a seed and a density function that excludes roads, water and buildings. `TerrainFoliage` [draws them](../terrain.md#scatter-plants) from resident pages, which the GPU culls and assigns detail levels per plant. Plants thin out with distance, follow edits and eviction, and cast simple shadows that the sun's cache keeps.

[Ridgeway](../../samples/Ridgeway) has grass, shrubs and pines. The courier walks around the trunks, which moved two of its replay events by one or two ticks.

Verified on Linux x64 with `TerrainFoliageTests` and `tests/foliage-smoke.cs` on llvmpipe and SwiftShader. Along a forest route, the placed plants match plain batches pixel by pixel. Detail levels, thinning and simple shadows reduce color triangles from 196,719 to 24,189 and shadow triangles from 187,433 to 73,354, most of which are the ground. Ridgeway also ran live in Chromium.

Ridgeway first placed three tiles per frame, so its picture depended on earlier frames, and `tests/smooth-motion-smoke.cs` failed. It now places all tiles in reach at once, which did not change its measured CPU time per frame.

Not done: physical hardware, blending between detail levels, and sharing transforms between the levels of a plant.
