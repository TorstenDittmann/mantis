# Particle emitters

[Fire, smoke and explosions](fire-and-smoke.md) · [Impact effects](impacts.md) · [Accumulate and resolve](accumulation.md) · [Surface shaders](surface-shaders.md) · [Soft transparent edges](render-graph.md#soften-transparent-edges) · [Prepare assets](preparation.md)

Sparks, smoke, dust, debris and embers are many small particles that are born, move for a while and die. Mantis runs them as **emitters**: a reusable `ParticleEffect` describes where and how often particles spawn, how they move and how they look over their life, and each running `ParticleEmitter` keeps a bounded pool of them. The CPU writes a particle once, when it spawns. The engine's particle program then moves it on the GPU in closed form, with drag, wind, gravity and one bounce, and resizes, recolors and fades it by age. Nothing changes per particle per frame on the CPU, and the same seed always spawns the same particles, so emitters are safe to rebuild from recorded events and replays.

Particles are presentation. Gameplay still owns damage, impacts and collision with the world. Start emitters from events in your game state and draw them from `Draw`.

For ready-made fire, smoke, sparks and dust, start with [`EffectLibrary`](fire-and-smoke.md).

## Start an emitter

```csharp
using Mantis.Rendering;

static readonly ParticleEffect Sparks = new()
{
    Capacity = 400, Rate = 90, Duration = 2.4f, Bursts = [new(0, 120)],
    Lifetime = new(.9f, 1.6f), Shape = ParticleShape.Sphere, ShapeSize = new(.12f),
    Direction = Vector3.UnitY, Spread = .55f, Speed = new(3, 5.5f), Drag = .7f,
    Size = new(.09f, .15f), SizeCurve = ParticleCurve.Line(1.2f, .5f), Opacity = new(1, 1, .8f, 0),
    StartColor = new(1, .75f, .3f), EndColor = new(.9f, .2f, .05f),
    Collision = ParticleCollision.Floor(0, restitution: .45f, friction: .25f)
};

// When the event happens. Derive the seed from game state so a replay spawns the same particles.
var emitter = new ParticleEmitter(Sparks, seed: (uint)hit.Id, position: hit.Point, start: hit.Seconds) { Wind = wind };

// In Draw, with the same clock the scene uses. Lighting.EyeTime.W must be these seconds.
emitter.Advance(seconds);
emitter.Draw(scene);
```

`Advance` spawns every particle due by that time and `Draw` adds one transparent or accumulation batch while any particle may be alive. Particles that spawn between two `Advance` calls start on the line between the two positions the emitter had, so a moving emitter leaves an even trail. `Wind` applies to particles spawned from then on. Going back in time starts the emitter again from its start, so a stationary emitter rebuilds exactly after a seek. A moving one needs [`Memory` and `Return`](rewind.md#particles-and-other-effects). `Stop(seconds)` ends continuous spawning early, and `Finished(seconds)` turns true once nothing will spawn and every particle has died.

The emitter's batch carries `Batch.Bounds`, a world box around every live particle's whole path and quad. Hosts test that box in each pass instead of the instance transforms, which hold particle data rather than placements, and skip emitters outside the view.

At 1,024 slots or more, the emitter caches bounds for groups of 256 slots. Writing a particle or reaching the earliest death in a group invalidates that group. A rewind clears the cache. `BoundsSlotsVisited` counts individual slots examined by the latest bounds check. A second read at the same time visits none.

Run `dotnet run -c Release benchmarks/particle-occupancy.cs` to measure one spawn at 1%, 10% and full occupancy. Add `-- --desktop artifacts/particles` to measure instance copies and staging bytes and compare sparse uploads with full replacements pixel for pixel.

## Run many emitters

`ParticleSet` holds concurrent emitters under one budget of particle slots:

```csharp
var particles = new ParticleSet(budget: 40_000);

// On an event. Returns null, and counts a rejection, when the effect's pool does not fit.
particles.Start(Sparks, seed, point, seconds);

// In Draw.
particles.Advance(seconds);
particles.Draw(scene);
```

`Advance` releases emitters that have finished and keeps their pools, up to the budget, for the next emitter of the same capacity. `Emitters`, `Alive(seconds)`, `Reserved`, `Pooled`, `Reused`, `Rejected` and `Released` report what the set holds. Do not draw an emitter after the set released it: its pool may belong to a new emitter.

## A cheaper review path

`Detail` keeps a fraction of the particles. `new ParticleEmitter(effect, seed, position, start, detail: .25f)` or `ParticleSet.Detail = .25f` keeps the same quarter of the particles for every seed, shrinks each pool to a quarter, uploads a quarter of the data and raises each kept particle's opacity, as `1 - (1 - opacity)^(1 / detail)`, so the coverage stays close. Positions of the kept particles do not change. Use it for long review captures, agent inspection or low quality tiers.

`ParticleEmitter.Sample(slot, seconds)` and `Particles(seconds)` evaluate the same model on the CPU: position, velocity, size, color, opacity and age of each live particle, without a GPU.

## Define effects as data

The same settings load from JSON. List effect files under `particles` in `Art/prepare.json`, and `mantis prepare` validates them and copies them into the manifest:

```json
{
  "particles": { "dust": "dust.json" },
  "license": "Original effects by the project authors"
}
```

```json
{
  "capacity": 300, "bursts": [{ "time": 0, "count": 160 }, { "time": 0.9, "count": 140 }],
  "lifetime": [2, 3], "shape": "box", "shapeSize": [0.5, 0.1, 0.3],
  "spread": 1.2, "speed": [1, 2.4], "gravity": [0, -2.5, 0], "drag": 1.2,
  "size": [0.18, 0.3], "opacity": [0.9, 0.8, 0.6, 0],
  "startColor": [0.85, 0.7, 0.5], "endColor": [0.5, 0.42, 0.3],
  "look": "accumulate", "softDistance": 0.2,
  "collision": { "normal": [0, 1, 0], "offset": 0, "kill": true }
}
```

```csharp
var dust = Assets.Load(typeof(ProjectGame).Assembly).Particles("dust");
```

`ParticleEffect.Parse(json)` and `ParticleEffect.Load(stream)` read the same form, and `ToJson()` writes it. Unknown settings and invalid values are errors that name the setting. Ranges take one number or `[min, max]`. Curves take one number, `[start, end]` for a straight line, or four keys. Colors and `shapeSize` take one number or three.

| Setting | Meaning | Default |
| --- | --- | --- |
| `capacity` | Particles alive at once, 1 to 65,536. A new particle replaces the oldest when the pool is full. | 256 |
| `rate` | Continuous spawns per second | 0 |
| `duration` | Seconds of continuous spawning. Zero spawns until `Stop`. | 0 |
| `bursts` | Up to 64 `{ "time", "count" }` releases after the start | none |
| `lifetime` | Seconds each particle lives, 0.001 to 3600 | 1 |
| `shape`, `shapeSize` | `point`, `sphere` (radius X), `box` (half extents) or `disc` (horizontal, radius X) | point |
| `direction`, `spread` | Center and half angle in radians of the launch cone, uniform over its solid angle | up, 0 |
| `speed` | Launch speed in units per second | 1 |
| `gravity` | Acceleration in units per second squared | [0, -9.81, 0] |
| `drag` | Linear drag per second towards the wind, 0 to 100. Zero ignores the wind. | 0 |
| `size`, `sizeCurve` | Width in world units, and its multiplier over the life | 0.1, 1 |
| `opacity` | Opacity over the life, 0 to 1 | [1, 1, 1, 0] |
| `startColor`, `endColor` | Linear colors mixed over the life. End channels go up to 16. | white |
| `look` | `glow`, `lit`, `accumulate`, `puff` or `haze` | glow |
| `softDistance` | Fade near opaque geometry in world units, as [soft edges](render-graph.md#soften-transparent-edges) | 0 |
| `stretch` | Seconds of motion a particle stretches along as seen from the eye, up to four widths | 0 |
| `heat` | How hot a puff burns over the life, 0 (smoke) to 1 (white-hot) | 0 |
| `heatColor` | Linear light of the hottest gas, 0 to 1000 | 3.6 |
| `erosion` | How far a puff has worn into wisps at the end of its life, 0 to 1 | 0.6 |
| `billows` | Lumps across a puff or ripples across haze, 0.25 to 8 | 2 |
| `translucency` | How freely light passes through a puff, 0 (soot) to 1 (steam) | 0.4 |
| `bend` | Largest shift of the world behind haze, as a fraction of the particle's size, 0 to 1 | 0.1 |
| `collision` | `{ "normal", "offset", "restitution", "friction", "kill" }`, a plane `dot(normal, p) = offset` | none |

A `license` string is allowed and ignored.

## Motion

Each particle starts at the emitter plus an offset in the shape, with a velocity in the cone. It then follows linear drag towards the wind: `dv/dt = gravity - drag × (v - wind)`. With drag `k` and acceleration `a = gravity + k × wind`, the position after `t` seconds is `p0 + v0 E + a F` with `E = (1 - e^(-kt)) / k` and `F = (t - E) / k`. Without drag that is ordinary ballistic motion. Particles settle at `wind + gravity / drag`: rising smoke uses an upward `gravity` and some drag.

A collision plane is solved once on the CPU when the particle spawns. A particle that starts in front of the plane bounces once at its first contact, keeping `restitution` of its normal speed and `1 - friction` of its speed along the plane, then slides along the plane for the rest of its life. With `kill` it dies at the contact instead. The plane is in world coordinates. Particles do not collide with other geometry or with each other.

## Looks

- **Glow** draws soft round discs in the transparent pass that emit their color. In an HDR scene, colors above 1 bloom.
- **Lit** draws the same discs lit by the sun, local lights and the environment, with a rounded normal so they shade like small puffs.
- **Puff** draws balls of noisy, lit gas with thickness, for [smoke and fire](fire-and-smoke.md#make-your-own). To move the puffs from your own simulation, use a [`PuffField`](fire-and-smoke.md#place-the-puffs-yourself).
- **Haze** bends the opaque world behind it, for [hot air](fire-and-smoke.md#make-your-own). It draws before other transparent layers when you call `Scene.SortTransparent`.
- **Accumulate** splats into the [accumulation layer](accumulation.md) instead. Each particle adds its color times its opacity to RGB and its opacity to alpha, weighted by the footprint. The scene needs a resolve function, for example:

```glsl
void resolve(inout vec4 color, ResolveInput i) {
    float a = 1. - exp(-1.6 * i.layer.a);
    color = vec4(i.layer.rgb / max(i.layer.a, 1e-4) * a, a);
}
```

Puffs draw from the farthest to the nearest. The other particles of one emitter are not sorted: soft discs hide most of the order, and in the accumulation layer it never matters. `SoftDistance` fades particles where they meet the ground or a wall.

## Limits

- One emitter is one draw of `Capacity` quads. Dead and unborn slots collapse to a point and cost only their vertices.
- The pool's instance array uploads whenever a particle spawns, 80 bytes per slot. Choose capacities close to the particles alive at once, or use `Detail`.
- Wind, gravity and the collision plane are fixed for each particle at its spawn. A gust affects particles spawned after it.
- Times are single-precision seconds. Keep the scene clock within a few hours of zero, or restart it between levels.
- The particle program is prepared ahead of time and embedded in `Mantis.Rendering`, so projects need no shader compilers. Maintainers regenerate it with `dotnet run tools/particle-shaders.cs` after editing the GLSL in [Particles](../src/Mantis.Rendering/Particles).

## Verify

[Unit tests](../tests/Mantis.Tests/ParticleTests.cs) cover seeded spawning across step sizes, seeks, pool limits and replacement, finishing, the CPU model against the closed form, bounces and kills, conservative bounds, detail, moving emitters, curves, JSON, budgets and pool reuse, and preparation. The [render check](../tests/particles-smoke.cs) draws sparks, lit smoke, accumulated dust and sliding pebbles on the desktop over software Vulkan and in Chromium's WebGPU, once moved by the GPU program and once frozen where the CPU puts them, and requires the frames to agree. It then starts 72 emitters through one set at full detail and at a quarter, records particle counts, uploads and rejections, and checks that every emitter is released and pools are reused. Run it from the repository root after a Release build with `dotnet run tests/particles-smoke.cs -- --out artifacts/particles-review`. It needs glslang and naga for the test's resolve function.
