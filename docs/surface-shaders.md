# Program a material surface

[Verdigris sample](../samples/Verdigris) · [Metallic-roughness materials](materials.md) · [Screen functions](screen-shaders.md) · [Prepare assets](preparation.md) · [Agent workflow](agents.md)

A surface shader is a short GLSL function in your project. It receives the starting material values for each pixel and returns modified ones. Mantis lights the result with the same BRDF, shadows, local lights and environment as every other PBR draw. You do not edit engine shader source.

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
| `float occlusion` | Ambient occlusion with `OcclusionStrength` applied | Clamped to [0, 1]. Scales ambient and environment light. |
| `vec3 emissive` | Emission factor × packed or surface emissive map | Negative values become zero. |

| `SurfaceInput i` field | Meaning |
| --- | --- |
| `position`, `normal`, `view` | World position, geometric world normal and the unit direction toward the camera |
| `uv` | Vertex texture coordinates |
| `uv1` | `Mesh.Uv1` on a mesh with surface maps. Otherwise the same as `uv`. |
| `color` | Vertex color |
| `instance` | `Instance.Color` of this draw. It does **not** tint the base color automatically. |
| `time` | `Lighting.EyeTime.W`, the seconds value the game passes to the scene |

The template also provides `hash21(vec2)` and `noise2(vec2)` value noise. Do not use `#version`, `#extension`, `#include`, `#line` or `#pragma`. Keep the source ASCII and under 64 KiB. Avoid names that begin with `mantis`. Write code that is valid in both GLSL 4.50 and GLSL ES 3.00. Preparation checks both.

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

Preparation needs [glslang](https://github.com/KhronosGroup/glslang) and [naga](https://github.com/gfx-rs/wgpu/tree/trunk/naga). On Debian or Ubuntu use `sudo apt install glslang-tools` and `cargo install naga-cli --version 31.0.1 --locked`. Mantis looks for `glslangValidator` and `naga` on `PATH`. To pin other builds, set `MANTIS_GLSLANG` and `MANTIS_NAGA` to absolute paths outside the game project. Mantis starts them without a shell and never downloads them.

```sh
mantis prepare
mantis check
mantis run --verify --expect-complete
```

`prepare` compiles the function to SPIR-V with glslang, translates it to one WGSL module with naga and still validates a WebGL 2 form of the source. It writes `Assets/Prepared/<hash>.surface` and reports `surfacesCompiled` and `shaderTools`. The hash covers the source, parameter defaults, the asset ID and the engine template. An unchanged recipe reuses the prepared file without starting either compiler, so other machines and CI only need the committed `Assets/`. Games and exports never contain a compiler.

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
- `Instance.Color` reaches the function as `i.instance` and tints neither the base color nor the cutout, also in shadows.
- Each shader keeps a separate program for meshes with maps. `mantis prepare` compiles both forms. A surface prepared by an older SDK still draws without maps. A scene that gives it maps is rejected until you run `mantis prepare` again.

## Override per instance

Every instance in a batch can pass four numbers through `Instance.Color`. In Verdigris the function multiplies `patina.x` by `i.instance.x`, so one draw shows five coverages.

```csharp
var row = new[] { 0f, .25f, .5f, .75f, 1f }.Select((amount, i) =>
    new Instance(CreateScale(.46f) * CreateTranslation((i - 2) * 1.6f, -3.2f, 2.2f), new(amount, 1, 1, 1))).ToArray();
scene.Add(new Mesh(vessel.Vertices, vessel.Indices) { Shading = weathered }, row);
```

Use `DynamicInstances` to animate those values without creating new arrays.

## Limits

- Surface shaders apply to lit `Surface.Standard` geometry in the color and transparent passes. Use `RenderPass.Transparent` for blended alpha. Shadows use the shared depth program, so a surface function cannot cut holes in shadows. Use [surface maps](surface-maps.md) alpha cutouts for that.
- A mesh can combine `Shading` with either a packed atlas region or `SurfaceMaps`, not both.
- The function reads the maps only at the mesh's own coordinates. It cannot sample a map at another position.
- The function runs per pixel. It cannot move vertices or change depth.
- Each distinct `SurfaceShader` is one program per pass type. A host releases a program after 300 frames without use. Load shaders through `Assets` rather than constructing new objects per frame.
- WGSL output is generated by naga. Metal and Direct3D 12 run it through wgpu; neither has been run on hardware in CI yet.

## Inspect and verify

`mantis check` lists every distinct instance in `shaderMaterials["3d"]` with its surface, parameter values and an index into `pbr["3d"]`. The asset entry for each surface lists its `Parameters`. Through MCP, call `prepare`, then `check`, and compare the same tick with `run` before and after an edit.

The [pixel regression](../tests/surface-smoke.py) prepares a test function, checks diagnostics and tool-free reuse, then renders four instances of five material instances under two light directions, one of them with base and emissive maps, on WebGPU over software Vulkan and in Chromium's WebGPU. It compares every pixel with a double-precision reference and fails above 2/255. Run it from the repository root after a Release build with `python3 -B tests/surface-smoke.py --out artifacts/surface-review`. [The Verdigris browser test](../tests/verdigris-smoke.py) checks the replay, the two instances and patina coverage at ticks 0 and 360. [Unit tests](../tests/Mantis.Tests/SurfaceShaderTests.cs) cover the instance API, the prepared file and the source checks.
