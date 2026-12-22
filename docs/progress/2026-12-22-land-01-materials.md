# LAND-01 · Terrain materials, roads and riverbeds

[Issue #281](https://github.com/TorstenDittmann/mantis/issues/281). `TerrainMaterials` blends up to four [ground materials](../terrain.md#blend-ground-materials) by height, slope and masks on the CPU. `TerrainGeometry.Materials` hands the shares to a surface shader as one small texture per tile. `TerrainPath` shapes roads and riverbeds, either inside the height function or with `Terrain.Carve`.

[Ridgeway](../../samples/Ridgeway) has a road, a dry riverbed, rock faces and dirt in the dug cut. Its replay did not change.

Verified on Linux x64 with `TerrainMaterialTests`, which walks a character along a road over seven tiles and compares the shares bit for bit, and `tests/ground-smoke.cs` on llvmpipe and SwiftShader. Drawn shares are within 1/255 of the ones gameplay reads, close to a tile corner, after carving and after eviction. From far away SwiftShader differs by up to 11/255, because it snaps corners to 1/16 of a pixel.

Not done: mip levels for the weight textures and physical hardware.
