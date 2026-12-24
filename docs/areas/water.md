# Water and buoyancy

**Covers:** Waves, tides, currents and wakes shared by floating bodies and the drawn surface.

**Read first:** [Water](../../src/Mantis.Core/Water.cs), [waves](../../src/Mantis.Core/WaterWaves.cs), [seabed](../../src/Mantis.Core/WaterBed.cs), [rivers](../../src/Mantis.Core/River.cs), [ripples](../../src/Mantis.Core/WaterRipples.cs), [buoyancy](../../src/Mantis.Core/Buoyancy.cs), [waterfalls](../../src/Mantis.Core/Waterfall.cs), [flooded hulls](../../src/Mantis.Core/FloodedHull.cs), [swimming](../../src/Mantis.Core/Swimmer.cs), [drawing](../../src/Mantis.Rendering/Waters/WaterGeometry.cs), [Tidewater](../../samples/Tidewater).

**Checks:** [Water guide](../water.md), `WaterTests`, `WaterFlowTests`, `WaterGeometryTests`, `RigidStressTests`, `dotnet run tests/water-smoke.cs`, `dotnet run tests/flood-smoke.cs` and `dotnet run tests/examples-smoke.cs -- Tidewater`. After editing the GLSL in `Waters`, run `dotnet run tools/particle-shaders.cs` and commit the new `.surface.gz` files. A change to `lit.vert` or `lit.frag` also needs it.
