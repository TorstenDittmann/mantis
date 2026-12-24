# High-end 3D plan

**Long-term objective.** Make it practical for a small team working through C#, the CLI and MCP to create games with AAA-quality 3D visuals. Start with [The Courtyard](#the-courtyard), a small playable European square. Make the same materials, lighting and animation tools work across all seven showcases.

| Priority | Work | First evidence |
| --- | --- | --- |
| Critical | [Rendering foundations](#first-playable-courtyard) and [production tools](#3d-asset-production-and-agent-tools) | Import a detailed door, inspect PBR materials, light the courtyard and profile the frame. |
| High | [Lighting and shadows](#materials-lighting-and-shadows), [post-processing](#image-quality-in-motion) and [dense worlds](#dense-worlds) | Capture stable shadows and reflections in motion. Stream a district without losing detail or exceeding memory budgets. |
| High | [Terrain, weather and VFX](#environments-and-visual-effects) and [characters, physics, AI, audio and cinematics](#characters-physics-and-gameplay-systems) | Traverse changing terrain, animate a character and capture the response to destruction. |
| Medium | [Advanced water](#water) | Cross the waterline and replay a boat in waves. |
| Research | [Virtualized geometry, ray tracing and temporal reconstruction](#long-term-experiments) | Compare each prototype against the established renderer on the same hardware. |

## Quality tiers

These are proposed profiles and performance targets. Measure both image quality and frame times on agreed reference devices before claiming support.

| Tier | Intended use | Visual budget | Target |
| --- | --- | --- | --- |
| Review | Browser exports and agent iteration | Simplified lighting, basic shadows, environment reflections, limited volumetrics and reduced geometry | Measure startup, transfer size and time to a usable preview. |
| Standard | Gaming PCs | Full PBR, baked and dynamic lights, cascaded shadows, probes, screen-space reflections, moderate volumetrics and full scene detail | Native 1080p at 120 FPS, p95 ≤ 8.33 ms |
| Cinematic | High-end hardware | Advanced materials, dynamic global illumination, detailed shadows, dense volumetrics, maximum geometry detail and optional ray tracing | 1440p output at 60 FPS, p95 ≤ 16.67 ms. Report internal resolution. |

Keep CPU-only simulation independent of all three profiles. A browser preview can use explicit visual fallbacks while native rendering evolves. Compare gameplay outcomes across hosts, and compare each tier’s images against its own references. Software rendering can validate visual behavior. Performance qualification needs physical GPUs.

The items are GitHub issues labelled `track: high-end 3d` in the [Mantis roadmap project](https://github.com/users/TorstenDittmann/projects/2). This page keeps each area's goal and guidance.

## Areas

### High-end 3D rendering

**Goal.** A material authored once looks convincing in sunlight, rain and a dim interior. A player can move continuously between those conditions without distracting flicker, missing shadows or stalls.

The [scene](../src/Mantis.Rendering/Scene.cs) supports a shared atlas and [independent surface maps](surface-maps.md). The [lighting model](../src/Mantis.Rendering/Lighting.cs) exposes a sun and a flash. [Local lights](local-lights.md) add point and spot sources for PBR meshes. The [lit shader](../src/Mantis.Graphics/Shaders/lit.frag) handles specific surfaces such as wet streets. Keep existing games working as the new path grows. Use `ART-07` and `ART-08` for timing and reference captures.

#### First playable courtyard

Start with a small set of reference objects and a single camera path. Develop these critical capabilities alongside [asset preparation and diagnostics](#3d-asset-production-and-agent-tools). Keep each test reproducible with fixed light positions, exposure, time and material inputs.

Issues: [`GFX-01`](https://github.com/TorstenDittmann/mantis/issues/242) · [`GFX-02`](https://github.com/TorstenDittmann/mantis/issues/243) · [`GFX-03`](https://github.com/TorstenDittmann/mantis/issues/244) · [`GFX-04`](https://github.com/TorstenDittmann/mantis/issues/245) · [`GFX-05`](https://github.com/TorstenDittmann/mantis/issues/246)

#### Materials, lighting and shadows

Issues: [`MAT-01`](https://github.com/TorstenDittmann/mantis/issues/247) · [`MAT-04`](https://github.com/TorstenDittmann/mantis/issues/248) · [`MAT-02`](https://github.com/TorstenDittmann/mantis/issues/249) · [`MAT-03`](https://github.com/TorstenDittmann/mantis/issues/250) · [`LIT-01`](https://github.com/TorstenDittmann/mantis/issues/251) · [`LIT-02`](https://github.com/TorstenDittmann/mantis/issues/252) · [`LIT-03`](https://github.com/TorstenDittmann/mantis/issues/253) · [`LIT-04`](https://github.com/TorstenDittmann/mantis/issues/254)

Start with image-based lighting, then ambient occlusion, baked lightmaps and probes. Reserve dynamic bounce lighting for scenes that need it. [Baked indirect light](baked-light.md) covers lightmaps and probes. Compare [Godot's GI options](https://docs.godotengine.org/en/stable/tutorials/3d/global_illumination/index.html), [Unity's probe volumes](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/probevolumes-concept.html) and [Unreal's Lumen](https://dev.epicgames.com/documentation/unreal-engine/lumen-global-illumination-and-reflections-in-unreal-engine) against the same constraints on edits and moving objects.

#### Image quality in motion

Issues: [`GFX-06`](https://github.com/TorstenDittmann/mantis/issues/255) · [`GFX-07`](https://github.com/TorstenDittmann/mantis/issues/256) · [`POST-01`](https://github.com/TorstenDittmann/mantis/issues/257) · [`POST-02`](https://github.com/TorstenDittmann/mantis/issues/258)

#### Dense worlds

Build on [world visibility and traversal](maintainers.md#worlds-and-physics) checks `WORLD-08` and `WORLD-09`. Use the same camera path with optimizations disabled for the visibility reference.

Issues: [`GFX-08`](https://github.com/TorstenDittmann/mantis/issues/259) · [`SCALE-01`](https://github.com/TorstenDittmann/mantis/issues/260) · [`SCALE-02`](https://github.com/TorstenDittmann/mantis/issues/261) · [`SCALE-03`](https://github.com/TorstenDittmann/mantis/issues/262) · [`SCALE-04`](https://github.com/TorstenDittmann/mantis/issues/263)

#### Long-term experiments

Use the same scenes, output resolution and reference devices for baseline and candidate. Publish measured quality, frame time, memory and portability tradeoffs before adopting any approach. Keep a working fallback on unsupported hardware.

Issues: [`NEXT-01`](https://github.com/TorstenDittmann/mantis/issues/264) · [`NEXT-02`](https://github.com/TorstenDittmann/mantis/issues/265) · [`NEXT-03`](https://github.com/TorstenDittmann/mantis/issues/266)

### 3D asset production and agent tools

**Goal.** A developer or agent can bring a detailed scene from Blender into a standalone C# game, optimize it and diagnose visual problems through files, the CLI and MCP. Keep a graphical editor optional. Asset validation and gameplay verification must still run without graphics.

#### Critical workflow

Issues: [`PROD-01`](https://github.com/TorstenDittmann/mantis/issues/267) · [`PROD-02`](https://github.com/TorstenDittmann/mantis/issues/268)

#### Import and optimization

Issues: [`IMPORT-01`](https://github.com/TorstenDittmann/mantis/issues/269) · [`IMPORT-02`](https://github.com/TorstenDittmann/mantis/issues/270) · [`IMPORT-03`](https://github.com/TorstenDittmann/mantis/issues/271) · [`IMPORT-04`](https://github.com/TorstenDittmann/mantis/issues/272) · [`IMPORT-05`](https://github.com/TorstenDittmann/mantis/issues/273) · [`IMPORT-06`](https://github.com/TorstenDittmann/mantis/issues/274)

#### Review and debugging

Issues: [`EDIT-01`](https://github.com/TorstenDittmann/mantis/issues/275) · [`EDIT-02`](https://github.com/TorstenDittmann/mantis/issues/276) · [`EDIT-03`](https://github.com/TorstenDittmann/mantis/issues/277) · [`EDIT-04`](https://github.com/TorstenDittmann/mantis/issues/278) · [`EDIT-05`](https://github.com/TorstenDittmann/mantis/issues/279)

[Route checks](route-checks.md) record a showcase route at two revisions on one device and name the first changed frame and debug channel, or the first render stage that grew, keeping both hardware records with the comparison.

#### Proposed command workflow

These examples describe future CLI and equivalent structured MCP operations. The [current agent guide](agents.md) lists the interfaces available today. Use [frame profiling](render-profiling.md#inspect-one-frame) to inspect a submitted frame through the CLI or MCP.

```sh
mantis import abandoned-house.glb
mantis optimize abandoned-house
mantis inspect materials
mantis generate-lods
mantis capture --material-preview weathered-brick
mantis capture --pass indirect
mantis inspect visibility
mantis profile gpu
```

Start with a small courtyard door containing glass, painted timber and a brass handle. Change only the brass roughness map. An agent should be able to explain the rebuild, inspect the changed pixels and prove the door still opens on the same tick.

### Environments and visual effects

**Goal.** Build an outdoor scene whose terrain, vegetation, sky, water and effects respond to the same world conditions. Preserve gameplay state and event order when presentation quality changes or rendering is disabled.

#### Terrain and vegetation

Issues: [`ENV-01`](https://github.com/TorstenDittmann/mantis/issues/280) · [`LAND-01`](https://github.com/TorstenDittmann/mantis/issues/281) · [`LAND-02`](https://github.com/TorstenDittmann/mantis/issues/282) · [`LAND-03`](https://github.com/TorstenDittmann/mantis/issues/283) · [`LAND-04`](https://github.com/TorstenDittmann/mantis/issues/420)

[Ridgeway](../samples/Ridgeway) is the reference for [heightmap terrain](terrain.md). A courier walks over seeded hills, through a cut that the player digs, and finds it unchanged after the ground was evicted. Its road, riverbed and rock faces are [blended materials](terrain.md#blend-ground-materials) that gameplay can read too. Its trees, flowers and grass are [scattered from a seed](terrain.md#scatter-plants), and the courier walks around the trunks. The errand takes a [year](seasons.md), with blossom, falling leaves and snow.

#### Atmosphere and weather

Issues: [`ENV-02`](https://github.com/TorstenDittmann/mantis/issues/284) · [`SKY-01`](https://github.com/TorstenDittmann/mantis/issues/285) · [`SKY-02`](https://github.com/TorstenDittmann/mantis/issues/286) · [`SKY-03`](https://github.com/TorstenDittmann/mantis/issues/544)

[Day and night](day-night.md) covers ENV-02. Its [yard test](../tests/daynight-smoke.cs) seeks between dawn, noon, dusk and night and compares sky, light, exposure and shadow direction with the CPU model.

[Clouds](atmosphere.md#clouds) with depth cover SKY-03. They follow the day, the wind and the storms of the weather timeline, and their shadows match them. The [cloud test](../tests/clouds-smoke.cs) checks noon, sunset and a storm on the desktop and in the browser.

#### Water

[Water](water.md) covers ENV-03, WATER-01 and WATER-02. The [flood test](../tests/flood-smoke.cs) pours a lake through a dam, sinks a boat through a hole and sends in a swimmer, with the same result at every frame rate. [Tidewater](../samples/Tidewater) sends crates down a river into a cove, where the tide lifts a boat and the camera crosses the waterline. Its [test](../tests/water-smoke.cs) compares low and high tide, the view under water, and the tracks of a crate, a boat and a splash across frame rates. [First Light](../samples/FirstLight#water-and-spray) shows breaking waves at a plunge pool with its own shaders.

Issues: [`ENV-03`](https://github.com/TorstenDittmann/mantis/issues/287) · [`WATER-01`](https://github.com/TorstenDittmann/mantis/issues/288) · [`WATER-02`](https://github.com/TorstenDittmann/mantis/issues/541)

#### Reusable effects

Issues: [`VFX-01`](https://github.com/TorstenDittmann/mantis/issues/289) · [`VFX-02`](https://github.com/TorstenDittmann/mantis/issues/290) · [`VFX-03`](https://github.com/TorstenDittmann/mantis/issues/291)

Start with [The Crossing](../samples/Crossing). Recreate one smoke burst through the reusable emitter API and use the existing breach tick as a timing reference. Let gameplay own damaging impacts and collision. Reconstruct cosmetic effects from recorded events with a documented warmup window where necessary.

[Fire, smoke and explosions](fire-and-smoke.md) are ready to use, and [Tinderbox](../samples/Tinderbox) blows up a breakable store with them. The [render check](../tests/vfx-smoke.cs) draws every effect against white and black walls. [Smoke can cast shadows](fire-and-smoke.md#let-smoke-cast-shadows) on the ground and on itself, and lamps [draw shafts in fog](atmosphere.md#lamps-behind-walls). Both cover LIT-05, and [their check](../tests/air-shadows-smoke.cs) compares them with exact rays.

[Impact effects](impacts.md) rebuild a projectile's trail, spark ribbons, particles, a decal, debris, a shock ring and a flash from one recorded event at any time. The Crossing's breach uses them, and the [replay check](../tests/impacts-smoke.cs) seeks and cuts through a wall impact on the desktop and in the browser.

### Characters, physics and gameplay systems

**Goal.** A character can climb, carry equipment, respond to an impact and navigate a changing environment. Test motion and contact in gameplay, close-ups and crowds. Evaluate established open-source physics and navigation libraries against licensing, replay behavior, CPU-only deployment, target support and measured cost.

#### Character animation

Issues: [`ANIM-01`](https://github.com/TorstenDittmann/mantis/issues/292) · [`ANIM-02`](https://github.com/TorstenDittmann/mantis/issues/293) · [`ANIM-03`](https://github.com/TorstenDittmann/mantis/issues/294) · [`ANIM-04`](https://github.com/TorstenDittmann/mantis/issues/295) · [`ANIM-05`](https://github.com/TorstenDittmann/mantis/issues/296) · [`ANIM-06`](https://github.com/TorstenDittmann/mantis/issues/297) · [`ANIM-07`](https://github.com/TorstenDittmann/mantis/issues/298) · [`ANIM-08`](https://github.com/TorstenDittmann/mantis/issues/299) · [`ANIM-09`](https://github.com/TorstenDittmann/mantis/issues/300)

#### Physics and traversal

Issues: [`PHYS-01`](https://github.com/TorstenDittmann/mantis/issues/301) · [`PHYS-02`](https://github.com/TorstenDittmann/mantis/issues/302) · [`PHYS-03`](https://github.com/TorstenDittmann/mantis/issues/303) · [`PHYS-04`](https://github.com/TorstenDittmann/mantis/issues/304) · [`PHYS-05`](https://github.com/TorstenDittmann/mantis/issues/305)

[Keystone](../samples/Keystone) is the reference for [breakable structures](structures.md). A hall holds without one pillar, falls without the second and is the same ruin after its area streams out and back.

[Overland](../samples/Overland) is the reference for [wheeled vehicles](physics.md#drive-a-vehicle). A pickup carries loose crates over mounds, through a riverbed with stones and over a hill. The recorded controls give the same drive at every frame rate.

#### AI, sound and camera direction

Issues: [`AI-01`](https://github.com/TorstenDittmann/mantis/issues/306) · [`AI-02`](https://github.com/TorstenDittmann/mantis/issues/307) · [`AUDIO-01`](https://github.com/TorstenDittmann/mantis/issues/308) · [`CAM-01`](https://github.com/TorstenDittmann/mantis/issues/309) · [`CAM-02`](https://github.com/TorstenDittmann/mantis/issues/310)

Use [Pelagic](../samples/Pelagic) as the small CPU skinning reference. [Drillyard](../samples/Drillyard) exercises [state machines, blend spaces and layers](animation.md#state-machines) on a procedural mannequin and compares them with [motion matching](motion-matching.md) on stops and turns. [Footlight](../samples/Footlight) speaks and emotes in close-up with [morph targets](faces.md). [Scramble](../samples/Scramble) puts [full-body IK and foot placement](animation.md#full-body-ik) on stairs, rubble and a ladder. [Tumble](../samples/Tumble) falls down stairs as a [ragdoll](animation.md#ragdolls) and gets up again. Follow with a licensed humanoid rig and an uneven path for [The Expedition](#showcase-checklist). Preserve headless access to any joint or root transform needed by the simulation.

[Portcullis](../samples/Portcullis) is the reference for the [cinematic timeline](timeline.md). A cutscene takes over from play, can be skipped scene by scene and hands the same game and camera back either way.

[Watchpost](../samples/Watchpost) is the reference for [behavior trees, perception and decision traces](ai.md). A guard hears a noise, loses sight of the intruder behind a wall and resumes its patrol, and `inspect` shows the rule and observations behind each transition on the recorded trace.

[Shortcut](../samples/Shortcut) is the reference for [navigation meshes and crowds](navigation.md). Porters change their route when a wall breaks and again when a gate closes.

[Crosstown](../samples/Crosstown) is the reference for [street traffic](traffic.md). 84 cars and 190 people share a town with signals and crossings, and a car brakes for the courier who steps onto the road.

[The Metropolis](../samples/Metropolis) is the reference for a [crowd in a few draws](animation.md#skin-a-crowd-in-one-draw). A trip leads from a shopping street over a scramble crossing and through the traffic to a view of the skyline, with 150, 1,000 or 3,000 people.

[Castellan](../samples/Castellan) is the reference for [levels from a seed](levels.md). Tiles make a castle wall, a dungeon makes the keep inside it and a town makes the village at its gate. A knight finds the keys and takes the crown of every castle.

[Haymaker](../samples/Haymaker) is the reference for [shake, hit stop, slow motion, easing and random numbers](game-feel.md). One sword cut is shown plain and then with every effect.

[Nightcap](../samples/Nightcap) is the reference for [dialogue, subtitles and translations](dialogue.md). An innkeeper talks in English, German or Japanese, and the player changes the language in the middle of a line.

[Switchback](../samples/Switchback) is the reference for [rewind, instant replays, ghosts and photo mode](rewind.md). In a stunt race the player goes back after a missed jump, watches it again from the trackside and races the best run so far.

[Kerfuffle](../samples/Kerfuffle) is the reference for [split screen](split-screen.md). Four friends race karts through a vegetable garden, each in a view with every effect, and join or leave in the middle of a lap.

[Halves](../samples/Halves) is the reference for [cutting solids](cutting.md). One blade slices fruit, statues and pillars, and the score compares the volumes on both sides.

### Playable 3D showcases

**Goal.** Keep seven original, redistributable scenes as permanent visual and performance regression tests. Each scene should exercise reusable engine APIs, support a repeatable route and let a reviewer take control. Judge the art direction, composition, material detail and motion alongside technical results.

#### The Courtyard

Build a small photorealistic European courtyard first. Start with one doorway, a stone arch, plaster, timber, a brass handle and glass. Place the camera beside the door, under the arch and at the far edge of the square. Use freely redistributable high-quality assets with recorded provenance. Agree on reference images, scene scale, lighting intent and a specific mid-range GPU before qualification.

1. Import the door and wall through `IMPORT-01` and `PROD-01`. Rotate the sun and inspect the approved material swatches with `GFX-02`. Keep the same geometry and cameras for subsequent comparisons.
2. Add HDR exposure, sky lighting, local lanterns, shadows and atmospheric effects with `GFX-03` through `GFX-05`, `LIT-01` and `SKY-01`. Walk from the square through the shaded arch into an interior. Check contact shadows, reflected highlights and readable detail on both sides of the doorway.
3. Record the same route in daylight, at sunset and in rain. Check the wet stone at grazing angles, rain under cover, lamp reflections and distant edges in motion. Retain a dry reference for the same camera and tick.
4. Aim first for native 1080p at 60 FPS on the agreed mid-range GPU, with p95 frame time at or below 16.67 ms. Pin quality and render scale, report cold stalls separately and publish the actual measurements. This intermediate target precedes the broader Standard target.

The [Threshold film](../samples/Threshold) demonstrates the first doorway and a repeatable path through its arch. [Fog and light shafts](atmosphere.md) are available for step 2 and are verified at a [test doorway](../tests/atmosphere-smoke.cs). [Rain, snow and wet surfaces](weather.md) are available for step 3 and are verified in a [test yard](../tests/weather-smoke.cs). [The Courtyard sample](../samples/Courtyard) is the playable square: one recorded route runs in daylight, at sunset, in rain and on dry stone under the same rain light. On an Apple M3 Pro its p95 frame time missed the 16.67 ms target when last measured. Later cuts were accepted by playing, without a new measurement. Its [reference images and clips](courtyard) were approved on 2026-12-22.

#### Showcase checklist

Issues: [`SHOW-01`](https://github.com/TorstenDittmann/mantis/issues/311) · [`SHOW-02`](https://github.com/TorstenDittmann/mantis/issues/312) · [`SHOW-03`](https://github.com/TorstenDittmann/mantis/issues/313) · [`SHOW-04`](https://github.com/TorstenDittmann/mantis/issues/314) · [`SHOW-05`](https://github.com/TorstenDittmann/mantis/issues/315) · [`SHOW-06`](https://github.com/TorstenDittmann/mantis/issues/316) · [`SHOW-07`](https://github.com/TorstenDittmann/mantis/issues/317)

[After the Rain](../samples/AfterTheRain) covers SHOW-02. One recorded walk down a wet street passes eight lanterns after the rain, in rain, in mist and on dry stone. Its [test](../tests/after-rain-smoke.cs) checks moving reflections, the offscreen fallback, wetness, fog and steady shadows. It [misses 60 FPS](../samples/AfterTheRain/README.md#known-limits) at 1080p on an Apple M3 Pro.

[The Wilderness](../samples/Wilderness) is the scene for SHOW-03. One recorded walk leads through forest and a clearing to a mountain ridge and back while the ground loads around it. Its [test](../tests/wilderness-smoke.cs) checks the streaming budget, that the trailhead returns unchanged and that a loading tile does not show. Times on real hardware and a review are open.

[Hush](../samples/Hush) covers SHOW-04 in place of The Workshop. In a dark house, a blind hunter feels the light and hears the steps that the player sees and hears. Its [test](../tests/hush-smoke.cs) checks that a room gets dark when its lamp goes out, 17 rules of the hunt, and that a browser replays the night to the last bit. Times on real hardware are open.

[The Storm](../samples/Storm) is the scene for SHOW-06. A fishing boat passes a pier that lightning sets on fire, and the pier falls into the channel. Its [test](../tests/storm-smoke.cs) checks buoyancy, that thunder arrives as late as its distance asks, and that a repeated strike moves every body the same way. Times on real hardware and a review are open.

#### Evidence for each showcase

- Check in a scene recipe, asset credits, build instructions, seed, input recording, camera bookmarks, time and weather settings. Specify the quality tier, enabled features, fallback behavior and any history warmup needed for a seek.
- Reproduce gameplay without a display. Compare the state and event trace with native play and browser review at the same ticks. Check the actual web export and document visual differences between tiers.
- Review fixed images and motion sequences against approved references per tier. Record tolerances, known artifacts and the reviewer’s decision. Include a fresh render and replay seek. An image match across backends alone cannot establish artistic quality.
- Follow the [performance protocol](testing.md#performance) on named hardware. Archive build, GPU, driver, resolution, render scale, frame-time distribution, first-use stalls, pass costs, peak memory, uploads and download size. Keep the evidence tied to a revision and link it when closing the item. Check in a [route](route-checks.md#describe-a-route) for the scene so each change can be compared with the last good revision frame by frame and pass by pass.
