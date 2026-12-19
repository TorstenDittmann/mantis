# Environments and visual effects

[Roadmap](../roadmap.md#high-end-3d) · [Worlds](03-worlds.md) · [Lighting](07-rendering.md) · [Showcases](11-showcases.md)

**Goal.** Build an outdoor scene whose terrain, vegetation, sky, water and effects respond to the same world conditions. Preserve gameplay state and event order when presentation quality changes or rendering is disabled.

## Terrain and vegetation

- [ ] `ENV-01` Generate seeded heightmap terrain alongside editable voxels. Traverse seams between tiles and detail levels, deform the surface, evict it and return. Compare visible edges, saved changes, collision and navigation.
- [ ] `LAND-01` Blend terrain materials by height, slope and masks. Cut roads, paths and riverbeds across chunk boundaries. Check texture scale, transitions and collision at close range and from a distant camera.
- [ ] `LAND-02` Scatter grass, shrubs and trees using seeded density and exclusion masks. Instance and cull foliage on the GPU. Compare placement, draw counts, shadow cost and peak memory along a forest route.
- [ ] `LAND-03` Drive grass and tree motion with coherent wind, local character interaction and seasonal variation. Check contact, recovery, shadow movement and distant transitions on a repeatable gust.

## Atmosphere and weather

- [ ] `ENV-02` Drive a physically based sky, atmospheric scattering, sun, moon and day-night cycle from explicit time and weather inputs. Capture dawn, noon, dusk and night and compare sky, lighting, exposure and shadow direction after a seek.
- [x] `SKY-01` Render moving volumetric clouds and cloud shadows, illuminated fog, smoke and light shafts. Cross a sunlit doorway in fog and verify occlusion, temporal stability and cost at each quality tier. [Atmosphere guide](../atmosphere.md), [unit tests](../../tests/Mantis.Tests/AtmosphereTests.cs) and [desktop and browser doorway reference, motion and tier costs](../../tests/atmosphere-smoke.cs). Costs were measured on software renderers only.
- [x] `SKY-02` Transition through rain, thunderstorms, lightning and snow. Verify surface wetness, puddles, snow accumulation and drying or melting under cover and in open air. Check replay timing against wind and sound events. [Weather guide](../weather.md), [timeline, shelter and replay tests](../../tests/Mantis.Tests/WeatherTests.cs) and [desktop and browser yard check](../../tests/weather-smoke.cs). Costs were measured on software renderers only.

## Water

[First Light](../../samples/FirstLight#water-and-spray) demonstrates rock deflection, breaking waves and foam at a plunge pool on the standard desktop and browser hosts. The sample uses fixed terrain and a steady current. The shared engine, underwater and interactive checks below remain open.

- [ ] `ENV-03` Render rivers and oceans with current, waves, reflection, refraction and shoreline foam. Cross the waterline and inspect underwater visibility, caustics and shore intersections at low and high tide.
- [ ] `WATER-01` Couple buoyancy and interactive ripples to a shared water surface. Compare a floating crate, a moving boat and a splash across frame rates. Verify the same gameplay trajectory in a headless run.

## Reusable effects

- [x] `VFX-01` Author reusable particle emitters from C# and data, with seeded spawning, lifetime curves, wind, GPU simulation, collisions and bounded pools. Stress concurrent emitters, record particle counts and verify cleanup and a cheaper review path. [Particle guide](../particles.md), [unit tests](../../tests/Mantis.Tests/ParticleTests.cs) and [desktop and browser GPU-against-CPU, stress, cleanup and review check](../../tests/particles-smoke.cs). Measured on software renderers only.
- [ ] `VFX-02` Ship reusable fire, smoke, explosions, sparks, embers, dust and atmospheric particles. Inspect volumetric lighting, depth intersections and heat haze against bright and dark backgrounds.
- [ ] `VFX-03` Combine trails, ribbons, projectile impacts, decals, debris and distortion from a recorded event. Replay a wall impact before, during and after destruction and verify that a seek or camera cut never duplicates the event.

Start with [The Crossing](../../samples/Crossing). Recreate one smoke burst through the reusable emitter API and use the existing breach tick as a timing reference. Let gameplay own damaging impacts and collision. Reconstruct cosmetic effects from recorded events with a documented warmup window where necessary.
