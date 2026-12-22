**Workers place the plants of new terrain tiles**

Roadmap: [#262](https://github.com/TorstenDittmann/mantis/issues/262) (streaming within budgets), for [#313](https://github.com/TorstenDittmann/mantis/issues/313) (the Wilderness scene). It follows [streaming of mesh and texture levels](2026-12-22-detail-streaming.md).

**Change.** `TerrainFoliage.Background` moves the placing of new tiles to worker threads. It uses `Loads`, `Ahead` and `Wait` of the scene's `DetailStream`. Placing stops for tiles that the camera or the terrain left, and edited ground is still placed again at once. `MaxInstanceBytes` keeps the farthest tiles empty when plants need too much memory. `TerrainScatter.Collect` also takes a copy of a tile's samples. The [guide](../terrain.md#place-plants-on-workers) has the rules and the measurements.

**Also.** A detail level that blends into the next one now counts as needed until it has dissolved completely, a fifth beyond its range. Before, its last part could draw with the coarser standby.

**Simulation.** Densities and tints run on several threads at once, so the mode is off by default. Gameplay reads its places from the `TerrainScatter` as before.

Verification: `dotnet run tests/foliage-smoke.cs` draws the same forest with and without workers, with frames that wait and frames that do not, across digging, eviction and return. All pictures are identical on native and browser WebGPU. `TerrainFoliageTests` cover jobs that are stuck, dropped, out of date or fail, and the memory limit. `DetailStreamTests` cover the blended ranges.

**Limits.** Times are from four cores of a cloud machine. The frame still copies finished tiles into shared buffers, up to 4.1 ms at 60 m/s. A browser places one tile per frame on the page's thread, which has not been timed. No sample uses the mode yet.

Next: turn it on in the Wilderness scene and measure its route on real hardware.
