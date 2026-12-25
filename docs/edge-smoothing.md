# Smooth edges without temporal anti-aliasing

[HDR](hdr.md) · [Temporal anti-aliasing](temporal-antialiasing.md) · [Dynamic resolution](dynamic-resolution.md) · [Render profiling](render-profiling.md)

Some players dislike the softness of temporal anti-aliasing (TAA), and multisampling (MSAA) costs more the larger the picture is. `SmoothEdges` is the simple third choice. One small pass finds jagged edges in the finished picture and blends along them, with the method known as FXAA.

```csharp
host.Renderer.SmoothEdges = true;
```

A game that has its own settings menu overrides [`CommandGame.SmoothEdges`](playability.md#keep-menus-responsive-during-pause) instead. The setting itself belongs to the host, so a settings page can change it between frames. A page passes `smoothEdges: true` to `createRenderer`, and exported pages accept `?smooth-edges=1`. `MANTIS_SMOOTH_EDGES=1` turns it on for any desktop game.

## Choose between the three

| | Smooths | Costs | Drawback |
| --- | --- | --- | --- |
| `SmoothEdges` | Every visible edge, including those in textures and shaders. | One pass over the picture. | Blurs fine detail a little. Wires thinner than a pixel still break up and shimmer in motion. |
| [MSAA](render-profiling.md#choose-quality) | Outlines of meshes. | Four samples per pixel in the world's targets. | Leaves masked leaves and bright highlights jagged. |
| [TAA](temporal-antialiasing.md) | Everything, including thin wires. | A motion pass, a resolve and history. | Can look soft or leave trails in motion. |

For a settings page with one list, set all three together:

```csharp
scene.Temporal = choice == "TAA" ? new TemporalAntialiasing() : null;
host.Renderer.AntialiasLitScenes = choice == "MSAA";
host.Renderer.SmoothEdges = choice == "FXAA";
```

`SmoothEdges` also works together with MSAA. A frame with active TAA skips it, since its edges are smooth already.

## What it covers

- It runs on lit scenes after the tone curve, color grading and screen functions, and before menus and the HUD, so text stays sharp.
- With a lower [render scale](dynamic-resolution.md) it runs before the picture is enlarged, on fewer pixels.
- A pixelated [lens](camera-views.md#apply-a-lens), debug views, and plain 2D or unlit scenes are left alone.
- With an [HDR output](hdr.md#show-highlights-on-an-hdr-screen) it keeps values above white.

A frame that used it lists `smooth-edges` in `GpuHost.ActiveEffects` and in the profile. With the setting off, nothing is compiled, allocated or drawn for it.

## Verify the result

```sh
dotnet run tests/hdr-output-smoke.cs -- --out artifacts/hdr-output
```

The [test](../tests/hdr-output-smoke.cs) draws eight tilted bars and compares them with a picture averaged from many offset frames. Smoothing has to at least halve the mean squared error on the desktop and in the browser. It took the error from 91.8 to 22.9 with software Vulkan. Flat areas and the interface must stay the same.
