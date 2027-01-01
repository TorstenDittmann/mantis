# Metallic-roughness materials

[Foundry](../samples/Foundry) shows nine spheres under a moving sun. Each row uses one set of maps. Moving from left to right increases the roughness factor and broadens the highlights. The same C# material draws through WebGPU on the desktop and in the browser.

For independent images, UV sets, filters, wrapping and alpha cutouts, use [surface maps](surface-maps.md). To compute channels in a project GLSL function, with reusable instances and per-instance overrides, use [surface shaders](surface-shaders.md).

## Start with constant factors

Use a mesh with outward normals. The factors below describe copper in linear RGB. The new mesh shares the source arrays, so the renderer can reuse their GPU buffers. Put this setup in initialization code and reuse the scene.

```csharp
using System.Numerics;
using Mantis.Rendering;

var source = Geometry.Cube;
var copper = new Mesh(source.Vertices, source.Indices)
{
    Material = new PbrMaterial(new(.96f, .59f, .43f, 1), Metallic: 1, Roughness: .34f)
};
var eye = new Vector3(2, 1, 3);
var sun = Vector3.Normalize(new Vector3(-.45f, .72f, .88f));
var scene = new Scene
{
    ViewProjection = new CameraPose(eye, Vector3.Zero, .8f).ViewProjection(16f / 9, .1f, 32),
    Lighting = new Lighting(Lighting.DirectionalShadow(Vector3.Zero, sun, 8),
        new(eye, 0), new(sun, 1), default, default)
};
scene.Add(copper, Matrix4x4.Identity, Vector4.One);
```

A material requires a lit world draw. Leave `Mesh.Surface` at its default `Standard`. The existing surface effects and HUD use separate shaders or branches. Omit `Material` to keep their original behavior. The [render graph](render-graph.md) rejects incompatible combinations before recording GPU commands.

## Add maps

Create matching RGBA8 [atlas images](../src/Mantis.Rendering/Scene.cs) for one material, with rows ordered from the top. Use a mesh with local UVs in [0, 1]. The built-in cube uses a constant UV, so use an authored mesh for visible patterns. [Foundry’s generator](../samples/Foundry/Finishes.cs) shows how to create the images procedurally.

```csharp
static Mesh Textured(Scene scene, Mesh source, Atlas color, Atlas normal, Atlas orm, Atlas emission)
{
    var packed = PbrAtlas.Pack(new PbrMaps(color, normal, orm, emission));
    scene.Texture = packed.Texture;
    return new Mesh(source.Vertices, source.Indices)
    {
        Material = new PbrMaterial(Vector4.One, Metallic: 1, Roughness: 1,
            Emissive: Vector3.One, Region: packed.Regions[0])
    };
}
```

For multiple materials, pass all map sets to one `PbrAtlas.Pack` call. The scene has one texture. Use `packed.Regions[i]` for set i. Pack once and reuse the texture. If you change the layout, update every affected region and any other UVs addressing that texture.

| Input | Stored values | Interpretation |
| --- | --- | --- |
| `BaseColor` | sRGB RGB, linear alpha | Decoded RGB and alpha multiply the linear material factor, vertex color and instance tint. |
| `Normal` | Linear OpenGL tangent-space XYZ | Red and green control the tangent and bitangent offsets. `NormalScale` scales both. A degenerate tangent basis falls back to the interpolated world normal. |
| `Orm` | Linear occlusion, roughness, metallic in R, G, B | Occlusion affects ambient light. Roughness and metallic multiply their scalar factors. |
| `Emissive` | sRGB RGB | Decoded RGB multiplies the linear emission factor. That factor defaults to zero. |

Each set needs at least one image. Missing maps are white except for the neutral normal, encoded as (128, 128, 255). A null region uses the factors directly. `BaseColor`, `Metallic`, `Roughness` and `OcclusionStrength` require finite values in [0, 1]. Emission and normal scale accept finite nonnegative values. Use [transparent batches](render-graph.md#draw-translucent-layers-and-tint-the-world) for non-depth-writing alpha blending. [Surface maps](surface-maps.md#refract-through-glass) add refractive glass.

The [packer](../src/Mantis.Rendering/PbrAtlas.cs) puts base and normal above ORM and emission in a 2 × 2 block. A region stores the normalized top-left corner in XY and the full block size in ZW. The shader clamps local UVs to the centers of the outermost texels in each quadrant. The packer preserves a white texel at (0, 0), uses nearest sampling, and limits the atlas to 8192 pixels per side and the packing budget to 256 MiB. Device limits may be lower.

## Let light through leaves and cloth

Leaves, grass, paper and thin cloth glow when a light stands behind them. Set how much of it passes, as a linear color from 0 to 1:

```csharp
var leaf = new PbrMaterial(new(.1f, .24f, .04f, 1), 0, .8f)
{
    Translucency = new(.45f, .5f, .2f),
    TranslucencyDepth = .5f,
};
```

`Translucency` multiplies the base color, so a leaf texture and the instance color tint this light too. At 1 the far side is lit as much as the near side. The side that faces the light keeps its brightness, unless the base color is so bright that both sides together would return more light than arrived. It works for the sun, local lights, the environment and baked light, with constant factors, [surface maps](surface-maps.md) and [surface shaders](surface-shaders.md), and snow blocks it. Zero is the default and changes nothing.

The leaves in front of a crown shade those behind them. `TranslucencyDepth` is the distance in world units that sunlight still passes through leaves before a shadow counts. In the shadow maps it applies only to surfaces that face away from the sun. [Contact shadows](sun-shadows.md) skip it on both sides, so leaf cards that overlap draw no black edges on each other. Start with a third of the crown's radius.

Mapped double-sided materials turn their normal towards the eye, so both faces of a leaf card work. Without maps, the normal decides which side is lit. The effect is for thin surfaces. Thicker ones need other models: see [skin and hair](hair-fur-skin.md), also for wax and marble, and [transmission](surface-maps.md#refract-through-glass) for glass.

## Cover paint with a clear coat

Car paint, varnished wood and glazed tiles have a second glossy layer. Give the material a clear coat with a roughness of its own:

```csharp
var paint = new PbrMaterial(new(.19f, .006f, .012f, 1), .8f, .45f)
{
    ClearCoat = 1,             // How much of the surface it covers, 0 to 1
    ClearCoatRoughness = .05f  // Fresh lacquer
};
```

The coat reflects the sun, lamps, area lights, the environment, probes and live reflections on top of the paint. Like glass it returns 4% of the light from straight ahead and more at a slant. The paint below gets only what the coat lets through, so the surface never returns more light than arrives. Zero is the default, and materials without a coat run a shader without it.

- The coat follows the shape of the mesh. A normal map or a [surface function](surface-shaders.md) that changes `s.normal` shapes the paint alone, such as metal flakes under a smooth layer.
- A surface function can set `s.clearCoat` and `s.clearCoatRoughness` for each pixel when the factors have a `ClearCoat` above zero.
- Snow covers the coat. Hair cannot have one.
- Screen reflections follow the roughness of the coat. [Impostors](impostors.md) keep the paint and lose the coat.
- A [glTF scene](gltf.md) brings the two factors of `KHR_materials_clearcoat`.

![The same flake paint with lacquer above and without it below](lacquer-coat.jpg)

[Lacquer](../samples/Lacquer) shows a sports car whose clear coat you can switch off. `dotnet run tests/coat-pattern-flare-smoke.cs` compares coated balls with a reference that adds up the light from every direction.

## Inspect without graphics

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll check --project samples/Foundry
```

In a project MCP session call `check` with `{}`. Look at `pbr["3d"]` or `pbr["2d"]`. Each view reports a distinct material count and the first 64 sets of factors and regions in draw-list order, before sampling, instancing and vertex tint. `truncated` indicates more entries. Compare the [frame profiler](render-profiling.md#inspect-one-frame) to see the actual draw counts, texture storage and uploads.

## Lighting model and limits

The [shader](../src/Mantis.Graphics/Shaders/lit.frag) uses a directional source with radiance π times `Scene.SunLight`, which is white by default, [clustered local sources](local-lights.md#light-many-lamps), Lambertian diffuse, GGX microfacets, height-correlated Smith visibility and Schlick Fresnel. Dielectrics start at 4% reflectance. Conductors use the base color. Perceptual roughness has a floor of 0.045 for numerical stability. The shader reconstructs the tangent basis from position and UV derivatives, including mirrored UVs. It supports the directional shadow map and a constant diffuse ambient term of 0.12 attenuated by occlusion and the nonmetal fraction.

By default the shader multiplies linear lighting plus emission by `SunExposure.W`, clamps to [0, 1] and converts to sRGB for the RGBA8 target. The optional world tint acts on those encoded values. Set [`Scene.HdrExposure`](hdr.md) to preserve highlights, blend in linear space and apply a tone curve before display conversion. `Lighting.Haze` fades these materials with the same extinction and sun-facing in-scattering as legacy surfaces, so both kinds fade together. Away from the sun the haze turns toward a sky blue, and [the scene can change both that color and the glow around the sun](#set-the-haze-colors). A zero sun direction means no sun, and the haze then keeps its own color. The shader decodes the haze color from sRGB and blends it in linear light before exposure. Fog starts 3 units from the eye. A zero `Haze.W` leaves the output unchanged. This material path omits the legacy flash and vignette. An [HDR environment](environment-lighting.md) replaces the constant ambient term with diffuse and roughness-dependent specular light. The material maps still use nearest sampling. glTF map import and artist-authored tangent frames remain separate work. Foundry uses an emissive fill on the copper to keep dark regions visible.

## Reduce shimmer on glossy surfaces

Set `scene.SpecularAntialiasing = true` when glints on curved metal or a detailed normal map flicker as the camera moves. The shader estimates how far the normal turns across half a pixel and uses that angle as a minimum width for direct GGX highlights. It leaves flat normals and already broad highlights alone. Narrow glints can look softer and less bright at their peak.

The estimate uses the interpolated or mapped normal before alpha testing, custom surface edits and weather. It applies to direct sunlight and local GGX lighting. Environment reflections, the separate area-light highlight, hair and impostors keep their usual shading. Run `mantis prepare` to update custom surface shaders.

The setting defaults to off. Set it before warming the scene because switching it can compile a shader variant. With the filter enabled, each shaded pixel uses two normal derivatives and two dot products shared by all lights. It needs no extra texture samples, history or render targets. Compare the `glossy` and `glossy-aa` rows in both orders on the target GPU.

```sh
dotnet run -c Release benchmarks/shading-scaling.cs -- 1920 1080 150 glossy glossy-aa glossy-aa glossy
```

## Dim the sun or moon

`Scene.SunLight` and `Lighting.SunExposure.W` both change how bright a scene looks, but only the first one belongs to the sun.

| Value | What it scales |
| --- | --- |
| `Scene.SunLight` | The direct light of the sun or moon on physical materials, in fog, on clouds and on rain. A linear color, white by default. |
| `Lighting.SunExposure.W` | The finished picture: direct light, local lights, the environment, emission, unlit surfaces, haze and fog alike. |

Keep `SunExposure.W` at 1 and set the brightness of the sun or moon with `SunLight`. For a dim moon:

```csharp
scene.Lighting = lighting with { SunExposure = new(toMoon, 1) };
scene.SunLight = new(.03f, .04f, .06f);
```

Lamps, flames, the sky and unlit effects then keep their own brightness. If you lower `SunExposure.W` instead, you have to multiply all of them back up. To darken or brighten the whole picture, use [`Scene.HdrExposure`](hdr.md).

`SunLight` does not change `Scene.Environment` or `Atmosphere.Ambient`. Lower their intensity as well when the sky gets darker. [`DaySky`](day-night.md) sets all of these from the time of day. Legacy display-color surfaces ignore `SunLight`.

## Set the haze colors

`Lighting.Haze` holds a display color and the extinction. Two more display colors on the scene shape the haze when it has a sun direction:

| Value | Default | Effect |
| --- | --- | --- |
| `Scene.HazeAway` | (0.53, 0.645, 0.728), pale blue | The haze away from the sun is 74% this color and 26% `Lighting.Haze`. Toward the sun it is `Lighting.Haze`. |
| `Scene.HazeGlow` | (1, 0.725, 0.386), gold | Added to the haze around the sun. |

For a gray or foggy evening with the same haze in every direction, and no golden glow around the moon:

```csharp
var gray = new Vector3(.32f, .33f, .35f);
scene.Lighting = lighting with { Haze = new(gray, .02f) };
scene.HazeAway = gray;
scene.HazeGlow = Vector3.Zero;
```

Physical, surface-shader, unlit and legacy surfaces all use these colors. The built-in `Surface.Sky` keeps its own blue and its own glow around the sun. A project surface prepared by an older SDK has the default colors built in. Drawing it in haze with other colors stops with an error that asks for `mantis prepare`.

## Verify the shader

```sh
dotnet test -c Release --filter 'FullyQualifiedName~Pbr'
dotnet run tests/pbr-smoke.cs -- --out artifacts/material-grid
```

Use a new output directory and the [visual test dependencies](testing.md#visual-checks-without-hardware-acceleration). The [regression](../tests/pbr-smoke.cs) compares 20 swatches against an independent double-precision implementation of the [Khronos visibility and distribution functions](https://github.com/KhronosGroup/glTF-Sample-Renderer/blob/82d229b66428194190e5d8d99c406c4651cdd4c5/source/Renderer/shaders/brdf.glsl#L74-L99) and [direct light composition](https://github.com/KhronosGroup/glTF-Sample-Renderer/blob/82d229b66428194190e5d8d99c406c4651cdd4c5/source/Renderer/shaders/pbr.frag#L503-L643). The reference samples source maps directly and evaluates the Smith term via masking functions. It includes Mantis’s ambient term, exposure and sRGB encoding. The test excludes shadows to isolate material response.

Both hosts render 256 × 320 pixels under each of two light directions, then under two hazy lights viewed from farther away. One of them faces the sun to cover the in-scattered glow. The comparison covers every RGB channel, including mirrored UVs, constant UVs, adjacent materials, atlas edges and normal fallbacks. A difference above 2/255 fails with the swatch name and pixel coordinates. The command preserves four reference images and eight host captures. The separate [Foundry test](../tests/foundry-smoke.cs) checks highlight movement on curved geometry and a matching headless replay.
