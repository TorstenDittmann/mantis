# Fire, smoke and explosions

[Particle emitters](particles.md) · [Impact effects](impacts.md) · [Local lights](local-lights.md) · [Tinderbox sample](../samples/Tinderbox) · [Render check](../tests/vfx-smoke.cs)

![A stone store explodes at sunset](tinderbox.jpg)

`EffectLibrary` holds ready-made fire, smoke, explosions, sparks, embers, dust, ash, motes and heat haze. You give each one a size and place it. They need no textures or models. Every effect is an ordinary immutable `ParticleEffect`, `VisualEffect` or `ImpactEffect`, so you can change any part of it with `with`.

## Light a fire

```csharp
static readonly VisualEffect Campfire = EffectLibrary.Fire(size: .8f, shadows: true);

// Once. A start in the past gives a fire that already burns.
var fire = new VisualEmitter(Campfire, seed: 1, position: hearth, start: seconds - 20) { Wind = wind };

// In Draw, with the seconds in Lighting.EyeTime.W.
fire.Advance(seconds);
fire.Draw(scene);
if (fire.Light() is { } light) lights.Add(light);
scene.LocalLights = [.. lights];
scene.SortTransparent(eye);
```

`Fire` has flames, embers, smoke, heat haze and a flickering light. `Stop(seconds)` puts it out: nothing new burns, the light dies within `VisualEmitter.LightFade` seconds, and the smoke that is left drifts away until `Finished(seconds)` is true. The same effect, seed, position and time always give the same frame, and going back in time rebuilds an effect that stands still.

Fill `LocalLights` before you draw or after, but call `SortTransparent` last. It draws heat haze first and then every cloud from the farthest to the nearest.

## Blow something up

```csharp
static readonly ImpactEffect Blast = EffectLibrary.Explosion(size: 2.6f, floor: 0);

// In the simulation: a recorded fact.
Hit = new ImpactEvent(Id: 1, seconds, position, Vector3.UnitY, Seed: 1);

// In Draw.
impacts.Record(Hit, Blast);
impacts.Advance(seconds);
impacts.Draw(scene);
lights.AddRange(impacts.Lights());
```

Blasts, sparks and dust are [impact effects](impacts.md). A replay, a seek or a camera cut rebuilds them from the event. `Explosion` throws a fireball that cools to soot, dust along the ground, glowing embers, chips, streaks and a shock ring. Pass a decal to scorch a surface. For a [breakable structure](structures.md), record `Dust` where its pieces land, as [Tinderbox](../samples/Tinderbox/Game.cs) does.

## The library

Sizes are in world units, with one unit as a meter.

| Method | Gives | `size` |
| --- | --- | --- |
| `Fire(size, shadows)` | `VisualEffect` with a light | Width of the fire: 0.25 for a torch, 1 for a campfire, 3 for a wreck |
| `Smoke(size, shade)` | `VisualEffect` | Width of the opening. `shade` is 0.06 for burning oil, 0.35 for wood and 0.9 for steam |
| `Flames(size)`, `Embers(size)`, `Haze(size)` | `ParticleEffect` | The parts of `Fire` alone |
| `Explosion(size, floor, decal)` | `ImpactEffect` with a light | Radius of the fireball: 2 for a grenade, 5 for a fuel tank |
| `Sparks(size, floor)` | `ImpactEffect` with a light | Reach of the sparks |
| `Dust(size, color, floor)` | `ImpactEffect` | Radius of the cloud |
| `Motes(halfSize, count)`, `Ash(halfSize, count)` | `ParticleEffect` | Half extents of the box of air they fill |

Run a plain `ParticleEffect` in a [`ParticleEmitter`](particles.md#start-an-emitter).

**Match the exposure.** The effects suit a scene lit by a sun of about 1. A night or sunset scene opens its exposure, which burns flames out to white. `Brighten(scale)` on any effect scales everything that glows and leaves smoke and dust alone. Tinderbox uses 0.14 at sunset.

## Make your own

Two particle looks draw the gas. Both work in any `ParticleEffect`, in code or [JSON](particles.md#define-effects-as-data).

**`ParticleLook.Puff`** draws each particle as a ball of noisy gas. It covers as much as there is gas between the eye and the nearest solid surface, so it sinks into walls and floors without a seam, and it thins out toward its outline. Sunlight, its shadows and local lights shine into it. It glows at its rim when the light is behind it.

- `Heat` runs over the life like the other curves. At 1 the gas gives off `HeatColor`. It cools through orange and dull red until only smoke is left at 0.
- `Erosion` is how much of the puff has worn into wisps at the end of its life.
- `Billows` is how many lumps fit across it.
- `Translucency` is how freely light passes, from 0 for soot to 1 for steam.

**`ParticleLook.Haze`** bends the opaque world behind it by up to `Bend` of the particle's size. `Billows` sets the ripples. It has no color, and nothing nearer than the haze bleeds into it.

```csharp
static readonly VisualEffect Torch = EffectLibrary.Fire(.25f) with
{
    Layers = [new(EffectLibrary.Flames(.25f) with { HeatColor = new(1.2f, 3.6f, 1.6f) }), new(EffectLibrary.Embers(.25f), Offset: new(0, .1f, 0))],
    Light = new(Intensity: new(.4f, 1.2f, .5f), Range: 5)
};
```

## Place the puffs yourself

An emitter moves its own particles. When your simulation decides where the smoke is, for example a trail behind a shell or gas that fills a trench, hand every puff to a `PuffField`:

```csharp
// Once.
var smoke = new PuffField(capacity: 400, new PuffStyle { Erosion = .7f, Translucency = .3f });

// In Draw, after Scene.Lighting is set. The field reads the eye and the time from Lighting.EyeTime.
smoke.Clear();
foreach (var p in cloud)
    smoke.Add(new Puff(p.Position, p.Size, Color: new(.35f), Cover: p.Density, Seed: p.Seed, Wear: p.Age / p.Life, Start: p.Born));
smoke.Draw(scene);
```

| `Puff` | Meaning |
| --- | --- |
| `Position`, `Size` | World center and width |
| `Height` | Height, for a flat bank of gas or a tall column. 0, the default, makes the puff a ball. Seen from above it stays round. |
| `Color` | Linear color from 0 to 1 |
| `Cover` | Opacity through the middle |
| `Seed` | Chooses the shape. Keep it for the life of the puff. |
| `Heat` | From 0 for smoke to 1 for white-hot gas, which gives off `PuffStyle.HeatColor` |
| `Wear` | How far the puff has worn into wisps, times `PuffStyle.Erosion` |
| `Start` | Scene seconds when the puff appeared. The gas boils from then on. |

`PuffStyle.Strokes` makes the gas look painted, from 0 (default) to 1: large patches with an edge, a lit top and a cool underside. Thin gas gets smaller patches. At 1 it reads one sample of noise instead of two.

The field sorts its puffs from the farthest to the nearest and draws them as one batch, with the same program as `ParticleLook.Puff`. `Add` returns false when the field is full. Use one field for all smoke that can overlap, and call `scene.SortTransparent(eye)` when other clouds are near it.

## Let smoke cast shadows

Assign `Scene.SmokeShadows` and smoke darkens what lies behind it: the ground, other surfaces, the fog, falling rain and the rest of the smoke. It is off by default.

```csharp
scene.SmokeShadows = new SmokeShadows();
```

Every puff casts, whether it comes from an emitter, an explosion or a `PuffField`. The shadow is as dark as the smoke looks from the light, so thin wisps leave a faint one. Steam and other gas with a high `Translucency` lets more light through, and gas that still glows casts less.

| Setting | Default | Effect |
| --- | --- | --- |
| `Strength` | 1 | Thickness of the smoke as light sees it, from 0 to 4. The smoke itself looks the same. |
| `Distance` | 80 | Smoke further from the eye casts no shadow in sunlight. A shorter distance gives a sharper shadow where smoke is spread wide. |
| `Lamps` | true | Whether smoke also dims lamps. Up to eight of them in a frame, the ones that matter most on screen. |

A lamp needs `shadows: true` for smoke to dim it. The flicker light of `EffectLibrary.Fire` has that with `shadows: true` in the call.

The engine sums the smoke along the light on the CPU, into one map for the sun and one for each lamp. Each frame builds them from the scene alone, so a replay or a seek shows the same shadows. A puff casts the shadow of an even ball, as wide and as high as the puff, so its shadow has none of the small lumps that you see in the smoke.

Surfaces prepared by an older SDK can't show the shadows. The frame then names the surface, and `mantis prepare` fixes it.

## Limits

- Smoke casts shadows only with [`Scene.SmokeShadows`](#let-smoke-cast-shadows). Fog volumes, haze and other particle looks cast none.
- [Fog](atmosphere.md) uses the distance of the opaque world, so it also covers smoke in front of the sky. Dark smoke looks washed out there in thick fog.
- Haze bends opaque surfaces and the sky. It doesn't bend flames, smoke or water.
- Haze reads [the scene's color](surface-shaders.md#read-the-scene-behind), which costs a copy of the frame. Remove that layer from small or distant fires.
- Wind is fixed for each particle when it spawns.
- Each emitter sorts its own particles. Two clouds that overlap draw one after the other.
- Big puffs near the camera fill many pixels. Lower `detail` on `VisualEmitter` or `ImpactEffects` to thin them.
- No hardware GPU has been timed. The checks use software renderers.

## Verify

[Unit tests](../tests/Mantis.Tests/VisualEffectTests.cs) validate the library from 0.01 to 100 units and check sorting, seeks, flicker, stopping and lights. The [render check](../tests/vfx-smoke.cs) draws every effect before a half white, half black wall, by day and by night, on the desktop over software Vulkan and in Chromium's WebGPU. It checks that each effect shows on both halves, that a partition cuts a ball of smoke in half, that a dense ball fades out at its outline, that a placed puff looks like an emitted one, that haze moves the tiles without changing their brightness, and that both platforms agree. After a Release build:

```sh
dotnet run tests/vfx-smoke.cs -- --out artifacts/vfx-review
dotnet run tests/air-shadows-smoke.cs -- --out artifacts/air-shadows
```

The [second check](../tests/air-shadows-smoke.cs) compares smoke shadows with exact rays through the same puffs, from the sun and from a lamp, and with how much the drawn smoke covers. It also compares [lamp shadows in fog](atmosphere.md#lamps-behind-walls) with a sum over many fine steps, and checks that a lamp in the next room leaves the fog here dark.
