# Meridian

[Sun shadow guide](../../docs/sun-shadows.md) · [Cross-host shadow test](../../tests/cascades-smoke.cs)

[![Pergola slats cast striped noon shadows in a sundial yard](../../docs/meridian.jpg)](../../docs/sun-shadows.md)

A 16-second walk through a sundial yard. The camera follows the same eased path twice. Ticks 0–479 use a high noon sun and ticks 480–959 a low sunset sun with long shadows. Four cascades cover 45 meters from the camera.

| Object | Size | What to look for |
| --- | --- | --- |
| Gnomon | 1.5 cm blade | A sharp wedge across the dial plate at noon |
| Picket fence | 4 cm pickets | Separate picket shadows at the fence base at noon |
| Pergola | 5 cm slats | A striped floor at noon that stretches into long bars at sunset |
| Wire | 1 cm | Where a shadow texel is wider than the wire, its shadow breaks into dashes. The dashes stay fixed while the camera moves. |
| Bench and block | Resting on the ground | Contact shadows along the base at sunset |

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis check --project samples/Meridian
mantis run --project samples/Meridian --verify --expect-complete
mantis sequence --project samples/Meridian --tick 0 --until 720 --stride 240 --out artifacts/meridian-frames
mantis benchmark --project samples/Meridian --quality review --tick 719 --frames 1 --width 960 --height 540
mantis export web --project samples/Meridian --out artifacts/meridian
```

`check` lists the `shadow`, `depth` and `opaque` stages. Ticks 240 and 720 show the same camera position at noon and at sunset. In the benchmark, `passes.shadow.cascades` lists draw calls and triangles for each cascade. In a browser export with `?profile=1`, read the same field from `window.mantisProfile`.

All geometry is built from scaled cubes in [Game.cs](Game.cs). Its bounced light is [baked](../../docs/baked-light.md) once for each sun and switches with it. Run `mantis bake --project samples/Meridian` after moving either. To compare stability, set `StableTexels = false` in `Yard.Draw` and watch the fence and wire shadows crawl while the camera moves.
