# Debug captures

A debug capture draws one channel of the lit world instead of the shaded frame: albedo, normals, roughness, depth, object IDs, direct light, indirect light, reflections, shadows, motion, overdraw or light probes. The desktop and browser hosts write the same encodings, so a pixel means the same thing on both hosts. Use an object ID capture to trace a wrong pixel to the draw and input file behind it. To see colliders, routes and other things a game computes, use [debug drawing](debug-drawing.md).

## Capture a pass

Run from the checkout with the installed tool or use `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll` in its place. Captures need a WebGPU device on Vulkan or Metal. [Software Vulkan](../src/Mantis.Native/README.md#runtime) works.

```sh
mantis run --project samples/Threshold --verify --save threshold.json
mantis capture --project samples/Threshold --from threshold.json --tick 120 --pass normals --out normals.png
```

`--pass` takes one of these names. The MCP `capture` tool accepts the same names as `"pass"`.

| Pass | Pixel value |
| --- | --- |
| `albedo` | Base color after maps, vertex colors, instance tints and surface functions, sRGB encoded. |
| `normals` | World-space shading normal after normal maps, as `0.5 + 0.5 n`. A wall facing +Z is (128, 128, 255). |
| `roughness` | Perceptual roughness as grey. Legacy surfaces report 1. |
| `depth` | Distance `d` from the eye as grey `255 (1 - log2(1 + d) / log2(1025))`. Black is beyond 1024 units or empty. |
| `ids` | The draw's index in `Scene.Batches` as a color. See [trace a pixel](#trace-a-pixel-to-its-file). |
| `direct` | Sun and local light reflected by the surface, after shadows and exposure, sRGB encoded. |
| `indirect` | Diffuse light from the environment, or the constant ambient term without one, sRGB encoded. |
| `reflections` | Specular reflection of the environment, sRGB encoded. Black without `Scene.Environment`. |
| `shadows` | Sun visibility after cascades, contact shadows and cloud shadows. White is fully lit. |
| `motion` | Screen motion since the previous tick. Red is 128 plus eight times the motion to the right in pixels, green the same for downward motion. Blue is 255 for a surface with history, 128 without. The background moves with the camera's rotation and counts as a surface with history, except under an orthographic camera, where blue is 0. |
| `overdraw` | Fragments of world draws that passed the depth test, as grey rising by 4 per fragment. 63 or more saturate. |
| `probes` | Light of the nearest probe of [live](live-light.md#look-at-the-probes) or [baked](baked-light.md) light on a white surface, after exposure, sRGB encoded. Magenta marks a probe inside a wall. Black without probes. |

A debug capture draws only the main camera of a lit 3D scene. It turns off HDR, bloom, [post effects](post-effects.md), the lens, screen functions, [resolve functions](accumulation.md), fog and the HUD, clears to black and draws single-sampled, so every pixel holds an exact value. Transparent draws replace what is behind them instead of blending, so `ids` names the front-most surface as [picking](picking.md) does. Camera views keep their normal output. A motion capture draws the previous tick first and needs no `Scene.Temporal`. With `Scene.Weather`, falling rain and snow disappear with the fog, but albedo, normals and roughness show surfaces after wetness, puddles and snow cover, and a lightning flash counts as direct light. Pixels count from the top left.

Legacy surfaces without a `PbrMaterial` shade in display colors. They report their vertex and atlas color as albedo, the sun and sky terms of the default surface as direct and indirect light, and no reflections. The sky reports only its object ID and overdraw. A capture rejects a scene without `Scene.Lighting` and one with more than 16,384 draws.

A `sequence` takes `--pass` too and draws the channel on every frame it writes. Its receipt names the pass. Motion is the exception, because each of its frames needs the tick before it. [Route checks](route-checks.md) use sequences of `shadows` and other channels to say which channel changed first.

```sh
mantis sequence --project samples/Glasshouse --tick 0 --until 120 --stride 30 --pass shadows --out shadows
```

## Trace a pixel to its file

Add `--x` and `--y` to any pass. The receipt's `debug.pixel` gives the pixel's bytes and, from a second object ID frame of the same tick, the draw under it.

```sh
mantis capture --project game --tick 5 --pass normals --x 295 --y 135 --out normals.png
```

```json
{"pass":"normals","draws":null,
 "pixel":{"x":295,"y":135,"rgba":[128,128,0,255],"distance":null,
  "hit":{"draw":1,"color":"#3c6ef2","objectId":"faulty","stage":"world",
   "source":{"asset":"faulty","file":"Assets/models/faulty.obj","part":null,"material":null},
   "material":null,"kind":"pbr"}}}
```

Blue 0 means the normal points away from the camera, so the panel's OBJ file has reversed normals. An `ids` capture also lists every draw in `debug.draws` with its color, object ID and source, so any pixel of the PNG can be looked up later. From C#, `RenderDebug.DrawOf(r, g, b)` returns the draw of a color and `ScenePicker.DescribeDraw(scene, draw)` describes it. `distance` decodes a `depth` pixel.

The CPU [pick](picking.md) of the same pixel reports the same draw. Prefer `pick` when no GPU is available. Use a capture when the question is what the renderer drew.

## Use it from a host

`NativeHost.Debug` and the web renderer's `Debug` take a `DebugView`. Changing it on the desktop rebuilds the lit pipelines once. `NativeHost.KeepPixels` keeps each captured frame in `Pixels`, and `NativeHost.Read(scene)` draws a frame and returns its RGBA bytes. `RenderDebug.EncodeMotion` turns the motion vectors of [temporal anti-aliasing](temporal-antialiasing.md) into the motion encoding.

## Test

```sh
dotnet run tests/debug-smoke.cs
dotnet run tests/debug-smoke.cs -- --out artifacts/debug
```

The test draws every pass of a fixture on desktop software Vulkan and Chromium WebGPU and compares interior pixels with values computed from the same numbers. It then makes a project with a sound panel and one whose OBJ normals are reversed, finds the reversed panel in a normals capture and traces one of its pixels to `Assets/models/faulty.obj` and draw 1. It needs Lavapipe and Chromium; the first run restores Playwright.
