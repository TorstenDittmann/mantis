# Seasons

[Wind](wind.md) · [Vertex functions](surface-shaders.md#move-vertices) · [Impostors](impostors.md) · [Day and night](day-night.md) · [Weather](weather.md) · [Ridgeway sample](../samples/Ridgeway) · [Test](../tests/season-smoke.cs)

One `Season` tells every plant what time of the year it is. Leaves sprout bright green, darken, turn, fall one by one and sprout again. Each plant keeps its own date, so a wood does not change all at once. The season is a pure value, so the same tick always shows the same leaves, also after a seek.

[![The same trees in spring, summer, autumn and winter](seasons.jpg)](../tests/season-fixture.cs)

## Set the season

```csharp
double tick = TickAt(blend);
scene.Season = Season.After(tick / TicksPerYear);  // Years since the first day of spring.
```

| Way to make one | Meaning |
| --- | --- |
| `Season.After(years)` | Any number of years after the first day of spring |
| `Season.OnDay(day, south)` | A day of the calendar year. 80 is the first day of spring in the north and of autumn in the south. |
| `sky.Season(hours)` | The season of a [`DaySky`](day-night.md), from its day of the year and latitude |

`Year` runs from 0 to 1. Summer begins at .25, autumn at .5 and winter at .75. `Spread` is the most that one plant is early or late, .02 by default, which is a week. A scene without a season shows summer. [Ridgeway](../samples/Ridgeway/Almanac.cs) derives season, sun and weather from one calendar. Leaves react like this:

| Part of the year | Leaves |
| --- | --- |
| .03 to .13 | Sprout, bright and yellowish until .27 |
| .47 to .62 | Turn |
| .60 to .73 | Fall |
| .95 to .03 | Grass turns green again |

## Color and shed leaves

These functions are available in every [vertex function](surface-shaders.md#move-vertices). The engine adds them only to functions that call them.

| Function | Result |
| --- | --- |
| `void seasonLeaf(inout Vertex v, VertexInput i, float order, vec3 autumn)` | Multiplies `v.color` by the color of the season and takes the leaf away once it has fallen |
| `void seasonLeaf(inout Vertex v, vec3 root, float order, vec3 autumn, float time)` | The same for a root you name, for example in a mesh that holds a whole hedge |
| `vec4 seasonAt(vec3 root, float time)` | For the plant at a root: share of its leaves, how far they have turned, how young they are, and its own part of the year |
| `vec3 seasonTint(vec4 season, float order, vec3 autumn)` | Only the color |

`order` is the leaf's place in the order of falling, from 0 to 1. High ones turn and fall first. It must be equal for all vertices of a leaf. A negative order never falls: use it for grass and evergreens. `autumn` is the color of a turned leaf relative to its summer color, so a dark green leaf needs numbers above one.

`LeafOrder.Of` gives each leaf of a mesh an order. Store it in a channel that the mesh does not use, here the alpha of the vertex color, with -1 on wood:

```csharp
float[] order = LeafOrder.Of(leaves.Vertices, leaves.Indices);
for (int i = 0; i < order.Length; i++)
    leaves.Vertices[i] = leaves.Vertices[i] with { Color = leaves.Vertices[i].Color with { W = order[i] } };
```

```glsl
void vertex(inout Vertex v, VertexInput i) {
    windBend(v, i, amount, rate);
    // After windBend, which would move the corners of a fallen leaf apart.
    if (i.color.a >= 0.) seasonLeaf(v, i, i.color.a, autumn.rgb);
}
```

`LeafOrder` treats triangles that share a vertex or a position as one leaf. A crown made of a few closed shapes would lose them whole, so build it from small leaves or cards.

Gameplay and everything that is not a plant can read the same state in C#. It is exact on every platform:

```csharp
PlantSeason oak = season.At(position);
if (oak.Turned > .5f) Rustle();
globals["turf"] = new(oak.Tint(-1, straw), 0);   // The ground below the grass.
```

`oak.Year` is the plant's own part of the year. Let flowers open while it is in a range you choose.

## Distant trees

An [impostor](impostors.md) follows the season when its options say how:

```csharp
var far = Impostor.Bake([tree], new()
{
    Season = new(Autumn: new(3.4f, 1.05f, .5f)),       // The color passed to seasonLeaf.
    Shade = static (Mesh _, ref ImpostorSample s) => s.Leaf = s.VertexColor.W >= 0,
});
```

`ImpostorSample.Leaf` separates leaves from wood. Without `Shade` it is true for meshes with a [translucent](materials.md#let-light-through-leaves-and-cloth) material. The images then also hold every view of the bare tree, which doubles the memory and the time to bake. Pass `Falls: false` for evergreens, which only change their color and need no second set. The card counts how many leaves lie behind each other, so that a crown thins out at the same pace as the mesh.

## Shadows

A shadow caster loses its leaves when its vertex function calls `seasonLeaf`. If that function does not also read the wind or the time, set `ShadowMotion` to `ShadowVertexMotion.Fixed` on the batch or the `FoliageLayer`. The [sun's cache](sun-shadows.md#cache-static-casters) with `ReuseTiles` then keeps the shadow and draws it again about every four hours of the season, when less than one percent of the leaves has fallen. A game that runs a year in minutes draws it in almost every frame.

`Impostor.Shadow` is a closed hull of the tree in summer and does not change. Use a coarse mesh with leaves as the caster of trees that shed them.

## Limits

- Fallen leaves disappear. Add a [particle emitter](particles.md) for leaves in the air and a ground color for those that lie there.
- A leaf goes in one frame. Its motion vectors are those of the last frame it hung on the tree.
- `seasonLeaf` multiplies colors. A base color map with saturated green leaves cannot turn red this way. Use a map in lighter, less saturated colors.
- Snow comes from the [weather](weather.md), not from the season.
- Culling and [picking](picking.md) see the mesh with all its leaves.

## Verify

`SeasonTests` cover the year, its seams, single plants, leaf orders and validation. [The season test](../tests/season-smoke.cs) takes six trees and a meadow through five dates. The picture must match the same season applied to every vertex in C#, on the desktop and in the browser. Impostors must keep the outline and the color of their meshes on each date, and kept sun shadows must follow the season.

```sh
dotnet run tests/season-smoke.cs -- --out artifacts/season
```
