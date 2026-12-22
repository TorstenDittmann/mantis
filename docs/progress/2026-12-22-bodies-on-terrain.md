**Rigid bodies and ragdolls on terrain**

Closes the gap that [ENV-01](https://github.com/TorstenDittmann/mantis/issues/280) and [ANIM-07](https://github.com/TorstenDittmann/mantis/issues/298) left open. [PHYS-04](https://github.com/TorstenDittmann/mantis/issues/304), wheeled vehicles, can build on it.

`RigidWorld.AddTerrain` adds a [`Terrain`](../terrain.md) as a static body. Spheres, hulls, compounds and ragdolls rest, slide and roll on the triangles that characters walk on. Seams between triangles do not trip a sliding body. Fast bodies are swept against the ground. `CastStatic` and `Physics3D.FindStanding` know terrain too, so a ragdoll can get up on a hill. See [stand on terrain](../physics.md#stand-on-terrain).

Two decisions matter to later work:

- Bodies also stand on tiles that are not resident, because the height function and the edits define them. Streaming therefore cannot change a simulation or drop a sleeping body.
- A sleeping body keeps a hash of the heights under it. It wakes when they change, so the order in which a game restores terrain and world makes no difference.

Rigid-world saves are now version 4. Versions 1 to 3 still load.

Verification on Linux x64:

- `dotnet test tests/Mantis.Tests -c Release`: 1,402 passed, 1 skipped. `RigidTerrainTests` compares sliding with the analytic distance and covers ledges, crests, rough ground, shots at up to 1,800 units/s, digging, streaming and saves. `RagdollTests` adds five falls on hills.
- `dotnet run tests/rigid-stress-web-smoke.cs`: all 8,821 tick digests and every scene's save match in Chromium WebAssembly with AOT, including the new `hills` scene. The digests of the older scenes did not change.
- A throwaway run dropped 2,880 random bodies on 48 terrains with four cell sizes. None sank through. Nine were still awake after 2,000 ticks, apart from rolling balls.

Remaining gaps:

- `PhysicsBody` debris and moving boxes still ignore terrain.
- A large pile on fine cells is the most expensive case. The 60 bodies of `hills` cost 2.4 ms at p95 in .NET and 4 ms in WebAssembly while they fall.
- No sample shows bodies on terrain yet. Hardware other than this Linux machine is unmeasured.

Next action: PHYS-04.
