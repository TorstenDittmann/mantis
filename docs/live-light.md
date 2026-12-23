# Live indirect light

[Baked indirect light](baked-light.md) · [Environment lighting](environment-lighting.md) · [Local lights](local-lights.md)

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

## What it costs

At most 512 probes trace 64 rays in one tick. Larger boxes take turns. The first frame, a seek and `ResetHistory` settle the box at once, which takes longer. Probes rest when nothing changes and cost nothing then. The host reports `LiveProbes`, `LiveProbeUpdates`, `LiveProbesUnsettled` and `LiveLightBytes`.

The light follows game time in `Lighting.EyeTime.W`, so it does not depend on the frame rate. Never read it back into the simulation.

Clouds do not dim the sun that the probes see, and reflections stay with the environment and its [probes](reflections.md).
