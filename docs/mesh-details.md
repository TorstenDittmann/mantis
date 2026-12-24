# Prepare mesh detail and collision

[Asset preparation](preparation.md) · [Game assets](assets.md) · [Geometry audit](geometry-audit.md) · [Agent workflow](agents.md)

Use this workflow for a static prop drawn at several distances. One CPU pass produces signed tangents, progressively smaller triangle meshes and an optional ray collider. All hosts load the same prepared bytes. A GPU or a window is unnecessary for preparation, collision or the geometry audit.

## Choose the source and budgets

Put the model in `Art/` beside `Art/prepare.json`. A path string copies the original file. An object requests conversion, even when it contains only `source`.

```json
{
  "meshes": {
    "urn": { "source": "urn.obj", "lod": [0.5, 0.2], "collision": true }
  }
}
```

- `source` accepts the [flat OBJ, GLB and VOX formats](assets.md). Preserve smooth vertex normals in the export. Hard edges, open edges, color and UV splits, and mirrored charts restrict which edges can collapse. Use [scenes](gltf.md) for a textured glTF hierarchy and [scans](scans.md) for dense textured surfaces. This conversion handles static geometry with one UV set and vertex colors.
- `lod` defaults to `[]`. Supply at most four strictly decreasing fractions of the **original** triangle count, each between zero and one exclusive. The [reducer](../src/Mantis.Rendering/MeshReducer.cs) scores edge collapses by squared distance to incident planes and keeps an existing endpoint. It rejects flips and poor triangles. A two-face collapse can leave an odd target one face over budget. Protected geometry can leave many more. A pass that saves no triangles contributes no level.
- `collision` defaults to `false`. Enable it for precise two-sided ray queries against the original triangles. It adds storage and load-time validation. The source can have up to 250,000 triangles and each level can have up to 750,000 vertices. All distinct prepared mesh files together have a 128 MiB limit.
- `stream` defaults to `false`. With it the finer levels [stay in the file until the camera needs them](detail-streaming.md). The game then reads the mesh with `assets.Streamed(id)` instead of `Details`. It needs at least one entry in `lod`.
- A [target override](preparation.md#select-assets-for-an-export) replaces the entire entry. Repeat `collision` for every target needing the same gameplay queries. Using fewer reductions reduces download size. To lower the full-resolution cost, supply a smaller source and check replay behavior again.

```sh
mantis prepare --project MyGame
mantis prepare --project MyGame --check
mantis check --project MyGame
mantis audit --project MyGame --no-build --tick 60 --view 3d --width 640 --height 360
```

`meshesBaked` lists the first ID for each new conversion. Identical inputs and settings share a file and a loaded object. In `check`, read the mesh's `Levels` array for actual `Vertices`, `Triangles` and `Tangents` counts. `CollisionTriangles` appears when collision is enabled. After a reimport, inspect the actual levels before relying on an index. Compare audit coverage at a fixed tick and camera.

## Select detail at draw time

Create the group once. Store it alongside other static draws. The first switch happens when the camera is 6 world units from the nearest point on the group's combined bounding box, the second at 14. Group nearby instances together so one near prop does not keep distant ones at full detail.

```csharp
var assets = Assets.Load(typeof(ProjectGame).Assembly);
var urn = assets.Details("urn");
Instance[] placements = [new(Matrix4x4.Identity, Vector4.One)];
var group = urn.CreateGroup(placements, 6, 14);

// During Draw, after setting scene.ViewProjection and any lighting
VisibilityDecision decision = group.AppendVisible(scene, eye);
```

Use `System.Numerics`, `Mantis.Game` and `Mantis.Rendering`. Supply increasing, positive finite distances, one per available reduction. Extra distances up to the four-switch limit are ignored. Distances apply to the produced chain in order. `decision.Level` is the camera level, zero for full resolution or a culled camera draw. Check `decision.Passes` for visibility. A visible shadow always uses level zero. All levels stay in memory. This can trade more storage and shadow submissions for fewer camera triangles. Measure both costs.

Existing `assets.Mesh("urn")` calls and prefabs use level zero. `Details` is available for converted entries only. Treat prepared arrays and placements as immutable. A marked vertex edit invalidates the group bounds. Rebuild the prepared data to change collision.

## Query the shape without rendering

```csharp
if (urn.Collider is { } shape &&
    shape.Raycast(new Vector3(0, 0, 4), -Vector3.UnitZ, 10, out MeshHit hit))
{
    int sourceTriangle = hit.Triangle;
    Vector3 contact = hit.Position;
}
```

Use mesh-local coordinates and distances. For a transformed instance, inverse-transform the ray origin and end point. Use their difference for direction and its length for the limit. Transform the hit back into world coordinates. `hit.Normal` follows source winding. The direction can have any nonzero length. The nearest hit wins, with ties resolved by the lowest original triangle index. The [collider](../src/Mantis.Rendering/MeshCollider.cs) stores a bounding volume hierarchy and a snapshot of the original triangles. It is a query shape. Dynamic body contacts still use the physics system.

## Inspect a mirror seam

`level.Tangents.Span[i]` has the tangent in XYZ and the sign in W. The bitangent is `W * cross(normal, tangent)`. The [generator](../src/Mantis.Rendering/MeshTangents.cs) splits shared corners with opposite handedness, repairs missing normals and supplies a perpendicular axis for collapsed UVs. A fallback axis cannot restore absent UVs. Use `MeshTangents.Apply(normal, tangent, signedSample)` to inspect a decoded normal in local space. The mapped shaders still compute their tangent frame from derivatives. The stored stream is available to CPU tools and game code.

## Reproduce the comparison

```sh
dotnet build -c Release
dotnet run tests/mesh-details-smoke.cs
dotnet run tests/mesh-details-smoke.cs -- --native --web --out artifacts/mesh-review
```

The first test needs only .NET. The optional capture step uses the [visual test dependencies](testing.md). The [fixture](../tests/mesh-details-game.cs) samples opposite sides of a mirrored UV seam, tests a hit and two misses at every step, and submits each level from two fixed cameras. The [comparison](../tests/mesh-details-smoke.cs) measures pixels inside exactly one of the two silhouettes divided by full-resolution coverage. Compare ticks 20 and 40 with 0, then 80 and 100 with 60. Each difference must stay below 2%. This test measures one original curved vessel. Check the silhouette of each shipped asset on its own route.
