# Shapes and curves

[Engine overview](../README.md) · [Rigid bodies](physics.md#rigid-bodies) · [Mesh detail](mesh-details.md) · [Tests](../tests/Mantis.Tests/SolidTests.cs)

`Solid` makes a shape in code: a mesh with normals, tangents and texture coordinates, coarser meshes for a distance, and rigid-body parts that fit it. `Curve` is a smooth path in space for tracks, pipes, camera moves and patrols. Both use basic arithmetic only, so the desktop and the browser build the same bytes and a replay that rolls a ball down a curved track stays exact.

![Balls, boxes, turned shapes, stairs, an arch, tubes along curves, a plate with holes and solid letters](shapes.jpg)

[Marble Run](../samples/MarbleRun) is a race down a track built this way, from its gutters and glass pipe to the sign.

## Make a shape

`Solid.SpiralStairs(32, 1, 1, .2f, 720)` makes two turns of 16 treads, each a closed wedge with a matching convex collider. The flight starts on +X, turns toward −Z and rises 3.2 metres per turn. Negate the angle for the other direction or use a partial turn for a curved stair. Leave space for the character beneath the next turn.

```csharp
using Mantis.Core;
using Mantis.Rendering;

var barrel = Solid.Cylinder(radius: .4f, height: 1.1f);

// Draw it.
scene.Batches.Add(new Batch(barrel.With(new PbrMaterial(new(.4f, .22f, .1f, 1), 0, .7f)), instances));

// Give it a body.
int body = world.Add(RigidMotion.Dynamic, barrel.Collider(density: 2), position);
```

Shapes are built when you first ask for a part of them, so a headless run that only needs `Collider()` makes no mesh. Create a `Solid` once and keep it.

| Shape | Notes |
| --- | --- |
| `Box`, `RoundedBox`, `Plane` | The plane faces up and is the only shape with open edges. Its collider is a slab below it. |
| `Sphere`, `Capsule`, `Cylinder`, `Cone`, `Torus` | They stand around the origin along Y. `Cone` with two radii has its top cut off. |
| `Icosphere` | An icosahedron with its corners on a sphere. Each subdivision turns one flat triangle into four. |
| `Turned` | A side view turned around the Y axis, from radius and height pairs. `ring: true` joins the last corner to the first, for bowls and wheels. |
| `Extrude` | An `Outline` with a depth. The front faces +Z. |
| `Sweep`, `Tube` | An `Outline` or a round tube along a `Curve`, with an optional width and twist. A tube with a wall is a hollow pipe. |
| `Stairs`, `Arch` | Stairs climb toward -Z from the origin. An arch stands on Y = 0. |
| `Sculpted` | A shape that is [blended, carved and roughened](caves.md#model-an-object) from others, for rocks, stumps and creatures. |
| `Text` | Solid letters in any [font](fonts.md), with holes and kerning. |

An `Outline` is flat, with X to the right and Y up. Start with `Polygon`, `Circle` or `Rectangle`. Use `Sector` for a filled slice of a disc and `Band` for a bent strip such as a gutter or half pipe. Both start at `from` degrees measured from +X toward +Y and sweep through more than 0 and less than 360 degrees. Give a sector at least one step for each quarter turn it spans, rounding up.

Cut into an outline with `WithHole` and shift it with `Moved`. Corners that turn by less than 30 degrees are shaded as one round surface. `Polygon` and `Turned` take another limit as `crease`. Zero keeps each corner of the profile sharp. A turned shape still looks round around its axis.

```csharp
var plate = Solid.Extrude(Outline.Rectangle(3, 2, corner: .3f).WithHole(Outline.Circle(.4f)), depth: .2f);
var wedge = Solid.Extrude(Outline.Sector(radius: 1, from: -45, degrees: 90), depth: .2f);
var vase = Solid.Turned([new(.2f, 0), new(.42f, .3f), new(.16f, .8f), new(.25f, 1.05f)], sides: 48, crease: 60);
```

## Low-poly games

Choose the silhouette with the side count. Choose how the light breaks across it with `Faceted()`, the equivalent of Three.js `flatShading` for a solid. Each triangle gets one normal. The positions, UVs, triangle count and collider stay the same. Hard edges need extra vertices, so build the shape once and reuse it.

For rocks, crowns and heads, `Solid.Icosphere(1)` starts at 20 triangles. One subdivision gives 80, two give 320, and the limit is six. The default smooth `Solid.Sphere(1)` has 960 triangles. To keep either look on a stretched rock, scale along the local axes before rotating the instance.

```csharp
// Build the grove once. Two meshes, two groups, a different tint on each tree.
var trunks = Solid.Cylinder(.12f, 1, sides: 6).Faceted().Mesh;
var crowns = Solid.Icosphere(1, subdivisions: 1).Mesh;
var grove = new InstanceBatcher();
for (int i = 0; i < 100; i++)
{
    var at = Matrix4x4.CreateTranslation(i % 10 * 3, 0, i / 10 * 3);
    grove.Add(trunks, Matrix4x4.CreateTranslation(0, .5f, 0) * at, new(.4f, .22f, .1f, 1));
    grove.Add(crowns, Matrix4x4.CreateTranslation(0, 1.6f, 0) * at, new(.1f, .48f + .06f * (i % 4), .2f, 1));
}
Batch[] trees = grove.Build();

// In Draw, after clearing the scene's batches.
scene.Batches.AddRange(trees);
```

`InstanceBatcher` groups by mesh object and pass mask, like building an `InstancedMesh` for each kind of prop. Keep copies close together in the list so the renderer can [cull blocks](visibility.md). For moving objects, keep the batcher, call `Clear()`, add the objects in stable order and call `AppendTo(scene)` each frame. It reuses buffers for groups of the same size. For a fixed count you can also update [DynamicInstances](../src/Mantis.Rendering/DynamicInstances.cs) directly. Submit glass and other order-sensitive objects separately.

For an imported static mesh, call `Geometry.FlatShaded(mesh)` once to replace smooth normals. If the source includes collapsed faces, use `Geometry.RemoveDegenerateTriangles(mesh)` first. For a [glTF scene](gltf.md) with PBR materials, keep the linear vertex colors. A Three.js hex tint such as `0x808080` is sRGB, about `0.216` per linear RGB channel. The basic shader and [simple GLB loader](assets.md) use display colors instead.

When lighting a flattened, vertex-colored GLB with PBR, decode its display colors once as you build the mesh.

```csharp
var matte = new PbrMaterial(Vector4.One, 0, .95f);
var clean = Geometry.RemoveDegenerateTriangles(assets.Mesh("pine"));
var pine = Geometry.FlatShaded(clean).WithLinearVertexColors(matte);
```

Skip the conversion for a glTF scene that is already linear. Keep the smooth normals on a rounded asset by calling the color helper directly on the mesh.

For a lit diorama with MSAA, try `scene.AmbientOcclusion = new(.52f, 1.5f) { HalfResolution = true };`. This keeps the outline samples and traces ambient occlusion at one quarter as many pixels. Inspect the contact shadows at feet, thin rails and grass. The [Windows measurements](progress/2026-12-26-geo-01-windows.md) compare this option with full resolution.

### Benchmark on a desktop GPU

From the checkout root with the .NET 11 SDK and a graphics driver installed, run

```sh
dotnet run tests/low-poly-benchmark.cs
```

The [runner](../tests/low-poly-benchmark.cs) builds the Release CLI and two temporary desktop projects. It saves four PNGs, each trial's JSON and a `summary.json` under `artifacts/low-poly/<timestamp>/`. Check the driver in the summary against the GPU you intended to measure. Windows prefers Vulkan. Keep the laptop plugged in and the machine idle for comparisons.

* The [640 × 360 grid](../tests/low-poly-game.cs) checks that batching 512 objects changes 512 draws to two with identical pixels and 7,168 triangles.
* [Fir Hollow](../tests/low-poly-grove.cs) compares smooth shapes with faceted cones, cylinders and lower-detail icospheres at 1920 × 1080 in cinematic quality. The two pictures should differ. The grove uses procedural firs by default. To replace four of them with your own static, vertex-colored pine, append `-- --pine path/to/pine.glb`. The original comparison used Shilpa Studio's Hillside chir pine. Compare runs with the same trees.

Each mode runs three times for 48 frames, alternating which goes first. The summary reports mean submission and wait times, the middle of each set of three medians and 95th percentiles, and peak working set. The trial files include [per-pass GPU timings](render-profiling.md#native-cli-or-mcp) when available. For a short setup check, append `-- --quick`. This runs two frames per mode and reduces the grove to 320 × 180 at review quality.

## Follow a curve

```csharp
var path = Curve.Through([new(0, 2, 0), new(1.5f, 1.4f, -2.5f), new(-1, .9f, -5), new(0, .3f, -8)]).WithUp(Vector3.UnitY);
var gutter = Solid.Sweep(Outline.Band(inner: .2f, outer: .25f, from: 180, degrees: 180), path);
world.Add(RigidMotion.Static, gutter.Collider(), default);

CurvePoint place = path.At(distance);   // Position, Tangent, Up and Side
float done = path.Nearest(ball) / path.Length;
```

Curves measure in world units, so equal distances are equally far apart however the points lie. `Through` passes every point, and `closed: true` leads back to the first. `Line`, `Circle`, `Helix` and `Bezier` make the other forms, and `Then` joins two curves that meet without a corner.

`WithUp` keeps a direction such as +Y above the curve, which suits roads and tracks. Without it the frame never turns about the curve, which suits pipes and loops. A sweep puts X of the outline on the curve's `Side`, which is on the right as you look along it, and Y on its `Up`. Keep every bend wider than the outline, because a tighter one folds the surface into itself.

## Draw it at a distance

`Details` holds the mesh and up to three coarser ones with a half, a quarter and an eighth of the steps. They are built from the exact shape, so they keep its silhouette better than a [reduced mesh](mesh-details.md) does. A shape without round parts has one level.

```csharp
var group = barrel.Details.CreateGroup(instances, 12, 30, 80);
group.AppendVisible(scene, eye);
```

`Tangents` has one signed tangent per vertex, in the form of `MeshTangents`. Spheres, capsules, cylinders, cones, tori and turned shapes wrap a texture around once, with its top edge at the top. All other shapes measure texture coordinates in world units, so one brick texture fits walls of every size.

## How well the collider fits

`Collider()` returns spheres and convex hulls. A hollow or bent shape is split into many, so a ball can roll inside a pipe or a bowl. `ColliderError` is the farthest that these parts lie from the finest mesh, in world units.

| Shape | Parts | Error |
| --- | --- | --- |
| Box, stairs | One box, or one per step | Rounding only |
| Sphere | One exact sphere | The flat faces of the mesh |
| Icosphere | One hull for 0 or 1 subdivision, then a sphere | Rounding for the hull, then the flat faces |
| Rounded box | One hull with cut corners | Up to 16% of the corner radius |
| Capsule | Two spheres and a hull | The flat faces of both |
| Cylinder, cone, turned shapes | A hull for each part that bulges outward, up to 32 sides | None up to 32 sides, then the flat faces |
| Torus, bowl, ring | Wedges around the axis | The same |
| Sculpted | Up to `parts` hulls that follow the hollows | Depends on the shape, so read `ColliderError` |
| Extrusion, sweep, tube, arch, text | Convex pieces of the outline for each step of the path | Curved edges beyond 16 steps per full turn, and twisting steps |

Long curved tracks and text have hundreds of parts, which suits static bodies. For something that moves, choose fewer sides or a simpler shape. For exact rays against the drawn triangles use `Surface`, a [`MeshCollider`](mesh-details.md#query-the-shape-without-rendering).

An outline that crosses itself, a hole outside its outline or a size of zero throws an `ArgumentException` that says what is wrong.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~SolidTests|FullyQualifiedName~CurveTests|FullyQualifiedName~IcosphereTests|FullyQualifiedName~LowPolyTests"
dotnet run tests/solids-smoke.cs
dotnet run tests/low-poly-smoke.cs
```

The unit tests check for open edges, faces that agree with their normals, unmirrored textures, a collider within the stated error and the mass of the mesh. They also roll a ball down a gutter. The solids smoke test builds 24 shapes and rolls the ball in Chromium, and compares every byte with .NET. The low-poly test checks the light on a stretched face and compares 512 individual draws with two instanced draws, pixel for pixel. See the [visual test dependencies](testing.md#visual-checks-without-hardware-acceleration).
