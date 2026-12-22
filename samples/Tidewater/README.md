# Tidewater

[Water guide](../../docs/water.md) · [Terrain guide](../../docs/terrain.md) · [Example checks](../../tests/examples-smoke.cs)

[![A river, a beach, a splash, the waterline, the view under a boat and its wake](../../docs/tidewater.jpg)](../../docs/water.md)

Crates wait behind a boom at the top of a river. A boat lies stranded on the beach of the cove below. The bundled replay takes 2,879 ticks:

| Tick | Change | Effect |
| --- | --- | --- |
| 60 | You open the boom | Six crates run the rapids between the boulders |
| 240 | The tide starts to rise | It climbs two meters in 23 seconds |
| 1,215 | The boat floats | Its motor bites and takes it across the cove |
| 1,500 | You push a boulder off the cliff | It splashes 97 ticks later and rocks everything nearby |
| 1,900 | The camera dives | The waterline crosses the screen, and the boat passes overhead |
| 2,585 | The boat reaches the mooring post | A short line holds it |

The run completes when the boat is moored and all six crates have reached the cove. Press Space to open the boom and again to push the boulder.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Tidewater --verify --expect-complete --save tidewater.json
mantis inspect --project samples/Tidewater tidewater.json boat --tick 1300
mantis play --project samples/Tidewater
```

`boat`, `boulder` and `crate-0` to `crate-5` have a position, a speed and the share under water. `water` has the level of the tide. The rules are in [Game.cs](Game.cs), the ground and the river in [Cove.cs](Cove.cs), and the drawing in [View.cs](View.cs). After changing [Art/ground.glsl](Art/ground.glsl), run `mantis prepare --project samples/Tidewater`.
