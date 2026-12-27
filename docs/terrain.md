# Heightmap terrain

[Engine overview](../README.md) · [Ridgeway sample](../samples/Ridgeway) · [Tests](../tests/Mantis.Tests/TerrainTests.cs) · [Voxels](voxels.md) · [Navigation](navigation.md)

`Terrain` turns a height function into ground that streams around the player, can be dug up and keeps its changes. Characters, rays, navigation and the nearest detail level all use the same triangles. `Terrain` lives in `Mantis.Core` and needs no GPU. `TerrainGeometry` in `Mantis.Rendering` draws it.

![The ridge before the player digs, the new cut, the courier on the way through it, and the same cut in winter after the ridge was evicted and loaded again](ridgeway.jpg)

## Generate and stream

```csharp
var hills = new TerrainNoise(seed: 1201, baseHeight: 2,
    new TerrainLayer(Wavelength: 90, Amplitude: 14, Octaves: 4),
    new TerrainLayer(40, 6, 3, Ridged: true));
var terrain = new Terrain(hills.Height, cellSize: 1, capacity: 64);

// In OnTick. Loads one tile per tick, nearest first, and evicts tiles outside the radius.
terrain.Stream(new(player.X, player.Z), radius: 70, maxLoads: 1);
```

A tile covers 32 × 32 quads. The height function takes world X and Z and must always return the same value, so a game can combine noise with its own shapes or read an imported heightmap. `TerrainNoise` gives the same bits on every runtime. `cellSize` must be a multiple of 1/64, which keeps tile edges exact.

Where the ground needs no detail, for example far outside a town, give the tiles larger quads:

```csharp
var terrain = new Terrain(hills.Height, cellSize: .5f, coarseness: tile => town.Contains(tile.X, tile.Z) ? 1 : 4);
```

A tile with 4 reads the height function at every fourth sample and is flat between them. It costs a sixteenth to load, draws with a coarse grid from close up, and characters, rays and navigation use the same flat quads. Allowed are powers of two up to 32. An edge between two tiles follows the coarser one, so no gap opens. Edits keep the full detail, so a crater out there is as sharp as one in the town. A coarse tile covers the same area, takes the same 5 KB and is one draw like any other.

`Stream` depends only on its arguments, so a replay loads the same tiles on the same ticks. Characters, rays and paths find no ground where no tile is resident. Keep the radius larger than anything that moves. `Height` works everywhere and `FindSurface` only on resident tiles.

## Dig, build and save

```csharp
terrain.Deform(new(12, 4), radius: 5, amount: -3);                       // a crater
terrain.Grade(new(-14, 3, 0), new(14, 3, 0), inner: 4, outer: 8);        // a road or a cut
terrain.Grade(site, site, inner: 6, outer: 9);                           // a building site
byte[] save = terrain.CaptureEdits();
terrain.RestoreEdits(save);
```

Edits belong to samples and not to tiles, so they survive eviction and may cross tiles. `editCapacity` bounds them. To write a shape of the game's own, pass all its samples to `terrain.Set` at once. Plants, navigation and drawing then hear of one edit. A crater of 305 samples took 0.1 ms that way and 2.2 ms with a call for each. A save holds 16 bytes per changed sample. A save from another seed is rejected, because it records the original heights, and changes nothing.

## Cut roads and riverbeds

```csharp
var river = TerrainPath.Follow(hills.Height, [new(66, -130), new(58, -70), new(54, 20), new(52, 130)],
    width: 7, shoulder: 6, depth: 1.2f, downhill: true);
var road = TerrainPath.Follow(hills.Height, [new(-34, 0), new(14, 52), new(104, 6)], width: 2.6f, shoulder: 2);
var terrain = new Terrain((x, z) => road.Shape(x, z, river.Shape(x, z, hills.Height(x, z))));
```

A `TerrainPath` is a line with a bed, and shoulders that blend into the ground. `Follow` draws a smooth curve through the points and averages the ground's height along it. With `downhill` it never rises. `depth` hollows the bed out. The constructor takes exact points instead. `Find` returns the closest point of the line with its direction and slope. A [river](water.md#add-a-river) fills the bed.

For a bed that changes its width, pass one width per point instead of `width`:

```csharp
var brook = TerrainPath.Follow(hills.Height, [new(0, 0), new(40, 12), new(90, 8)], [3, 5, 12], shoulder: 4, depth: 1.2f, downhill: true);
```

`Width` and `Reach` are then the widest ones, and `Find` returns the width at a place. The depth in the middle stays the same.

A path ends in a half circle. For a road that stops straight across, use `WithFlatEnds`:

```csharp
var lane = TerrainPath.Follow(hills.Height, [new(-34, 0), new(14, 52)], width: 2.6f, shoulder: 2).WithFlatEnds();
var ramp = lane.WithFlatEnds(start: 0, end: 5);   // Starts at once, where a bridge goes on. Ends over 5 units.
```

The bed then stops at the first and last point and blends into the ground over the shoulder behind them. `Shape`, `Coverage`, `Carve` and `Find` follow. For both kinds of ends, `Find` returns in `Past` how far a place lies behind the last point, or before the first one as a negative number. It is 0 beside the path.

`Shape` makes the path part of the generated ground, which costs no edits. `terrain.Carve(path)` cuts it while the game runs and uses one edit slot per changed sample. Both use world coordinates, so tile borders do not show in height, collision or color. `Coverage` returns how much a point belongs to the path. Keep the radius of bends larger than `Reach`, or the inside of the bend gets a step.

## Blend ground materials

```csharp
var materials = new TerrainMaterials(
    new TerrainMaterial("grass"),
    new TerrainMaterial("rock", Slope: TerrainBand.Above(.85f, fade: .3f)),
    new TerrainMaterial("snow", Height: TerrainBand.Above(40, fade: 8)),
    new TerrainMaterial("dirt", Mask: road.Coverage));
string step = materials.Find(terrain, feet.X, feet.Z).Name;
```

Up to four materials lie on top of each other in order, each with an optional height range, slope range and mask. The first one lies everywhere. `At` returns the four shares at a position and `Find` the largest, for footsteps, speed or tracks. Neither needs a GPU.

### Streaming weight maps

With a [`DetailStream`](detail-streaming.md) on the scene and `Wait = false`, `TerrainGeometry.AppendVisible` prepares one weight map at a time. It starts with camera and reflection tiles, then shadow casters, then a predicted view and tiles within `Ahead` of the current view. A new tile shows the first material. An edit keeps the last complete map on the updated mesh until its replacement arrives. Both passes switch together. `TerrainGeometry.Waiting` counts visible tiles still using a preview, excluding speculative work. Never use it to drive gameplay.

Set `DetailStream.TerrainPrefetch` to a scene with a likely next camera, lighting and shadow settings. Wilderness uses the nearest bookmark. Its weight maps and up to one new vertex grid per call can be prepared before the camera switches. The predicted scene needs no batches. Leave the property null if no camera switch is likely.

`TerrainSamples` defaults to 2,048 per call. By default a live mask runs on the drawing thread and can finish its row. Filtering eight texels costs about one sample in this budget. Only one tile holds scratch space between calls. Unloading a tile, editing its heights or changing its edge detail discards the affected work. Call `Clear` if a mask changes.

For native background preparation, enable `TerrainGeometry.Background` and use materials with `ParallelMasks`. This lets one worker build a map from a copy of the heights while play continues. Only enable it when every mask is safe to run concurrently with simulation. A cancelled callback retains the worker slot until it returns. With either option off or in the browser, preparation stays incremental on the drawing thread.

`TerrainUploadBytes` defaults to 2 MiB per call. It limits the new weight maps a frame introduces, including prefetched maps. One larger map can go alone. The host also uploads meshes and may need to restore previously drawn resources after eviction. These costs are outside this limit.

For a capture or seek, set `Wait = true`. Without a stream or while waiting, the draw finishes every required map. `Get` always finishes the requested tile. On a multicore desktop, `TerrainGeometry.AppendVisible` can then build several missing weight maps at once. With a custom mask, set `ParallelMasks = true` on `TerrainMaterials` only if every mask can run on worker threads in any order and always returns the same value for the same inputs. Leave it off for masks that read mutable game state. Materials without masks enable this automatically. The draw waits for all maps it needs, including shadow and reflection tiles. Vertex colors and gameplay queries still run on the calling thread. The browser builds the same maps serially.

To draw them, set `Materials` and give `Shading` a [surface shader](surface-shaders.md#bind-textures) that declares a `"2d"` texture named `weights`:

```csharp
var ground = new TerrainGeometry(terrain) { Materials = materials, Shading = assets.Surface("ground").CreateMaterial(factors) };
```

```glsl
void surface(inout Surface s, SurfaceInput i) {
    vec4 share = texture(weights, i.instance.zw + i.position.xz * i.instance.xy);
    s.baseColor = texture(turf, i.uv / 3.).rgb * share.x + texture(stone, i.uv / 4.).rgb * share.y;
}
```

Every tile gets its own small weight texture with two texels per quad (`WeightDetail`, up to 4). The weights come from the full grid, so they stay the same at every detail level, and neighboring tiles hold the same values on their shared edge, also in the smaller images that distant ground reads. A tile's weights are computed again after an edit. Call `Clear` when a mask changes without one. Three textures remain for the ground itself, and two more can be [globals](surface-shaders.md#share-global-values). [Ridgeway's function](../samples/Ridgeway/Art/ground.glsl) blends by detail height, projects rock from the sides, bends the light by the height of the detail and mixes two texture sizes to hide repetition from afar.

Where two texels are too few, for example for wheel ruts on a coarse grid, give only those tiles more:

```csharp
foreach (var tile in terrain.TilesAlong(road)) ground.SetWeightDetail(tile, 8);
```

`SetWeightDetail` takes 1 to 16. On the edge to a neighbor with fewer weights, a tile takes the neighbor's. No seam shows if one number is a multiple of the other. A tile with 2 weights per quad takes 23 KB, with 8 it takes 350 KB and with 16 1.4 MB, and the time to compute them grows alike.

## Scatter plants

```csharp
var pines = new TerrainScatter(seed: 3, spacing: 3.2f, (position, slope) =>
    slope > .6f || road.Coverage(position.X, position.Z) > 0 ? 0 : groves.Height(position.X, position.Z))
    { MinScale = .7f, MaxScale = 1.5f };
var trees = new List<ScatterPoint>();
pines.Collect(terrain, from, to, trees);      // For collision, navigation or gameplay.
```

A `TerrainScatter` offers one place per cell of a world grid. The density function decides with a chance from 0 to 1 whether something stands there. Return 0 on roads, water and building sites. The result depends only on the seed, the density and the ground. A tile finds the same plants whenever it loads, and drawing and gameplay agree.

`Adjust` changes the size, turn, `Stretch`, `Depth`, `Rotation`, `Tint` or `Value` of a place that is used. `Stretch` makes a plant taller without making it wider, and `Depth` thicker from front to back. `Value` is a free number that a vertex function reads as `i.transform[3].w`, for example how strongly a plant sways. A function can hand it on to the surface in `v.color`.

```csharp
var reeds = new TerrainScatter(4, .8f, shore) { Adjust = p => p with { Stretch = 1 + .5f * moisture.Height(p.Position.X, p.Position.Z), Value = .3f } };
```

`TerrainFoliage` draws them:

```csharp
var foliage = new TerrainFoliage(terrain,
    new FoliageLayer(grass, new FoliageLevel(0, tuft), new FoliageLevel(.02f, simpleTuft))
        { Reach = 75, Dense = .35f, Tilt = 1, Sway = .11f },
    new FoliageLayer(pines, new FoliageLevel(0, pine), new FoliageLevel(.05f, lowPine), new FoliageLevel(.14f, farPine))
        { Reach = 260, Dense = .7f, Shadow = cone, ShadowReach = 110 });

// Each frame, after setting the scene's camera and lighting.
foliage.Append(scene);
```

Tiles within a layer's `Reach` are placed once and stay on the GPU, in a [resident scene](visibility.md). A compute pass picks the visible plants and a level for each, by its error in pixels. Edits place the plants of the changed tiles again. `Append` places every missing tile at once. Pass `maxTiles` to spread very dense plants over frames, but then plants are missing for some frames after the camera jumps. [Workers](#place-plants-on-workers) can do the placing instead. Four things keep a forest cheap:

- **Levels.** The second number of a level is its error in world units, as in [mesh details](mesh-details.md). The last one can be an [impostor](impostors.md).
- **Thinning.** Up to `Dense` × `Reach` all plants are drawn. From there to `Reach` they disappear one by one. Each dissolves over the last fifth of its own distance, so a layer looks thinner a little before the end.
- **Shadows.** Only `Shadow` casts, on tiles within `ShadowReach`. Without a vertex function on that mesh, the sun's maps are only drawn again when the camera moves far enough or tiles change. `Layers` puts the plants and their shadows on [layers](local-lights.md#choose-what-a-light-reaches), so a live reflection in a room or a lamp can leave them out. `SwayingShadow` takes over the nearest `SwayCascades` sun cascades with a mesh that bends in the wind. A `Shadow` that [sheds its leaves](seasons.md#shadows) needs `ShadowMotion = ShadowVertexMotion.Fixed`.
- **Reach per layer.** Grass can end long before trees.

Plants share a draw per level with up to 4,096 others of their layer. So a dense meadow takes a draw for every 4,096 plants in reach, however large its tiles are. `PlantsPerDraw` on the layer changes that number, from 64 to 65,536. A draw keeps its plants in one buffer, and a tile that comes, goes or changes writes the whole buffer again. In a flat meadow of 230,400 plants with two levels, one edit gave:

| `PlantsPerDraw` | Draws | Written again |
| --- | --- | --- |
| 4,096 | 116 | 2.3 MB |
| 16,384 | 30 | 2.6 MB |
| 65,536 | 8 | 10.4 MB |

The picture stays the same. Keep 4,096 unless a measurement says otherwise. No Man's Village tried 32,768 for its dense grass on an RTX 5050 laptop. It took 140 fewer draws at the same frame rate, uploaded 356 instead of 222 KB per frame and had more slow frames of 13 to 21 ms. `dotnet run tests/foliage-smoke.cs -- --measure` prints these numbers.

Plants also dissolve from one level into the next. Both levels draw for a while, each in its part of a fine pattern, so together they fill every pixel once. The finer level stays up to a fifth beyond its error, so the picture never gets coarser than `Scene.LodPixelError` allows. [Temporal anti-aliasing](temporal-antialiasing.md) averages the pattern into a smooth fade. Without it the pattern stands still and can be seen up close. Set `Blend = false` on a layer to switch at once, which halves its GPU lists. Prefer levels that are close in cost when the fine one is expensive, because it draws longer.

With a surface shader, `i.instance.rgb` is the plant's `Tint` and `i.instance.w` the distance at which it disappears. [Ridgeway's vertex function](../samples/Ridgeway/Art/sway.glsl) uses it to shrink plants before they go. [Impostors](impostors.md) shrink only in layers that do not blend. Set `Sway` to the largest distance that the function moves a vertex away from the resting plant.

### Place plants from a map

`PlacedPlants` stands wherever a `TerrainScatter` does, with places that a map or an editor gives:

```csharp
var orchard = new PlacedPlants([new(12, 40) { Turn = .25f, Scale = 1.1f }, new(17, 40) { Stretch = 1.2f, Tint = new(.9f, 1, .8f) }]);
var foliage = new TerrainFoliage(terrain, new FoliageLayer(orchard, new FoliageLevel(0, appleTree)) { Reach = 200 });
```

`Scale` is the width, `Stretch` the height and `Depth` the size from front to back, both as multiples of it. A layer's `Tilt` leans all its plants with the ground. A plant with a `Rotation` stands as that says instead, and its `Turn` does not count:

```csharp
new PlacedPlant(21, 38) { Scale = 1.4f, Stretch = .8f, Depth = .5f, Rotation = Quaternion.CreateFromYawPitchRoll(.6f, .1f, 0) }
```

A plant stands on the ground and follows it when it is dug up, unless it has a `Height` of its own. Its `Rank` says how early it disappears with the distance.

### Plant ground that is not a Terrain

`TerrainFoliage` also takes a height function, for ground that is a mesh or whose tiles are too large for the plants:

```csharp
var foliage = new TerrainFoliage(map.Height, tileSize: 16, layers);
foliage.Invalidate(new(4, -3), new(12, 5));     // The height or a density changed in this rectangle.
```

Tiles around the eye come and go by themselves, up to `maxTiles` with each `Append`, and `Waiting` counts those that are missing. `tileSize` is a multiple of 1/2, and the height is read at 33 places along each side, so plants between them stand on a straight line. Choose about an eighth to a quarter of the reach.

### Place plants on workers

```csharp
var foliage = new TerrainFoliage(terrain, layers) { Background = true, MaxInstanceBytes = 32L << 20 };

scene.Details = details;     // The game's DetailStream.
foliage.Append(scene);
```

With `Background`, worker threads place new tiles for scenes that have a [`DetailStream`](detail-streaming.md). Its `Loads` says how many at once and its `Ahead` how far before a tile comes into reach. The terrain must be loaded that far too. A predicted camera in `TerrainPrefetch` can also start placements outside `Ahead`, up to the existing retention limit of half a tile beyond that margin. A tile shows no plants until its own are ready. Placing stops when the camera has moved away or the ground has gone. On edited ground, a live frame keeps the last placement while it builds a replacement. Without background streaming edits still take effect immediately.

Each live `Append` has its own `TerrainUploadBytes` allowance. Repacking charges the full changed page, including existing plants, reach data and culling blocks. Each level counts even if another level shares its arrays. One oversized page can proceed alone. The last valid page can still draw while additions wait. An eviction invalidates pages containing removed plants. New placements pause while outstanding pages drain.

After a cut the picture needs its surroundings at once. Leave `Scene.Details` empty for that one frame: with `Background`, the call then places the nearest `maxTiles` tiles on all processors before it returns, and does not wait for what the workers had begun elsewhere. Set `TerrainGeometry.Together` for it too, which makes all new tiles of the ground at the same time. The colors and masks then have to allow calls from several threads. In Night Parade a jump of 300 metres takes a third of the time.

- **Densities and tints run on several threads at once.** They may read noise, paths and other data that never changes, but no game state. An exception in one comes out of a later `Append`.
- **Replays and captures.** A frame with `DetailStream.Wait` places everything in reach before it draws, whatever `maxTiles` says.
- **Loading screens.** `Waiting` counts outstanding placements and pages still awaiting publication. Gameplay must not read it. Collect the places it needs from the `TerrainScatter`.
- **Browser builds** have no worker threads. Each live call shares `TerrainSamples` across scatter candidates, bucket counts and transforms, resuming in order on the next frame. `Loads` limits the number of placements that can finish. A single callback, finalizing the tile and packing a page can still take time. The limits bound work per call. Elapsed time depends on the callbacks and tile size.

`MaxInstanceBytes` limits the plant transforms, `InstanceBytes`, with and without workers. When the plants in reach need more, the farthest tiles of all layers stay empty. `DetailStream.GpuBytes` does not include plants.

To use the plants of a tile on a thread of your own, copy `Terrain.Samples` and give the copy to `TerrainScatter.Collect`.

### What it saves

`tests/foliage-smoke.cs` walks through a forest with 37,777 plants on a 200 m wide terrain. The numbers are means over four stops, for a 480 × 270 image and three shadow cascades, including the ground:

| | Draws | Color triangles | Shadow triangles | Transforms | GPU lists |
| --- | --- | --- | --- | --- | --- |
| All plants in plain batches | 112 | 208,047 | 222,760 | 3.0 MB | none |
| `TerrainFoliage`, one level, same picture | 111 | 150,109 | 163,768 | 3.3 MB | 9.3 MB |
| With levels, thinning and simple shadows | 98 | 21,043 | 108,681 | 3.1 MB | 6.0 MB |
| The same, selected on the CPU | 549 | 27,822 | 108,681 | 3.1 MB | none |

The first two rows give identical pixels, as do the last two. The last two switch levels at once, because the CPU does not blend them. Blending doubles the GPU lists, as in the second row. While the camera holds still, nothing is uploaded and no shadow is drawn. The CPU keeps the transforms twice. Each level stores its own copy of them, so prefer two levels for dense grass.

Plants of a layer share a draw for each level and mesh, up to `PlantsPerDraw` of them, wherever they stand. Sparse layers such as flowers and weeds therefore cost one draw per level and mesh. In a test with four such layers around 62 m and trees up to 190 m, 66,113 plants took 39 batches. Shadows stay in groups of neighboring tiles, so that a far tile does not make the sun's nearest map draw again.

## Walk and climb

```csharp
motor.Traverse(move, solids, stepHeight: .3f, terrain: terrain);
```

The ground supports the center of the feet, uphill and downhill, across tiles and at any speed. Ground steeper than `maxSlope` (1 is 45°) stops the way up and lets the character slide down. Raised ground lifts a character that stands on it. `CharacterMotor.Move`, `Physics3D.FindGround`, `RootMotionPhysics.Follow` and `Physics3D.FindStanding` take the same argument, and `Terrain.Raycast` traces rays.

Solids and voxels combine with terrain. The feet rest on whichever is higher, so walls can have foundations and digging can uncover them.

## Drop bodies on it

`world.AddTerrain(terrain)` lets [rigid bodies](physics.md#stand-on-terrain) and ragdolls collide with the ground. They wake when it is dug up under them. Unlike characters, they also stand on tiles that are not resident.

## Find paths

Pass the terrain to a [navigation mesh](navigation.md#walk-on-terrain). It follows loading, eviction and edits by itself. A goal outside the resident tiles gives a route to the closest reachable point, and agents plan again as more ground loads.

## Draw

```csharp
var ground = new TerrainGeometry(terrain, (position, normal) => normal.Y < .8f ? rock : grass)
    { Material = new PbrMaterial(Vector4.One, 0, .95f) };

// Each frame, after setting the scene's camera and lighting.
ground.AppendVisible(scene, width, height);
```

Each tile has six grids, from 32 × 32 quads to a single one. It uses the coarsest whose height error stays below `Scene.LodPixelError` pixels. Where a neighbor is coarser, the tile's edge uses only the neighbor's vertices. Tiles therefore share the same vertices along every edge, and no crack can open between them. Normals always come from the full grid. `Shading` accepts a [surface shader](surface-shaders.md), and texture coordinates are world X and Z.

Vertex colors do not count at first, because many grounds only vary them softly. If they have edges, such as a path painted on level ground, a coarser grid moves those edges. Set `ColorDetail = 1` to keep finer grids where that would show. An edge between black and white that moves by a pixel then counts like a height error of a pixel, and a fainter one counts less.

A tile does not switch to the next grid at once. Its vertices move there in sixteen steps while the camera moves away, together with their normals and colors. Both tiles at an edge take the same step there. A step moves the surface by a small part of a pixel, and the drawn error stays below `LodPixelError` all the way.

A decal or a thin mesh laid on the ground, such as a painted road, follows the full grid. Where the tile below draws a coarser one, it can sink in or float. Pin that tile to keep its full grid at any distance, about 2,000 triangles for the camera and as many for the shadows:

```csharp
var tile = new TerrainTile((int)MathF.Floor(place.X / hills.TileSize), (int)MathF.Floor(place.Z / hills.TileSize));
ground.Pin(tile);   // Pin(tile, false) lets it coarsen again.
```

An edge still follows a coarser neighbor, so pin both tiles where something crosses it.

Shadows come from separate grids with a height error of at most `ShadowError`, 2 cm by default. They lie lower by that much, so a coarse one never darkens the ground it stands for. They do not depend on the camera, so shadows hold still and the sun's maps are drawn again only when they move. On rough ground this is the full grid, about 2,000 triangles per tile. [Rain maps](weather.md#shelter-from-the-scene) draw the same grids. Raise `ShadowError` where the ground's shadows cost too much. Because the camera draws other grids than the sun, the ground is missing from the camera depth when only contact shadows ask for it. Ambient occlusion, fog and screen reflections still see it.

## Cost

Run the [terrain benchmark](../benchmarks/terrain.cs) with `dotnet run -c Release benchmarks/terrain.cs` to measure short rays, streaming while walking, and cutting diagonal roads. The first ray after a tile loads, leaves or changes measures the resident bounds. Later rays reuse them. Streaming compares the edges of each row while the whole disc is loaded. With tiles still missing, it checks the resident set.

Measured in .NET on a shared cloud Linux x64 machine with eight octaves of noise:

| Operation | Mean |
| --- | --- |
| Generate a tile | 0.5 ms |
| Deform a radius of 5 | 0.06 ms |
| Update navigation after that, or after a tile loads | 1.8 ms |
| Build navigation for 44 tiles | 38 ms |
| Move a character for one tick | 0.001 ms |
| Trace a ray of up to 300 units | 0.013 ms |
| Append 94 visible tiles with cached meshes | 0.1 ms |

Placing 55,938 plants of two layers in one frame took 75 ms. While moving with one new tile per frame, `TerrainFoliage.Append` took 0.2 ms on average and up to 4.4 ms.

`dotnet run tests/foliage-smoke.cs -- --measure` moves 400 m over a dense meadow with pines, about 44,000 plants in reach, at 60 frames per second. It times `Append` without drawing. One run on four processor cores:

| | All at once | `maxTiles: 1` | `Background` |
| --- | ---: | ---: | ---: |
| All plants there after a cold start | at once | 777 ms | 383 ms |
| Longest `Append` during the cold start | 28.6 ms | 4.4 ms | 3.2 ms |
| At 20 m/s: mean, 99%, longest | 0.17, 3.5, 7.6 ms | 0.16, 2.2, 4.8 ms | 0.13, 1.0, 2.7 ms |
| At 60 m/s: mean, 99%, longest | 0.37, 7.0, 9.9 ms | 0.34, 3.7, 4.6 ms | 0.22, 2.2, 4.1 ms |
| Longest time a tile in reach had no plants, at 20 and 60 m/s | none | 21, 21 ms | none, 17 ms |

What workers leave for the frame is copying the finished tiles into the buffers they share with their neighbors.

Noise is most of the cost of a tile. Weights for four materials add 0.3 ms per tile when it is first drawn or changes, and 23 KB. Walking at 5 m/s over 400 m of ground moved the vertices of 1 to 3 tiles per frame, which took 0.2 to 0.4 ms with `AppendVisible` and up to 72 KB of uploads. WebAssembly has not been measured.

## Limits

- Detail levels are chosen by height alone, so far ground blurs vertex colors that change from one sample to the next. Put colors that must stay sharp in `Materials` or in a picture that the surface function reads by position.
- Dug walls stay as steep as they are. Use [loose ground](loose-ground.md) for sand, snow and mud that wheels sink into and that slides.
- A heightmap has one height per position. Use [sculpted ground](caves.md) for caves and overhangs.
- `PhysicsBody` debris and `Physics3D.MoveWithPlatforms` do not collide with terrain. Use [rigid bodies](physics.md#stand-on-terrain).
- Rigid bodies need contacts accurate to millimetres, so keep them within about 10,000 units of the origin.
- Heights are limited to ±8,192 units and positions to ±131,072 units.
- Plants switch levels at once in secondary views and when the CPU selects them.
- Shadows of plants do not blend. Give a layer one `Shadow` mesh, so that they have no levels.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~Terrain|FullyQualifiedName~NavMeshTests"
dotnet run tests/terrain-smoke.cs
dotnet run tests/ground-smoke.cs
dotnet run tests/foliage-smoke.cs
dotnet run tests/pop-in-smoke.cs
dotnet run tests/examples-smoke.cs
```

The tests compare shared samples and mesh edges between tiles at every pair of levels, walk characters over seams, slopes and slabs, and compare local navigation updates with fresh builds. The smoke test renders the ground from above on the desktop and in the browser and looks for background pixels. One frame has mismatched edges on purpose, to prove that it would see a crack. The ground test compares drawn materials with the shares that gameplay reads, close to a tile corner, from far away, after carving and after eviction. The pop-in test walks through a forest and counts the parts of the picture that change at once, with and without blending.
