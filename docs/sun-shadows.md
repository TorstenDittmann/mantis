# Cascade sun shadows

[Meridian](../samples/Meridian) walks the same path through a sundial yard twice, first at noon and then at sunset. Fence pickets, pergola slats, a two-centimeter gnomon and a one-centimeter wire keep their shadows from the near fence to the far wall. The camera can move without shadow edges crawling.

## Turn on cascades

Start with a lit scene. Assign `SunShadows` after the camera and lighting, and before selecting static, voxel or distance-based geometry.

```csharp
scene.ViewProjection = camera.ViewProjection(aspect, .1f, 90);
scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 40), new(camera.Eye, 0),
    new(sun, 1), default, default);
scene.SunShadows = new SunShadows { Distance = 45, Softness = .03f, ContactLength = .35f };
```

Without `SunShadows` the hosts keep the single map in `Lighting.LightViewProjection`. Existing games render as before. With cascades the hosts fit their own maps to the camera and use `Lighting.EyeTime` as the eye. Set it to the camera position. The single matrix is then unused for drawing.

| Setting | Default | Effect |
| --- | ---: | --- |
| `Cascades` | 4 | One to four maps. Each occupies a square tile of one depth atlas. |
| `Distance` | 60 | View depth covered by the last cascade, limited by the camera's far plane. Shadows fade out at the end. |
| `SplitBlend` | 0.75 | 1 places splits logarithmically and 0 uniformly. Higher values give the nearest cascade more detail. |
| `Transition` | 0.15 | The share of each cascade's depth range that blends into the next one. |
| `Softness` | 0.04 | Penumbra radius in world units. A cascade never filters with less than 1.5 of its own texels. |
| `ContactLength` | 0.3 | Ray length toward the sun for contact shadows. Zero removes the depth prepass. |
| `Resolution` | 1024 | Tile edge in pixels, a power of two from 256 to 2048. |
| `CasterReach` | 40 | Distance toward the sun behind each slice from which casters still reach it. |
| `StableTexels` | true | Snap maps to whole texels. Turn it off only to measure shimmer. |
| `CacheMargin` | 0.1 | Extra map radius around each slice, as a fraction of the slice. A map holds still until its slice reaches the margin. Zero refits every frame. |
| `CacheStatic` | true | Keep static casters in a second atlas and redraw them only when their map or the static caster set changes. |
| `ReuseTiles` | false | With `CacheStatic`, invalidate only affected tiles and reuse the sampled depth when complete. |
| `LayeredDepth` | true | With `CacheStatic` and `ReuseTiles`, render moving casters in a separate depth layer. |

## How the cascades stay stable

`SunCascades.Fit` splits the camera frustum by view depth and encloses each slice in a sphere. The camera's center ray sets the near and far limits. The four corner rays meet each split at the same depth. This keeps the size of a shadow texel steady as the camera turns, even when a close near plane and a distant horizon leave too little precision to locate the far corners accurately.

With `StableTexels`, the fit rounds the near distance to the nearest millimeter for split placement. The first slice still starts at the actual near plane. The fit quantizes the radius in steps of 1/16 unit and moves the map origin in whole texels in light space. Each slice starts early enough to contain the previous cascade's transition band. In that band the shader samples both maps and blends them with a smoothstep.

With `CacheMargin` above zero each map is that much wider than its slice. The scene keeps the last maps and a new fit keeps a map while its slice, with the same filter margin a fresh fit leaves and `CasterReach` toward the sun, still lies inside it. A map that no longer holds its slice is refitted around it as above. A slice that grows as the view widens uses up the same margin. When the view narrows, a map stays until a fresh one would be 15% smaller, so its texels are at most 18% wider than a fresh fit's. A new sun direction, new settings or a view of another shape, as when a window or a split-screen pane is resized, refit every map. The default 0.1 makes texels 10% wider. Reuse one `Scene` across frames to keep maps between them.

The fit is deterministic. The desktop host, the browser host and the CPU culling helpers fit the same maps from the same camera, sun and history. A temporal frame uses the unjittered camera for both fitting the maps and deciding which cascade lights a point. The screen-space contact test still uses the jittered projection that drew the depth buffer. `CascadeBuffer` packs them for both shaders.

## Cache static casters

With the default `CacheStatic` settings the hosts split the casters into two groups.

- A caster is static when `Batch.StaticShadow` is true (immutable instance array, vertices never marked changed, no vertex sway and no [vertex function](surface-shaders.md)) and the same vertex, index and instance arrays were also submitted in the previous frame. A pose submitted as a new array every frame therefore stays moving.
- Static casters are drawn into a second depth atlas. A changed map redraws its tile. Any change to the static set, such as a culled cluster entering or leaving, redraws every tile.
- A caster normally joins the static set in the second frame that it stands still. One with `StaticTransforms`, as every page of a [resident scene](visibility.md#resident-scenes) has, joins at once when it replaces a caster that left in the same frame and touches no other tiles. So a pane that breaks costs one redraw. Casters that change in every frame wait in the moving pass until they settle.
- Frames that use the cache copy that atlas into the sampled atlas and draw the moving casters on top.

Shadows read geometry, instances and cutout inputs, so changing a colour-only program on the same arrays keeps the cache. A cutout using a live render texture stays in the moving pass.

When all tiles change twice in a row, as with a turning sun, the renderer draws all casters directly into the sampled atlas and skips the copy. It keeps the static atlas allocated but invalid. As soon as any tile holds with the same caster set, the renderer refills the whole atlas. Subsequent frames can reuse unchanged tiles.

Check `staticCascadeBypassed` and `staticCascadeCopyBytes` in the frame profile. The byte count is the size of the requested depth copy. A bypass has zero copied bytes, zero static redraw bits and zero cached triangles. The shadow draw counts still include all submitted casters.

Submit static casters consistently. Culling shadow casters against the camera changes the static set as the camera moves and redraws every tile. `StaticGeometry` and `VoxelGeometry` select shadow casters with the same held maps, so their selection only changes when a map moves.

Each cascade uses 12 fixed Poisson taps with the radius given by `Softness`. Because the pattern is fixed to the shadow map, it moves with the ground rather than the screen. The normal offset is 1.4 texels and the constant depth bias 0.6 texels, so thin casters still reach the depth test. A wide filter on a tilted face would otherwise compare its outer taps with the face itself. The shader derives the receiver's depth slope in the map from screen derivatives of its world position. Each tap is compared with that plane at its own offset. The correction is limited to four filter radii at grazing angles.

For physically based materials the shader tests the final normal after applying material and weather detail. A surface facing away from the sun receives no direct sun, so it can skip the cascade filter. Local lights, indirect light and emission still apply. The shadows debug view evaluates visibility on both sides. Re-run `mantis prepare` for custom surfaces to incorporate the updated shader.

## Reuse unchanged tiles

Change `Scene.CameraShot` when cutting to another camera. After a held view, tile reuse can put
eligible `Batch.StaticTransforms` casters directly into the destination's static depth on the cut.
This avoids a second redraw to promote them when the new view holds. During continuous travel,
new arrivals still use the moving layer so that their departure cannot invalidate a full tile.
The renderer checks the same geometry, light, eye and cutout inputs in either case.

Set `scene.SunShadows = new SunShadows { ReuseTiles = true }` to narrow invalidation to changed projections and tiles touched by added or removed casters. A replacement checks both old and new bounds and cascade masks. While the eye moves, new casters draw immediately over a populated cache and join the static set once the eye stops. A removed caster invalidates its old tiles immediately.

With tile reuse, the default `LayeredDepth` keeps cached depth in layer zero of a 2D texture array. The moving pass clears and draws only layer one. Lit surfaces and fog use the nearer of the two depths at each shadow tap before filtering. This costs a second depth sample per tap while both layers contribute. The array uses the same texture slot as the single map.

When the last moving caster leaves, lighting immediately samples layer zero alone. If no cached tile changed, `GpuHost.ReusedSunDepth` is true and the renderer skips the entire sun draw. Local maps still draw independently. Full redraws on a cache miss or bypass use layer zero alone.

Set `LayeredDepth = false` to compare with the copy path at the same quality. That path restores the sampled atlas before drawing a moving overlay and once when the overlay disappears. Four 2048² tiles cost 64 MiB per restore. Compare total frame time on your target GPU, including the cost of sampling the layers.

Distance-limited [resident pages](visibility.md#resident-shadow-casters) can enter this cache. A changed eye invalidates their range selection. A custom vertex program stays dynamic by default. Only set `Batch.ShadowMotion` to `ShadowVertexMotion.Fixed` if the silhouette depends solely on immutable geometry, instances and material, or to `Eye` if it also depends on the camera position. Material replacement invalidates this depth. Keep time, wind, light and other frame-dependent displacements dynamic. Supply conservative `Batch.Bounds` for displacement outside the mesh bounds. These hints never freeze dynamic arrays, skinning or built-in sway.

## Cheaper casters in far cascades

Set `SunShadows.LodTexelError` to select [resident levels by projected error](visibility.md#screen-space-error) independently for each cascade. For example, a budget of 2 allows two shadow texels of geometric deviation. The renderer uses the fitted light projection and tile resolution. Changing this budget invalidates cached depth. A projected range alone has no eye dependence, so moving the camera inside a stable cascade can reuse the selection and depth. Distance ranges and eye-dependent vertex programs still depend on the eye.

The default of zero, single-map shadows and local lights keep the finest projected level. The main camera's pixel budget cannot hide a caster. Use separate `RenderPass.Shadow` registrations to supply different error estimates or dedicated shadow geometry.

Far cascades spread each texel over more of the world, so detail that the near cascades need is lost there. `Batch.ShadowCascades` limits a batch to some cascades: bit i is cascade i, nearest first, and the default `Batch.AllCascades` is every cascade. Submit the detailed mesh for the near cascades and a reduced copy for the far ones:

```csharp
var proxy = MeshReducer.ShadowProxy(rock, .3f);  // once, at load
scene.Batches.Add(new Batch(rock, placements) { ShadowCascades = 0b011 });
scene.Batches.Add(new Batch(proxy, placements) { Passes = RenderPass.Shadow, ShadowCascades = 0b100 });
```

`MeshReducer.ShadowProxy` joins vertices at the same position, since split normals and UVs do not change depth, drops the material, maps and shading and reduces the triangles with the same quadric reducer as `mantis prepare`. Its vertices are a subset of the source positions. With a `maxDeviation`, in model units, it stops where the surface would leave the source by more than that on average, so pass a small share and let the deviation decide. Use it only for meshes without alpha cutouts or vertex functions, whose shadows depend on the maps or the shader. Local light shadows ignore `ShadowCascades`. The static cache treats a batch with another cascade mask as another caster. [First Light](../samples/FirstLight/README.md#how-it-is-drawn) picks a level for each cascade this way.

## Contact shadows

Depth bias can detach a shadow from the object that casts it. With `ContactLength` above zero the plan adds a `Depth` stage before `Opaque`. A contact-only prepass draws batches flagged `Both`. When ambient occlusion or other depth readers need the full opaque scene, the same target includes the ground and other opaque receivers.

The lit shader marches eight steps toward the sun in screen space. A visible caster less than one ray length in front of a step can darken the sun term. Samples on the receiver's own plane are rejected at the sampled texel centre. The contact contribution fades as the projected ray shrinks from four pixels to one. Below that, the sun map supplies the shadow alone.

## Budget local shadows

`Scene.LocalShadowBudget` caps the shadow projections of point lights and spotlights. See [how lights compete for it](local-lights.md#budget-shadows).

## Memory and profiles

The atlas holds `Cascades × Resolution` by `Resolution` 32-bit depth texels. Four 1024² tiles take 16 MiB. The copy path adds another atlas of the same size while static casters are cached. The layered path allocates both layers up front, even before a caster qualifies for caching. Four 2048² tiles use 128 MiB in either case once the cache is populated. Reducing the cascade count replaces the atlas. Removing `SunShadows` restores the square map. The depth prepass adds one full-resolution depth target, which is released when contact shadows are off.

Each cascade draws only the casters inside its own projection. Both hosts test every block of 64 instances against the cascade's matrix and skip the rest, see [instance blocks](visibility.md#instance-blocks-per-pass). The static cache culls the same way, so a held map keeps its culled set until it moves. [Resident pages](visibility.md#resident-scenes) keep this independent caster test even when the main camera uses GPU culling. With `GpuDrivenShadows` each selected light receives a separate indirect command per intersecting page. Ranged pages require `ReuseTiles` for caching. `passes.shadow.cascades` lists draw calls and triangles per cascade in atlas order on both hosts. With the static cache these count what was drawn this frame. `redrawn` tells whether the static casters were drawn again and `cachedTriangles` how many triangles the cascade reused. `GpuHost.StaticCascadeRedraws` and `CachedCascadeStats` report the same. The shadow totals also include local light faces. Indirect triangles require native count readback. `passes.depth` reports the prepass, and `shadowCascades` the active count. See [frame profiling](render-profiling.md).

## Verify

`SunShadowTests` cover splits, slice containment, texel snapping under rotation and drift, held maps under a walking and turning camera, validation, static casters, the uniform layout, budgets and cascade culling. The [cross-host test](../tests/cascades-smoke.cs) renders a yard with thin poles and a plate at noon and sunset with two, three and four cascades. It compares floor pixels with an analytic ray cast against the casters. Pixels near shadow edges are skipped. It moves a downward camera one pixel per frame and counts changed pixels with and without texel snapping. It also checks contact shadows, budgets, per-cascade counts, attachment sizes, and desktop against browser. A cached run moves, holds and refits the camera, moves one pole and adds a static caster late. Every frame must match the uncached frame exactly, and it checks which cascades redrew.

The yard test also compares six camera angles at two far clip distances, 80 and 2,000 meters. Shadows end at 40 meters in both renders. The [CPU benchmark](../benchmarks/sun-cascades.cs) turns a fixed lens for 240 frames with `CacheMargin = 0` to expose every fit. Check the four scale-change counts, the largest displacement from the expected slice center, and median nanoseconds per fit.

```sh
dotnet run tests/cascades-smoke.cs -- --out artifacts/cascades
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/sun-cascades.cs
```

A second scene compares resident CPU draws with uncached depth against GPU shadow lists with tile reuse. It checks full sun depth and colour on both hosts, including edits, streaming, a moving caster, budget fallback, range changes, local lights and the single-map path. It switches between copy and array layouts in fog and checks that removing a moving caster leaves no stale depth. See [resident shadow measurements](progress/2026-12-20-resident-shadows.md) and [layered depth results](progress/2026-12-20-layered-sun-depth.md).
