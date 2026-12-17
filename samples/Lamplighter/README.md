# Lamplighter

[Watch the film](https://fresh-star-6209.yeet.page/) · [Both sources](https://fresh-star-6209.yeet.page/?tick=0&quality=review&profile=1) · [Point only](https://fresh-star-6209.yeet.page/?tick=240) · [Spot only](https://fresh-star-6209.yeet.page/?tick=480) · [Moon only](https://fresh-star-6209.yeet.page/?tick=720) · [Lighting guide](../../docs/local-lights.md)

A brass lantern swings across a village courtyard, sweeping the shadow of a pierced fountain railing over wet cobblestones. A second, cool light grazes the arched door on the right. Watch one slow camera move through four lighting conditions. The 16-second film needs no input.

## Reproduce the shot

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll`.

```sh
mantis run --project samples/Lamplighter --verify --expect-complete --save lamplighter.json
mantis inspect lamplighter.json lamp --tick 240
mantis inspect lamplighter.json arch --tick 480
mantis play --project samples/Lamplighter
mantis sequence --project samples/Lamplighter --tick 0 --until 960 --stride 240 --out artifacts/lamplighter-frames
mantis export web --project samples/Lamplighter --out artifacts/lamplighter-web
```

Pin a browser export with `?tick=240` to inspect a single light. The direction of the moon and the exposure stay fixed. The windows are emissive surfaces.

| Tick | Active local lights | Local shadow faces |
| ---: | --- | ---: |
| 0 | Warm point and cool spot | 7 |
| 240 | Point only | 6 |
| 480 | Spot only | 1 |
| 720 | Neither | 0 |
| 960 | Opening frame again | 7 |

## Change the lighting

[Game.cs](Game.cs) derives the camera position, lantern position and light powers from the simulation tick. Five small-angle pendulum cycles fit the loop. Each power fades smoothly and reaches exactly zero at switch-off. The headless replay tracks `lamp`, `arch` and `camera` and emits `lit` and `extinguished` at the transitions.

[Lantern.cs](Lantern.cs) builds the cage and chain in local coordinates so they follow the light as a rigid assembly. The source enclosure only draws in the color pass. The fountain, ironwork and selected doorway details cast shadows. Excluding the pavement, houses and small trim from the shadow passes keeps each of the six point-light faces inexpensive.

[Patterns.cs](Patterns.cs) generates sRGB base colors, tangent normals from relief fields, occlusion and roughness variations for the textured surfaces. [Geometry.cs](Geometry.cs) packs those maps once. [Village.cs](Village.cs) adds the shuttered windows, door and planting.
