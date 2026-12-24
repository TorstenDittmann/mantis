**PHYS-07 · Holdfast, a climb through a collapsing tower**

Issue: [#549](https://github.com/TorstenDittmann/mantis/issues/549). Guide: [Walk on anything](../physics.md#walk-on-anything).

- [Holdfast](../../samples/Holdfast) is a playable climb to the bell of a clock tower. The climber crosses rubble, a tipping slab, a floor on ropes, a swinging stair and a tilted, turning wheel, and hangs from a wall that leans out. Each part falls once the climber is past it.
- `tests/holdfast-smoke.cs` replays the 2,521 ticks in .NET and in WebAssembly. The states match on every tick, with digests of the climber and of every body.
- While it was made, 12 players with random input ran for 12,000 ticks each. None fell out of the world or stayed stuck.

```sh
dotnet run tests/holdfast-smoke.cs
```
