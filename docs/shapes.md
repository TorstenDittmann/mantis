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
| `Turned` | A side view turned around the Y axis, from radius and height pairs. `ring: true` joins the last corner to the first, for bowls and wheels. |
| `Extrude` | An `Outline` with a depth. The front faces +Z. |
| `Sweep`, `Tube` | An `Outline` or a round tube along a `Curve`, with an optional width and twist. A tube with a wall is a hollow pipe. |
| `Stairs`, `Arch` | Stairs climb toward -Z from the origin. An arch stands on Y = 0. |
| `Sculpted` | A shape that is [blended, carved and roughened](caves.md#model-an-object) from others, for rocks, stumps and creatures. |
| `Text` | Solid letters in any [font](fonts.md), with holes and kerning. |

An `Outline` is flat, with X to the right and Y up. Start with `Polygon`, `Circle` or `Rectangle`. Use `Sector` for a filled slice of a disc and `Band` for a bent strip such as a gutter or half pipe. Both start at `from` degrees measured from +X toward +Y and sweep through more than 0 and less than 360 degrees. Give a sector at least one step for each quarter turn it spans, rounding up.

Cut into an outline with `WithHole` and shift it with `Moved`. Corners that turn by less than 30 degrees are shaded as one round surface. `Polygon` and `Turned` take another limit as `crease`, and 0 keeps every side flat.

```csharp
var plate = Solid.Extrude(Outline.Rectangle(3, 2, corner: .3f).WithHole(Outline.Circle(.4f)), depth: .2f);
var wedge = Solid.Extrude(Outline.Sector(radius: 1, from: -45, degrees: 90), depth: .2f);
var vase = Solid.Turned([new(.2f, 0), new(.42f, .3f), new(.16f, .8f), new(.25f, 1.05f)], sides: 48, crease: 60);
```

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
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~SolidTests|FullyQualifiedName~CurveTests"
dotnet run tests/solids-smoke.cs
```

The unit tests check 35 shapes at every level: no open edges, faces that agree with their normals, unmirrored textures, a collider within the stated error and the mass of the mesh. They also roll a ball down a gutter. The smoke test builds 21 shapes and rolls the ball in Chromium, and compares every byte with .NET. It needs the [browser dependencies](testing.md#visual-checks-without-hardware-acceleration).
