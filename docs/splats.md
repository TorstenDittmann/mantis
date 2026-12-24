# Show captured scenes as Gaussian splats

[Documentation](README.md) · [Photo scans](scans.md) · [Asset preparation](preparation.md) · [Frame graph](render-graph.md)

A Gaussian splat scene is a cloud of soft colored ellipsoids that a program such as Brush, Postshot or the original 3DGS trainer fits to photos of a real place. It shows fine things that a mesh handles badly, such as leaves, wires and reflections, with the light of the day it was captured. Mantis imports such clouds, sorts them on the graphics card in every frame and draws them together with ordinary models.

```json
{
  "splats": {
    "square": {
      "source": "square.ply", "degree": 1,
      "scale": 1.8, "turn": [180, 0, 0], "move": [0, 1.2, 0],
      "crop": { "min": [-20, -1, -20], "max": [20, 15, 20] },
      "colliders": [
        { "center": [0, -0.5, 0], "size": [40, 1, 40] },
        { "center": [6, 2, -3], "size": [4, 4, 8], "turn": [0, 30, 0] }
      ]
    }
  },
  "licenses": {
    "square.ply": { "title": "Market square", "author": "A. Surveyor", "license": "CC0-1.0", "source": "https://example.com/square" }
  }
}
```

```csharp
private readonly SplatInstance _square = new(assets.Splats("square"));

scene.Splats.Add(_square);                                        // with scene.Lighting and a perspective camera
foreach (var box in _square.Colliders) world.Add(RigidMotion.Static, [box.Shape], default); // or _square.Solids() for a CharacterMotor
```

## Files

- `.ply` as the common trainers write it: binary little endian, `x y z`, `f_dc_*`, `opacity`, `scale_*`, `rot_*` and optionally `f_rest_*` for color that depends on the view. ASCII and compressed variants are refused by name.
- `.glb` and `.gltf` with [`KHR_gaussian_splatting`](https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Khronos/KHR_gaussian_splatting), in either color space of the extension. Node transforms apply. Meshes in the same file are skipped, so add the file to `scenes` as well to get them. Compressed splats (SPZ) are refused by name.

## Settings

| Setting | Meaning |
| --- | --- |
| `source` | The file below `Art/`. A plain path instead of the object uses the defaults. |
| `degree` | How much view-dependent color to keep, 0 to 3. Default 3, or what the file has. See [memory](#memory). |
| `minOpacity` | Leave out splats that cover less than this. Default 0.005. |
| `scale`, `turn`, `move` | Place the capture: one factor, then degrees around X, Y and Z in this order, then a distance. Trainers know neither the size nor the direction of up, so nearly every capture needs them. Many come out with Y pointing down, which `"turn": [180, 0, 0]` corrects. |
| `crop` | Keep splats with their center in this box, in placed units. Captures have a halo of loose splats around them. |
| `colliders` | Solid boxes in placed units: `center`, full `size` and optional `turn`. |

`prepare` packs the splats and adds up to three coarser levels, each with a quarter of the splats. It reports the levels with their error, the degree, the colliders and the size under `splats`. A credit with `title`, `author`, `license` and `source` is [required](scans.md#credits), as for scans, and reaches the exported game. Check that the license allows your use. It covers the photos, and everything trained from them.

`SplatSource` and `SplatCloud.Build` do the same in code. `SplatSource.WritePly` saves a cloud made in code.

## Colliders

Splats have no surface, so nothing can be hit until someone places boxes. `SplatCollider.Shape` is a static shape for a [`RigidWorld`](physics.md), at any angle. `SplatInstance.Solids()` returns boxes for a [`CharacterMotor`](physics.md), which only knows upright ones, and says so when a box is turned by something other than quarter turns. Both follow `SplatInstance.Model`. To place boxes, draw them as translucent meshes over the capture and adjust the numbers.

## In the picture

- Splats and opaque meshes hide each other per pixel. A mesh inside a cloud shows exactly as far as it sticks out. Glass and other transparent draws come after the splats and in front of them.
- Pixels that splats cover by half or more write depth. Fog, depth of field, soft particles and temporal anti-aliasing then treat them as a surface.
- Splats keep their captured colors. Lights and shadows of the scene do not change them. With [HDR](hdr.md) the renderer undoes the tone curve and `HdrExposure` for them, so they look the same as without it. It does not know the factor that [automatic exposure](post-effects.md) adds, so that brightens and darkens them.
- `SplatInstance.Tint` and `Opacity` change a whole cloud. `Model` moves, turns and evenly scales it.
- Several clouds, up to 64, sort with each other splat by splat.

## Detail

The cloud is split into groups of 8,192 neighboring splats. Each group draws the coarsest level whose error stays within `Scene.SplatPixelError` pixels, 1 by default. Groups outside the view cost nothing. When more than `Scene.SplatBudget` splats remain, 1.5 million by default, the allowed error grows until they fit, so the picture gets softer and never loses a part. `SplatsDrawn` and `SplatPixelError` of the host say what happened.

### Memory

A splat takes 16 bytes, plus 12, 24 or 48 for degree 1, 2 or 3. The coarser levels add a third. A million splats need about 21 MB at degree 0 and 85 MB at degree 3, once in main memory and once on the graphics card, and nearly the same in the exported game. One cloud holds at most 1 GiB. Each player of a [split screen](split-screen.md) keeps a copy on the graphics card. The whole cloud stays in memory: [detail streaming](detail-streaming.md) does not load splats in parts.

## Splats without a capture

`tools/scan_to_splats.py` covers a textured photo scan with flat splats and writes a `.ply`. It needs Python with numpy and Pillow.

```sh
python3 -I tools/scan_to_splats.py church.glb Art/church.ply --spacing 0.05
```

The result cannot show more than the scan did, and its colors do not depend on the view. It helps where a free scan exists and a free capture does not, and the tests use it because the scan then is an exact reference.

## Limits

- Splats cast no shadows on meshes and receive none.
- [Camera views](camera-views.md), screen reflections of splats off the screen and debug views do not show them.
- They need a perspective camera and `Scene.Lighting`, like everything in 3D.
- A cloud whose `Model` changes draws as if it stood still, so temporal anti-aliasing blurs it.
- The order comes from the distance of the centers. Two large splats that cross can swap places when the camera moves, as in other renderers.

## Checks

`dotnet run tests/splats-smoke.cs` compares the renderer with splats drawn one by one on the CPU as the glTF extension describes, from four sides, with meshes in front, inside and behind, at coarser levels, in linear light, in a split screen, with multisampling and with temporal anti-aliasing. `dotnet run tests/splat-scan-smoke.cs` turns the boulder of [Kopje](../samples/Kopje) into 200,000 splats and compares them with the textured scan from seven places. Pictures at the usual distance are 34 dB or closer to the scan. Both tests require the browser to match the desktop.
