# Camera views and lenses

A scene can draw extra cameras into textures before the main camera. Use them for a CCTV feed on an in-room monitor, a mirror, a scope or a picture-in-picture view. A full-screen `Lens` adds pixelation, scanlines and a vignette to the main camera or to any view. The desktop and browser hosts render both features with the same WebGPU renderer. For several players at one screen, use [panes](split-screen.md), which draw every effect and an interface for each.

## Show a camera on a monitor

```csharp
using System.Numerics;
using Mantis.Rendering;

var feed = new RenderTexture(256, 144);           // Create once and keep it.
var monitor = new Mesh(screenVertices, screenIndices)
{
    Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One), // Black base, full emission.
    Maps = new SurfaceMaps(Emissive: new TextureMap(feed.Image)),
    Uv1 = screenUv1
};

// In Draw:
scene.Lighting = lighting;                         // Views need a lit scene.
scene.Add(monitor, monitorModel, Vector4.One);
scene.Views.Add(CameraView.Look(feed, new CameraPose(cctvEye, cctvTarget, .9f))
    with { Lens = new Lens(PixelSize: 3, Scanlines: .3f, Vignette: .4f) });
```

`RenderTexture.Image` is an `Atlas` that stands for the GPU image. Pass it to any `TextureMap`, normally the `Emissive` or `BaseColor` slot. Those slots decode sRGB, which matches the stored display colors. The usual sampler settings apply. A mip filter samples the single level. CPU tools and headless runs see opaque black pixels of the right size.

## Show a camera in the HUD

`Hud.Image` takes a `RenderTexture`, so a minimap, a rear mirror or a picture-in-picture needs no geometry:

```csharp
var map = new RenderTexture(256, 256);             // Create once and keep it.

// In Draw:
scene.Views.Add(new CameraView(map, fromAbove, eyeAbove));
hud.Begin(aspect);
hud.Image(new HudRect(hud.Width - 72, 8, 64, 64), map);
hud.AppendTo(scene);
```

A source rectangle in pixels of the texture shows a part of it, and the tint darkens or fades it. The colors appear as the view graded them. An [ImageView](ui.md#build-an-interface-screen) widget shows the same picture through `UiTexture.FromView(map)`.

## Recolor a feed

To recolor a feed, for example grey with a green tint, give the monitor a [surface shader](surface-shaders.md#read-surface-maps) as well. The function receives the sampled feed in `s.emissive` or `s.baseColor`.

## How a view draws

- A `CameraView` draws the scene's own batches, lighting, local lights, environment and shadow maps with its own camera. The shadow maps are rendered once per frame and shared.
- Each view builds its own [local light](local-lights.md) clusters from its camera, so lamps that the main camera cannot see still light the view.
- `Eye` sets the position used for specular light and haze. `CameraView.Look` fills it from a `CameraPose` and matches the target's aspect ratio. With the primary constructor, pass any `ViewProjection` and its eye.
- Views skip HUD overlays, so a HUD can show a view without appearing in it. A view also skips every draw whose maps sample its own target, so a camera that sees its own monitor shows the clear color there.
- `ClearColor` defaults to the scene's. `Tint` is the view's own RGB multiplier. The scene's `PostTint` and `Lens` apply only to the main camera. HDR exposure applies to the world and to every view.
- A view sees what the scene submits. If you cull batches against the main camera, include the batches the view needs too.
- A texture keeps its last image while no view draws it. Draw an expensive camera every few frames by adding its view only on those frames. A texture that a material samples before any view has drawn it is black.
- Each target may appear once per frame. A scene accepts up to `CameraView.Limit` (8) views. Every view redraws the world at the texture's size, so keep feeds small. `RenderTexture.MaxSize` is 2048.

The [render graph](render-graph.md) schedules a `Views` stage after `Shadow` and before `Opaque`. It writes `ViewColor`, which the world then reads.

## Apply a lens

```csharp
scene.Lens = new Lens(PixelSize: 6);                       // Chunky pixels on the main camera.
scene.Views.Add(view with { Lens = new Lens(4, .5f, .3f) }); // CCTV look on one view.
```

| Field | Range | Effect |
| --- | --- | --- |
| `PixelSize` | 0 to 64 | Shows one source pixel per square block, counted from the top left. 0 and 1 disable it. |
| `Scanlines` | 0 to 1 | Darkens every other row of blocks by this fraction. |
| `Vignette` | 0 to 1 | Darkens toward the corners. The corners lose this fraction. |
| `Rows` | 0 to 4320 | Number of block rows across the output height, such as 360. Replaces `PixelSize`, and the block size can be fractional. See [rows](screen-shaders.md#size-pixels-by-rows). |
| `Screen` | effect or null | A [project screen function](screen-shaders.md) that runs after the built-in effects. |
| `Time` | finite | Seconds passed to the screen function. |

The lens runs in the post-processing pass after HDR tone mapping and the tint, in display space. Setting `scene.Lens` enables that pass even without a tint or HDR. The HUD is drawn afterwards and keeps its pixels. For colour grading, dither, fringing, grain or any other per-pixel effect, write a [screen function](screen-shaders.md).

## Diagnose and verify

- The desktop host reports `NativeHost.RenderTextures`, includes view attachments in `TargetCount` and `TargetBytes`, and times the stage in `LastTimings.ViewsMs` and `PassStats(FrameStage.Views)`.
- The browser reports `mantisProfile.passes.views` and `mantisProfile.textures.renderTextures` with `?profile=1`.

`CameraViewTests` covers planning, validation and allocation-free planning. On Linux, `dotnet run tests/views-smoke.cs` builds a fixture for both backends. It checks a 64x64 monitor pixel by pixel at review and multisampled cinematic quality: orientation, view and main lenses, a kept image, the self-view skip, release and reallocation, HDR grading, and the picture in the HUD. It requires the same tools as the other [render probes](render-graph.md#diagnose-and-verify).
