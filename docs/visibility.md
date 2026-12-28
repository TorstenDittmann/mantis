# Distance detail and indoor visibility

Use [`LodGroup`](../src/Mantis.Rendering/LodGroup.cs) for a fixed prop or a small cluster of nearby instances. It selects the camera mesh, checks editable voxel walls or [static building occluders](#hide-draws-behind-buildings) for occlusion and submits light-visible shadows independently. It runs on the CPU before either host's renderer receives the scene.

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

- `Passes` reports the combined camera and light passes. `Distant` means the simpler mesh was submitted for the camera. `Occluded` indicates camera rejection by an opaque voxel wall or a mesh occluder. Pass no occluders for frustum and distance selection alone.
- The distance is measured to the nearest point on the combined world bounds. At or beyond the switch distance the camera uses the simpler mesh. One nearby instance keeps the whole group detailed. Group instances by neighborhood to avoid oversized bounds.
- Shadows always use the full mesh when the light frustum intersects the group. A nearby object can use one shared batch for both passes. A distant object can have separate camera and shadow batches. Explicit pass masks and noncasting surfaces still apply.

## Resident scenes

For thousands of static, opaque placements of the same meshes, build a [`ResidentScene`](../src/Mantis.Rendering/ResidentScene.cs) once. Each registration is a spatial cell. Keep instances in the same neighbourhood together. Give adjacent levels the same world box so they switch together.

```csharp
var district = new ResidentScene();
var box = new BatchBounds(min, max);
var close = new Batch(lampMesh, posts) { Passes = RenderPass.Color };
int nearHandle = district.Add(close, until: 24, distanceBox: box);
int farHandle = district.Add(close with { Mesh = simpleLampMesh }, from: 24, distanceBox: box);

// Each frame, after setting ViewProjection and Lighting
scene.Batches.Clear();
district.AppendTo(scene);
// Append moving objects, transparent batches and independent shadow casters as usual.
```

The range includes `from` and excludes `until`. It uses the nearest point of the box to `Lighting.EyeTime.xyz` or the secondary view's own eye. Omit both distances for unlimited visibility. The default box encloses the cell. Use `Batch.Bounds` to cover custom vertex displacement. Keep the source arrays immutable. Use `Replace(handle, batch, ...)` with the new interval and box, or `Remove(handle)` to stream a cell out. Do this for each level.

Append once per frame, even when the district is offscreen. That costs little, because a scene without edits copies its packed pages in one piece, and the renderer remembers which pages it already checked. It checks them again when the scene starts to use something new, such as HDR or live reflections. Pages group cells by shared mesh, pass mask, cascade mask, vertex motion, winding, explicit bounds, data layout and object ID. Each holds up to 65,536 instances or 4,096 blocks. A changed cell repacks its affected pages on the next append. A packed page has its own copy of the instances, so a registration does not keep the array it came from. When the game drops it too, its memory is free. Detail levels and mesh parts that were registered with the same arrays share one packed copy, also when `ResidentGroups` packs them in the background. Omitted pages release their GPU storage. Picking refers to the packed batch and its original instance offset, independent of GPU compaction. Use explicit IDs for distinct objects. Grouping can change the order of coincident surfaces and automatic draw IDs. Keep order-sensitive geometry, animated meshes and frequently edited arrays on ordinary batches.

With `GpuHost.GpuDriven` enabled (the default), the main camera tests block bounds, refines ordinary rigid mesh bounds per instance, and compacts them in source order. The compacted list names each surviving instance by its place in a shared buffer, where the vertex stage reads its transform and tint. Depth, opaque colour and motion share one indexed indirect command per participating page. Changing the projection or the error budget refreshes the affected compacted lists. No visibility readback is needed. A page wholly outside the camera's view gets neither culling nor draws. It keeps its compacted list while it is in the scene, so turning back uploads nothing. Its instances are on the graphics card once: the culling, the compacted draws and any direct draw read the same shared buffer, and the page gives up a buffer of its own in the frame after it first enters the view. Where the graphics card and browser support it, the command also says where the page starts in shared buffers, so pages that share them need no buffer changes between their draws. A large buffer that is full stays as it is, and later pages go into another one, because making a buffer of hundreds of megabytes takes several milliseconds. `GpuHost.ResidentAllocatedBytes` says how much the last frame made. Expect zero during play, and look there when a single frame takes long.

wgpu can check the arguments of every indirect draw on the graphics card first, with a compute pass and a second copy before each render pass. Mantis writes those arguments in its own compute shaders, so the desktop hosts leave the check out. Set `MANTIS_CHECK_INDIRECT=1` to bring it back when you suspect a broken argument buffer. Browsers always check.

Set `GpuDriven = false` for a direct CPU comparison with the same pages. `CullInstances = false` also selects direct draws and retains distance and projected detail selection. See [resident profiling](render-profiling.md#resident-draws) for memory and counter limits.

### Secondary cameras

[Camera views](camera-views.md) use direct CPU selection by default. Set `GpuHost.GpuDrivenViews = true` with `GpuDriven` and `CullInstances` to try GPU selection. The CPU rejects whole pages outside each view. The remaining pages share the early resident dispatches. Each view uses its own projection, eye and render texture dimensions for frustum tests and detail selection. It switches levels immediately and never consults the main camera's depth pyramid. Live reflection faces still draw directly.

`ViewScratchLimit` defaults to 64 MiB across all secondary cameras on the host. Each camera and page needs 4 bytes per instance, another 16 for custom data or lightmap charts, 24 per block and 80 for indirect arguments. Pages with both attributes or without room draw directly. Removing a camera returns its ranges to the shared buffers on the next draw, even if a monitor still samples its last image. The buffers retain spare capacity for reuse until their last page leaves.

Compare `dotnet run -c Release benchmarks/resident-views.cs -- direct` and `-- gpu` on the target hardware before enabling this option. Small scenes with contiguous runs can already submit very few draws. See the [district measurements](progress/2026-12-27-gfx-10-resident-views.md).

## Breakable parts

One wall of a destructible town usually has placements in several scenes: its colour mesh, its bricks, its shadow casters and a simplified level. [`ResidentGroups`](../src/Mantis.Rendering/ResidentGroups.cs) owns them all under one handle and replaces them in the same frame. It can prepare the replacement on a worker thread while the old part keeps drawing.

```csharp
readonly ResidentScene _color = new(), _shadows = new();
readonly LodHierarchy _levels = new();
readonly ResidentGroups _parts = new();

// Runs on a worker. Read only data that no longer changes, such as this copy of the wall.
ResidentPart Build(WallState wall)
{
    var part = new ResidentPart { Tag = wall };
    part.In(_color).Add(Bricks(wall), until: 60);
    part.In(_shadows).Add(new Batch(Mesh(wall), wall.Place) { Passes = RenderPass.Shadow });
    var tree = part.In(_levels);
    tree.GroupByError([tree.Add(new Batch(Mesh(wall), wall.Place) { Passes = RenderPass.Color })], .1f, Simplify);
    return part;
}

int handle = _parts.Add(Build(wall));                      // at load
var broken = wall.Copy();
_parts.Replace(handle, () => Build(broken));               // after a blast

// Each frame, after setting Lighting and before appending the scenes
_parts.Update(scene, wait: blend == 1);
_color.AppendTo(scene);
_shadows.AppendTo(scene);
_levels.AppendTo(scene);
```

`part.In(target)` returns an empty scene or hierarchy to fill as you would fill the target, with the same ranges and proxies. Nothing reaches the target until the part shows. `Current(handle).Tag` returns whatever the game keeps with the part that shows now, so its own lists can switch in the same frame. `Remove` takes a whole part out.

| Way to replace | When it shows | Cost on the drawing thread |
| --- | --- | --- |
| `Replace(handle, () => Build(state))` | A few frames later, when the part is built, packed and uploaded | Uploads within `Budget`, then the swap |
| `Replace(handle, part)` | From the next append | The build, the repack and the upload in one frame |
| `Update(scene, wait: true)` | From this frame, for every request so far | Waits for all workers. It ignores the budget. |

Use the immediate form where the old part must not show again, such as a wall that no longer stops bullets.

A background replacement depends on how fast the workers are. Pass `wait: true` wherever a picture must depend on the tick alone, which covers captures, seeks and paused frames. Hosts draw those with a blend of 1. The draw order inside the pages depends on the groups and not on the order they changed in, so a seek past ten breaks gives the picture of playing through them. If the same mesh fills more than one page, their split can differ, which only matters for surfaces at exactly equal depth.

[`Budget`](../src/Mantis.Rendering/ResidentGroups.cs) limits each frame that does not wait. `UploadBytes` defaults to 4 MiB of geometry per frame, and one larger page goes alone. `Swaps` is the most groups that change together, and `Workers` the most prepared at once. Groups nearest to `Lighting.EyeTime` go first. Parts that share a mesh share pages, so breaking twenty walls together repacks their brick page once or a few times, not twenty times.

- A group that breaks again while its replacement runs shows that result first, then the newest state. Requests in between are dropped.
- A preparation that throws leaves the old part in place. The next `Update` throws the error.
- `Changes` lists the groups that changed at the last `Update` with a box around their old and new parts.
- Old and new pages are both in memory during a swap.
- [Decals](decals.md#choose-a-surface) attach to a group and leave, or project again, in the frame that shows its replacement.
- A scene or hierarchy can hold parts of one `ResidentGroups` only, next to ordinary registrations. Editing those during a swap finishes the swap at once. Edit before `Update`, not between two appends.
- A hierarchy group cannot span several parts. Use a separate part for a proxy of a whole terrace.
- Browser builds have one thread. They prepare one group per frame inside `Update`, so the build cost stays on that frame.

[`dotnet run tests/groups-smoke.cs`](../tests/groups-smoke.cs) breaks walls in the native and browser hosts and compares every frame, sun shadows included, with a street built that way from nothing. Add `-- --measure` for the times below. Each wall has about 31,000 vertices and 1,660 bricks.

| Break, in one tick | Worst frame, immediate | Worst frame, background | Shown after |
| --- | ---: | ---: | ---: |
| 1 wall | 16.6 ms | 4.3 ms | 5 frames |
| 1 wall, 20,000 other bricks on its page | 20.9 ms | 4.0 ms | 5 frames |
| 20 walls | 217 ms | 7.4 ms | 25 frames |

These are means of six breaks on the drawing thread: requests, `Update`, appends and command recording with uploads. A quiet frame takes 1.1 ms. The largest single background frame was 10.9 ms, when the driver freed the old buffers of 20 walls. The machine was a 4-core Linux container with llvmpipe, which shares its cores with the workers. Compare the columns, and measure the target hardware.

## Loading the next view

The renderer normally releases uploads as soon as a batch leaves the scene. For a route that revisits
the same cells, set a budget on the host. It keeps recently used static buffers and 2D material images
until the least recently used entries must make room. The default budget is zero.

```csharp
host.UploadCacheLimit = 128L << 20;
host.Preload(destination.Batches);
host.Draw(current);
```

`Preload` copies the batch list, so a game can reuse the scene builder. Call it during loading with
the same immutable arrays, images and lighting mode the destination will use. The next draw prepares
the geometry, direct bounds, applicable depth indices and material images, including mip chains.
It renders only `current`. The request adds no visibility tests to subsequent frames and cannot
add a caster, change a pick or seed temporal history. UI, skins, revised vertices and dynamic
transforms are skipped. Generate procedural placements at load time too.

Preloading is synchronous. To spread the uploads of an area over frames, [stream it](mesh-memory.md#stream-an-area). Requests count as active for the upload draw and can increase peak
staging memory. On subsequent draws `UploadCacheBytes` counts extra inactive storage, charging at
least 256 bytes per entry. Add it to active geometry and material bytes when budgeting. The
cache does not keep the source arrays and images alive: an upload is released within about 60 draws of its
source being collected, so an interface that hands over new arrays cannot fill the budget. Hold on to what a
later view will draw. The count excludes driver overhead and copies in flight. `UploadCacheHits` counts resources restored without a transfer on the latest draw. Check
`uploadedBytes`, `uploadCacheBytes` and `uploadCacheHits` in the frame profile. Lowering the budget,
including setting it to zero, takes effect on the next draw. Disposal releases everything.

For a known camera path, sample the cell sets at loading time. For free movement, start with
the budget alone. The first visit to a new cell will still pay its upload cost.

## Screen-space error

Set `scene.LodPixelError` to the allowed displacement in **render pixels**. The default is one. Zero keeps the source level of every projected range. Only registrations with projected thresholds use this budget. Existing distance switches and explicit reach limits keep their world units.

Supply the maximum deviation of each alternative from the source mesh. Use the **same bounds** for all levels, large enough to enclose them all. For a mesh with differently sized copies, supply a local box and errors in local units. Mantis accounts for each instance's translation, rotation, nonuniform scale and shear.

```csharp
var district = new ResidentScene();
var posts = new Batch(detailed, placements) { Passes = RenderPass.Both };
var box = new BatchBounds(localMin, localMax);
district.Add(posts, [ResidentRange.Detail(box, 0, .04f, perInstance: true)]);
district.Add(posts with { Mesh = medium }, [ResidentRange.Detail(box, .04f, .12f, perInstance: true)]);
district.Add(posts with { Mesh = coarse }, [ResidentRange.Detail(box, .12f, perInstance: true)]);
```

The coarsest acceptable level wins. Here a tolerance of exactly .04 local units selects `medium`. A finite last threshold omits that detail beyond the threshold. Keep essential geometry unbounded. Omit `perInstance` to select a whole cell together using world bounds and world errors. Multiple ranges on one registration must all pass, so a distance reach and an error interval can coexist.

Levels switch at once by default. Add `with { Blend = true }` to the ranges of all adjacent levels to dissolve one into the next. Each range then stays for a fifth of the distance or error beyond its end, while the next one fills the pixels that it leaves. Depth, motion vectors and color leave out the same pixels. Instances that dissolve draw with a second indirect command and a program that can discard. All others keep their early depth test. A page with blending ranges needs twice the room for its compacted instances. Blending applies to the main camera with `GpuDriven`. Secondary views, shadow casters and picking switch at once.

For a [hierarchy](#hierarchical-detail), call `districtLod.GroupByError(children, worldError, buildProxy)`. The group and its descendants share one test against the combined leaf bounds. Specify total error relative to the leaves at every level. A parent's accepted proxy replaces the entire subtree. Optional `until` is still a distance.

Mantis uses the larger horizontal or vertical focal length in pixels, adjusted for the current render target. With perspective, a world error projects to approximately `error * focalPixels / nearestDepth`. Orthographic projections use a constant pixel scale. Bounds crossing the near plane retain the finest level. The main camera uses its unjittered projection. Secondary cameras use their own targets. Picking uses the size passed to the picker, so use render dimensions and corresponding coordinates when rendering below display resolution. There is no hysteresis. Check motion through switches and test narrow fields of view.

For ordinary geometry, compute a [projection](../src/Mantis.Rendering/LodProjection.cs) once per camera, then choose a mesh before submission. The example uses a static world-space mesh with an identity transform.

```csharp
// At load time
var proxy = LodProxy.SnapToGrid(source, .2f);

// Each frame
var lod = LodProjection.Create(scene.ViewProjection, renderWidth, renderHeight, scene.LodPixelError);
var mesh = proxy is { } level && level.MaxDisplacement <= lod.AllowedError(worldBounds)
    ? level.Mesh : source;
```

`SnapToGrid` rounds local positions to a grid, removes collapsed faces and compacts the remaining attributes. It returns null if it cannot produce a smaller nonempty mesh. Its maximum vertex displacement is an estimate for choosing a level. Thin features can vanish, disconnected parts can touch and differences in lighting can exceed the geometric estimate. Keep authored silhouettes for critical shapes. Avoid independently snapping adjacent borders or meshes that deform in a shader. Resident alternatives cost memory even while hidden.

## Resident shadow casters

Enable `GpuHost.GpuDrivenShadows` with `GpuDriven` and `CullInstances` to prepare separate indirect lists for the fitted sun map, each selected sun cascade and each shadowed local face. The CPU rejects whole pages outside the light volume. The GPU tests the remaining blocks, distance ranges and eligible instances against the light projection. Camera occlusion never removes a shadow caster. The eye still selects the detail level.

`RenderPass.Both` shares the camera's placements and distance intervals. Use `RenderPass.Shadow` for independent reach or proxy meshes. Supply up to 16 simultaneous ranges to `Add` or `Replace`. This example switches meshes 40 units from a group and drops both meshes 120 units from the cell.

```cs
var casters = new ResidentScene();
var reach = new ResidentRange(cellBounds, Until: 120);
casters.Add(new Batch(detail, placements) { Passes = RenderPass.Shadow },
    [reach, new ResidentRange(groupBounds, Until: 40)]);
casters.Add(new Batch(proxy, placements) { Passes = RenderPass.Shadow },
    [reach, new ResidentRange(groupBounds, From: 40)]);
```

Pages that no sun cascade reaches stay in the scene to keep their buffers, and the shadow, depth and color passes skip them. Group nearby cells together so lights can reject entire pages. Each participating light needs its own compact buffer. `GpuHost.ShadowScratchLimit` defaults to 64 MiB. Additional lists fall back to direct CPU block draws. Set the limit to zero to test this fallback. The first buffer for compacted instances also gets room for these lists, up to the limit or the size of the camera's own lists, whichever is smaller, so the first lamp that needs shadows does not have to make a new one. For a custom vertex function, opt into per-instance tests with `ResidentScene.RefineVertexBounds` only if each transformed mesh box still encloses the result. An explicit `Batch.Bounds` always disables this refinement. [Tile reuse](sun-shadows.md#reuse-unchanged-tiles) is independent of GPU culling.

When the [upload cache](#loading-the-next-view) is enabled, spare shadow scratch can hold the compact
buffers and bindings of inactive light views for pages still submitted. Active views always get the
first allocation. Inactive lists count against `ShadowScratchLimit` and `ShadowScratchBytes`. They
do no work until needed again, and leaving the scene releases their scratch.

## Hierarchical depth

Set `Scene.HierarchicalDepth = true` on a lit scene to hide resident detail behind opaque geometry. This opts into a camera depth prepass when the scene contains eligible pages. Ordinary opaque batches can already supply depth. Put large, solid resident surfaces in their own scene and mark it once when creating it.

```csharp
var buildings = new ResidentScene { Occluder = true };
var furniture = new ResidentScene();
int wall = buildings.Add(wallBatch);
furniture.Add(chairs);

// Each frame after setting the camera and lighting
scene.Batches.Clear();
scene.HierarchicalDepth = true;
buildings.AppendTo(scene);
furniture.AppendTo(scene);
```

The first draw fills depth for ordinary geometry and resident occluders. Two compute dispatches generate eight maximum-depth levels covering 2 × 2 through 256 × 256 pixels. Every multisample contributes, including uncovered samples. The GPU rejects a projected box only when the entire padded footprint lies behind nearer depth. Near-plane crossings and large or uncertain projections stay visible. The remaining pages finish depth before lighting, ambient occlusion and colour. Shadow maps and secondary cameras keep independent visibility.

Depth comes from this frame. Replace an opened door or remove a destroyed wall before appending, even with a stationary camera. The renderer repeats the depth test on the detail pages each frame. If little is hidden, the extra passes can cost more than they save. Compare frame time with the flag off, especially for elevated cameras. With direct CPU draws the flag can still request a depth prepass, but the host skips depth reduction and rejection.

## Hierarchical detail

Use [`LodHierarchy`](../src/Mantis.Rendering/LodHierarchy.cs) for nested groups. Register leaves once. A group takes independent roots and a function that builds one immutable proxy from its children's coarsest batches. For example, group neighbouring, similarly coloured boxes into two terraces, then a district.

```csharp
var district = new LodHierarchy();
int first = district.Add(houseA);
int west = district.Group([first, district.Add(houseB)], 80, cells => LodProxy.Clustered(cells, 8));
int east = district.Group([district.Add(houseC), district.Add(houseD)], 80, cells => LodProxy.Clustered(cells, 8));
int block = district.Group([west, east], 200, cells => LodProxy.Clustered(cells, 32));

// Each frame after setting the camera and lighting
scene.Batches.Clear();
district.AppendTo(scene);

// After an edit, before the next append
district.Replace(first, rebuiltHouse);
```

Below a switch distance each child makes its own choice. At the threshold the parent replaces the entire subtree. The distance uses the nearest point of the union of the leaf bounds. Supply a shared `distanceBox` to pin a transition to another volume or to a point. An optional exclusive `until` limits the whole subtree using the leaf bounds. Keep outer switches farther away than inner ones to give each level room to appear. These are hard switches. Check them while approaching and retreating.

The GPU follows the ancestor tests during compaction. Direct rendering, other cameras, shadow maps and picking follow the same ranges. A proxy has its own geometry bounds and picking ID. Use `RenderPass.Color` at every level with separate shadow batches to keep full shadow detail. All alternatives consume resident memory. Limit nesting to 16 groups and each batch to one page. An edit regenerates the affected ancestor proxies and refreshes any pages whose geometry or ranges changed. `Remove` accepts a leaf or group handle and prunes empty groups.

[`LodProxy.Clustered`](../src/Mantis.Rendering/LodProxy.cs) bins transformed mesh centres on a world grid. It fits a copy of the same mesh to each bin's combined axis-aligned bounds and takes the first instance's tint. It preserves a singleton's transform. Use matching meshes, IDs and pass settings without extra instance data or explicit bounds. This approximation can fill openings and inflate rotated shapes. Use an authored proxy for distinctive silhouettes. For an individual mesh level, precompute a shared mesh with `MeshReducer.Simplify` and group a single leaf with `items => items[0] with { Mesh = coarse }`.

Run [the regression](../tests/hierarchy-smoke.cs) with `dotnet run tests/hierarchy-smoke.cs` to compare CPU and GPU choices, silhouettes, edits, doors and camera cuts in the native and browser hosts.

## Instance blocks per pass

Both hosts split every batch into blocks of `InstanceBlocks.Size` (64) consecutive instances and test each block against the projection of every pass they draw: the camera, the camera depth prepass, each [sun cascade](sun-shadows.md) and each [local shadow face](local-lights.md). A pass draws only the blocks inside its own volume. Neighbouring visible blocks share one draw call through the first instance offset, so the instance buffer is never rewritten or uploaded again. A batch that the game marks `Shadow` therefore costs a near cascade nothing when it lies outside that cascade.

The renderer clips the same geometry anyway, so the image is unchanged. Bounds come from the mesh's vertex bounds and each instance matrix, plus the wind sway of `Surface.Foliage`. They are computed once per instance array and refreshed when the dynamic revision, the vertex array or its revision changes. Sky and HUD batches are never culled. Keep spatially close instances next to each other in an array: a block is as large as the space its 64 instances span.

The CPU tests [groups of consecutive blocks](../src/Mantis.Rendering/BoundsGroup.cs) together. A group entirely inside the view contributes one range. A group outside it contributes none. Only groups crossing the boundary need finer tests. `StaticGeometry` uses the same grouping to skip clusters outside the camera, lights and live reflections. Both walks preserve submission order. The [CPU benchmark](../benchmarks/visibility-physics.cs) measures moving views and a view covering the whole batch.

`CulledInstances` on the desktop host and `culledInstances` in a profile sum the instances left out over all passes of the last draw. Set `CullInstances = false`, or `MANTIS_CULL_INSTANCES=0` in the environment, to compare against drawing every instance. The CPU helpers above still decide which batches reach the scene. Block culling only refines what each pass draws.

## Back faces of single-sided materials

A single-sided `SurfaceMaps` material hides its back faces. The fragment shader can do that for any draw, even one that mixes mirrored and unmirrored instances, but the hidden fragments still run, and on tile-based GPUs a program that can discard also loses hidden surface removal. So when every instance of a batch has the same winding, the hosts let the rasterizer cull those faces instead: back faces when no instance mirrors the mesh, front faces when all of them do. This covers the color, transparent, camera depth and shadow passes. `InstanceBlocks.Orientation` reports the winding and refreshes with the block bounds. The image is unchanged.

Keep mirrored copies in their own batch, because a batch that mixes both windings keeps the slower shader test. Double-sided materials and surface shader programs are never culled. Set `MANTIS_CULL_FACES=0` to compare against the shader test alone. In Glasshouse at 2560 × 1440 with 4× MSAA on an M3 Pro, culling took the median frame from 38.7 ms to 17.6 ms.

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

## Hide draws behind buildings

A town built from meshes has no voxel grid to test against. Register simple occluders for its static buildings and walls in a [`MeshOccluders`](../src/Mantis.Rendering/MeshOccluders.cs) and pass it wherever voxel walls are accepted. Use a box or a low-poly shell that lies inside each building's drawn, opaque geometry: an occluder that sticks out of its building can hide something the player should see.

```csharp
// Mantis.Rendering and System.Numerics
var occluders = new MeshOccluders();                 // 256 × 144 depth pixels by default
foreach (var house in houses)
    occluders.AddBox(house.Min, house.Max);          // or AddBox(matrix) for a rotated box
occluders.AddMesh(townHallShell, townHallPlacement); // triangles in the drawn winding

// Each frame, after setting scene.ViewProjection:
VisibilityDecision lamp = lamps.AppendVisible(scene, camera.Eye, occluders);
int hiddenClusters = props.AppendVisible(scene, camera.Eye, occluders); // StaticGeometry
var both = new Occluders(walls, occluders);          // voxel walls and buildings together
```

The first query with a new `scene.ViewProjection` rasterizes every occluder on the CPU into a small depth buffer. Later queries with the same matrix reuse it. The buffer is never carried from one camera to the next, so a fast turn, a teleport or a cut cannot hide anything with stale depth. Adding an occluder or calling `Clear` invalidates it too. After destroying a building, clear and register the remaining ones. `Stats` reports the polygons rasterized, the pixels filled, and the tests and rejections since the last rasterization.

The test can only keep a draw that might be visible:

- **Coverage.** A depth pixel takes an occluder only if the occluder covers the whole pixel, and it stores the farthest depth of that occluder inside the pixel. A box is hidden only if every pixel its projected bounds touch holds an occluder nearer than the box's nearest corner. A doorway, window or slit stays open even when it is much narrower than one depth pixel.
- **Faces.** Only faces turned toward the camera occlude, using counterclockwise outward winding like `Geometry.Cube`. A mirrored placement flips the winding, as the renderer does. A wall that the near plane cuts open leaves the same hole that the camera sees.
- **Meshes.** `AddMesh` joins pairs of coplanar triangles that share an edge into quads, matching edges by position, so a wall split along its diagonal covers its pixels. Other triangles stay separate. Two separate occluders that meet at a seam leave the pixels along the seam open, so prefer one box per straight run of wall.
- **Fail open.** Bounds that cross the near plane, an eye inside an occluder and polygons seen edge-on never reject a draw.

Occluders hide only the camera draw. `LodGroup` and `StaticGeometry` still select shadow casters with the light alone, so a hidden building keeps casting its shadow into the street. Sky batches are never occluded.

`dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~MeshOcclusionTests` runs the [district, doorway, slit, turn, teleport, near-plane and winding checks](../tests/Mantis.Tests/MeshOcclusionTests.cs). The district is 64 box buildings 6 to 14 m tall on a 12 m grid with 256 street props of 256 triangles each, one `LodGroup` per building and per prop. For every rejected group the test samples 486 points on its bounds and checks that each one in view lies behind a building along the ray from the eye. Camera draws and their triangles over six views:

| View | Camera draws without → with occluders |
| --- | --- |
| Street corner, looking up a street at an angle | 277 → 34 |
| Center intersection, along a street | 84 → 22 |
| Center intersection, diagonally | 80 → 18 |
| Far corner, across the district | 320 → 32 |
| East edge, along a street | 37 → 14 |
| Above the rooftops at 30 m | 298 → 114 |
| **All six** | **1,096 → 234 draws, 224,700 → 29,160 triangles** |

Shadow casters were the same with and without occluders in every view. These are CPU draw-list counts. Rasterizing 384 box faces and testing 320 groups took about 2.4 ms a frame in that test in a Linux cloud container, including JIT warm-up. Measure the frame time of a real level on target hardware, and in the browser, before relying on it.

## Reproduce the district comparison

Run `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~VisibilityTests`. The [fixture](../tests/Mantis.Tests/VisibilityTests.cs) places two props in a street and one inside the room. It removes one wall cell and repeats the same three camera views. Counts exclude the editable room itself.

| Camera | Color before → after | Distant color before → after | Wall rejections before → after | Full shadow casters before → after |
| --- | --- | --- | --- | --- |
| Inside | 0 → 1 | 0 → 0 | 2 → 1 | 3 → 3 |
| At the doorway | 0 → 2 | 0 → 0 | 2 → 0 | 3 → 3 |
| Across the street | 2 → 3 | 2 → 3 | 1 → 0 | 3 → 3 |

The test compares shadow meshes and instance arrays against the full-detail frustum reference, then evicts the room, returns and restores the closed wall. These are CPU draw-list checks. Measure frame time on target hardware separately.
