**Marble Run, 2026-12-24**

Demo of [GEO-01](https://github.com/TorstenDittmann/mantis/issues/547), after the [shape builders](2026-12-24-geo-01-shapes.md).

[Marble Run](../../samples/MarbleRun) races eight marbles through a coil, down stairs, around a bowl, through a glass pipe and into a tray. The track is six curves with `Solid` pieces along them, and the same solids give the picture and the colliders. The font of the sign is the only asset file.

**Verification**

```sh
dotnet run tests/marble-run-smoke.cs
dotnet run tests/examples-smoke.cs
```

All marbles reached the tray from forty different starts, and WebAssembly matched all 1,913 ticks of the recorded race.

**Remaining.** Nothing was timed on real hardware. A changed track can jam where it narrows, so run the first check after an edit.
