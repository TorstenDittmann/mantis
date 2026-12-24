**WATER-02 · Waterfalls, hulls that fill and swimming.** [Issue #541](https://github.com/TorstenDittmann/mantis/issues/541). `Water.PourInto` joins two waters with a fall, `Buoyancy.AddHull` lets a boat take on water and sink, and `Swimmer` wades, swims, dives and climbs out. All of it lives in the simulation and is part of the saves. See the [guide](../water.md#pour-a-waterfall).

New beside it: `Water.Area` for closed lakes, `WaterBed.Basin` for a lake in the hills, `WaterGeometry.AppendHull`, and `EffectLibrary.Mist` and `Droplets`. Saves of a sea without falls keep their bytes. `lit.frag` is unchanged, so no sample needs to be prepared again.

`dotnet run tests/flood-smoke.cs` draws a dam, a boat and a swimmer on llvmpipe and in Chromium with a software WebGPU adapter. The hosts differ by less than 3/255 on average. Over 20 seconds, the sinking boat, the swimmer and both waters have the same digests without graphics, at 30, 60 and 144 frames per second and in WebAssembly. `WaterFlowTests` and `WaterGeometryTests` cover the formulas, saves and meshes.

Not done: water that sloshes, air trapped in a hull, falls that break on rocks, a sample game, and physical hardware.
