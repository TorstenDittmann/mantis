# Ridgeway

[Terrain guide](../../docs/terrain.md) · [Seasons guide](../../docs/seasons.md) · [Weather guide](../../docs/weather.md) · [Year check](../../tests/ridgeway-smoke.cs) · [Example checks](../../tests/examples-smoke.cs)

[![The same hills in spring, summer, autumn and winter](../../docs/ridgeway-year.jpg)](../../docs/seasons.md)

A courier carries mail from a village to a depot and back over seeded hills, and the errand takes a whole year. A steep ridge lies between them, and its only pass is far to the north. An old road leads over it and crosses a dry riverbed. Maples, birches, cherries and pines grow in groves, and the courier walks around their trunks. The bundled replay takes 2,568 ticks, 43 seconds:

| Tick | Season | Change | Effect |
| --- | --- | --- | --- |
| 0 | Spring | The ridge is whole | The courier heads for the pass |
| 60 | | You dig a cut through the ridge | It uncovers an old voxel wall, so the detour stays the only way |
| 120 | | You break the wall | The courier turns around and takes the cut |
| 528 | Summer | The grass is high and the crowns are full | |
| 1,097 | | The courier nears the depot | The ridge is evicted |
| 1,128 | Autumn | Birches turn yellow, maples red, and the wind strips them | |
| 1,378 | | The courier is on its way back | The ridge loads again with the cut unchanged |
| 1,728 | Winter | Snow settles on the ground, the roofs and the pines | |
| 2,153 | | The courier is home | It waits for spring |
| 2,328 | Spring | The snow thaws and the cherries bloom again | |

The run completes when the courier is home and the new leaves are out. Press Space to dig and again to break the wall.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Ridgeway --verify --expect-complete --save ridgeway.json
mantis inspect --project samples/Ridgeway ridgeway.json terrain --tick 1400
mantis inspect --project samples/Ridgeway ridgeway.json year --tick 1500
mantis play --project samples/Ridgeway
```

`courier.on` names the ground under its feet: grass, rock, gravel or dirt. `terrain` holds the resident tiles, the changed samples and a digest of the cut. `year` holds the season, the temperature, and how many leaves are left and have turned.

## One calendar

[Almanac.cs](Almanac.cs) turns the tick into a season, a day for the [sun](../../docs/day-night.md) and the [weather](../../docs/weather.md). Nothing else keeps time, so a seek to any tick shows the same leaves, flakes and puddles. The seasons do not touch the errand: the courier takes every step at the same tick in snow as in summer.

| File | What it holds |
| --- | --- |
| [Game.cs](Game.cs) | The simulation: the hills, the courier, the cut and where plants grow |
| [View.cs](View.cs) | The camera, the sky, the old wall and the season dial |
| [Postman.cs](Postman.cs), [Cottage.cs](Cottage.cs) | The courier with its bag, and the timbered cottages |
| [Plants.cs](Plants.cs) | Trees from sprays of scanned leaves, flowers and grass, and distant trees as [impostors](../../docs/impostors.md) |
| [Leaves.cs](Leaves.cs), [Precipitation.cs](Precipitation.cs) | Leaves and petals in the air, and flakes and rain |
| [Country.cs](Country.cs) | The hills and mountains beyond the walkable ground |
| [Scans.cs](Scans.cs) | The scanned materials, stones and people. [ASSETS.md](ASSETS.md) names their sources |
| [Art/ground.glsl](Art/ground.glsl), [Art/land.glsl](Art/land.glsl) | The ground and the far hills, which turn with the grass and gather fallen leaves |
| [Art/sway.glsl](Art/sway.glsl), [Art/shed.glsl](Art/shed.glsl) | Plants that bend in the [wind](../../docs/wind.md), and shadow casters that shed their leaves |

After changing a function in `Art`, run `mantis prepare --project samples/Ridgeway`. After changing a tree or its pictures, run `mantis bake --project samples/Ridgeway`.
