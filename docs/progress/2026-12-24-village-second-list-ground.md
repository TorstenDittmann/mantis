**Flat path ends, material weights per tile, plants with a depth and a lean, fewer foliage draws, and merging prepared assets**

No roadmap ID. No Man's Village, a game made with Mantis, sent a second list of findings, and Torsten asked for all of them. These are the ones that need no change of the lit shaders.

- **[`TerrainPath.WithFlatEnds`](../terrain.md#cut-roads-and-riverbeds)** ends a road straight across, with a distance of its own over which each end blends. `TerrainPathPoint.Past` tells how far a place lies past an end, for round ends too. Paths without the call give the same bits as before.
- **[`TerrainGeometry.SetWeightDetail`](../terrain.md#blend-ground-materials)** gives single tiles up to 16 weights per quad, and `Terrain.TilesAlong` finds those that a path crosses. A tile's edge takes the weights of a neighbor with fewer.
- **[`PlacedPlant` and `ScatterPoint`](../terrain.md#place-plants-from-a-map)** have a `Depth` beside the width and a `Rotation` of their own.
- **Foliage draws.** The plants of a layer shared a draw with those of 4 or 16 tiles around them. Now up to 4,096 share one, wherever they stand, because the GPU selects them in small blocks anyway. A meadow of five layers went from 112 batches to 39. The forest of the foliage test, with two dense layers, went from 110 draws to 98. Placing plants while walking takes as long as before, within the noise of the measurement.
- **[Merging art branches](../preparation.md#merge-branches-that-both-prepared-assets).** `mantis prepare` finishes a merge in which both branches prepared assets, and uses again what either converted. `--rebuild` is for merges that were resolved by hand.

Antialiasing and texture filtering that change while the game runs were on the list too. The [rendering part of the audit](2026-12-24-audit-rendering.md) had already added them.

Verification, from the repository root after a Release build, on software Vulkan and in Chromium's software WebGPU:

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/foliage-smoke.cs
dotnet run tests/pop-in-smoke.cs
dotnet run tests/ground-smoke.cs
dotnet run tests/prepare-recovery-smoke.cs
```

All pass. No hardware GPU has drawn this, and what the saved draws are worth in time was not measured.

Next, after the reversed depth is in main: a specular factor for surface functions, `Batch.Data` in vertex functions, and a depth range for first-person hands.
