# Verdigris

[Surface shader guide](../../docs/surface-shaders.md) · [Material guide](../../docs/materials.md)

A 12-second study of polished and weathered copper under a light that swings from left to right. Every urn uses the same vertex array and the same [surface function](Art/copper.glsl). The function adds green patina on upward faces and in streaks, roughens it and removes its metallic response. Bare metal keeps a fine brushed roughness.

| Draw | Material instance | Instance color X | Result |
| --- | --- | --- | --- |
| Left pedestal | `polished` with `patina` 0 | 1 | Bare copper |
| Right pedestal | `weathered`, derived with `With("patina", 1)` | 1 | Full verdigris |
| Front row, one batch | `weathered` | 0, 0.25, 0.5, 0.75, 1 | Coverage grows from left to right |

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis check --project samples/Verdigris
mantis run --project samples/Verdigris --verify --expect-complete
mantis sequence --project samples/Verdigris --tick 0 --until 360 --stride 360 --out artifacts/verdigris-frames
mantis export web --project samples/Verdigris --out artifacts/verdigris
```

`check` lists both instances under `shaderMaterials["3d"]`. Their parameters differ only in `patina`. Ticks 0 and 360 light the urns from opposite sides. Tick 720 repeats the opening state.

The prepared shader is committed under `Assets/`, so building, running and exporting need no shader compiler. After editing [copper.glsl](Art/copper.glsl) or [the recipe](Art/prepare.json), install glslang and SPIRV-Cross and run `mantis prepare --project samples/Verdigris`. [Gallery.cs](Game.cs) creates the instances, [Vessel.cs](Vessel.cs) turns the urn profile and [Studio.cs](Studio.cs) bakes the softbox panorama at startup.
