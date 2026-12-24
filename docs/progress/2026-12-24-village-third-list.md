**Rendering · Reflections prepared during play, leaves without black edges and hands without the sun's shadow**

Three findings from a first-person game with dense plants:

- **[`Prepare`](../pipeline-cache.md#prepare-what-a-game-will-need) covers frames after a moving object left.** While something moved, each planned frame had a moving shadow. With reflections switched on, about 40 programs without one were then built during play. The first two planned frames now leave moving shadows out, whatever the scene holds.
- **[`TranslucencyDepth`](../materials.md#let-light-through-leaves-and-cloth) keeps contact shadows away on both sides of a leaf.** Before, it did so only on the side that faces away from the sun, and leaf cards close to the camera drew black edges on each other. Contact shadows that start beyond the depth remain.
- **[`Batch.ReceiveSunShadow = false`](../render-graph.md#keep-hands-in-front-of-the-world)** lights a batch as if nothing stood between it and the sun. Clouds, smoke and local lights still count.

Surface shaders need `mantis prepare` for the last two.

```sh
dotnet run tests/lighting-transitions.cs
dotnet run tests/first-person-smoke.cs
```

The second holds a box that overlaps another as two leaves do. Contact shadows changed it by up to 109 of 255 without a depth and by 0 with one, on the desktop and in Chromium.

Limit: a batch without the sun's shadow also stays lit indoors, unless the game sets it back there.
