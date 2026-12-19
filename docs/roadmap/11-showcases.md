# Playable 3D showcases

[Roadmap and quality tiers](../roadmap.md#high-end-3d) · [Rendering](07-rendering.md) · [Production tools](08-production.md) · [Environments](09-environments.md) · [Characters and gameplay](10-characters.md)

**Goal.** Keep seven original, redistributable scenes as permanent visual and performance regression tests. Each scene should exercise reusable engine APIs, support a repeatable route and let a reviewer take control. Judge the art direction, composition, material detail and motion alongside technical results.

## The Courtyard

Build a small photorealistic European courtyard first. Start with one doorway, a stone arch, plaster, timber, a brass handle and glass. Place the camera beside the door, under the arch and at the far edge of the square. Use freely redistributable high-quality assets with recorded provenance. Agree on reference images, scene scale, lighting intent and a specific mid-range GPU before qualification.

1. Import the door and wall through `IMPORT-01` and `PROD-01`. Rotate the sun and inspect the approved material swatches with `GFX-02`. Keep the same geometry and cameras for subsequent comparisons.
2. Add HDR exposure, sky lighting, local lanterns, shadows and atmospheric effects with `GFX-03` through `GFX-05`, `LIT-01` and `SKY-01`. Walk from the square through the shaded arch into an interior. Check contact shadows, reflected highlights and readable detail on both sides of the doorway.
3. Record the same route in daylight, at sunset and in rain. Check the wet stone at grazing angles, rain under cover, lamp reflections and distant edges in motion. Retain a dry reference for the same camera and tick.
4. Aim first for native 1080p at 60 FPS on the agreed mid-range GPU, with p95 frame time at or below 16.67 ms. Pin quality and render scale, report cold stalls separately and publish the actual measurements. This intermediate target precedes the broader Standard target.

The [Threshold film](../../samples/Threshold) demonstrates the first doorway and a repeatable path through its arch. [Fog and light shafts](../atmosphere.md) are available for step 2 and are verified at a [test doorway](../../tests/atmosphere-smoke.cs). [Rain, snow and wet surfaces](../weather.md) are available for step 3 and are verified in a [test yard](../../tests/weather-smoke.cs). The playable square, the recorded rain route and hardware measurements remain open.

## Showcase checklist

- [ ] `SHOW-01` **The Courtyard.** Complete the playable route above in all three conditions. Archive reviewed images, movement sequences, independent headless verification and hardware results against the first target.
- [ ] `SHOW-02` **After the Rain.** Follow a wet cobblestone street at night and pass a row of lanterns. Check moving reflections, offscreen fallback, fog, wetness and local shadow stability with `GFX-07`, `LIT-02` and `SKY-02`.
- [ ] `SHOW-03` **The Wilderness.** Traverse dense forest, a clearing and a mountain ridge, then return. Inspect wind, grass interaction, terrain seams and pop-in. Record streaming hitches and peak residency with `ENV-01`, `LAND-02`, `LAND-03` and `SCALE-03`.
- [ ] `SHOW-04` **The Workshop.** Enter a detailed interior, swing a lamp, move tools and open a wall. Check bounced light, contact, room acoustics and recovery after the edit with `LIT-03`, `LIT-04`, `PHYS-02` and `AUDIO-01`.
- [ ] `SHOW-05` **The Expedition.** Follow a clothed character across uneven ground, a climb and a cinematic close-up. Check contact, cloth, expression, camera continuity and player takeover with `ANIM-05`, `ANIM-06`, `ANIM-08` and `CAM-02`.
- [ ] `SHOW-06` **The Storm.** Pilot a boat through waves, lightning and a collapsing pier. Synchronize thunder, spray, fire and debris. Inspect buoyancy and repeat the destruction with `ENV-03`, `SKY-02`, `PHYS-03` and `VFX-03`.
- [ ] `SHOW-07` **The Metropolis.** Travel from a crowded street through traffic to a skyline view. Sweep crowd and vehicle density. Compare visible geometry, navigation, animated character cost, uploads and worst frames with `GFX-08`, `SCALE-02`, `ANIM-01`, `PHYS-04` and `AI-01`.

## Evidence for each showcase

- Check in a scene recipe, asset credits, build instructions, seed, input recording, camera bookmarks, time and weather settings. Specify the quality tier, enabled features, fallback behavior and any history warmup needed for a seek.
- Reproduce gameplay without a display. Compare the state and event trace with native play and browser review at the same ticks. Check the actual web export and document visual differences between tiers.
- Review fixed images and motion sequences against approved references per tier. Record tolerances, known artifacts and the reviewer’s decision. Include a fresh render and replay seek. An image match across backends alone cannot establish artistic quality.
- Follow the [performance protocol](../testing.md#performance) on named hardware. Archive build, GPU, driver, resolution, render scale, frame-time distribution, first-use stalls, pass costs, peak memory, uploads and download size. Keep the evidence tied to a revision and link it when closing the item.
