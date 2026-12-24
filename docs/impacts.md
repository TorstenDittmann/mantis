# Impact and destruction effects

[Fire, smoke and explosions](fire-and-smoke.md) · [Particle emitters](particles.md) · [Projected decals](decals.md) · [Surface shaders](surface-shaders.md#read-the-scene-behind) · [The Crossing](../samples/Crossing)

A shell that hits a wall is many effects at once: the streak of its approach, sparks thrown off the hit, embers and dust, chips that land in the street, a scorch on the stone, a shock ring that bends the view and a flash. Mantis draws all of them from one recorded **impact event**. Gameplay records the event. `ImpactEffects` rebuilds every layer from the event and the scene seconds, so a frame looks the same whether the host played up to it, seeked to it, rewound to it or cut to a new camera, and an event recorded again never plays twice.

[`EffectLibrary`](fire-and-smoke.md#blow-something-up) has ready-made explosions, sparks and dust.

Gameplay still owns damage, collision and any debris that blocks movement. These effects are presentation.

## Record and draw

```csharp
using System.Numerics;
using Mantis.Rendering;

static readonly ImpactEffect Shell = new()
{
    Trail = new ImpactTrail { Lead = .4f, Length = .06f },
    Ribbons = new ImpactRibbons { Count = 40 },
    Particles = [new(embers), new(dust, Delay: .08f, Lift: .2f)],
    Decal = new ImpactDecal(scorch, Target: "wall", Size: new(2.4f, 2.4f)),
    Debris = new ImpactDebris(Geometry.Cube) { Count = 60, Floor = 0 },
    Distortion = new ImpactDistortion { Radius = 3 },
    Flash = new ImpactFlash(Intensity: 3, Duration: .45f)
};

// In the simulation, when the shell is fired: a recorded fact, keyed by a stable ID and seeded from game state.
Shell = new ImpactEvent(Id: 780, Time: 13f, Position: hit, Normal: Vector3.UnitZ, Velocity: new(-7, -31, 3), Seed: seed);

// In Draw. The effects set lives with the presentation and survives seeks.
if (game.Shell is { } shell) impacts.Record(shell, Shell);   // false, and nothing changes, when already recorded
impacts.Advance(seconds);                                    // the same seconds as Lighting.EyeTime.W
scene.Batches.Add(wall);                                     // the decal target, with batch ID "wall"
impacts.Draw(scene);
lighting = lighting with { Flash = impacts.Flash() };
scene.LocalLights = [.. impacts.Lights()];                   // lights PBR surfaces
```

`Record` keys events by `Id`. Recording the same event and effect again returns false, so a game that resets and replays after a seek can record its events every frame. A different event or effect under a known ID throws. `Remove(id)` and `Clear()` forget events, for example after loading a different save.

`Advance` moves every event to the given seconds, forward or back. `Draw` adds whatever is visible then: it turns trails, ribbons and rings toward `Scene.Lighting`'s eye, so a camera cut needs nothing else. Call it after the frame's other batches, so the decal finds its target. `Stats()` reports events, active events, trails, ribbons, emitters, live particles, debris pieces, decals and rings at the current time. `Emitters(id)` and `ImpactEffects.DebrisAt` expose the particles and debris to CPU review.

## Timing and the warmup window

An event draws from `ImpactEffect.Lead` seconds before its time until `ImpactEffect.Span` seconds after it. Only the trail leads: record a projectile no later than when it is fired, and its trail shows from then on. Every other layer starts at the impact.

There is no hidden warmup. Trails, ribbons, debris, rings and the flash are closed-form functions of the event and the time. Particle emitters start at the impact plus their `Delay` and spawn every particle due since then on the first `Advance` after a seek, skipping particles that already died, as [emitters do](particles.md#start-an-emitter). A seek into the middle of the effect therefore costs one catch-up of the live particles, never a replay of the whole event. Particles that overlap within one emitter can draw in a different order after a seek, which changes a few blended pixels at most.

Decals appear at the event's tick and follow their material's fades and lifetime in ticks of `ImpactEffects.TickRate` (60). Seeking back over the start or the end of a decal places every decal again in event order, so eviction from the set's capacity (`new ImpactEffects(decals: 32)`) gives the same result after any seek.

## Layers

| Layer | What it draws | Settings |
| --- | --- | --- |
| `ImpactTrail` | The projectile's streak along `Velocity`, ending at the hit. The tail catches up after the impact. Skipped when `Velocity` is zero. | `Lead`, `Length` in seconds of flight, `Width`, `HeadColor`, `TailColor`, `Opacity`, `Look` |
| `ImpactRibbons` | Streamers thrown into a cone around the normal, with gravity and linear drag like particles, drawn over the last `Length` seconds of their paths | `Count`, `Lifetime`, `Speed`, `Spread`, `Gravity`, `Drag`, `Length`, `Width`, colors, `Opacity`, `Look` |
| `ImpactParticles` | A [particle effect](particles.md) started at the hit plus `Lift` along the normal, after `Delay`. `Align` turns the effect's launch direction from up to the normal. | Any finite `ParticleEffect`: continuous spawning needs a `Duration` |
| `ImpactDecal` | A [projected decal](decals.md) on the batch with ID `Target`, centered on the hit and projected along the normal. `Turn` rotates it by a seeded angle. | `Material`, `Target`, `Size`, `Depth`, `Turn` |
| `ImpactDebris` | Instances of a mesh thrown into a cone, bouncing once off a horizontal `Floor`, resting on the second contact and shrinking away over `Fade` at the end of their lives | `Mesh`, `Count`, `Size`, `Speed`, `Spread`, `Gravity`, `Lifetime`, `Fade`, `Floor`, `Restitution`, `Friction`, `Spin`, `Colors`, `Passes` |
| `ImpactDistortion` | A camera-facing shock ring that grows to `Radius` and bends the opaque world behind it outward, by up to `Strength` of its on-screen radius | `Delay`, `Duration`, `Radius`, `Width`, `Strength`, `Lift` |
| `ImpactFlash` | A point light for `Lighting.Flash` that fades with the square of the remaining time. `Flash()` returns the brightest one. It lights only surfaces without a PBR material. | `Intensity`, `Duration`, `Lift` |
| `ImpactLight` | A [local light](local-lights.md) that fades the same way and lights PBR surfaces and smoke. `Lights()` returns every one that glows. | `Intensity`, `Range`, `Duration`, `Lift`, `Shadows` |

`ImpactLook.Glow` adds light, so colors above 1 bloom in an HDR scene. `ImpactLook.Smoke` covers what lies behind. Trails and ribbons narrow and fade to nothing at their tails. `ImpactEffect.Validate()` names the first invalid setting. `ImpactEffect.Brighten(scale)` scales everything that glows, to match a scene's exposure.

`new ImpactEffects(detail: .25f)` keeps the same quarter of the ribbons, debris pieces and particles for every seed, like the [particle review path](particles.md#a-cheaper-review-path).

## Cost and limits

- Events that are over or still far ahead cost nothing per frame once their decal is placed, so a long session can keep them all for a rewind.
- Trails and ribbons are one strip mesh per event and look, `ImpactEffects.Segments` (10) segments per ribbon, rewritten on the CPU each frame and uploaded while the event is active. Debris is one instanced draw per event. Each ring is one quad.
- A ring reads the opaque world's color, so a frame with a ring needs [the scene copy](surface-shaders.md#read-the-scene-behind) that refraction uses. It does not bend other transparent layers, and it draws before them, so smoke covers it.
- Debris does not collide with walls or other pieces, and the floor is horizontal. Debris that matters to gameplay belongs in the simulation, as in [the Crossing's breach](../samples/Crossing/Breach.cs).
- Particle wind is read when particles spawn. Take it once per event, for example from [`WindField.At`](wind.md) at its tick, and keep it constant during the event, or a seek can rebuild it differently.
- The ribbon and distortion programs are prepared ahead of time and embedded in `Mantis.Rendering`. Maintainers regenerate them with `dotnet run tools/particle-shaders.cs` after editing [ribbon.glsl](../src/Mantis.Rendering/Impacts/ribbon.glsl) or [distortion.glsl](../src/Mantis.Rendering/Impacts/distortion.glsl).

## Verify

[Unit tests](../tests/Mantis.Tests/ImpactTests.cs) replay a wall impact before the shot, on approach, during the destruction and long after, then seek back and forth while recording the event on every frame, and require every vertex, instance, decal and particle to match a set that only ever saw that time, with never more than one decal. They cut to a second camera and back, land and rest the debris, thin the review path and reject invalid recipes.

The [render check](../tests/impacts-smoke.cs) draws the same kind of impact on the desktop over software Vulkan and in Chromium's WebGPU. It plays through 16 steps from before the trail to 10 seconds after the hit, seeking back before the shot and into the destruction and cutting between two cameras, and compares every frame with a cold render of the same time and camera and with a frame without effects. Run it from the repository root after a Release build with `dotnet run tests/impacts-smoke.cs -- --out artifacts/impacts-review`.

The Crossing records its shell at tick 756 and draws the impact at tick 780. `mantis capture --project samples/Crossing --tick 790` seeks straight to a frame of the destruction. It should match the last frame of `mantis sequence --project samples/Crossing --tick 750 --until 790 --stride 4`, which plays through the shot, apart from a few pixels where dust particles overlap in another order.
