# Heightmap terrain

**Covers:** Seeded tiles, streaming, edits, contacts, matched detail levels, blended materials and foliage.

**Read first:** [Terrain](../../src/Mantis.Core/Terrain.cs), [noise](../../src/Mantis.Core/TerrainNoise.cs), [edits](../../src/Mantis.Core/TerrainEdits.cs), [rays and triangle walks](../../src/Mantis.Core/TerrainQueries.cs), [character contact](../../src/Mantis.Core/TerrainFooting.cs), [navigation patches](../../src/Mantis.Core/TerrainPatch.cs), [roads and riverbeds](../../src/Mantis.Core/TerrainPath.cs), [materials](../../src/Mantis.Core/TerrainMaterials.cs), [scattering](../../src/Mantis.Core/TerrainScatter.cs), [placed plants](../../src/Mantis.Core/PlacedPlants.cs), [foliage](../../src/Mantis.Rendering/TerrainFoliage.cs), [meshes](../../src/Mantis.Rendering/TerrainGeometry.cs), [Ridgeway](../../samples/Ridgeway).

**Checks:** [Terrain guide](../terrain.md), `TerrainTests`, `TerrainGeometryTests`, `NavMeshTests`, `RigidTerrainTests`, `dotnet run tests/terrain-smoke.cs`, `TerrainMaterialTests`, `dotnet run tests/ground-smoke.cs`, `TerrainFoliageTests`, `dotnet run tests/foliage-smoke.cs`, `dotnet run tests/pop-in-smoke.cs` and `dotnet run tests/examples-smoke.cs -- Ridgeway`.
