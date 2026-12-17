# Foundry

[Watch the loop](https://fresh-cat-7217.yeet.page/) · [First light](https://fresh-cat-7217.yeet.page/?tick=0) · [Second light](https://fresh-cat-7217.yeet.page/?tick=360) · [Material guide](../../docs/materials.md)

A 12-second study of nine material samples under one moving directional light. The camera and specimens stay fixed. Compare columns to see the highlight spread as roughness increases. The illuminated graduations around each mount indicate the roughness factor.

| Row | Base color and relief | Metallic factor |
| --- | --- | --- |
| Copper | Brushed copper with recessed patches of green patina | 1, reduced locally by oxidation |
| Marble | Cool ivory with branching slate and gold veins | 0 |
| Walnut | Figured grain with knots and darker pores | 0 |

From left to right, roughness factors are 0.20, 0.46 and 0.80. A shared map modulates the factor within each row. The camera, mesh, UVs, textures, exposure and orientation stay the same across the columns.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll`.

```sh
mantis check --project samples/Foundry
mantis run --project samples/Foundry --verify --expect-complete --save foundry.json
mantis inspect foundry.json sun --tick 360
mantis play --project samples/Foundry
mantis sequence --project samples/Foundry --tick 0 --until 720 --stride 360 --out artifacts/foundry-frames
mantis export web --project samples/Foundry --out artifacts/foundry-web
```

Compare ticks 0 and 360 for light from the upper left and upper right. Tick 720 repeats the opening frame. Pin the browser export with `?tick=360` to inspect the second pose. The headless recording contains the direction to the light and builds no graphics resources.

## Material inputs

[Finishes.cs](Finishes.cs) generates 512 × 256 pixel maps from the local surface position. A finite difference of the relief field gives a tangent-space normal. Base color and emission are sRGB. Normals and the packed occlusion, roughness and metallic channels are linear. The copper emission map includes a stylized stationary studio fill. It stays fixed as the sun moves. The scene uses no environment lighting.

[Game.cs](Game.cs) shares one sphere vertex and index buffer between the nine meshes. Each mesh selects a region of the same PBR atlas. [Stand.cs](Stand.cs) uses constant material factors for the machined sockets and backplate. At 640 × 360 the sphere centers project near x = 170, 320, 470 and y = 68, 180, 292, with a radius of about 44 pixels. The replay needs no controller input or external assets.
