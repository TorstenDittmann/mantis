# Program a material surface

[Verdigris sample](../samples/Verdigris) · [Metallic-roughness materials](materials.md) · [Screen functions](screen-shaders.md) · [Prepare assets](preparation.md) · [Agent workflow](agents.md)

A surface shader is a short GLSL function in your project. It receives the starting material values for each pixel and returns modified ones. An optional [vertex function](#move-vertices) next to it moves the mesh's vertices on the GPU. Mantis lights the result with the same BRDF, shadows, local lights and environment as every other PBR draw. You do not edit engine shader source.

[Verdigris](../samples/Verdigris) draws a polished urn and a weathered urn from one function and one vertex array. A row of small urns is a single batch. Each instance color sets its own patina coverage.

## Write the function

Save `Art/copper.glsl` in a Mantis project. Define exactly this signature. The engine template supplies the version line, precision and inputs, so the file contains only functions and constants.

```glsl
void surface(inout Surface s, SurfaceInput i) {
    float amount = clamp(patina.x * i.instance.x, 0., 1.);
    float cloud = noise2(i.position.xz * grain.x);
    float mask = amount * smoothstep(.45, .55, cloud + .3 * i.normal.y);
    s.baseColor = mix(s.baseColor, vec3(.1, .4, .3), mask);
    s.metallic = mix(s.metallic, 0., mask);
    s.roughness = mix(s.roughness, .8, mask);
}
```

| `Surface s` field | Starts with | After the function |
| --- | --- | --- |
| `vec3 baseColor`, `float alpha` | Material base color × vertex color × packed or [surface](#read-surface-maps) base map | Clamped to [0, 1] |
| `vec3 normal` | World normal, perturbed by a packed or surface normal map | Normalized. Zero keeps the input normal. |
| `float metallic`, `float roughness` | Factors × packed ORM map or surface metallic-roughness map | Clamped. Roughness has a 0.045 floor. |
| `float specular` | 1 | Clamped to [0, 1]. Scales the white highlight of a surface that is not metal. See [Dull the highlight](#dull-the-highlight). |
| `float puddles` | 1 | Clamped to [0, 1]. Scales the standing water that [weather](weather.md#keep-water-and-snow-off-a-surface) puts on level faces. |
| `float snow` | 1 | Clamped to [0, 1]. Scales the snow that [weather](weather.md#keep-water-and-snow-off-a-surface) lays on upward faces. Skin sets 0. |
| `float wet` | 1 | Clamped to [0, 1]. Scales how much [weather](weather.md) darkens and glosses the surface. Lower it on slopes far away, which would mirror the sky like glass. Puddles have their own share. |
| `float occlusion` | Ambient occlusion with `OcclusionStrength` applied | Clamped to [0, 1]. Scales ambient and environment light. |
| `vec3 emissive` | Emission factor × packed or surface emissive map | Negative values become zero. |
| `vec3 translucency` | [`Translucency`](materials.md#let-light-through-leaves-and-cloth) of the factors | Clamped to [0, 1]. Set zero for bark next to leaves. |
| `vec3 scatter` | [`Scatter`](hair-fur-skin.md#skin) of the factors | Clamped to [0, 1]. Works only if the factors have a nonzero `Scatter`. |
| `float clearCoat`, `float clearCoatRoughness` | The [clear coat](materials.md#cover-paint-with-a-clear-coat) of the factors | Clamped to [0, 1]. Roughness has a 0.045 floor. Work only if the factors have a `ClearCoat` above zero. |
| `vec3 strand` | Direction of the hair in the world with [`Hair`](hair-fur-skin.md#surface-functions) in the factors, otherwise zero | Normalized. Works only if the factors have `Hair`. |

| `SurfaceInput i` field | Meaning |
| --- | --- |
| `position`, `normal`, `view` | World position, geometric world normal and the unit direction toward the camera |
| `uv` | Vertex texture coordinates |
| `uv1` | `Mesh.Uv1` on a mesh with surface maps. Otherwise the same as `uv`. |
| `color` | Vertex color |
| `instance` | `Instance.Color` of this draw. It does **not** tint the base color automatically. |
| `time` | `Lighting.EyeTime.W`, the seconds value the game passes to the scene |
| `screen` | This pixel's position on the screen from 0 to 1, counted from the top left, for [scene reads](#read-the-scene-behind) |
| `data` | `Batch.Data` of this instance, or zero. See [Override per instance](#override-per-instance). |

The template also provides `hash21(vec2)` and `noise2(vec2)` value noise, `cameraPosition()`, `rainShelter(vec3)` and `snowShelter(vec3)` for [shelter from the weather](weather.md#draw-your-own-drops), `snowTrack(vec3)` for [tracks in snow](weather.md#draw-tracks-in-snow-of-your-own), and `sceneDistance(vec2)` and `sceneColor(vec2)` for [scene reads](#read-the-scene-behind). Do not use `#version`, `#extension`, `#include`, `#line` or `#pragma`. Keep the source ASCII and under 64 KiB. Avoid names that begin with `mantis`. Write code that is valid in both GLSL 4.50 and GLSL ES 3.00. Preparation checks both.

## Shade with bands and stripes

[Orbit](../samples/Orbit) uses all four functions in [one shader](../samples/Orbit/Art/orbit.glsl) for a planet, its rings and a lake at dusk.

Call these [vGPU primitives](https://vgpu.sh/primitives) directly in a surface, unlit, [screen](screen-shaders.md), [resolve](accumulation.md) or [vertex](#move-vertices) function. `mantis prepare` adds only the helpers a shader calls and their dependencies, before defining your parameter macros. The CLI contains the source. These four functions need no extra package, texture or uniform slot.

For an illustrated material, save this as `Art/ink.glsl`. Use an [unlit function](#write-an-unlit-function) so the bands control the final lighting. The example uses a fixed light from the upper left in world space.

```glsl
void unlit(inout Unlit u, SurfaceInput i) {
    float x = dot(i.normal, normalize(vec3(-.8, .6, .4)));
    float light = vgpuBandedDiffuse(x, vec3(.16, .54, .84), vec4(.25, .55, 1., 1.));
    vec3 tone = vgpuWarmCoolTone(x, u.color);
    float paint = vgpuSteppedGradient(i.uv.y, 6);
    float ink = vgpuStripeMask(i.uv.x * 24., .3);
    u.color = tone * light * mix(.65, 1., paint) * (1. - .35 * ink);
}
```

Declare the material in `Art/prepare.json`, then [prepare the shader](#prepare-on-a-machine-with-the-compilers) and [create an instance](#create-material-instances).

```json
{ "surfaces": { "ink": { "source": "ink.glsl", "lighting": "unlit" } } }
```

| GLSL call | Result |
| --- | --- |
| [`vgpuBandedDiffuse(x, cuts, tones)`](https://vgpu.sh/primitives/banded-diffuse-ramp) | Clamps the normal-light dot product to [0, 1]. Three increasing `vec3` thresholds select four `vec4` brightnesses, all in [0, 1]. Repeat a brightness to remove a boundary. |
| [`vgpuWarmCoolTone(x, baseColor)`](https://vgpu.sh/primitives/warm-cool-tone-shading) | Gooch shading in linear RGB. Keep the signed dot product so the back stays cool. An optional third argument `vec4(.55, .3, .25, .5)` sets added blue, added yellow and how much base color the cool and warm sides keep. The output can exceed one. |
| [`vgpuSteppedGradient(value, levels)`](https://vgpu.sh/primitives/stepped-gradient) | Rounds a scalar to 2–256 evenly spaced levels including zero and one. Use the result in `mix` to shade between colors. |
| [`vgpuStripeMask(phase, duty)`](https://vgpu.sh/primitives/filtered-stripe-mask) | Repeats every unit of phase. Ink fills the first `duty` fraction of each cycle. Pass the continuous coordinate, including negative cycles. Between four and two pixels per cycle, contrast fades to the mean coverage. |

The band, gradient and stripe calls above measure a pixel with screen derivatives. Call them before a branch that varies across pixels. Each also accepts a final `float width` giving the full pixel span in input units. Supply it in vertex functions and inside branches. Zero takes a point sample. For bands the automatic width is the length of the screen gradient. Gradients and stripes use `fwidth`.

For CPU texture baking and headless checks, [`Mantis.Rendering.ShaderPrimitives`](../src/Mantis.Rendering/ShaderPrimitives.cs) has the same calls without the `vgpu` prefix. Use `Vector3` and `Vector4` for vectors. CPU width defaults to zero. For example, for 24 stripes across a 512-pixel texture, sample each column at its center.

```csharp
float ink = ShaderPrimitives.StripeMask((column + .5f) * 24 / 512, .3f, 24f / 512);
```

## Light a rainy street

[Midnight](../samples/Midnight) uses five more [vGPU primitives](https://vgpu.sh/primitives). Like the functions above, they work in any project shader stage. Each has a C# counterpart in [ShaderPrimitives](../src/Mantis.Rendering/ShaderPrimitives.Materials.cs) or its [noise functions](../src/Mantis.Rendering/ShaderPrimitives.Noise.cs). Omit the `vgpu` prefix in C#. Colors use linear RGB and seeds are unsigned 32-bit integers.

| GLSL call | Result |
| --- | --- |
| [`vgpuBlackbodyColor(kelvin)`](https://vgpu.sh/primitives/blackbody-color) | Color at unit luminance. The fit covers 700 to 20,000 K. Use `vgpuBlackbodyColor(kelvin, reference)` for radiance relative to a second temperature. Brightness rises quickly, so use [HDR](hdr.md) for fire. |
| [`vgpuInteriorMapping(entry, slope, depth)`](https://vgpu.sh/primitives/interior-mapping) | Ray hit in a box behind a window. Give the entry UV in [0, 1] from the bottom left, UV travel per unit depth as a second `vec2`, and a positive room depth. |
| [`vgpuThinFilmFresnel(cosine, nm, film, baseIndex)`](https://vgpu.sh/primitives/thin-film-iridescence) | RGB reflectance for light from air, given the incidence cosine, thickness in nanometres and two positive refractive indices. For metal, replace the last argument with two `vec3` values giving the real and imaginary indices at 650, 550 and 450 nm. |
| [`vgpuCurlNoise(p, time, seed)`](https://vgpu.sh/primitives/curl-noise) | A swirling `vec3` velocity field. Scale the 3D position to set eddy size. Zero time freezes the field. It uses three consecutive seeds, so step by three for unrelated fields. |
| [`vgpuBrushedGrain(p, along, frequency, seed)`](https://vgpu.sh/primitives/brushed-grain) | A `vec4` with a bump slope in XYZ and signed variation in W. Give a local 3D point, an XY direction and three frequencies across, into and along the surface. Omit the direction for concentric strokes around local Z. |

For a flat pane facing +Z, where `i.uv` covers one room, this [unlit function](#write-an-unlit-function) makes a recessed window. The view points toward the eye, so negate it for a ray into the room. This example uses a four-metre width, three-metre height and five-metre depth.

```glsl
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 slope = -i.view.xy / (max(.001, i.view.z) * vec2(4., 3.));
    VgpuInteriorHit hit = vgpuInteriorMapping(i.uv, slope, 5.);
    float shade = hit.face == 0 ? .25 : .1;
    u.color = vgpuBlackbodyColor(2700.) * shade;
}
```

The hit has `position.xy` in opening UV, `position.z` in depth units, `uv` on the face and an integer `face`. Back, left, right, floor and ceiling are 0 through 4. C# returns `ShaderPrimitives.InteriorHit` with `Position`, `Uv` and `Face`. [The diner](../samples/Midnight/Art/glass.glsl) uses the position to sample a panorama through several adjacent panes.

For a whole street of windows, use interior mapping for scenery and model the rooms players can enter. Compute a fixed lamp color once with `ShaderPrimitives.BlackbodyColor`. For [steam](../samples/Midnight/Art/steam.glsl), keep the effect close to the visible plume. Each curl sample evaluates three noise gradients at eight corners each.

The [puddle](../samples/Midnight/Art/road.glsl) evaluates 32 wavelengths only where oil covers the asphalt. For a large surface with fixed refractive indices, consider baking a lookup texture indexed by angle and thickness. Keep thickness times the film index below about 2,000 nm to avoid aliasing. The function returns a color for your material to use. The engine's lighting model stays unchanged. For [brushed metal](../samples/Midnight/Art/front.glsl), try `vec3(192., 192., 6.) / panelWidth` and fade the slope as the grooves become smaller than a pixel.

## Illustrate a moving model

[Etch](../samples/Etch) turns a mechanical drawing into a flying dragonfly. Its [specimen shader](../samples/Etch/Art/specimen.glsl) uses the same local coordinates as the wings change pitch. The [camera](post-effects.md#flow-xdog-lines) traces the outline after the ink and paper are on screen.

| GLSL call | Result |
| --- | --- |
| [`vgpuToneRamp(x, detail, lowCuts, low, highCuts, high)`](https://vgpu.sh/primitives/view-dependent-tone-ramp) | Interpolate two sets of band cuts and brightnesses using detail clamped to [0, 1], then evaluate a single banded ramp. Use `abs(dot(i.normal, i.view))` for more detail on surfaces facing the eye. |
| [`vgpuTonalHatching(darkness, lightInk, darkInk)`](https://vgpu.sh/primitives/tonal-art-map-hatching) | Blend adjacent tones between blank paper at zero and the sixth ink layer at one. Returns brightness, so one means paper. Both ink arguments are RGB samples at the same UV. |
| [`vgpuStylisedHighlight(n, tangent, l, v, shift, scale, split, angle, square, size)`](https://vgpu.sh/primitives/stylised-highlight-shapes) | A specular mask in [0, 1]. Use a unit normal and unit directions towards the light and eye. A zero tangent chooses a basis. The three `vec2` controls move, stretch and split the lobe. The angle is in radians. Square rounds the lobe towards a box. Larger sizes lower the cutoff from one. |
| [`vgpuOklabMix(a, b, t)`](https://vgpu.sh/primitives/oklab-color) | Interpolate two linear sRGB colors in Oklab, then return linear RGB. Extrapolation and negative channels are preserved. `vgpuOklabFromLinear(rgb)` and `vgpuLinearFromOklab(lab)` give access to the intermediate coordinates. |

The tone ramp and highlight take an optional final pixel width. Supply it in vertex functions or branches with nonuniform control flow. The [C# equivalents](../src/Mantis.Rendering/ShaderPrimitives.Illustration.cs) on `ShaderPrimitives` omit the `vgpu` prefix and default to zero width.

For hatching, declare `"textures": { "fineInk": "2d", "crossInk": "2d" }` on the surface. Build one [tonal art map](../src/Mantis.Rendering/TonalArtMap.cs) and share it across the materials that use the same drawing style.

```csharp
var hatch = TonalArtMap.Build(levels: 3, candidates: 12, seed: 0);
var paper = assets.Surface("specimen").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1))
    .With("fineInk", new TextureMap(hatch.Light))
    .With("crossInk", new TextureMap(hatch.Dark));
```

```glsl
void unlit(inout Unlit u, SurfaceInput i) {
    float facing = abs(dot(i.normal, i.view));
    float brightness = vgpuTonalHatching(1. - facing,
        texture(fineInk, i.uv).rgb, texture(crossInk, i.uv).rgb);
    u.color = vgpuOklabMix(vec3(.018, .01, .006), vec3(.9, .69, .44), brightness);
}
```

Each darker tone retains every lighter mark. At each scale above 32 pixels, the generator redraws existing strokes one texel wide and adds finer strokes until it reaches the target coverage. Three levels give 128, 64 and 32 pixel tiles. Below that the mip chain averages ink down to a single texel. Use one to five levels and one to 64 candidates per mark. The defaults are four levels and twelve candidates. Build the pair during loading. Including all mip levels, the two RGBA8 textures use about 171 KiB at three levels or 683 KiB at four.

## Dull the highlight

A surface that is not metal reflects 4% of the light that hits it straight on, and everything at a grazing angle. That holds for smooth plastic, but not for a crown of leaves or a mat of moss, whose many small gaps swallow the light. Against the sun they get a pale rim. Lower `s.specular` to take that reflection back, down to none at 0.

```glsl
void surface(inout Surface s, SurfaceInput i) {
    s.specular = .3;
}
```

It scales the reflection of the sun, lamps, the environment and the screen alike, and the light that no longer reflects goes into the color of the surface. It is the specular factor of glTF's `KHR_materials_specular`. The highlight of hair follows it too. Metals keep theirs, and so do water and snow that [weather](weather.md) puts on the surface.

## Specialize a procedural surface

When every instance in a draw uses the same kind of detail, prepare a named surface
for each path. Each entry can reuse the same source and select code with `defines`.

```json
{
  "surfaces": {
    "plain": { "source": "stone.glsl" },
    "veined": { "source": "stone.glsl", "defines": ["VEINS"] }
  }
}
```

```glsl
void surface(inout Surface s, SurfaceInput i) {
#ifdef MATERIAL_VEINS
    float vein = noise2(i.position.xz * 12.);
    s.baseColor *= mix(.65, 1., smoothstep(.02, .06, abs(vein - .5)));
#endif
}
```

The plain shader omits the noise calculation entirely. Select the prepared surface
by name when creating its material. Keep a runtime branch for details that vary
within a draw. Each extra surface costs preparation time, storage and potentially
another GPU pipeline. Mantis compiles only the entries you declare.

Each flag becomes `#define MATERIAL_<FLAG> 1` in the lit or unlit fragment function
and any associated vertex function, including depth, shadow and motion passes.
Use up to 32 unique names of 1–32 uppercase ASCII letters and digits, starting
with a letter. Order is irrelevant. An empty list behaves like an omitted list.
Flags use no material parameter slots.

## Declare parameters

Add the function to `Art/prepare.json`. Each surface can declare up to four named parameters. Each parameter is a `vec4` in the shader. Write one to four numbers. Missing components are zero. Declaration order is the uniform order.

```json
{
  "surfaces": {
    "copper": {
      "source": "copper.glsl",
      "parameters": { "patina": [0], "grain": [3.2, 0.3] }
    }
  },
  "license": "Original surface function by the project authors"
}
```

A source with no parameters can use the short form `"copper": "copper.glsl"`. Parameter names are lowercase ASCII letters and digits starting with a letter. `prepare` rejects names that the engine template already uses, such as `camera` or `sun`.

## Prepare on a machine with the compilers

Preparation needs [glslang](https://github.com/KhronosGroup/glslang) and [naga](https://github.com/gfx-rs/wgpu/tree/trunk/naga). On Debian or Ubuntu use `sudo apt install glslang-tools`. In a Mantis checkout `mise install` builds the pinned naga from [mise.toml](../mise.toml). Elsewhere use `cargo install naga-cli --version 31.0.1 --locked`. Mantis looks for `glslangValidator` and `naga` on `PATH`. To pin other builds, set `MANTIS_GLSLANG` and `MANTIS_NAGA` to absolute paths outside the game project. Mantis starts them without a shell and never downloads them.

```sh
mantis prepare
mantis check
mantis run --verify --expect-complete
```

`prepare` compiles the function to SPIR-V with glslang and translates it to one WGSL module with naga, which the browser and the desktop both run. It writes `Assets/Prepared/<hash>.surface` and reports `surfacesCompiled` and `shaderTools`. The hash covers the source, parameter defaults, the asset ID and the engine template. An unchanged recipe reuses the prepared file without starting either compiler, so other machines and CI only need the committed `Assets/`. Games and exports never contain a compiler.

Prepared files belong to the version of Mantis that wrote them. When an update changes the engine template in a way that old files cannot follow, the game stops at the first of them and asks for `mantis prepare`. Commit the new files together with the update.

A [game-owned host](game-loop.md#prepare-and-watch-with-the-cli) prepares its functions the same way with `mantis prepare --project DIR`, checks them with `mantis check --project DIR` and edits them live with `mantis play --watch --project DIR`. [Picket](../samples/Picket/Art/turf.glsl) draws its ground with an unlit function that reads a global.

A compile error fails preparation and leaves the previous assets in place. Diagnostics name the source file and line, for example `Art/copper.glsl:7: 'noise3' : no matching overloaded function found`. Lines reported as `engine template` usually mean a parameter name or macro collides with template code.

## Create material instances

Load the shader once. `CreateMaterial` returns an immutable material instance with the default parameters. `With` returns a new instance and leaves the original unchanged. Create instances during initialization and reuse them. Each `ShaderMaterial` object is a separate uniform state.

```csharp
var assets = Assets.Load(typeof(ProjectGame).Assembly);
var copper = assets.Surface("copper");
var polished = copper.CreateMaterial(new PbrMaterial(new(.955f, .637f, .538f, 1), Metallic: 1, Roughness: .3f));
var weathered = polished.With("patina", 1);

var vessel = Vessel.Build();
scene.Add(new Mesh(vessel.Vertices, vessel.Indices) { Shading = polished }, left, Vector4.One);
scene.Add(new Mesh(vessel.Vertices, vessel.Indices) { Shading = weathered }, right, Vector4.One);
```

Both meshes wrap the same arrays, so each host uploads the geometry once. `Mesh.Material` reports the instance's factors for code that inspects materials. A `PbrMaterial` with a packed `Region` gives the function the [atlas maps](materials.md#add-maps) as starting values.

## Read surface maps

A shaded mesh can also set `Maps` and `Uv1`. The engine samples every map with its own sampler and UV set as it does for a [mapped material](surface-maps.md), then passes the results to the function as the starting `Surface`. Map colors arrive in linear light. This works with a [camera view](camera-views.md) texture too. The function below shows a CCTV feed in grey and then tints it, the way a monitor wall would:

```glsl
void surface(inout Surface s, SurfaceInput i) {
    float grey = dot(s.emissive, vec3(.2126, .7152, .0722));
    s.emissive = grey * screen.rgb * screen.w;
    s.baseColor = vec3(0.);
}
```

```csharp
var feed = new RenderTexture(256, 144);
var monitor = new Mesh(screenVertices, screenIndices)
{
    Shading = assets.Surface("cctv").CreateMaterial(new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One))
        .With("screen", new Vector4(.45f, 1, .55f, 1.4f)),
    Maps = new SurfaceMaps(Emissive: new TextureMap(feed.Image)),
    Uv1 = screenUv1
};
```

- The material factors must not have a packed `Region`, as with any surface maps.
- `Mask` cutouts discard before the function runs, using the sampled base alpha. With `Blend`, the function's `alpha` is the output alpha. Shadows use the shared cutout program, so they follow the base map, not the function.
- A function can `discard` a pixel. The world behind then shows there, also in reflections, fog and motion vectors. Shadows still follow the mesh and its mask.
- `Instance.Color` reaches the function as `i.instance` and tints neither the base color nor the cutout, also in shadows.
- Each shader keeps a separate program for meshes with maps. `mantis prepare` compiles both forms.

## Move vertices

A surface can name a vertex function next to its source. It runs on the GPU for every vertex of every instance and moves the vertex in world space before the engine projects it. Use it for wind, sway, bobbing and other motion that would otherwise rewrite instance transforms or vertex arrays every frame. Save `Art/sway.glsl`:

```glsl
void vertex(inout Vertex v, VertexInput i) {
    float h = i.local.y;
    float phase = i.time * wind.y + dot(i.origin.xz, vec2(.7, .3));
    v.position.xz += wind.x * i.instance.x * h * h * vec2(sin(phase), .5 * cos(phase));
}
```

Add it to the surface in `Art/prepare.json`. The vertex function reads the same parameters as the surface function.

```json
"grass": { "source": "grass.glsl", "vertex": "sway.glsl", "parameters": { "wind": [0.35, 2.4] } }
```

| `Vertex v` field | Starts with | After the function |
| --- | --- | --- |
| `vec3 position` | World position: the instance transform applied to the vertex | Projected by the camera, the sun cascades and the light faces |
| `vec3 normal` | World normal: the inverse transpose of the instance basis applied to the vertex normal | Normalized. Zero keeps the starting normal. |
| `vec4 color` | The vertex color, `i.color` | The vertex color of the color, transparent and cutout programs. In the [accumulation layer](accumulation.md#move-splats-on-the-gpu) it is the value the splat adds. |

| `VertexInput i` field | Meaning |
| --- | --- |
| `local`, `localNormal` | Vertex position and normal in model space |
| `origin` | The instance's translation, `transform[3].xyz` |
| `transform` | The instance's `mat4` model transform. `length(i.transform[1].xyz)` is its scale along local Y. For plants of a [`TerrainFoliage`](terrain.md#scatter-plants), `transform[3].w` is the plant's `Value`, otherwise 1. |
| `uv`, `color` | Vertex texture coordinates and color |
| `instance` | `Instance.Color` of this draw, as in the surface function |
| `data` | `Batch.Data` of this instance, or zero, as in the surface function. See [Override per instance](#override-per-instance). |
| `time` | `Lighting.EyeTime.W`, the same seconds the surface function reads |
| `eye` | The position of the camera that draws the view, `Lighting.EyeTime.xyz`. Shadow passes see the main camera's eye, and a [camera view](camera-views.md) its own. |

The engine compiles the function into every program that draws the mesh: the color and transparent passes, sun cascades, local light shadows, the camera depth prepass that ambient occlusion, contact shadows, fog and soft particles read, the motion vector pass and, for `RenderPass.Accumulate` batches, the accumulation layer. Shadows, occlusion and temporal anti-aliasing therefore follow the moved geometry. The motion pass runs the function twice, with this frame's transform, instance color, data, seconds and eye and with the previous frame's, so a vertex that moves only because time advanced still gets a motion vector. Parameters are this frame's in both calls.

`hash21` and `noise2` are available. The function can also [read 2D textures](#read-textures-in-a-vertex-function). It cannot read the camera's projection or other vertices. A function that reads `i.eye` moves with the camera, so a camera view can see the vertex somewhere other than the main camera does. Keep it a pure function of its inputs and the parameters, so every pass computes the same position. A mesh with `SurfaceMaps` keeps its cutouts: shadows of a moved mesh with maps use the moved positions and the base map's alpha.

Each vertex function is compiled offline with the surface. `prepare` writes seven WGSL vertex programs into the same prepared file and recompiles the surface when either source changes. A compile error names the vertex file and line. Surfaces without a vertex function prepare exactly as before, and their prepared files keep their names. Parameter names `model` and `previousModel` are reserved when a vertex function is present, because the vertex templates define them as macros. Do not declare globals in the vertex file with names the engine vertex templates use, such as `world` or `camera`. The compiler reports such a collision at the line.

### Bend with the wind

`windAt` and `windBend` read the scene's [wind](wind.md), so plants need no sway formula of their own. `windBend` moves a trunk, its branches and its leaves by amounts you give per vertex, and lets grass yield to bodies and blasts.

### Follow the season

`seasonLeaf` turns a leaf yellow, drops it and lets it sprout again with [`Scene.Season`](seasons.md). `seasonAt` returns the state of a plant for effects of your own.

### Read textures in a vertex function

A vertex function can read the `"2d"` and `"color"` [textures the surface declares](#bind-textures) and the project's [global textures](#share-global-values) by name. Give the level explicitly with `textureLod`. The picture below holds the height where rain stops, and each splash sits on it:

```glsl
void vertex(inout Vertex v, VertexInput i) {
    vec2 at = (i.origin.xz - area.xy) / area.zw;
    v.position.y += textureLod(ground, at, 0.).r * 20.;
}
```

```json
"splash": { "source": "splash.glsl", "vertex": "settle.glsl", "lighting": "unlit",
            "parameters": { "area": [-32, -32, 64, 64] }, "textures": { "ground": "2d" } }
```

- `texture` reads level 0, because a vertex has no screen derivatives. `texelFetch` and `textureSize` work too.
- The `TextureMap` a material or the globals bind carries the sampler, as in the surface function. An unbound texture reads white.
- Textures hold 8 bits per channel. Spread a value over two channels when 256 steps are too coarse, and sample those with a nearest filter.
- `"3d"` textures stay with the surface function.
- The motion pass reads this frame's textures for both frames, as it does parameters. A vertex that moves only because a texture changed gets no motion vector. If the texture changes, leave [`Batch.ShadowMotion`](sun-shadows.md) at `Dynamic`.
- The texture is bound in every pass that draws the mesh, shadows and camera depth included. Vertex functions that name no texture keep the programs they had.

### Culling and picking

The CPU never runs the vertex function. Picking, `mantis check`, the geometry audit and any culling the game does see the undeformed mesh. If the game culls instances or cells by bounds, pad the bounds by the largest displacement the function can produce, as [First Light](../samples/FirstLight) pads swaying cells.

## Write an unlit function

Smoke, dust, light shafts, searchlight beams, muzzle flashes, rain sheets and decals drawn as geometry need no lighting. An unlit function sets a color and a coverage, and the engine applies only exposure, optional haze and the material's blend. It skips the sun, shadows, local lights, the environment and weather. Save `Art/beam.glsl`:

```glsl
void unlit(inout Unlit u, SurfaceInput i) {
    // Brightest along the axis, fading toward the cone's rim and its far end.
    float rim = 1. - abs(i.uv.x * 2. - 1.);
    float fall = 1. - i.uv.y;
    float flicker = .9 + .1 * noise2(vec2(i.time * 7., 0.));
    u.color = beam.rgb * i.instance.rgb * flicker;
    u.alpha = beam.w * rim * rim * fall;
}
```

Mark it unlit in `Art/prepare.json`. A vertex function works exactly as it does for a lit surface.

```json
"beam": { "source": "beam.glsl", "lighting": "unlit", "parameters": { "beam": [4, 3.6, 2.8, 0.35] } }
```

| `Unlit u` field | Starts with | After the function |
| --- | --- | --- |
| `vec3 color` | Material base color × vertex color × packed or [surface](#read-surface-maps) base map, in linear light | Negative values become zero. Values above one are HDR light. Scaled by exposure like emissive light. |
| `float alpha` | Base alpha | Clamped to [0, 1]. Its meaning depends on the [blend](#blend-depth-and-culling). |

The function receives the same `SurfaceInput` and helpers as a lit surface. It cannot read the `Surface` fields: there is no normal map, metallic, roughness or emissive. Leave `"lighting"` out, or write `"lit"`, for a lit surface. `mantis check` reports `lighting` for each instance in `shaderMaterials["3d"]`.

## Blend, depth and culling

Each material instance carries a `MaterialState`. The default keeps what every surface did before: alpha blending, a depth test, depth writes in `RenderPass.Color` and none in `RenderPass.Transparent`, both faces drawn and haze applied. Set the fields that differ when creating the instance, or derive a variant with `With`.

```csharp
var beam = assets.Surface("beam").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
    new MaterialState { Blend = MaterialBlend.Add, Cull = MaterialCull.Front });
var throughWalls = beam.With(beam.State with { DepthTest = false, Order = 10 });
scene.Batches.Add(new(cone, lights) { Passes = RenderPass.Transparent, SoftDistance = .5f });
```

| Field | Values | Effect |
| --- | --- | --- |
| `Blend` | `Pass` (default), `Opaque`, `Mix`, `Add`, `Premultiplied` | `Opaque` replaces the destination and ignores alpha. `Mix` is color × alpha + destination × (1 − alpha). `Add` adds color × alpha, so order does not matter. `Premultiplied` adds color, which the function has already multiplied by alpha, and keeps destination × (1 − alpha): alpha zero adds light, alpha one covers. |
| `DepthTest` | `true` (default) or `false` | Off draws over nearer surfaces, for markers seen through walls. |
| `DepthWrite` | `null` (default), `true` or `false` | Null writes depth for `Pass` and `Opaque` blends in `RenderPass.Color` and never in `RenderPass.Transparent`. A draw that does not write depth stays out of the camera depth prepass, so ambient occlusion, fog, soft edges and motion vectors see the world behind it. |
| `Cull` | `None` (default), `Back`, `Front` | Counterclockwise triangles face the camera. Mirrored instances swap faces. A batch that mixes mirrored and unmirrored instances draws both faces. |
| `Fog` | `true` (default) or `false` | Unlit only: fade into the scene's haze with distance. `Mix` and `Opaque` colors fade toward the haze color. Added light fades toward nothing, and premultiplied light toward the haze color times its coverage. Lit surfaces always receive haze. |
| `Order` | Any integer, default 0 | [`Scene.SortTransparent`](../src/Mantis.Rendering/TransparentOrder.cs) draws lower values first and sorts back to front only within one value. Use it for layers such as a heat haze sheet over smoke over the ground. |

`Batch.SoftDistance` fades every blend, so a premultiplied or added sheet also loses its seam where it meets the ground. Blending happens in the world target's format: on review quality that is 8-bit display color, so added light saturates at white, while HDR qualities add linear light. Each distinct state is one more program per surface and pass type, created on first use and released like the others.

## Read the scene behind

A function in `RenderPass.Transparent` can read the finished opaque world at any screen position:

- `sceneDistance(uv)` is the distance from the camera to the nearest opaque surface, or 1e9 for the sky.
- `sceneColor(uv)` is the opaque world's color in linear light, before exposure.

Pass `i.screen` to read straight behind the pixel, or offset it for refraction and heat haze.

```glsl
// Water that fades where it meets the shore and bends what lies beneath.
void unlit(inout Unlit u, SurfaceInput i) {
    float depth = sceneDistance(i.screen) - distance(i.position, cameraPosition());
    vec2 bend = .01 * vec2(sin(i.time + i.position.x * 4.), cos(i.time + i.position.z * 3.));
    u.color = mix(sceneColor(i.screen + bend), u.color, clamp(depth / 2., 0., 1.));
    u.alpha = 1.;
}
```

A transparent draw of such a function makes the host keep the camera depth or a copy of the opaque world for that frame, as soft edges and refraction do. In `RenderPass.Color`, in camera views and in shadows the two functions return 1e9 and black. Transparent draws never see each other through these functions.

## Bind textures

A surface can declare up to four textures of its own under `"textures"`, in binding order. `"2d"` samples stored values, `"color"` decodes sRGB to linear light and `"3d"` is a volume for `sampler3D`. Use the names as samplers in the function. The function can sample them anywhere, unlike surface maps.

```json
"mist": { "source": "Surfaces/mist.glsl", "lighting": "unlit",
          "textures": { "flow": "2d", "tint": "color", "cloud": "3d" } }
```

```glsl
void unlit(inout Unlit u, SurfaceInput i) {
    vec2 drift = texture(flow, i.uv).rg * 2. - 1.;
    float density = texture(cloud, vec3(i.position.xz * .1 + drift * i.time * .02, i.position.y * .2)).r;
    u.color = texture(tint, i.uv).rgb;
    u.alpha = density;
}
```

```csharp
var mist = assets.Surface("mist").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1),
        new MaterialState { Blend = MaterialBlend.Premultiplied })
    .With("flow", new TextureMap(flowImage, MinFilter: 9729))
    .With("tint", new TextureMap(tintImage))
    .With("cloud", VolumeTexture.FromSlices(cloudSlices, 32));
```

A `TextureMap` carries its sampler: wrap modes and filters as in glTF. A [`VolumeTexture`](../src/Mantis.Rendering/MaterialInputs.cs) holds RGBA8 texels up to 256 on each edge, trilinear by default and repeating on every axis. `FromSlices` stacks the slices of a tall image, so a 32 × 1024 PNG becomes 32 slices of 32 × 32. An unbound texture samples white. To change a picture often, write into `Atlas.Pixels` and call `MarkPixelsChanged`, which copies them into the same GPU texture. To upload only [the part that changed](surface-maps.md#change-part-of-an-image), call `Update`. A surface with textures draws without `SurfaceMaps`, whose maps use the same slots.

## Share global values

Values the game sets once per frame, such as wind, wetness or a heat map, belong in `"globals"` next to `"surfaces"` in `Art/prepare.json`. Numbers declare a vec4 and its default. `"2d"` or `"color"` declares a texture. Every surface, unlit and vertex function can read the values and textures by name.

```json
"globals": { "wind": [1, 0.3, 0, 0], "wetness": 0, "heat": "2d" }
```

```csharp
var globals = assets.CreateGlobals();
globals.SetTexture("heat", new TextureMap(heatImage));
// Each frame:
globals["wind"] = new(strength, gust, 0, 0);
scene.Globals = globals;
```

Up to sixteen values and two textures. A parameter or texture of a surface cannot reuse a global's name. Changing the globals recompiles every surface on the next `mantis prepare`.

## Override per instance

Every instance in a batch can pass four numbers through `Instance.Color`. In Verdigris the function multiplies `patina.x` by `i.instance.x`, so one draw shows five coverages.

```csharp
var row = new[] { 0f, .25f, .5f, .75f, 1f }.Select((amount, i) =>
    new Instance(CreateScale(.46f) * CreateTranslation((i - 2) * 1.6f, -3.2f, 2.2f), new(amount, 1, 1, 1))).ToArray();
scene.Add(new Mesh(vessel.Vertices, vessel.Indices) { Shading = weathered }, row);
```

Use `DynamicInstances` to animate those values without creating new arrays.

When four numbers are not enough, `Batch.Data` passes a second vec4 per instance, one entry for each instance, which the surface or unlit function reads as `i.data`. Batches without it read zero. After writing into an array a batch already drew, call `InstanceData.MarkChanged(array)` so hosts upload it again. A [vertex function](#move-vertices) reads the same four numbers as `i.data` in every pass, for example how far a door has opened or when a plant was hit. A change moves the vertices with the right motion vectors, whether the game writes into the array or replaces it.

```csharp
scene.Batches.Add(new(crop, plants) { Data = growth });
```

A batch whose vertex function reads `i.data` costs a second copy of its instances, which is written again whenever its data or its transforms change. Its transforms must be affine, as `Matrix4x4.Create…` methods make them. Levels of detail of a [resident scene](visibility.md) switch at once in such a batch and do not dissolve.

## Draw the sky

An unlit function can replace the sky. Give a mesh that surrounds the origin, such as a cube, `Surface = Surface.Sky` and the material. The host moves it with the camera and draws it behind everything, like the built-in sky. `i.position - cameraPosition()` is the view direction.

```glsl
void unlit(inout Unlit u, SurfaceInput i) {
    vec3 d = normalize(i.position - cameraPosition());
    u.color = mix(horizon.rgb, zenith.rgb, smoothstep(-.05, .5, d.y));
}
```

Turn `Fog` off in its `MaterialState` unless the sky should fade into the haze. A sky material must be unlit and draw without surface maps.

## Limits

- Surface shaders apply to `Surface.Standard` geometry in the color and transparent passes. Use `RenderPass.Transparent` for blended alpha, or set a [blend](#blend-depth-and-culling). Shadows use the shared depth program, or the vertex function's depth program, so a surface function cannot cut holes in shadows. Use [surface maps](surface-maps.md) alpha cutouts for that.
- A mesh can combine `Shading` with either a packed atlas region or `SurfaceMaps`, not both.
- The function reads surface maps only at the mesh's own coordinates. Sample anywhere with [its own textures](#bind-textures), at most four, and two global textures.
- A constant array that is read with an index known only while drawing, such as `const vec3 TINTS[16]` with `TINTS[int(hash * 16.)]`, is slow. The compiled shader copies the whole array into a variable before each read. Compute the values, or read them from a [texture](#bind-textures). A constant index costs nothing. `mantis prepare` lists arrays above 64 bytes in `shaderWarnings` when it compiles the function.
- The surface function runs per pixel. It cannot change depth. Move vertices with a [vertex function](#move-vertices).
- Each distinct `SurfaceShader` is one program per pass type and material state. A host releases a program after 300 frames without use. Load shaders through `Assets` rather than constructing new objects per frame.
- Scene depth and color reads work only in the main camera's transparent pass. 3D textures do not reach vertex functions.
- WGSL output is generated by naga. Metal and Direct3D 12 run it through wgpu; neither has been run on hardware in CI yet.

## Inspect and verify

`mantis check` lists every distinct instance in `shaderMaterials["3d"]` with its surface, parameter values and an index into `pbr["3d"]`. The asset entry for each surface lists its `Parameters`. Through MCP, call `prepare`, then `check`, and compare the same tick with `run` before and after an edit.

The [pixel regression](../tests/surface-smoke.cs) prepares a test function, checks diagnostics and tool-free reuse, then renders four instances of five material instances under two light directions, one of them with base and emissive maps, on WebGPU over software Vulkan and in Chromium's WebGPU. It compares every pixel with a double-precision reference and fails above 2/255. Run it from the repository root after a Release build with `dotnet run tests/surface-smoke.cs -- --out artifacts/surface-review`. [The Verdigris browser test](../tests/verdigris-smoke.cs) checks the replay, the two instances and patina coverage at ticks 0 and 360. [Unit tests](../tests/Mantis.Tests/SurfaceShaderTests.cs) cover the instance API, material states, transparent order, the prepared file and the source checks.

[The unlit regression](../tests/unlit-smoke.cs) prepares an unlit function, checks that bad recipes fail before writing assets, then draws every blend with and without a depth test, opaque draws with and without depth writes, back and front culling on clockwise and mirrored quads, and haze on mixed and added light. It compares every pixel with a double-precision reference on WebGPU over software Vulkan and in Chromium's WebGPU, single-sampled and multisampled. Run it with `dotnet run tests/unlit-smoke.cs -- --out artifacts/unlit-review`.

[The inputs regression](../tests/inputs-smoke.cs) prepares unlit functions that read the camera depth, the opaque world, a 2D, an sRGB and a 3D texture, project globals, instance data with and without `Batch.Data`, and a shaded sky, plus a lit and a vertex function against the same declarations. It checks that bad texture and global recipes fail, then compares every input with a double-precision reference on WebGPU over software Vulkan and in Chromium's WebGPU, single-sampled and multisampled. Run it with `dotnet run tests/inputs-smoke.cs -- --out artifacts/inputs-review`.

[The vertex function regression](../tests/vertex-smoke.cs) prepares a vertex function, checks its diagnostics and tool-free reuse, then draws a meadow under a low sun with cascaded shadows, ambient occlusion, contact shadows and temporal anti-aliasing. It bends the blades with the vertex function, with one that reads the same numbers from textures, with one that reads them from `Batch.Data`, and on the CPU with the same formula. The desktop frames and motion vectors and the browser frames must match the CPU bend and differ from the unbent meadow. Run it with `dotnet run tests/vertex-smoke.cs -- --out artifacts/vertex-review`.
