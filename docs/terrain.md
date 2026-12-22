# Heightmap terrain

[Engine overview](../README.md) · [Ridgeway sample](../samples/Ridgeway) · [Tests](../tests/Mantis.Tests/TerrainTests.cs) · [Voxels](voxels.md) · [Navigation](navigation.md)

`Terrain` turns a height function into ground that streams around the player, can be dug up and keeps its changes. Characters, rays, navigation and the nearest detail level all use the same triangles. `Terrain` lives in `Mantis.Core` and needs no GPU. `TerrainGeometry` in `Mantis.Rendering` draws it.

![A courier detours around a ridge, then uses the cut that the player dug, also after the ridge was evicted](ridgeway.jpg)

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

`Stream` depends only on its arguments, so a replay loads the same tiles on the same ticks. Characters, rays and paths find no ground where no tile is resident. Keep the radius larger than anything that moves. `Height` works everywhere and `FindSurface` only on resident tiles.

## Dig, build and save

```csharp
terrain.Deform(new(12, 4), radius: 5, amount: -3);                       // a crater
terrain.Grade(new(-14, 3, 0), new(14, 3, 0), inner: 4, outer: 8);        // a road or a cut
terrain.Grade(site, site, inner: 6, outer: 9);                           // a building site
byte[] save = terrain.CaptureEdits();
terrain.RestoreEdits(save);
```

Edits belong to samples and not to tiles, so they survive eviction and may cross tiles. `editCapacity` bounds them. A save holds 16 bytes per changed sample. A save from another seed is rejected, because it records the original heights, and changes nothing.

## Cut roads and riverbeds

```csharp
var river = TerrainPath.Follow(hills.Height, [new(66, -130), new(58, -70), new(54, 20), new(52, 130)],
    width: 7, shoulder: 6, depth: 1.2f, downhill: true);
var road = TerrainPath.Follow(hills.Height, [new(-34, 0), new(14, 52), new(104, 6)], width: 2.6f, shoulder: 2);
var terrain = new Terrain((x, z) => road.Shape(x, z, river.Shape(x, z, hills.Height(x, z))));
```

A `TerrainPath` is a line with a bed, and shoulders that blend into the ground. `Follow` draws a smooth curve through the points and averages the ground's height along it. With `downhill` it never rises. `depth` hollows the bed out. The constructor takes exact points instead. `Find` returns the closest point of the line with its direction and slope. A [river](water.md#add-a-river) fills the bed.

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

Every tile gets its own small weight texture with two texels per quad (`WeightDetail`). The weights come from the full grid, so they stay the same at every detail level, and neighboring tiles hold the same values on their shared edge. A tile's weights are computed again after an edit. Call `Clear` when a mask changes without one. Three textures remain for the ground itself, and two more can be [globals](surface-shaders.md#share-global-values). [Ridgeway's function](../samples/Ridgeway/Art/ground.glsl) blends by detail height, projects rock from the sides and mixes two texture sizes to hide repetition from afar.

## Scatter plants

```csharp
var pines = new TerrainScatter(seed: 3, spacing: 3.2f, (position, slope) =>
    slope > .6f || road.Coverage(position.X, position.Z) > 0 ? 0 : groves.Height(position.X, position.Z))
    { MinScale = .7f, MaxScale = 1.5f };
var trees = new List<ScatterPoint>();
pines.Collect(terrain, from, to, trees);      // For collision, navigation or gameplay.
```

A `TerrainScatter` offers one place per cell of a world grid. The density function decides with a chance from 0 to 1 whether something stands there. Return 0 on roads, water and building sites. The result depends only on the seed, the density and the ground. A tile finds the same plants whenever it loads, and drawing and gameplay agree.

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

Tiles within a layer's `Reach` are placed once and stay on the GPU, in a [resident scene](visibility.md). A compute pass picks the visible plants and a level for each, by its error in pixels. Edits place the plants of the changed tiles again. `Append` places every missing tile at once. Pass `maxTiles` to spread very dense plants over frames, but then plants are missing for some frames after the camera jumps. Four things keep a forest cheap:

- **Levels.** The second number of a level is its error in world units, as in [mesh details](mesh-details.md). The last one can be an [impostor](impostors.md).
- **Thinning.** Up to `Dense` × `Reach` all plants are drawn. From there to `Reach` they disappear one by one.
- **Shadows.** Only `Shadow` casts, on tiles within `ShadowReach`. Without a vertex function on that mesh, the sun's maps are only drawn again when the camera moves far enough or tiles change. `SwayingShadow` takes over the nearest `SwayCascades` sun cascades with a mesh that bends in the wind.
- **Reach per layer.** Grass can end long before trees.

With a surface shader, `i.instance.rgb` is the plant's `Tint` and `i.instance.w` the distance at which it disappears. [Ridgeway's vertex function](../samples/Ridgeway/Art/sway.glsl) uses it to shrink plants before they go. Set `Sway` to the largest distance that the function moves a vertex away from the resting plant.

### What it saves

`tests/foliage-smoke.cs` walks through a forest with 37,777 plants on a 200 m wide terrain. The numbers are means over four stops, for a 480 × 270 image and three shadow cascades, including the ground:

| | Draws | Color triangles | Shadow triangles | Transforms | GPU lists |
| --- | --- | --- | --- | --- | --- |
| All plants in plain batches | 104 | 196,719 | 187,433 | 3.0 MB | none |
| `TerrainFoliage`, one level, same picture | 97 | 150,109 | 128,441 | 3.1 MB | 3.0 MB |
| With levels, thinning and simple shadows | 110 | 24,189 | 73,354 | 3.0 MB | 2.9 MB |
| The same, selected on the CPU | 363 | 31,777 | 73,354 | 3.0 MB | none |

The first two rows give identical pixels, as do the last two. While the camera holds still, nothing is uploaded and no shadow is drawn. The CPU keeps the transforms twice. Each level stores its own copy of them, so prefer two levels for dense grass.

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

## Cost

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

Noise is most of the cost of a tile. Weights for four materials add 0.24 ms per tile when it is first drawn or changes, and 17 KB. WebAssembly has not been measured.

## Limits

- A heightmap has one height per position. Use [voxels](voxels.md) or meshes for caves and overhangs.
- `PhysicsBody` debris and `Physics3D.MoveWithPlatforms` do not collide with terrain. Use [rigid bodies](physics.md#stand-on-terrain).
- Rigid bodies need contacts accurate to millimetres, so keep them within about 10,000 units of the origin.
- Detail levels switch at once. Keep `LodPixelError` near one pixel to hide it.
- Heights are limited to ±8,192 units and positions to ±131,072 units.
- Coarse levels also cast the shadows.
- Plants without a vertex function that shrinks them pop at their distance, and detail levels of plants switch at once.
- Weight textures have no mip levels. From very far away, a path narrower than a pixel can flicker.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~Terrain|FullyQualifiedName~NavMeshTests"
dotnet run tests/terrain-smoke.cs
dotnet run tests/ground-smoke.cs
dotnet run tests/foliage-smoke.cs
dotnet run tests/examples-smoke.cs
```

The tests compare shared samples and mesh edges between tiles at every pair of levels, walk characters over seams, slopes and slabs, and compare local navigation updates with fresh builds. The smoke test renders the ground from above on the desktop and in the browser and looks for background pixels. One frame has mismatched edges on purpose, to prove that it would see a crack. The ground test compares drawn materials with the shares that gameplay reads, close to a tile corner, from far away, after carving and after eviction.
