**PHYS-09, soft bodies that squash and spring back, December 24, 2026.**

The engine half of [PHYS-09](https://github.com/TorstenDittmann/mantis/issues/562). The [guide](../soft-bodies.md) shows how to use it.

- `SoftDesign` fills a ball, a capsule, a box or any closed mesh with tetrahedra.
- `SoftWorld` moves the bodies next to a `RigidWorld`. They keep their volume, push rigid bodies and are pushed by them, lie on terrain, collide with each other and fall asleep. `Save` and `Restore` continue with the same bits.
- `SoftMesh` lets a detailed mesh follow a body.
- No shader or host changed, and nothing changes for games without soft bodies.

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/soft-bodies-smoke.cs
dotnet run -c Release --project benchmarks/Mantis.PhysicsBench -- --check
```

All pass on Linux x64. The browser matches all 541 frames of the scene, including a restore halfway. The volume of a body stays within 3 %, and within 4 % at the bottom of a pile of 64. A pile of 32 jelly balls costs 7.5 ms per tick in .NET on a cloud vCPU while it moves and nothing once it lies still. Pictures used software renderers.

Known limits: a body does not collide with itself and cannot tear, and triggers, water and the casts of the rigid world do not see it.

Next: a playable sample in which a jelly creature squeezes through pipes.
