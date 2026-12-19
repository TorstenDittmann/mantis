# Glasshouse

[![An armillary sphere beneath an iron and glass roof](../../docs/glasshouse.jpg)](https://brilliant-fish-5a44.yeet.page/glasshouse-73ba5aa9/index.html)

[Watch the loop](https://brilliant-fish-5a44.yeet.page/glasshouse-73ba5aa9/index.html) · [Inspect tick 480](https://brilliant-fish-5a44.yeet.page/glasshouse-73ba5aa9/index.html?tick=480&profile=1&quality=review) · [Frame profiler](../../docs/render-profiling.md#inspect-one-frame)

Follow a brass armillary sphere through a tropical conservatory. The camera glides above a mosaic path, passes the warm lamps and returns to its starting point after 16 seconds. The film plays without input. Watch the enamel belt turn in front of the glowing sun as the color grade cools.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Glasshouse --verify --expect-complete --save glasshouse.json
mantis inspect glasshouse.json camera --tick 480
mantis check --project samples/Glasshouse
mantis benchmark --project samples/Glasshouse --quality review --tick 479 --frames 1 --width 640 --height 360
mantis play --project samples/Glasshouse
mantis sequence --project samples/Glasshouse --tick 0 --until 960 --stride 240 --out artifacts/glasshouse-frames
mantis export web --project samples/Glasshouse --out artifacts/glasshouse-web
```

The headless replay records the camera, armillary rotation and tint without creating a renderer. Add `?tick=480` to the served web export to hold the closest view. The opening pose and warm color grade repeat at tick 960. End a looping video at tick 959.

## Edit the models

At tick 367 the full instrument fits between the last pair of lamps. At tick 480 the close-up shows the minute marks and jewel settings. The [fixed stand and hour circle](Art/solarium.sculta) meet the [rotating hoops](Art/zodiac.sculta) at a height of 2,850 mm. [Game.cs](Game.cs) gives the [glass sun](Art/helios.sculta) its own emissive material and shares the rotation between the sun and hoops.

The other six [Sculta sources](Art/) supply the roof ornaments, urns, lamps, mosaic inlays, hibiscus and lotus flowers. Each assembly loads once as a colored mesh. The sample draws repeated copies in batches and generates its own foliage and glass atlas. All nine original models and their [GLBs](Assets/) use the [repository license](../../LICENSE).

The checked-in meshes run without Sculta. To rebuild them after an edit, run these commands at the repository root.

```sh
bun install --cwd tools/sculta --frozen-lockfile --ignore-scripts
dotnet run tools/sample_models.cs -- --project Glasshouse --write
```

## Trace the five passes

For this version of the scene, the native 640 × 360 review frame at tick 480 submits 26 draws and 1,626,891 triangles including shadows. The transparent geometry fits in one draw. Use `measurements.lastFrame.passes` to see the breakdown. The browser exposes this data under `window.mantisProfile` with `?profile=1`.

| Stage | What to look for |
| --- | --- |
| Shadow | The ribs, palms and leaves cast moving silhouettes onto the path. |
| Opaque | [Ironwork.cs](Ironwork.cs) places the arch ornaments and lamps. [Flora.cs](Flora.cs) grows the palms and positions each flower. The brass reflects the skylight. |
| Transparent | [Glass.cs](Glass.cs) sorts the panes, mist, lamp halos and pollen by camera depth, farthest first. They share one mutable vertex buffer and a fixed index buffer. |
| Post-process | [Game.cs](Game.cs) varies the whole scene from amber at tick 0 to cool blue at tick 480. |
| HUD | The ivory viewfinder marks keep a constant color after grading. |

The glass uses alpha blending and a procedural highlight pattern. For a simple comparison, remove the `DrawGlass(shot)` call or set `_scene.PostTint` to `null` and capture the same tick. Compare the reported stages and the appearance of the distant fanlight.
