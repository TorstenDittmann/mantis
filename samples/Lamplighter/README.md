# Lamplighter

[![An amber lantern and blue doorway](../../docs/lamplighter.jpg)](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html)

[Watch the film](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html) · [Both sources](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html?tick=0&quality=review&profile=1) · [Point only](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html?tick=240) · [Spot only](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html?tick=480) · [Moon only](https://intelligent-cloud-e0a0.yeet.page/lamplighter-5e65ea15/index.html?tick=720) · [Lighting guide](../../docs/local-lights.md)

A brass lantern swings across a village courtyard, sweeping the shadow of a pierced fountain railing over wet cobblestones. A second, cool light grazes the arched door on the right. Watch one slow camera move through four lighting conditions. The 16-second film needs no input.

## Reproduce the shot

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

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

## Edit the models

Pin tick 68 to see the star motif on the lantern and the railing together. The [lantern](Art/vesper.sculta) has its origin at the flame. Its upper link meets the hook 2,510 mm above that origin. The [basin](Art/basin.sculta), [gallery](Art/gallery.sculta) and [water jets](Art/spring.sculta) share a floor-level origin so you can change the ironwork without moving the water.

The [Sculta sources](Art/) also include the double doors, shuttered windows, footbridge, bench, glazed planters and anemones. All ten original models and their [GLBs](Assets/) use the [repository license](../../LICENSE). Each assembly loads once as a colored mesh, with a shared finish for its parts. The film runs from the checked-in meshes without Sculta.

To rebuild the meshes after an edit, run these commands at the repository root.

```sh
bun install --cwd tools/sculta --frozen-lockfile --ignore-scripts
dotnet run tools/sample_models.cs -- --project Lamplighter --write
```

## Change the lighting

[Game.cs](Game.cs) derives the camera position, lantern position and light powers from the simulation tick. Five small-angle pendulum cycles fit the loop. Each power fades smoothly and reaches exactly zero at switch-off. The headless replay tracks `lamp`, `arch` and `camera` and emits `lit` and `extinguished` at the transitions.

[Lantern.cs](Lantern.cs) moves the chain, cage and frosted chimney together. The enclosure draws only in the color pass so it cannot block its own light. The fountain, railing, door, stone arch, bench and planters cast shadows. The pavement, houses, water jets and small trim stay out of all six point-light shadow passes.

[Patterns.cs](Patterns.cs) generates sRGB base colors, tangent normals from relief fields, occlusion and roughness variations for the textured surfaces. [Geometry.cs](Geometry.cs) packs those maps once. [Village.cs](Village.cs) adds the shuttered windows, door and planting.
