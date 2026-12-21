# PHYS-03 · Breakable structures

[Issue #303](https://github.com/TorstenDittmann/mantis/issues/303). `Mantis.Core` now has [`StructureDesign` and `Structure`](../structures.md). A design is a set of convex pieces, bonded where their faces touch. After each change, a direct solver finds the static load on every bond, treating pieces as rigid and bonds as elastic seams. Overloaded bonds break, and whatever loses the ground turns into welded rigid bodies. `StructureObstacles` keeps standing pieces and resting debris on a `NavMesh`. `Save`, `Unload` and `Load` stream a ruin out and back bit for bit.

`RigidWorld` gained `SetMotion`, `Remove`, `RemoveJoint`, `Sleep` and a list of contacts with impulse and approach speed. Freed slots are used again. Its save format is now version 2, and version 1 still loads. The digests of the eight stress scenes did not change.

[Keystone](../../samples/Keystone) covers the requested outcome in 2,040 ticks. A hall holds without one pillar at 92% of its strength and falls without the second. The porters go around the ruin, before and after it was streamed out.

Verified on Linux x64 with `StructureTests`, `RigidChangeTests`, the Release suite, `tests/examples-smoke.cs` and `tests/keystone-smoke.cs`. The last one matches every tick in Chromium WebAssembly and checks the sunlight on the floor and an identical picture after the return. Pictures used software renderers.

Not measured: physical hardware. An earlier version solved the loads with conjugate gradients and took 160 ms where the direct solver takes 10 ms, for a slab of 312 pieces. Loads from people, vehicles and resting debris, different stiffness by material and pieces that split further are left to later work. BridgeWakes keeps its directed collapse.
