# Independent material textures

Use [PBR factors](materials.md) for a uniform surface. If the base color and roughness use different images, UVs or sampling modes, bind them to the same mesh with [SurfaceMaps](../src/Mantis.Rendering/SurfaceMaps.cs). The desktop and browser hosts use the same shader source and shadow coverage rules. For seeded 4K detail that is baked at build time instead of committed, see [finishes](finishes.md).

## Paint a mesh

This example uses one tiny repeating color texture and a separately clamped roughness texture. Supply a [lit scene](materials.md#start-with-constant-factors) and a mesh with outward normals. Store the mesh and images between frames.

```csharp
using System.Numerics;
using Mantis.Rendering;

var paint = new Atlas(2, 1, [19, 106, 126, 255, 29, 130, 135, 255]);
var varnish = new Atlas(2, 1, [0, 45, 0, 255, 0, 195, 0, 255]);
var source = Geometry.Cube;
var panel = new Mesh(source.Vertices, source.Indices)
{
    Material = new PbrMaterial(Vector4.One, Metallic: 0, Roughness: 1),
    Uv1 = source.Vertices.Select(v => new Vector2(v.UV.Y, v.UV.X)).ToArray(),
    Maps = new SurfaceMaps(
        BaseColor: new TextureMap(paint),
        MetallicRoughness: new TextureMap(varnish, TexCoord: 1, WrapS: 33071, WrapT: 33071))
};
scene.Add(panel, Matrix4x4.Identity, Vector4.One);
```

Each vertex requires a secondary coordinate pair. Use a zero-filled array of the same length as the vertices if you only use UV0. All coordinates have their origin at the top left. Keep UV1, pixel and instance arrays immutable. Share objects to reuse buffers, image storage and samplers. Leave `PbrMaterial.Region` unset when supplying independent maps. Packed maps continue to use the scene atlas.

## Choose channels

| Slot | RGBA8 interpretation | Factor |
| --- | --- | --- |
| BaseColor | sRGB color, linear alpha | Multiply by base color, vertex and instance tints |
| Normal | Linear tangent-space XYZ | Scale XY by normal scale |
| MetallicRoughness | Linear green and blue | Multiply roughness by G and metallic by B |
| Occlusion | Linear red | Blend the ambient term using occlusion strength |
| Emissive | sRGB color | Multiply by linear emission |

Color textures decode to linear RGB before filtering. A shared pixel array can serve multiple roles. Reuse one Atlas object across the slots. Binding it for both color and data requires two textures. Normals use a derivative tangent frame reconstructed from the selected UVs. Authored tangent streams are outside this path.

Each slot independently chooses UV0 or UV1 and the glTF sampler values below.

| Setting | Choices | Default |
| --- | --- | --- |
| WrapS and WrapT | Clamp to edge 33071, mirrored repeat 33648, repeat 10497 | 10497 |
| MagFilter | Nearest 9728, linear 9729 | 9729 |
| MinFilter | Nearest 9728, linear 9729, nearest or linear within the nearest mip 9984 or 9985, nearest or linear across two mips 9986 or 9987 | 9987 |
| Anisotropy | 1–16 samples along the steepest direction. Applies with MinFilter 9985 or 9987 and linear MagFilter | 1 |

## Change part of an image

Call `Update` between draws to replace a rectangle of an `Atlas`, such as a map that fills in or a sign that changes. Hosts upload about that area and rebuild the same part of the smaller mip levels.

```csharp
// 32 x 16 texels of RGBA8 at column 128, row 64.
sheet.Update(new ImageRegion(128, 64, 32, 16), pixels);
```

- `pixels` holds the rows from the top. Pass a `stride` in bytes when the rows come from a wider image.
- To draw into `Pixels` yourself, call `MarkPixelsChanged(region)` afterwards, or `MarkPixelsChanged()` for the whole image. If a worker draws the picture, let it fill its own buffer and call `Update` on the thread that draws.
- Several changes before a draw upload together. Neighboring rectangles join, and with many scattered ones a few unchanged texels between them upload too.
- The scene's `Texture` and the textures of surface functions change the same way. A cutout's cached shadow follows its image.
- Images with prepared levels, render textures and `Atlas.White` cannot change and throw. Baked light keeps the colors it was baked with.
- Interface images have the same methods. See [images in the interface](ui.md#change-part-of-an-interface-image).

## Use prepared textures

Hosts build mip levels from an `Atlas` with pixels when it first needs a mip sampler. For large images, build `new Atlas(PreparedTexture.Load(stream))` from a `.mtex` file instead. [Preparation](preparation.md#prepare-large-textures) writes these files for glTF scenes, and `Assets.ReadScene` loads them with the scene. A prepared image carries its own levels in up to four GPU formats. Both hosts pick BC7, BC5 or ASTC 4x4 when the WebGPU device supports them. Without a supported format, the host decodes the first chain on the CPU once and uploads RGBA8 levels. `Pixels` decodes the first level on first use for CPU code.

| Role | Slots | Stored channels |
| --- | --- | --- |
| Color | BaseColor and Emissive | sRGB color, alpha with mask coverage kept per level |
| Data | MetallicRoughness and Occlusion | Linear RGBA |
| Normal | Normal only | Linear X and Y. The shader rebuilds Z from the unit length |

Prepared images use the same samplers as other maps. Each slot in the `mappedMaterials` report of `mantis check` shows `anisotropy` and, for a prepared image, its role, level count and formats.

## Set opacity and shadows

- `AlphaMode.Opaque` ignores alpha for coverage. Use the default `RenderPass.Both` to cast shadows.
- `AlphaMode.Mask` discards fragments whose combined alpha falls below `Cutoff` (default 0.5). The same test runs for directional, point and spot shadows.
- `AlphaMode.Blend` requires `RenderPass.Transparent`. The depth test uses existing opaque geometry. Blended primitives leave depth unchanged and cast no shadows.
- Set `DoubleSided` for a sheet visible from either side. Mirrored instances preserve the authored front face. Use `RenderPass.None` to hide a batch.

## Refract through glass

`Transmission` lets the opaque scene behind a surface show through it, tinted by the base color. It replaces the dielectric diffuse light, as in glTF [KHR_materials_transmission](https://github.com/KhronosGroup/glTF/tree/main/extensions/2.0/Khronos/KHR_materials_transmission). Specular reflection and emission remain. A positive `Thickness` bends the view ray at the surface with `Ior` and samples the scene where the ray leaves after that distance in world units. Zero thickness is a thin wall, and the scene behind stays in place. Roughness above about 0.3 softens the image.

```csharp
var pane = new SurfaceMaps(Alpha: AlphaMode.Blend, DoubleSided: true) { Transmission = .85f, Ior = 1.52f, Thickness = .03f };
var glass = new Mesh(quad.Vertices, quad.Indices)
{
    Material = new PbrMaterial(new(.11f, .57f, .62f, .43f), Metallic: 0, Roughness: .1f),
    Maps = pane, Uv1 = new Vector2[quad.Vertices.Length]
};
scene.Batches.Add(new(glass, [new(model, Vector4.One)]) { Passes = RenderPass.Transparent });
```

A transmissive material requires `RenderPass.Transparent` with any alpha mode. Alpha still controls coverage. In the example, 43% of each pixel shows the refracted and tinted scene with reflections. The rest blends with the layers already drawn. With `AlphaMode.Opaque`, transmission and reflection cover the whole surface.

The [render graph](render-graph.md) copies the opaque world once after the opaque pass and adds the post-processing pass that presents it. Transmissive panes sample only that copy. Layers drawn earlier in the transparent pass, including other glass, appear only through the uncovered fraction. [Camera views](camera-views.md) draw these materials without transmission. Imported glTF materials read `transmissionFactor`, `ior` and the volume `thicknessFactor`. Transmission and thickness textures, and volume attenuation, are ignored.

## Order layers

Call `scene.SortTransparent(eye)` after building the frame. It reorders transparent batches from the farthest to the nearest and leaves every other batch in place. Each batch sorts by the mean world position of its instances' bounding-box centers. Ties keep submission order. Sort once per frame. Within a batch, instances draw in array order. Split crossing or interlocking panes into separate batches. The [TransparentOrder](../src/Mantis.Rendering/TransparentOrder.cs) helper sorts any batch list without allocating.

## Inspect a frame

Run `mantis check --project DIR` or call MCP `check`. Read `mappedMaterials["3d"]` or `mappedMaterials["2d"]` for distinct factor and image combinations in first-use order. The list includes up to 64 entries and a full count. Check `truncated` before relying on absence. Within each view, matching image numbers mean the same Atlas object. IDs can change with draw order. The report includes color space, size, coordinate set, filter settings, `transmission`, `ior` and `thickness`. It contains no raw pixels.

[Profiles](render-profiling.md) report `measurements.lastFrame.textures.materialBytes`, including generated or prepared mip levels at their compressed size. A mip sampler upgrades storage when first used. Hosts retain the chain until the image leaves the draw list. The estimate excludes alignment, staging, in-flight retirements and driver overhead.
Run `dotnet run tests/mapped-smoke.cs -- --out artifacts/mapped-proof` after following the [visual test setup](testing.md). The [fixture](../tests/mapped-fixture.cs) checks colors against reference calculations as well as backend agreement. It also switches material types, changes a sampler on shared geometry, and verifies that retired textures release their storage. Run `dotnet run tests/textures-smoke.cs -- --out artifacts/textures-proof` for prepared 2K, 4K and 8K normal maps, cutouts and a grazing floor in every encoding.

Run `dotnet run tests/glass-smoke.cs -- --out artifacts/glass-proof` to look through a window from both sides. The [fixture](../tests/glass-fixture.cs) places a thin tinted pane, a thick slab turned 30 degrees and blended layers in front of striped paint. A card moves behind the glass and another hides part of it. Each checked pixel must match a scalar reference within 3/255 on the desktop and in the browser, with and without multisampling. The reference repeats the refraction, the transmission tint, the blending order after sorting from either side, and the shadows of a masked leaf, a frame and a pane that casts none.
