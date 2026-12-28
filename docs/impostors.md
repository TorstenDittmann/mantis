# Impostors: distant trees as pictures

An impostor shows a mesh as `Impostor.Bake` drew it from several directions. It is a card of twelve triangles that turns towards the eye. Use it as the farthest detail level of a tree, or of any object with many small parts, when even its simplest mesh costs too much or loses its leaves.

![The same three trees as meshes and as impostors, in front light, in back light and under snow](impostors.jpg)

*Left: meshes with 1,420 triangles per tree. Right: impostors.*

```csharp
var far = Impostor.Bake([trunk, crown], new()
{
    Sway = new(.7f, 6.4f, 1.5f),   // The top moves .7 units in a wind of ten, 6.4 units high, 1.5 radians per second.
});
var foliage = new TerrainFoliage(terrain,
    new FoliageLayer(trees, new FoliageLevel(0, trunk, crown), new FoliageLevel(far.Error, far.Mesh))
        { Reach = 260, Shadow = far.Shadow, ShadowReach = 110, Sway = 1.2f });
```

In a wood where thousands of cards are only a few pixels high, use `far.Distant` in place of `far.Mesh`, or as one more level behind it. It shows the same views with four triangles in place of twelve, and covers a little more empty space.

Bake once, when the game starts. The meshes stand on the origin with Y up and have [PBR materials](materials.md). The result depends only on the inputs.

## Bake ahead of time

A bake takes about a second per tree on a desktop. In a browser it can take many seconds, and minutes when the game is interpreted, as in a build from [`mantis live`](live.md) or with `--no-aot`. Let `mantis bake` do it instead. Give each impostor a name and list it in your [game](projects.md):

```csharp
public override IEnumerable<ImpostorBake> ImpostorBakes() => [Pine];
private static readonly ImpostorBake Pine = new("pine", [Trunk, Crown], new() { Sway = new(.7f, 6.4f, 1.5f) });

// Where the game creates its trees:
var far = assets.Impostor(Pine);
```

```sh
mantis bake --project MyGame
```

The command writes `Assets/Baked/pine.impostor`. Commit it. The next build embeds it, and exports ship it. The picture is the same as from a bake at the start. A file holds the three textures without loss and is 0.6 to 5.4 MB in [Ridgeway](../samples/Ridgeway) and [the Wilderness](../samples/Wilderness), which a browser has to download.

`mantis bake` skips files that are current, and `--check` only reports them. `mantis check` lists their state under `impostors`. When a file is missing, or the options or the shape of the meshes changed since, the game draws the impostor at the start as before. That check does not notice a changed texture, material or `Shade`, so run `mantis bake` after such an edit. Processors can round generated meshes differently, so `--check` can report a file from another kind of machine as stale. The game still uses it.

Fewer `Samples` or a smaller `Size` shorten a bake.

## What the card shows

Three textures hold sRGB color and coverage, the normal, depth and thinness, and occlusion, roughness and metallic. A pixel looks up the nearest one to three views, follows the depth to the point where its line of sight meets the tree, and lights that point with the ordinary lit program. It also writes that point's depth, so crowns that touch grow into each other, and a wall inside a hedge hides only the leaves behind it. The card therefore takes:

- the sun, [local lights](local-lights.md), the environment, shadows and [light through leaves](materials.md#let-light-through-leaves-and-cloth)
- wetness, snow, lightning and haze from the [weather](weather.md), but no puddles. Snow lies where the averaged normals face up. Leaves often have normals that lean up for softer light, and a hedge then turns white all over. Lower `ImpostorSample.Snow` for such samples in `Shade`, as a surface function does with `Surface.snow`.
- `Scene.Wind`. The card bends like the stem in `windBend`, with the same phase, when `Sway` matches the tree's `amount.x`, height and `rate`. Both grow with the scale of the tree, and the sway slows with its root. With `Gleam` a gust also lightens the card and a lull darkens it, so that a wave crosses a far wood.
- `Scene.Season`, when `ImpostorOptions.Season` is set. [Leaves turn, fall and sprout](seasons.md#distant-trees) on the card as on the mesh.
- the instance color, and motion vectors for temporal anti-aliasing

`far.Shadow` is a closed hull with the average outline of the tree. It stands still, so the sun's maps are drawn once. Use one caster for all levels, as `FoliageLayer.Shadow` does. The shadow then stays the same when the level changes.

## Where to switch

`far.Error` is the size of a texel in world units. As the error of a level it switches where a texel of the card becomes smaller than `Scene.LodPixelError` pixels, so the picture keeps its detail. A larger number switches sooner.

| `ImpostorOptions` | Default | Effect |
| --- | --- | --- |
| `Size` | 128 | Texels along the longer side of a view. Double it to switch at half the distance, for four times the memory. |
| `Columns` | 16 | Directions around the tree. More blend less. |
| `Rows`, `Elevation` | 3, 1 | Directions from the horizon up to this angle in radians. For a camera high above a wood, add rows up to 1.4. |
| `Samples` | 3 | Samples along each side of a texel. They only cost time while baking. |
| `Specular` | 1 | Share of the white highlight that the card keeps, like `Surface.specular`. |
| `Season` | none | Lets leaves turn and fall with the [season](seasons.md#distant-trees). Falling leaves double the memory. |
| `Shade` | none | Changes a sample before it is kept. |

The defaults take 9 MB for a wide tree and half of that for one twice as high as it is wide. A share of the snow below 1 anywhere adds a ninth.

For trees that the camera only sees from the ground, `Rows = 1` is enough. A pixel then blends two views instead of three, and the images take a third of the memory.

A bake runs on the CPU, so it cannot run a [surface function](surface-shaders.md). It starts from the factors, the vertex color, the base color map with its cutout and the occlusion map. Repeat in `Shade` what the function adds, except the instance color. If the function lowers `Surface.specular`, lower `ImpostorOptions.Specular` too: leaves whose normals lean up reflect the sky towards every eye on the ground, so a crown would turn paler and greyer where it becomes a card. [Ridgeway](../samples/Ridgeway/Plants.cs) does this for its pines and broadleaf trees.

## What it saves

[`tests/impostor-smoke.cs`](../tests/impostor-smoke.cs) checks triangle counts and depth prepass images for 2,400 trees at 960 × 540. An earlier benchmark drew the same wood at 1920 × 1080 with a moving camera. The table shows median times across 20 frames on four-core llvmpipe.

| | Triangles | Frame |
| --- | --- | --- |
| Full meshes, 700 leaf cards each | 3,408,002 | 398 ms |
| Simplest leafy meshes, 80 leaf cards each | 432,002 | 150 ms |
| Impostors | 28,802 | 72 ms |

A software renderer pays most for pixels. These numbers compare the three with each other and say nothing about a GPU. A pixel of an impostor costs more than one of an opaque mesh, so a tree that is a plain cone gains nothing in frame time from it. On an M3 Pro, impostors take a wood of pines with 1,410 triangles each from 11.9 to 8.1 ms of GPU time, and one of 142-triangle cones from 5.1 to 4.4 ms ([timings](progress/2026-12-22-forest-timings.md)). Measure your own wood with [`mantis benchmark`](render-profiling.md).

The card takes a depth in front of its leaves, and a pixel only writes one further away. Where the driver allows it, the GPU therefore drops cards behind a hill before it runs their program (`GPUEarlyDepth`). Browsers cannot do this. A card closer than its own depth keeps the ordinary test.

## Limits

- The card knows the depth of the outermost leaves. What stands between them and the stem shows only through gaps in the crown. With parallel rays, as in an orthographic view, the card's depth is flat and trees that touch cut each other along a straight line.
- The card draws only in `RenderPass.Color`. Another pass stops with an error.
- Emission and normal maps are left out. So are skinned, blended and glass meshes.
- Averages of many leaf normals look a little smoother than single leaves. In the test, sunlit trees are 7 of 255 brighter than their meshes. Other views differ by less than 4. To make up for it, snow also settles on steeper parts of the card than of a mesh.
- [Picking](picking.md) finds triangles in the box around the tree, not its outline.
- The view should be a perspective one.
