# Caves and sculpted ground

**Covers:** Shapes that blend and carve, ground from a density field, chunks, digging, saves, matched detail levels, collision and sculpted single objects.

**Read first:** [Guide](../caves.md), [shapes](../../src/Mantis.Core/Sculpture.cs), [ground](../../src/Mantis.Core/SculptedGround.cs), [edits](../../src/Mantis.Core/SculptedEdits.cs), [meshes](../../src/Mantis.Core/GroundMesher.cs), [rigid bodies](../../src/Mantis.Core/RigidCaves.cs), [drawing](../../src/Mantis.Rendering/SculptedGeometry.cs), [single objects](../../src/Mantis.Rendering/SolidSculpted.cs) and [their colliders](../../src/Mantis.Core/SculptedParts.cs).

**Checks:** `SculptureTests`, `SculptedGroundTests`, `RigidCaveTests`, `SolidTests`, `RigidTerrainTests`, `dotnet run tests/caves-smoke.cs` and `dotnet run tests/solids-smoke.cs`. Use `RigidMath` instead of `Vector3.Dot` or `Vector3.Normalize` in anything that the simulation reads, or the browser gets other bits.
