# Projected decals

[Surface maps](surface-maps.md) · [Undercroft sample](../samples/Undercroft) · [Cross-host test](../tests/decals-smoke.cs)

A decal paints grime, damage, footprints or a wet patch onto existing geometry. Mantis projects an image through an oriented box, clips the surface triangles inside the box on the CPU and draws the result as a blended PBR mesh over the surface. The clipped mesh follows its surface when the surface moves, fades in and out over a lifetime, leaves when a set is full and disappears with the wall underneath. The desktop and browser hosts draw decals with the same transparent pass as other blended [surface maps](surface-maps.md), so they need no extra shader, target or render stage.

Use a decal instead of a thin plate that lies on the surface. Two faces in one plane [flicker](making-games.md#keep-faces-apart), and a decal does not.

## Place a decal

Give each surface that can carry decals a batch `Id`. Create a `DecalMaterial` and a `DecalSet` once, then add decals and submit the set every frame.

```csharp
using System.Numerics;
using Mantis.Rendering;

var soot = new Atlas(64, 64, pixels);              // RGBA8, alpha is coverage.
var grime = new DecalMaterial(new PbrMaterial(new(.1f, .08f, .06f, .85f), Metallic: 0, Roughness: .95f),
    new SurfaceMaps(new TextureMap(soot, WrapS: 33071, WrapT: 33071), Alpha: AlphaMode.Blend));
var decals = new DecalSet(capacity: 32);
var wall = new Batch(wallMesh, [new(wallModel, Vector4.One)]) { Id = "wall" };

// During a tick, or when a draw first reaches this tick:
decals.Add(wall, new DecalBox(Center: hit, Normal: Vector3.UnitZ, Size: new(.8f, .8f, .4f)), grime, Tick);

// In Draw, after adding the frame's batches and sorting transparent layers:
scene.Batches.Add(wall);
scene.SortTransparent(eye);
decals.Submit(scene, (float)TickAt(blend));
```

`DecalBox.Center` lies on the surface. `Normal` points out of it toward the side the decal is seen from, and the image projects along the opposite direction. `Size.X` and `Size.Y` are the image width and height. `Size.Z` is the depth that the box reaches into and out of the surface. With no `Angle`, the top of the image faces world +Y, or world −Z on a floor or ceiling. `Angle` turns the image about the normal in radians, for example to point a footprint along a walk.

The decal mesh lives in the target's own space and draws with the target instance's current model matrix. `Submit` finds the target by batch ID each frame, so a door, crate or moving platform carries its marks. If the target is absent in a frame, for example culled, its decals are skipped and kept. `DecalSet.Add` projects once, at placement. For geometry that changes shape, project again or remove the decal.

## Choose a surface

A surface in a [resident scene](visibility.md#resident-scenes) has no batch of its own in the frame. Name it with a [`DecalSurface`](../src/Mantis.Rendering/DecalSurface.cs). One call takes any number of surfaces, so a burn can lie on ground, road and wall together:

```csharp
_scorches.Add(new DecalBox(hit, Vector3.UnitY, new(3, 3, 1)), soot, Tick,
    DecalSurface.Of(_parts, ground) with { Reproject = true },   // a breakable group
    DecalSurface.Of(_roads, road),                               // a handle of a ResidentScene
    DecalSurface.Of(_parts, wall));

// In Draw, after the resident scenes are appended:
_scorches.Submit(scene, (float)TickAt(blend));
```

| Surface | Follows | Leaves |
| --- | --- | --- |
| `Of(batch, instance)` | The batch with that ID, every frame | With `Remove(id)` |
| `Of(residentScene, handle)` | Nothing. Resident placements do not move | When the handle is replaced or removed |
| `Of(groups, group)` | Nothing | In the frame that shows a replacement of the [breakable part](visibility.md#breakable-parts) |
| `World(mesh, model)` | Nothing. It needs no object in the frame | When it ends or the game removes it |

The burn above is one decal. It counts once against the capacity and fades as one. When the wall breaks, only the part on the wall goes. The decal itself leaves with its last surface.

A mark on a resident placement shows and hides with that placement. A group with several levels of detail gets the mark on each level, and only the level in range draws it. Groups skip shadow casters, cutouts, foliage and meshes with a vertex function. Name a handle to mark a cutout anyway. A decal is skipped while its resident scene is not appended.

`Reproject` projects the same box onto the replacement instead of taking the mark away. Use it where a surface is rebuilt around a mark, such as ground that gets a crater. The mark stays on whatever the replacement still has inside the box. It also keeps seeks right without extra work: marks added after a seek land on the current part, where playing through would have carried them. Without `Reproject`, add only the marks placed since the part was last replaced when you rebuild a set.

### Large meshes

Projection finds the triangles near the box through a spatial index of about ten bytes per triangle. The first projection onto a mesh of more than 1,024 triangles scans it and builds the index in the background. Call `DecalProjector.Prepare(mesh)` to have it ready earlier, for example in the function that builds a breakable part on a worker. The picture is the same with and without the index. Browser builds have one thread, so they scan first and build the index on the second projection. A mesh edited with `MarkVerticesChanged` is always scanned.

Time to project one burn that covers about a hundred triangles, on one core of a Linux container. These are medians of fully compiled code. The first column is the version before the index:

| Triangles in the mesh | Before | First projection, a scan | Build the index | With the index |
| ---: | ---: | ---: | ---: | ---: |
| 200 | 0.04 ms | 0.06 ms | none | 0.06 ms |
| 10,082 | 0.09 ms | 0.10 ms | 0.5 ms | 0.05 ms |
| 100,352 | 0.43 ms | 0.56 ms | 6.4 ms | 0.04 ms |
| 1,002,528 | 9.6 ms | 8.4 ms | 55 ms | 0.04 ms |

Reproduce the last three columns with `DOTNET_TieredCompilation=0 dotnet run tests/decals-smoke.cs -- --measure`.

## Choose a material

`DecalMaterial` wraps the PBR factors and [surface maps](surface-maps.md) of the mark. The maps must use `AlphaMode.Blend`, read UV0 and must not transmit. The base color alpha, the factor alpha, the fades and the angle fade multiply into coverage. Every other channel replaces the surface underneath in proportion to that coverage.

| Mark | Suggested material |
| --- | --- |
| Grime and soot | Dark, rough base color with a mottled alpha. No lifetime |
| Damage | Base color of the exposed material, a tangent-space normal map for the dent, full alpha in the hole |
| Footprints | A sole-shaped alpha, `FadeIn` of a few ticks, a lifetime and a long `FadeOut` |
| Wet patches | Nearly black base with alpha around 0.7 and roughness near 0.05, so specular highlights and reflections sharpen. A long `FadeOut` dries the patch |

`Region` selects a rectangle of the maps, so many decals can share one sheet. `Offset` (default 2 mm) lifts the decal toward its projector to win the depth test. Increase it for far views with a short depth range.

## Corners and grazing faces

One box can cover several faces. Each face receives the part of the image that the box projects onto it, so a box at 45° to a pillar wraps its corner with the image unbroken. Neighbouring triangles cut their shared edge at bit-identical points with the same texture coordinates, and every vertex lifts in the same direction, so no crack opens along a hard edge.

Faces that turn away from the projector would smear the image. `Facing` gives the cosines between the surface normal and the box normal where coverage starts (default 0.1, about 84°) and where it is full (0.35, about 70°). Back faces and faces beyond the first cosine are skipped. The vertex normals decide which side of a triangle is its front, whatever its winding. A mesh without normals uses the winding. `DepthFade` softens the mark over the outer quarter of the box depth, so it does not end in a hard line where a surface leaves the box.

A box that spans two batches, such as the joint between a floor and a wall, needs both named as [surfaces](#choose-a-surface) in one call. Both halves use the same projection and meet without a seam.

## Fade, evict and remove

Durations count simulation ticks. `FadeIn` ramps coverage up after placement. `Lifetime` is the total time on the surface, including `FadeOut`. Zero keeps the decal until it is evicted or removed. `Decal.Opacity(tick)` reports the result.

A `DecalSet` keeps at most `Capacity` live decals. Adding one more evicts the oldest live decal, which fades out over its material's `FadeOut` and then leaves. Fading decals are not counted against the capacity, but the set never keeps more fading decals than its capacity. Use separate sets for kinds with separate budgets, such as footprints and bullet holes. `Live`, `EvictedCount`, `ExpiredCount` and `RemovedCount` report the set's state.

Call `Remove("wall")` when a surface is destroyed. Every decal on it disappears at once, and a rebuilt surface with the same ID starts clean. Decals on resident surfaces leave by themselves. `Remove(decal)` and `Clear()` remove single decals or the whole set.

## Draw order

`Submit` inserts its decals after decals already submitted this frame and before the scene's other transparent batches. Within a set, older decals draw first, so a new footprint covers older grime. `Scene.SortTransparent` leaves decal batches in place, because they lie on opaque surfaces and belong under any glass or smoke in front of them. `DecalProjector.IsDecal(mesh)` identifies decal geometry. Decals are submitted as batches with the target's ID, so [picking](picking.md) a mark reports the surface under it.

## Keep replays deterministic

Decals are presentation. Derive their placement from game state, such as recorded impacts or a path, and pass ticks rather than frame times. A host can draw ticks out of order when seeking. The [Undercroft sample](../samples/Undercroft/Game.cs) keeps a fixed schedule, clears its sets when the requested tick goes backwards and adds every mark due since the last drawn tick, in tick order.

## Verify

`DecalTests` cover the box orientation, crack-free clipping across a corner, angle fades, the uniform lift, material validation, attachment, draw order, fades, eviction and removal. Run `dotnet run tests/decals-smoke.cs -- --out artifacts/decals-proof` after the [visual test setup](testing.md). The [fixture](../tests/decals-fixture.cs) projects a striped image across the corner of a pillar turned 45°, a patch onto a wall, and a third mark that evicts the first. Every checked pixel must match a reference within 3/255 on the desktop and in the browser, with and without multisampling, including both columns that meet at the corner. The frames cover a fade at half coverage, a moved wall, the fading evicted decal, the removed wall and a clean rebuilt wall. The same frames repeat with the pillar under a resident handle and the wall as a breakable group with two levels, and must match the batches. Two more put one burn across pillar and wall, and carry marks over to a replaced wall.
