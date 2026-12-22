# Ridgeway

[Terrain guide](../../docs/terrain.md) · [Navigation guide](../../docs/navigation.md) · [Example checks](../../tests/examples-smoke.cs)

[![The detour, the uncovered wall, the open cut and the way home](../../docs/ridgeway.jpg)](../../docs/terrain.md)

A courier carries mail from a village to a depot and back over seeded hills. A steep ridge lies between them, and its only pass is far to the north. An old road leads over it and crosses a dry riverbed. Pines grow in groves, and the courier walks around their trunks. Gusts cross the hills and bend the grass, the shrubs and the pines in turn, and the grass gives way to the courier and to the falling wall. The bundled replay takes 2,153 ticks:

| Tick | Change | Effect |
| --- | --- | --- |
| 0 | The ridge is whole | The courier heads for the pass |
| 60 | You dig a cut through the ridge | It uncovers an old voxel wall, so the detour stays the only way |
| 120 | You break the wall | The courier turns around and takes the cut |
| 1,097 | The courier nears the depot | The ridge is evicted |
| 1,378 | The courier is on its way back | The ridge loads again with the cut unchanged |

The run completes when the courier is home. Press Space to dig and again to break the wall.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Ridgeway --verify --expect-complete --save ridgeway.json
mantis inspect --project samples/Ridgeway ridgeway.json terrain --tick 1400
mantis play --project samples/Ridgeway
```

`courier.on` names the ground under its feet: grass, rock, gravel or dirt. `terrain` holds the resident tiles, the changed samples and a digest of the cut. The simulation is in [Game.cs](Game.cs) and the drawing in [View.cs](View.cs). [Art/ground.glsl](Art/ground.glsl) blends the ground, [Plants.cs](Plants.cs) shapes the plants and draws far pines as [impostors](../../docs/impostors.md), [Art/sway.glsl](Art/sway.glsl) bends them in the [wind](../../docs/wind.md), and [GroundTextures.cs](GroundTextures.cs) makes its textures from noise. After changing a shader function, run `mantis prepare --project samples/Ridgeway`. After changing the pine, run `mantis bake --project samples/Ridgeway`.
