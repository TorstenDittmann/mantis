# Distance detail and indoor visibility

Use [`LodGroup`](../src/Mantis.Rendering/LodGroup.cs) for a fixed prop or a small cluster of nearby instances. It selects the camera mesh, checks editable walls for occlusion and submits light-visible shadows independently. It runs on the CPU before either host's renderer receives the scene.

## Build once

Keep one [voxel mesh cache](voxels.md#render-and-edit) for the editable world. Give each static group a detailed mesh, an optional simpler mesh in the same local coordinates and a switch distance in world units. Supply the meshes through your [asset manifest](assets.md) or build them in C#.

```csharp
// Mantis.Core, Mantis.Rendering and System.Numerics
using var walls = new VoxelGeometry(world, id => id == 1 ? Vector4.One : new(.4f, .5f, .65f, 1));
Instance[] posts = [new(Matrix4x4.CreateTranslation(4, 1, 8), Vector4.One)];
var lamps = new LodGroup(new Batch(lampMesh, posts), simpleLampMesh, switchDistance: 24);
var sign = new LodGroup(new Batch(signMesh, signInstances));
```

Both detail levels use the same surface and instance array. Keep the arrays immutable and build a new group after changing placement or geometry. The group rejects changed vertex revisions. Draw animated meshes, editable chunks, sky and HUD through their usual paths.

## Submit each frame

```csharp
scene.Batches.Clear();
scene.ViewProjection = camera.ViewProjection(aspect);
scene.Lighting = lighting;
walls.AppendVisible(scene);
VisibilityDecision lampDraw = lamps.AppendVisible(scene, camera.Eye, walls);
VisibilityDecision signDraw = sign.AppendVisible(scene, camera.Eye, walls);
```

- `Passes` reports the combined camera and light passes. `Distant` means the simpler mesh was submitted for the camera. `Occluded` indicates camera rejection by an opaque voxel wall. Pass no walls for frustum and distance selection alone.
- The distance is measured to the nearest point on the combined world bounds. At or beyond the switch distance the camera uses the simpler mesh. One nearby instance keeps the whole group detailed. Group instances by neighborhood to avoid oversized bounds.
- Shadows always use the full mesh when the light frustum intersects the group. A nearby object can use one shared batch for both passes. A distant object can have separate camera and shadow batches. Explicit pass masks and noncasting surfaces still apply.

## Transparent camera draws

Select `RenderPass.Transparent` explicitly for a transparent camera batch. The default `RenderPass.Both` still means `Color | Shadow`. Use `RenderPass.Transparent | RenderPass.Shadow` to request an independent shadow draw for a casting surface. Both culling helpers reject `Transparent` combined with `Color` or `Overlay` at construction.

```csharp
var panes = new Batch(glassMesh, windowInstances) { Passes = RenderPass.Transparent };
var windows = new LodGroup(panes, simpleGlassMesh, switchDistance: 24);
```

`LodGroup` keeps the chosen camera pass when it switches meshes. A wall can hide the transparent draw while the original mesh still casts a shadow. Smoke and water remain noncasting surfaces. [StaticGeometry](../src/Mantis.Rendering/StaticGeometry.cs) splits transparent batches into contiguous ranges to preserve the submitted instance order. Supply overlapping transparent instances back to front. Neither helper sorts them by camera depth.

Run `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~TransparentCullingTests` to check [pass selection, ordering and wall edits](../tests/Mantis.Tests/TransparentCullingTests.cs).

## When a wall can hide an object

Only pass walls that are drawn in this scene, using the same camera, atlas and palette. Update the world before drawing. Don't change the grid or palette between wall submission and group selection. The [visibility test](../src/Mantis.Rendering/VoxelVisibility.cs) queries current voxel data on every call. Opening a doorway, unloading a wall or [restoring an edit](voxels.md#keep-edits-across-eviction) affects the next decision without a separate cache update.

For a perspective camera, the test projects the entire bounding box onto candidate voxel face planes between the eye and the object. It rejects the camera draw only if one outward-rounded rectangle is covered by exposed opaque faces beyond the near plane. A hole between the center and corner rays keeps the object visible. For custom geometry, `walls.Occludes(scene, camera.Eye, min, max)` accepts world-space bounds directly.

Each group checks up to 32 planes per axis and 256 face positions in total. Each position needs at most two cell reads. Uncertain coverage keeps the draw. Examples include orthographic views, near-plane clipping, missing cells, transparent materials, a transparent atlas origin or an exhausted search budget. Angled or staggered walls may hide an object without covering a complete rectangle. The cost in that case is extra drawing.

## Reproduce the district comparison

Run `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~VisibilityTests`. The [fixture](../tests/Mantis.Tests/VisibilityTests.cs) places two props in a street and one inside the room. It removes one wall cell and repeats the same three camera views. Counts exclude the editable room itself.

| Camera | Color before → after | Distant color before → after | Wall rejections before → after | Full shadow casters before → after |
| --- | --- | --- | --- | --- |
| Inside | 0 → 1 | 0 → 0 | 2 → 1 | 3 → 3 |
| At the doorway | 0 → 2 | 0 → 0 | 2 → 0 | 3 → 3 |
| Across the street | 2 → 3 | 2 → 3 | 1 → 0 | 3 → 3 |

The test compares shadow meshes and instance arrays against the full-detail frustum reference, then evicts the room, returns and restores the closed wall. These are CPU draw-list checks. Measure frame time on target hardware separately.
