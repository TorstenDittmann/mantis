# Wind

[Weather](weather.md) · [Vertex functions](surface-shaders.md#move-vertices) · [Terrain plants](terrain.md#scatter-plants) · [Particles](particles.md) · [Cloth](cloth.md) · [Seasons](seasons.md) · [Test](../tests/wind-smoke.cs)

One `WindField` drives everything that the air moves. It has a mean velocity and gusts that travel over the ground with it, so a gust bends a field, then the hedge behind it, then the tree. The field is a pure function of its values, so the same tick always shows the same picture, also after a seek.

[![A field, a hedge and a tree in a lull and in a gust](wind.jpg)](../tests/wind-fixture.cs)

## Set the wind

A [`WeatherTimeline`](weather.md) gives the wind for any tick, also between two ticks. Vertex functions take their time from `Lighting.EyeTime.W`, so set that to the seconds of the same tick.

```csharp
double tick = TickAt(blend);
scene.Lighting = lighting with { EyeTime = new(eye, (float)(tick / 60)) };
scene.Wind = weather.Wind(tick);
```

Without a timeline, `WindField.Steady(new(6, 2), gusts: .8f, seconds)` is a wind that never turns.

| `WindField` | Default | Meaning |
| --- | ---: | --- |
| `Velocity` | 0 | Mean wind on X and Z in units per second |
| `Gusts` | 0 | From 0 to 1. At 1 the speed varies from half to one and a half times the mean. |
| `GustSize` | 16 | Typical distance between gusts. Keep it constant, or the gusts jump. `WeatherTimeline.GustSize` sets it for a timeline. |
| `Travel` | 0 | How far the wind has carried the gusts. A timeline adds up its changing wind for you. |
| `Seed` | 0 | Selects the gust pattern. A timeline uses its own seed. |

`wind.At(position)` returns the velocity at a place, gusts included. It uses only basic arithmetic, so gameplay can read it in a tick and gets the same value on every platform. Use it for whatever does not bend in a shader:

```csharp
smoke.Wind = wind.At(chimney);                                       // a particle emitter
scene.Weather = weather.Render(Tick) with { Wind = weather.Conditions(Tick, eye).Wind }; // rain at the eye
```

`Conditions(tick).Wind` is the wind at the world origin.

## Bend plants

Three functions are available in every [vertex function](surface-shaders.md#move-vertices). The engine adds them only to functions that call them.

| Function | Result |
| --- | --- |
| `vec3 windAt(vec3 position, float time)` | The wind velocity at a world position, equal to `WindField.At` |
| `float windGust(vec3 position, float time)` | The gust there from 0 in a lull to 1 at its peak, and .5 in calm air. Leaves that turn their pale side up can lighten with it, as `ImpostorOptions.Gleam` does with far trees |
| `void windBend(inout Vertex v, VertexInput i, vec4 amount, float rate)` | Bends a plant whose root is the instance's origin |
| `void windBend(inout Vertex v, vec3 root, vec4 amount, float rate, float time)` | The same for a root you name, for example in a mesh that holds a whole hedge |
| `void windFlag(inout Vertex v, VertexInput i, float rate)` | Streams a [flag that is too far away for cloth](cloth.md#far-away) |

`amount` says how far this vertex moves, in world units, in a wind of 10 units per second:

| Part | Motion | Typical value |
| --- | --- | --- |
| `x` | The trunk leans with the wind and sways around that. It keeps its length. | Grows with the square of the height |
| `y` | Branches swing with the wind at their own place | Grows with the distance from the trunk |
| `z` | Leaves flutter | 0 on wood, a few centimeters on leaves |
| `w` | Yields to [bodies and blasts](#let-plants-yield) | Grows with the height. 0 for trees. |

`rate` is the sway of the trunk in radians per second. Tall plants sway slowly. It must be the same for a whole plant. The load grows with the square of the wind speed and levels off in a storm.

```glsl
// Stiffness per vertex comes from the texture coordinates here, and per plant from i.instance.a.
void vertex(inout Vertex v, VertexInput i) {
    float h = i.local.y / stem.x;
    windBend(v, i, bend * i.instance.a * vec4(h * h, i.uv, h), stem.y);
}
```

The motion depends only on a vertex's position and its amounts. Vertices that share a place and the same amounts stay together, so no seam opens. Detail levels that compute amounts from the position bend alike. The normal turns with the trunk. The engine compiles the function into every pass, so shadows, occlusion and motion vectors follow, and temporal anti-aliasing does not smear.

A bent plant leaves its resting bounds. Pad `Batch.Bounds` or `FoliageLayer.Sway` by `WindField.Reach(trunk, branch, leaf, contact, speed)`, with the largest amounts and one and a half times the mean speed.

## Let plants yield

`Scene.PlantContacts` holds up to 32 spheres that push plants away. `PlantContacts` keeps them over time, so grass stays down under a body and springs back in about a second after it has left.

```csharp
readonly PlantContacts _pressed = new(recovery: 1.2f);

// OnTick, for each body near plants, then once:
_pressed.Touch(feet, radius: .9f);
if (exploded) _pressed.Blast(center, radius: 6);
_pressed.Step();

// Draw:
scene.PlantContacts = _pressed.At(eye, blend);
```

It belongs to the simulation. Call `Clear` in `OnReset`, and include `Save` and `Load` in a [checkpoint](checkpoints.md). It remembers up to 256 places, and `At` returns the 32 nearest to the eye. A vertex tests each of them, so pass a contact amount of zero for plants that do not yield.

## Shadows

A mesh that bends draws its shadow every frame. Far shadows can stand still, which keeps them in the [sun's cache](sun-shadows.md#cache-static-casters):

```csharp
scene.Batches.Add(new(tree, trees) { ShadowCascades = 0b0011 });
scene.Batches.Add(new(stillTree, trees) { Passes = RenderPass.Shadow, ShadowCascades = 0b1100 });
```

`stillTree` has the same geometry or a coarser one and no vertex function. [`TerrainFoliage`](terrain.md#scatter-plants) does this with `Shadow`, `SwayingShadow` and `SwayCascades`.

## Limits

- The wind is horizontal and does not know about buildings. It blows indoors too, so pass smaller amounts for plants under a roof.
- The gust pattern repeats after 64 gust sizes, 1,024 units by default.
- Contacts push sideways from their center. They do not collide with single blades.
- `Surface.Foliage`, the built-in sway of legacy materials, does not read this wind.
- Wind does not tear leaves off. They fall with the [season](seasons.md).

## Cost

`windBend` takes four noise lookups for a trunk and a branch, or two for grass without a branch amount. In [Ridgeway](../samples/Ridgeway), which also gained moving shadows near the eye, the median frame went from 258 to 270 ms on a 4-core Linux container with a software renderer at 1280 × 720. That does not qualify hardware performance.

## Verify

`WindTests` cover the travel of gusts, their range and repeats, seeks, contacts and validation. [The wind test](../tests/wind-smoke.cs) bends a field, a hedge and a tree with `windBend` and with the same formula in C#. Colors, shadows, ambient occlusion and motion vectors must match on the desktop, and colors in the browser. It also compares a seek with playing up to the tick and checks that still far shadows stay cached.

```sh
dotnet run tests/wind-smoke.cs -- --out artifacts/wind
```
