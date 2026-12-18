# Independent material textures

Use [PBR factors](materials.md) for a uniform surface. If the base color and roughness use different images, UVs or sampling modes, bind them to the same mesh with [SurfaceMaps](../src/Mantis.Rendering/SurfaceMaps.cs). The SDL and WebGL hosts use the same shader source and shadow coverage rules. For seeded 4K detail that is baked at build time instead of committed, see [finishes](finishes.md).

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

## Use prepared textures

Hosts build mip levels from an `Atlas` with pixels when it first needs a mip sampler. For large images, build `new Atlas(PreparedTexture.Load(stream))` from a `.mtex` file instead. [Preparation](preparation.md#prepare-large-textures) writes these files for glTF scenes, and `Assets.ReadScene` loads them with the scene. A prepared image carries its own levels in up to four GPU formats. SDL picks BC7, BC5 or ASTC 4x4 when the GPU supports them. WebGL also accepts ETC2 and EAC through their extensions. Without a supported format, the host decodes the first chain on the CPU once and uploads RGBA8 levels. `Pixels` decodes the first level on first use for CPU code.

| Role | Slots | Stored channels |
| --- | --- | --- |
| Color | BaseColor and Emissive | sRGB color, alpha with mask coverage kept per level |
| Data | MetallicRoughness and Occlusion | Linear RGBA |
| Normal | Normal only | Linear X and Y. The shader rebuilds Z from the unit length |

Prepared images use the same samplers as other maps. Each slot in the `mappedMaterials` report of `mantis check` shows `anisotropy` and, for a prepared image, its role, level count and formats.

## Set opacity and shadows

- `AlphaMode.Opaque` ignores alpha for coverage. Use the default `RenderPass.Both` to cast shadows.
- `AlphaMode.Mask` discards fragments whose combined alpha falls below `Cutoff` (default 0.5). The same test runs for directional, point and spot shadows.
- `AlphaMode.Blend` requires `RenderPass.Transparent`. Submit glass back to front. The depth test uses existing opaque geometry. Blended primitives leave depth unchanged and cast no shadows. Glass here uses alpha blending without refraction.
- Set `DoubleSided` for a sheet visible from either side. Mirrored instances preserve the authored front face. Use `RenderPass.None` to hide a batch.

## Inspect a frame

Run `mantis check --project DIR` or call MCP `check`. Read `mappedMaterials["3d"]` or `mappedMaterials["2d"]` for distinct factor and image combinations in first-use order. The list includes up to 64 entries and a full count. Check `truncated` before relying on absence. Within each view, matching image numbers mean the same Atlas object. IDs can change with draw order. The report includes color space, size, coordinate set and filter settings. It contains no raw pixels.

[Profiles](render-profiling.md) report `measurements.lastFrame.textures.materialBytes`, including generated or prepared mip levels at their compressed size. A mip sampler upgrades storage when first used. Hosts retain the chain until the image leaves the draw list. The estimate excludes alignment, staging, in-flight retirements and driver overhead.

Run `python3 -B tests/mapped-smoke.py --out artifacts/mapped-proof` after following the [visual test setup](testing.md). The [fixture](../tests/mapped-fixture.cs) checks colors against reference calculations as well as backend agreement. It also switches material types, changes a sampler on shared geometry, and verifies that retired textures release their storage. Run `python3 -B tests/textures-smoke.py --out artifacts/textures-proof` for prepared 2K, 4K and 8K normal maps, cutouts and a grazing floor in every encoding.
