# Accumulate and resolve

[Screen functions](screen-shaders.md) · [Surface shaders](surface-shaders.md) · [Particle emitters](particles.md) · [Prepare assets](preparation.md) · [Render graph](render-graph.md) · [Atmosphere](atmosphere.md)

Some effects are easier to rebuild from many small contributions than to draw as surfaces. A sheet of falling water, a column of smoke, ink spreading in a tank, a crowd's dust or a heat map over terrain can all start as thousands of soft splats. Mantis gives a game two primitives for this:

1. **An accumulation layer.** Batches flagged `RenderPass.Accumulate` add values into an offscreen half-float RGBA target instead of drawing into the world. The game chooses what the four channels mean, for example density, density times distance, foam and brightness. Each splat has a soft round footprint, is tested against the scene depth and never writes depth.
2. **A resolve function.** A short GLSL function in your project runs once per pixel after the transparent pass and before the [atmosphere](atmosphere.md) and post-processing. It reads the layer, the scene depth, the eye, the view ray of the pixel, up to eight parameters and the time, and blends its result over the world.

Together they turn overlapping splats into one continuous surface: the resolve function reads density, rebuilds opacity and a normal from the density gradient, adds flowing noise and shades the result. The engine has no built-in water or smoke model. The game decides what to splat and what the resolve function does with it. [Particle emitters](particles.md) with the `accumulate` look splat into the same layer.

## Splat into the layer

An accumulation batch is an ordinary mesh and instance array with `Passes = RenderPass.Accumulate`. Each fragment adds `vertex color × instance color × footprint` to the four channels. The footprint is a soft disc over the mesh's UV square: with `o = uv × 2 − 1`, the weight is `(1 − |o|²)²` inside the unit circle and zero outside. A quad with UV corners from (0, 0) to (1, 1) therefore adds a round splat that fades to zero at its edge.

```csharp
// One quad, scaled and oriented per splat by its instance matrix.
static Vertex Corner(float u, float v) => new(new(u - .5f, .5f - v, 0), Vector3.UnitZ, Vector4.One, new(u, v));
static readonly Mesh Splat = new([Corner(0, 1), Corner(1, 1), Corner(1, 0), Corner(0, 0)], [0, 1, 2, 0, 2, 3]);

// In Draw. Face each splat to the camera and choose the four values it adds.
for (int i = 0; i < parcels.Count; i++)
{
    var p = parcels[i];
    float distance = Vector3.Distance(p.Position, eye);
    var facing = Matrix4x4.CreateScale(p.Radius * 2) * Matrix4x4.CreateBillboard(p.Position, eye, Vector3.UnitY, cameraForward);
    // Density, density times distance, aeration and brightness.
    splats[i] = new Instance(facing, new Vector4(1, distance, p.Aeration, p.Light) * p.Mass);
}
scene.Batches.Add(new Batch(Splat, splats) { Passes = RenderPass.Accumulate, SoftDistance = .3f });
```

Values add without clamping in half-float precision, about three significant digits up to 65,504. Pre-multiply anything you want to average by a weight, then divide in the resolve function. In the example `layer.y / layer.x` is the density-weighted distance of the sheet.

Fragments behind the scene depth add nothing, so a rock in front of the stream hides the splats behind it. `SoftDistance` fades a splat's values to zero over that many world units in front of the opaque surface behind it, as it does for [soft transparent edges](render-graph.md#soften-transparent-edges). Order does not matter, so `StaticGeometry` may split a large accumulation batch into clusters and keep only those the camera sees.

An accumulation batch:

- combines with no other pass flag, so it casts no shadow and never draws into the world,
- takes plain vertices, so `SurfaceMaps` are rejected and a `PbrMaterial` is ignored. `Shading` is allowed only when its surface has a [vertex function](#move-splats-on-the-gpu), and only that function runs,
- requires `Scene.Resolve`, since nothing else reads the layer, and
- draws in the main camera only. [Camera views](camera-views.md) skip it.

## Move splats on the GPU

Writing every splat's instance each frame costs CPU time and an upload of 80 bytes per splat. When the splats follow a rule, such as ballistic water parcels, drifting smoke or orbiting dust, give the mesh a surface with a [vertex function](surface-shaders.md#move-vertices) instead and keep the instance array fixed. The array uploads once, and the function places and weights every splat on the GPU each frame.

In the accumulation layer the vertex function also sets what the splat adds:

- `v.position` starts as the instance transform applied to the vertex. Set it to place and orient the splat. `i.eye` is the camera position, so the function can face the splat to the eye.
- `v.color` starts as the vertex color, and the fragment adds `v.color × footprint`. The instance color is not multiplied in: it reaches the function as `i.instance`, as it does for surface functions, so the instance can carry the splat's own data.

```glsl
// Art/parcels.glsl: launch position and lifetime in transform[0], velocity in transform[1].
void vertex(inout Vertex v, VertexInput i) {
    float age = mod(i.time, i.transform[0].w);
    vec3 p = i.transform[0].xyz + i.transform[1].xyz * age - vec3(0., 4.905 * age * age, 0.);
    vec3 forward = normalize(p - i.eye), right = normalize(cross(vec3(0., 1., 0.), forward));
    vec3 up = cross(forward, right);
    v.position = p + (i.local.x * right + i.local.y * up) * size.x;
    v.color = vec4(1., distance(p, i.eye), 0., 1.) * i.instance.x;
}
```

```json
"parcels": { "source": "plain.glsl", "vertex": "parcels.glsl", "parameters": { "size": [0.2] } }
```

```csharp
var mesh = new Mesh(Splat.Vertices, Splat.Indices) { Shading = assets.Surface("parcels").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)) };
scene.Batches.Add(new Batch(mesh, launches) { Passes = RenderPass.Accumulate, SoftDistance = .3f });
```

The surface needs a `source` because every surface has one, but the accumulation layer never runs it. Each distinct surface is one more accumulation program. [First Light](../samples/FirstLight/Art/parcels.glsl) moves its 287,000 falls parcels this way. As with any vertex function, the CPU never sees the moved splats: if the game or `StaticGeometry` culls the batch by bounds, the bounds must cover where the function moves them.

## Write the resolve function

Save `Art/sheet.glsl` in a Mantis project with exactly this signature. As with [surface functions](surface-shaders.md#write-the-function), the engine template supplies the version line, precision and inputs, so the file contains only functions and constants.

```glsl
// A liquid sheet rebuilt from splats: density gives opacity, its gradient gives a normal,
// flowing noise breaks up the surface and foam lightens it.
void resolve(inout vec4 color, ResolveInput i) {
    float density = i.layer.x;
    if (density < .002) return;
    float depth = min(i.depth, i.layer.y / density);
    vec3 point = i.eye + i.ray * depth;

    // Neighbouring texels give the density gradient in screen space.
    vec2 texel = 1. / i.size;
    vec2 slope = vec2(layerAt(i.uv - vec2(texel.x, 0.)).x - layerAt(i.uv + vec2(texel.x, 0.)).x,
                      layerAt(i.uv - vec2(0., texel.y)).x - layerAt(i.uv + vec2(0., texel.y)).x) / (.4 + density);

    // Noise that moves down the stream in time.
    vec3 flow = vec3(point.x * .2, point.y * .3 + i.time * flowRate.x, point.z * .2);
    vec3 wobble = noise33(flow * 3.) - .5;
    float mass = density * clamp(1. + (fbm3(flow) - .5) * 1.6, .3, 1.9);

    float alpha = 1. - exp(-mass * opacity.x);
    vec3 normal = normalize(vec3(slope + wobble.xy * .9, 1.));
    float foam = clamp(i.layer.z / density, 0., 1.);
    float light = .55 + .45 * max(dot(normal, i.sun), 0.);
    vec3 water = mix(deep.rgb, foamColor.rgb, foam) * light;
    color = vec4(water * alpha, alpha);
}
```

`color` starts as zero. Return premultiplied color: the host blends `world = color.rgb + world × (1 − color.a)` and keeps the world's alpha. In an [HDR](hdr.md) scene the world is linear light before exposure and tone mapping, so the function writes linear values and later passes grade them. Without HDR the world holds display colors from 0 to 1.

| `ResolveInput i` field | Meaning |
| --- | --- |
| `uv` | Center of this pixel from 0 to 1, counted from the top left |
| `pixel` | Center of this pixel in pixels, counted from the top left |
| `size` | Layer and output size in pixels |
| `layer` | Accumulated values at this pixel |
| `eye` | Eye position, `Lighting.EyeTime.xyz` |
| `ray` | Unit world direction from the eye through this pixel |
| `depth` | Distance from the eye to the nearest opaque surface along `ray`, or to the far plane for the sky |
| `sky` | True where no opaque surface was drawn |
| `sun` | Unit direction to the sun, from `Lighting.SunExposure` |
| `time` | `Lighting.EyeTime.w`, the seconds value the game passes |

The template also provides these helpers. Pixel and uv coordinates count from the top left on every host.

| Helper | Returns |
| --- | --- |
| `vec4 layerAt(vec2 uv)` | Accumulated values at `uv`, filtered between the four nearest pixels. Use it for blurs and gradients. |
| `vec4 layerTexel(ivec2 p)` | Accumulated values of pixel `p`, clamped to the edge |
| `vec3 scenePoint(vec2 uv)` | World position of the nearest opaque surface at `uv` |
| `float sceneDistance(vec2 uv)` | Distance from the eye to that surface |
| `float hash31(vec3 p)` | Hash of a lattice point in [0, 1) |
| `float noise3(vec3 p)` | Smooth 3D value noise in [0, 1] on a unit lattice |
| `vec3 noise33(vec3 p)` | Three independent `noise3` values, for flow offsets and perturbed normals |
| `float fbm3(vec3 p)` | Four octaves of `noise3`, normalized to [0, 1] |
| `float hash21(vec2 p)`, `float noise2(vec2 p)` | 2D hash and value noise, as in surface and screen functions |

The same source rules as for [surface functions](surface-shaders.md#write-the-function) apply: no `#version`, `#extension`, `#include`, `#line` or `#pragma`, ASCII source under 64 KiB, code valid in GLSL 4.50 and GLSL ES 3.00, and no names that begin with `mantis`.

## Declare parameters

Add the function to `Art/prepare.json` under `resolves`. Each resolve function can declare up to eight named `vec4` parameters with one to four numbers each. Missing components are zero, and declaration order is the uniform order.

```json
{
  "resolves": {
    "sheet": {
      "source": "sheet.glsl",
      "parameters": {
        "flowRate": [1.2], "opacity": [1.3], "deep": [0.01, 0.07, 0.08], "foamColor": [0.5, 0.69, 0.78]
      }
    }
  },
  "license": "Original resolve function by the project authors"
}
```

A source with no parameters can use the short form `"sheet": "sheet.glsl"`. Parameter names follow the [surface rules](surface-shaders.md#declare-parameters). `prepare` rejects names that the template already uses, such as `eye`, `layer` or `layerAt`.

`mantis prepare` compiles the function with glslang and naga, exactly like a [surface function](surface-shaders.md#prepare-on-a-machine-with-the-compilers). It writes `Assets/Prepared/<hash>.resolve` and reports `resolvesCompiled`. An unchanged recipe reuses the prepared file without either compiler. A compile error names the source line, for example `Art/sheet.glsl:9: 'depht' : undeclared identifier`.

## Apply an effect

Load the function once and create an effect. Effects are immutable. `With` returns a new effect, so derive one when a setting changes and keep it, rather than creating one every frame.

```csharp
var assets = Assets.Load(typeof(ProjectGame).Assembly);
var sheet = assets.Resolve("sheet").CreateEffect();

// When the flow changes:
sheet = sheet.With("flowRate", 2.4f);

// In Draw. Lighting.EyeTime.w is the resolve function's time.
scene.Resolve = sheet;
```

`Scene.Resolve` requires `Scene.Lighting`. Setting it adds an `Accumulate` stage and a `Resolve` stage to the [render graph](render-graph.md). They run after `Transparent` and before `Atmosphere`, so fog, bloom, grading, temporal anti-aliasing and screen functions all see the resolved result. Without accumulation batches the layer stays zero, and the function still runs.

## Stand in fog

The [atmosphere](atmosphere.md) runs after the resolve and fogs each pixel up to the opaque surface behind it. So smoke 20 units away in front of a hill 500 units away fades with the hill. Tell the effect where the layer keeps its distance, and it takes only the fog in front of it:

```csharp
// The second channel holds weight times distance and the first the weight, as in the splats above.
var smoke = assets.Resolve("sheet").CreateEffect().AtDistance(distance: 1, weight: 0);
```

The distance runs from the eye along the view ray, in world units. The fog pass divides the two channels. Splats that overlap give their weighted mean, so two layers of smoke far apart in one pixel share one distance. A pixel without weight takes the fog of the surface behind it, as before.

This costs 8 more bytes per pixel, and a second, shorter march with a third of the steps in the pixels that the effect draws. Without `Scene.Atmosphere` it changes nothing.

## Limits

- The layer has the main camera's size and costs 8 bytes per pixel. Each splat fragment reads the scene depth once. The resolve function runs once per pixel of the main camera.
- Transparent batches draw before the resolve, so the resolved surface covers glass behind or in front of it. Draw transparent effects that must appear in front of the sheet as accumulation splats or in the screen function.
- The resolve function cannot read the world color it blends over. Use the layer and scene depth.
- Each distinct `ResolveShader` is one program per world format. A host releases a program after 300 frames without use.
- WGSL output is generated by naga. Metal and Direct3D 12 run it through wgpu; neither has been run on hardware in CI yet.

## Verify

The [pixel regression](../tests/accumulation-smoke.cs) prepares a test function, checks diagnostics and tool-free reuse, then renders the [fixture](../tests/accumulation-fixture.cs) with WebGPU on the desktop over software Vulkan and in Chromium. It also stands the splats in even fog, at full and half resolution, and compares them with the closed form. An orthographic camera looks at a wall over half the frame. Two splats overlap in front of the sky, one sits behind the wall's edge and one fades softly just in front of it. The first splat is drawn away from its place with half its value, and a prepared vertex function moves it back, by a distance it reads from the eye, and doubles it. Every pixel is compared with a reference of the footprint, computed in C# by the fixture, depth test, soft fade, gain and blending. A probe band checks that `ray`, `depth`, `sky` and `scenePoint` agree, and another checks the noise helpers, `time` and filtered layer reads. An HDR frame checks that the result is tone mapped like the world. Run it from the repository root after a Release build with `dotnet run tests/accumulation-smoke.cs -- --out artifacts/accumulation-review`. [Unit tests](../tests/Mantis.Tests/AccumulationTests.cs) cover effects, the prepared file, the stage order and the validation rules.
