**Overlapping faces in audit and playtest**

Games that are built in code often put two faces in the same plane, which flickers and hardly shows in a still picture. `playtest` found flicker only in the pictures it took and could not name the cause.

- [SurfaceOverlaps](../../src/Mantis.Rendering/SurfaceOverlaps.cs) finds such faces from the triangles that a scene draws, in view or not. It names both objects, the places, and how far to move the smaller one.
- `mantis audit` lists them under `overlaps` and as `overlappingFaces` warnings. The exit code does not change. `mantis playtest` reports them at each moment it looks at, for at most 30 seconds in total. See the [audit guide](../geometry-audit.md#overlapping-faces).
- [Make a good game](../making-games.md#keep-faces-apart) and the `AGENTS.md` of new games say how to build without them.

`dotnet run tests/overlap-smoke.cs` draws 96 combinations of gap, distance and angle with a software renderer. All that lost pixels were found, and the wide gaps were left alone. `dotnet run tests/playtest-smoke.cs` finds a rug that lies exactly in the floor. Nobody has compared the limit with a real graphics card yet.

An audit of 63 samples at tick 60 names overlaps in 29, such as After the Rain, Midnight, Crossing and Crosstown. They are not repaired here. Skinned meshes, foliage, water, alpha cutouts and materials with a vertex function are not checked.
