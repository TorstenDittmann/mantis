# Live indirect light

[Baked indirect light](baked-light.md) · [Environment lighting](environment-lighting.md) · [Local lights](local-lights.md) · [Undercroft sample](../samples/Undercroft)

Light bounces off walls and floors and carries their color. [Baked light](baked-light.md) stores that for a scene that does not change. Live light traces it on the GPU while the game runs. There is nothing to bake.

Give it a box around the rooms and assign it to every frame.

```csharp
private readonly LiveLight _light = new(new(new(-8, .3f, -6), new(8, 3, 6)), spacing: 1);

scene.LiveLight = _light;
```

A grid of probes fills the box. Each probe follows rays to the nearest surfaces, adds the light of the sun, the lamps, glowing materials and the sky there, and reads the other probes for later bounces. [PBR materials](materials.md) inside the box read the probes in place of the diffuse light of the environment. The scene needs `Lighting` and uses either live or baked light, not both.

## Choose the box and the spacing

Keep the outermost probes just inside the walls and use at least two probes across a room. Walls that separate light from dark should be thicker than a few centimeters. A box holds at most 16,384 probes.

`Reach` is how far around the box objects block and reflect light, 16 meters by default. Rays that go further find the environment.

## Choose the geometry

Live light traces the opaque batches of the scene that cast shadows. Skinned meshes and meshes whose vertices change receive the light and do not block it. It takes up to 4,096 objects and 262,144 triangles near the box and an error names the limit.

Add the geometry yourself when the game does not submit everything, for example because [`StaticGeometry`](visibility.md) leaves out what the camera does not see. The light would otherwise change with the camera. You can also give it simpler shapes than you draw, or the color of a surface that a [project function](materials.md) computes.

```csharp
_light.Add(walls).Add(terrainProxy, albedo: new(.2f, .25f, .1f));
```

Move instances through `DynamicInstances`, so that the light sees the change. After `Clear` add a new set.

## What a change does

The light finds out by itself. When a wall breaks, a large object appears or a lamp switches, all probes react quickly. In the test room 97% of the new light is there after a tenth of a second. When something small moves, or a lamp flickers, the light follows more slowly, over about a third of a second, so the picture stays calm. A box with more than 512 probes keeps half of its work for those around the change, and the rest take turns.

An object counts as large when one of its sides covers half a square of the probe spacing. An object that moves by more than a quarter of its size in one tick counts as gone from one place and new in another.

## What it costs

One tick updates at most 512 probes with 64 rays each. Boxes of up to 256 probes trace twice a tick after a change. The first frame, a seek and `ResetHistory` settle the box at once, which takes longer. Probes rest and cost nothing while the light differs by less than two percent from what they gathered last, so a slow sun costs little.

`mantis check` counts what the light would trace at tick 0 without a GPU, under `liveLight`: `probes`, `spacing`, `reach`, `objects` and `triangles`. A [profile](render-profiling.md) reports a drawn frame under `liveLight`: `probes`, `updates`, `rays`, `unsettled`, `objects`, `triangles` and `bytes`. It is absent without live light. Hosts have the same numbers as `LiveProbes`, `LiveProbeUpdates`, `LiveProbesUnsettled`, `LiveGeometry` and `LiveLightBytes`.

`dotnet run tests/live-light-smoke.cs -- --measure` times frames of a small, a medium and a large hall without the light, with it at rest, while a lamp keeps switching, and with a bake of the same probes. On an RTX 5050 laptop at 1920 × 1080 tracing took 0.2 to 0.55 ms a frame while the light changed, and nothing at rest. Reading the probes on every surface took 2 to 12 ms, as much as with a bake. The [hardware record](hardware/windows-webgpu-2026-12-24.md#live-bounce-light) has every hall.

The light follows game time in `Lighting.EyeTime.W`, so it does not depend on the frame rate. Never read it back into the simulation.

Clouds do not dim the sun that the probes see, and reflections stay with the environment and its [probes](reflections.md).

Each lit pixel can blend eight probes. The shader reads the distance and three color coefficients per probe. It checks the separate validity flag only for a zero mean distance, because every probe inside a wall has a cleared distance tile. This saves up to eight texture reads per pixel for both live and baked light.

Run `dotnet run -c Release benchmarks/shading-scaling.cs -- 1920 1080 150` to compare the same camera path without probes, with open probes and with some probes inside walls. The benchmark uses a bake to isolate the cost of reading the probes. It also measures screen reflections, half-resolution ambient occlusion and temporal anti-aliasing separately. Compare each stage across builds on the same device.

## Look at the probes

```sh
mantis capture --project samples/Undercroft --tick 480 --pass probes --out probes.png
```

This [debug capture](render-debug.md) paints every surface with the light of its nearest probe alone, as a white surface would show it. Each cell of the grid becomes one patch.

| What you see | What to do |
| --- | --- |
| Magenta patches | The probe is inside a wall. Surfaces around it use the others. Move the box a little when many are. |
| A bright patch in a closed, dark room | The probe is on the lit side of the wall. Lit pictures ignore it when the wall is thick enough. If light leaks, use a smaller spacing or a thicker wall. |
| Large jumps from patch to patch | The spacing is too wide for the room. |
| Black patches | No probe is within one spacing, or no light arrives. The box may not cover the place. |

`--pass indirect` shows the light that surfaces take from the probes. To compare with a bake, describe the same box as a `LightBake`. [Undercroft](../samples/Undercroft) has a switch for that, and a test holds both against each other through the breach of a wall.
