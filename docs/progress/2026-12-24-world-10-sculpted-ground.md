**WORLD-10, caves and ground to sculpt, December 24, 2026.**

The engine half of [WORLD-10](https://github.com/TorstenDittmann/mantis/issues/554). The [guide](../caves.md) shows how to use it.

- `Sculpture` blends, carves, roughens and paints shapes. `SculptedGround` turns one into ground in chunks that stream, can be dug, filled, smoothed and painted, and save their edits.
- `SculptedGeometry` draws each chunk at one of four levels. A chunk has extra vertices on its sides and edges that depend on the samples there alone, so any two levels meet without a crack and without skirts.
- `RigidWorld.AddGround` makes it a static body for rigid bodies, casts, `CharacterCapsule`, soft bodies and `NavMesh`. Bodies stand on the finest mesh whether or not a chunk is loaded.
- `Solid.Sculpted` makes single objects from the same shapes, with levels and a collider of hulls.
- No shader or host changed. `TriangleMesh` connects its triangles faster than before, with the same result.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~Sculpt|FullyQualifiedName~RigidCaveTests|FullyQualifiedName~SolidTests'
dotnet run tests/caves-smoke.cs
dotnet run tests/solids-smoke.cs
```

All pass on Linux x64. The browser has the same bits as .NET for every triangle, the bodies and the character. Pictures used software renderers.

What it showed:

- A sample exactly on the surface needs a side. A dig frees it and a fill takes it. Otherwise a hole that is filled again keeps a slit as thin as paper.
- Distances below the surface are not a way out for something buried, because filled holes leave small values where their walls were. The search for the nearest air is.

Next: a mining game in a glowing cave.
