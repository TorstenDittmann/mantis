# Loose ground

**Covers:** Sand, snow and mud on a terrain: presses, ruts, piles, slides, digging, ploughs, wheel treads, packed ruts, saves and drawing.

**Read first:** [Guide](../loose-ground.md), [grid](../../src/Mantis.Core/LooseGround.cs), [materials](../../src/Mantis.Core/LooseMaterial.cs), [slides](../../src/Mantis.Core/LooseSlide.cs), [presses](../../src/Mantis.Core/LoosePressing.cs), [saves](../../src/Mantis.Core/LooseSave.cs), [treads and contacts](../../src/Mantis.Core/RigidLoose.cs) and [drawing](../../src/Mantis.Rendering/LooseGeometry.cs).

**Checks:** `LooseGroundTests`, `RigidTerrainTests`, `VehicleTests`, `TerrainTests`, `dotnet run tests/loose-ground-smoke.cs` and `dotnet run tests/terrain-smoke.cs`. Amounts are whole numbers. Whatever leaves one sample must arrive in another, and no result may depend on which squares are in memory.
