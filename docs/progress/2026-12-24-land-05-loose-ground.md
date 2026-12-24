**LAND-05, loose sand, snow and mud, December 24, 2026.**

The engine half of [LAND-05](https://github.com/TorstenDittmann/mantis/issues/558). The [guide](../loose-ground.md) shows how to use it.

- `LooseGround` is a grid of whole numbers over a `Terrain`. Loads press it down and push it aside, and it slides at the angle of its material. `Surface` is an ordinary terrain, so bodies, characters, casts and navigation need nothing new.
- `VehicleWheel.Width` gives a wheel a tread: it stands on the mean of the ground below it, sinks in by its load and digs itself in when it spins.
- Ruts outside the streaming radius are packed. A tick has the same result with and without them in memory.
- `LooseGeometry` replaces touched terrain tiles with squares of matched detail. No shader or host changed. Marks are vertex colors, so it shares nothing with the marks in the weather's thin snow cover except the places in `Presses`.

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~LooseGroundTests
dotnet run tests/loose-ground-smoke.cs
```

All pass on Linux x64. The browser has the same bits as .NET for the ground and the bodies. Pictures used software renderers. On this container a truck that drives through sand costs about 0.3 ms per tick for the ground, on top of 0.4 ms for the rigid world.

What it showed:

- A wheel that presses where it stands climbs the wall it has just made. It has to press where the next tick takes it, and the work must slow the body instead of lifting it.
- Material flows back under a resting body and lifts it for ever, unless the slide treats the body as a roof.
- The interpreter in the browser read a `Vector4` argument from the wrong place when it followed `LooseSpot` in a delegate. The tint function takes the color first.
- The terrain's tiles have no walls below their edges, so a finer square next to one must use exactly its vertices there.

Next: a truck that crosses dunes, mud and a snowy pass.
