**ENV-03 and WATER-01 · Rivers, sea and floating bodies.** [Issue #287](https://github.com/TorstenDittmann/mantis/issues/287) and [issue #288](https://github.com/TorstenDittmann/mantis/issues/288). `Water` describes waves, a tide, rivers and ripples in the simulation. `Buoyancy` floats rigid bodies on it, and `WaterGeometry` draws it from above and below. See the [guide](../water.md) and [Tidewater](../../samples/Tidewater).

New beside it: `RigidWorld.ApplyForce` and `ApplyTorque`, `TerrainPath.Find`, `At` and `Length`, and `Atlas.MarkPixelsChanged` for textures that change every frame. The rigid save format is unchanged, because forces last one tick.

`dotnet run tests/water-smoke.cs` draws the shore at low and high tide, a river, the waterline and the view under water on llvmpipe and SwiftShader. The hosts differ by less than 3/255 on average. The tracks of a crate, a powered boat and a splash have the same digests without graphics, at 30, 60 and 144 frames per second and in WebAssembly. `WaterTests`, `WaterGeometryTests`, the `water` stress scene and the Tidewater replay cover the rest.

Not done: breaking waves that curl, water that flows into hulls or over falls, swimming characters, waves that bend around islands, refraction of transparent things, and physical hardware.
