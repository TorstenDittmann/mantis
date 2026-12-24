**PHYS-08, cut and break any solid object, December 24, 2026.**

The engine half of [PHYS-08](https://github.com/TorstenDittmann/mantis/issues/557). The [guide](../cutting.md) shows how to use it.

- `Breakables` cuts solids of convex shapes along planes and breaks them into shards, again and again, up to a limit on the number of pieces.
- `Blade` cuts what an edge sweeps over. A static solid keeps the piece that holds an anchor.
- `CutGeometry` and `BreakableMeshes` draw the pieces. Cut faces have their own material and texture coordinates that match on both sides.
- `Structure.Rubble` lets pieces of a structure break into smaller ones. It is off unless a game sets it, so existing structures behave as before.
- No shader or host changed.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~BreakablesTests|FullyQualifiedName~StructureTests'
dotnet run tests/cutting-smoke.cs
```

Both pass on Linux x64. The browser matches all 421 frames of the cutting scene with the digests of the world and of every piece. Pictures used software renderers.

Known limits: shapes are convex, a cut removes the joints of a piece, and the shards of a shattered stone carry no load.

Next: a playable sample that slices statues, pillars and fruit with one blade.
