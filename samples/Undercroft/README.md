# Undercroft

[Decal guide](../../docs/decals.md) · [Cross-host decal test](../../tests/decals-smoke.cs)

A 12-second film of a cellar that collects marks. Every mark is a [projected decal](../../docs/decals.md) on the existing floor, walls, pillar and panel. The schedule is fixed, so any tick can be drawn again, and the last tick shows the clean cellar of tick 0.

| Mark | Ticks | What to look for |
| --- | --- | --- |
| Grime | 0 | One box wraps the front corner of the pillar, which is turned 45 degrees. Three boxes bend over the joint between the floor and the back wall, each added to both surfaces. Soot runs above the pipe's drop |
| Footprints | 30–324 | 22 boot prints along a diagonal walk. The set keeps 14. Older prints fade out over three seconds after eviction |
| Puddles | 60, 250, 470 | Dark, glossy patches under the dripping pipe. Each dries over four seconds |
| Chips | 120–300 | Five craters with dents from a normal map. The set keeps four, so the first fades out at tick 300 |
| Breach | 420 | The plaster panel bursts into dust and rubble, takes its chips with it and shows the lit storeroom behind it |
| Rebuilt | 540 | The panel returns clean. A new chip lands at tick 600 |

Every chip and the breach also play an [impact effect](../../docs/impacts.md) with sparks, dust and falling crumbs. The game records each impact once with its tick, so any tick rebuilds the same pieces. The rubble is gone before the panel returns.

The bounced light is [baked](../../docs/baked-light.md) twice, once with the panel standing and once with the storeroom lamp shining through the gap. Run `mantis bake --project samples/Undercroft` after moving a wall or a lamp.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis check --project samples/Undercroft
mantis run --project samples/Undercroft --verify --expect-complete
mantis sequence --project samples/Undercroft --tick 0 --until 600 --stride 120 --out artifacts/undercroft-frames
mantis export web --project samples/Undercroft --out artifacts/undercroft
dotnet run tests/undercroft-smoke.cs -- artifacts/undercroft
```

`State` reports the panel, footprints placed, chips on the panel and puddles placed. `breached` and `rebuilt` events mark the panel changes. [Game.cs](Game.cs) holds the schedule and the cellar, and [Looks.cs](Looks.cs) generates the 64 × 64 decal images and materials at startup. All geometry is built from scaled cubes.
