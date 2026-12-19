# High-end 3D rendering

[Roadmap and quality tiers](../roadmap.md#high-end-3d) · [Production tools](08-production.md) · [Showcases](11-showcases.md) · [Performance protocol](../testing.md#performance)

**Goal.** A material authored once looks convincing in sunlight, rain and a dim interior. A player can move continuously between those conditions without distracting flicker, missing shadows or stalls.

The [scene](../../src/Mantis.Rendering/Scene.cs) supports a shared atlas and [independent surface maps](../surface-maps.md). The [lighting model](../../src/Mantis.Rendering/Lighting.cs) exposes a sun and a flash. [Local lights](../local-lights.md) add point and spot sources for PBR meshes. The [lit shader](../../src/Mantis.Graphics/Shaders/lit.frag) handles specific surfaces such as wet streets. Keep existing games working as the new path grows. Use `ART-07` and `ART-08` for timing and reference captures.

## First playable courtyard

Start with a small set of reference objects and a single camera path. Develop these critical capabilities alongside [asset preparation and diagnostics](08-production.md). Keep each test reproducible with fixed light positions, exposure, time and material inputs.

- [x] `GFX-01` Describe passes and their resource dependencies in a render graph. Trace the shadow, opaque, transparent, post-processing and HUD passes. Catch missing inputs and cycles, and verify that resizing or disabling a pass releases unused targets. [Render graph](../render-graph.md), [scheduler tests](../../tests/Mantis.Tests/RenderGraphTests.cs) and [desktop and browser pixel and lifetime checks](../../tests/framegraph-smoke.py)
- [x] `GFX-02` Render physically based materials with base color, metallic, roughness, tangent-space normals, ambient occlusion and emission. Capture a grid of metals, stone and wood under two light directions and compare with a trusted reference. [Material API and reference](../materials.md#verify-the-shader), [per-pixel comparison](../../tests/pbr-smoke.py) and [Foundry](../../samples/Foundry)
- [x] `GFX-03` Decode color textures from sRGB, keep data maps linear and light into a floating-point HDR target. Verify exposure, tone mapping, color grading and output conversion with a gray ramp, bright windows, dark interiors and an unchanged HUD. [Color pipeline](../hdr.md), [cross-host comparison](../../tests/hdr-smoke.py) and [Clerestory](../../samples/Clerestory)
- [x] `GFX-04` Place independently colored point and spot lights alongside the sun. Switch individual courtyard lanterns on and off, move a shadow caster between them and verify direct light, attenuation and shadow coverage. [Light API](../local-lights.md), [cross-host pixel checks](../../tests/local-lights-smoke.py), [caster selection tests](../../tests/Mantis.Tests/LocalLightTests.cs) and [Lamplighter](../../samples/Lamplighter)
- [x] `GFX-05` Use HDR environments for diffuse and roughness-dependent specular image-based lighting. Rotate the environment around a chrome ball and a matte statue. Verify that highlights move and rough surfaces blur reflections. [Environment lighting](../environment-lighting.md), [map tests](../../tests/Mantis.Tests/EnvironmentMapTests.cs), [rotating studio comparison](../../tests/environment-smoke.py) and [Ornithopter](../../samples/Ornithopter)

## Materials, lighting and shadows

- [x] `MAT-01` Let a project define programmable surface shaders, reusable material instances and per-instance overrides. Put patinated copper and polished copper on the same mesh without changing engine shader source or duplicating geometry. [Surface shaders](../surface-shaders.md), [desktop and browser pixel reference](../../tests/surface-smoke.py), [instance tests](../../tests/Mantis.Tests/SurfaceShaderTests.cs) and [Verdigris](../../samples/Verdigris) with its [browser check](../../tests/verdigris-smoke.py)
- [x] `MAT-02` Render masked leaves, layered transparency, glass and refraction in front of opaque and moving geometry. Check ordering, depth and shadow cutouts while crossing a window. [Refraction and ordering](../surface-maps.md#refract-through-glass), [unit tests](../../tests/Mantis.Tests/TransmissionTests.cs), [desktop and browser window check](../../tests/glass-smoke.py) and the [Threshold fanlight](../../samples/Threshold/Game.cs)
- [x] `MAT-03` Project decals for grime, damage, footprints and wet patches. Check seams on corners, surface attachment, fade and eviction, including removal of the underlying wall. [Projected decals](../decals.md), [clipping, fade and eviction tests](../../tests/Mantis.Tests/DecalTests.cs), [desktop and browser corner, fade, attachment, eviction and removal check](../../tests/decals-smoke.py) and [Undercroft](../../samples/Undercroft) with its [browser check](../../tests/undercroft-smoke.py)
- [x] `LIT-01` Stabilize cascaded sun shadows across camera movement. Test soft edges, contact shadows, local shadow budgets, thin geometry and transitions between cascades at noon and sunset. [Sun shadows](../sun-shadows.md), [cascade tests](../../tests/Mantis.Tests/SunShadowTests.cs), [desktop and browser pixel, shimmer and profile checks](../../tests/cascades-smoke.py) and [Meridian](../../samples/Meridian)
- [ ] `LIT-02` Cull local lights by tile or cluster. Run a route past hundreds of visible lights, compare sampled pixels with an uncapped reference and report GPU time, memory, shadow updates and any overflow. Clustered culling for up to 1,024 lights is in place. The [Gaslight route](../../samples/Gaslight) passes 337–854 visible lamps with 24 moving shadow faces, and its [route test](../../tests/light-route-smoke.py) matches an uncapped sum within 3/255 on the desktop and in the browser and reports cluster work, light data and overflow. GPU time on hardware remains: run the route test with `--hardware` on a physical GPU.
- [ ] `LIT-03` Bake indirect light into lightmaps for static surfaces and irradiance probes for movable objects. Walk a character from direct sunlight into a colored room. Check light leaks, bounce color, seams and reproducible incremental rebakes.
- [ ] `LIT-04` Update indirect illumination in changing environments. Breach and restore a wall, measure the delay before the room brightens and darkens, and inspect stale probe data, light leaks and frame cost.

Start with image-based lighting, then ambient occlusion, baked lightmaps and probes. Reserve dynamic bounce lighting for scenes that need it. Compare [Godot's GI options](https://docs.godotengine.org/en/stable/tutorials/3d/global_illumination/index.html), [Unity's probe volumes](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/probevolumes-concept.html) and [Unreal's Lumen](https://dev.epicgames.com/documentation/unreal-engine/lumen-global-illumination-and-reflections-in-unreal-engine) against the same constraints on edits and moving objects.

## Image quality in motion

- [x] `GFX-06` Write motion vectors for the camera, rigid bodies and animated meshes. Verify temporal anti-aliasing on railings and foliage, then test ghosting, newly revealed surfaces and history resets on camera cuts, resizes and replay seeks. [Temporal anti-aliasing](../temporal-antialiasing.md), [jitter and history tests](../../tests/Mantis.Tests/TemporalTests.cs) and [desktop and browser motion, railing, foliage, trail and reset checks](../../tests/temporal-smoke.py)
- [x] `GFX-07` Combine screen-space ambient occlusion, reflection probes and screen-space reflections. Pan past wet stone and windows. Check contact detail, offscreen fallback, disocclusion and probe transitions. [Ambient occlusion and reflections](../reflections.md), [plan, probe and history tests](../../tests/Mantis.Tests/ReflectionTests.cs) and [desktop and browser contact, mirror, fallback, disocclusion, probe blend and pan checks](../../tests/reflections-smoke.py)
- [x] `POST-01` Expose bloom, automatic and manual exposure, color grading, depth of field and motion blur as independently adjustable effects. Record a focus pull and an indoor transition with per-effect timings. Keep menus and HUD sharp. [Post effects](../post-effects.md), [bloom](../hdr.md#bloom), [settings and plan tests](../../tests/Mantis.Tests/PostEffectTests.cs) and [desktop and browser indoor transition, grading, focus pull, motion blur and timing checks](../../tests/effects-smoke.py)
- [ ] `POST-02` Add dynamic resolution with a configurable frame budget and scale limits. Cross an expensive view twice and record scale, response time, image stability and recovery at fixed output resolution.

## Dense worlds

Build on [world visibility and traversal](03-worlds.md) checks `WORLD-08` and `WORLD-09`. Use the same camera path with optimizations disabled for the visibility reference.

- [ ] `GFX-08` Submit visible instances with GPU culling and indirect draws. Compare object IDs, shadow casters, draw counts and CPU submission time against the existing path in a dense district.
- [ ] `SCALE-01` Test hierarchical depth occlusion through doorways, rapid turns, teleports and destruction. Detect any visible object lost to stale depth and measure the work saved.
- [ ] `SCALE-02` Generate mesh levels of detail and hierarchical proxies for groups of distant buildings. Record transitions, silhouette error, shader and shadow costs. Invalidate affected proxies after edits.
- [ ] `SCALE-03` Stream texture mip levels and mesh detail asynchronously within CPU and GPU memory budgets. Test cold loads, cancellation, eviction and a fast return trip. Record fallback duration, peak residency, uploaded bytes and worst frame.
- [ ] `SCALE-04` Precompile shader variants and warm pipeline caches per device. Measure first use of each effect with cold and warm caches and prove that shader or driver changes invalidate stale entries.

## Long-term experiments

Use the same scenes, output resolution and reference devices for baseline and candidate. Publish measured quality, frame time, memory and portability tradeoffs before adopting any approach. Keep a working fallback on unsupported hardware.

- [ ] `NEXT-01` Partition dense scanned meshes into meshlets and prototype virtualized geometry with streamed cluster hierarchies. Compare visible detail, cracks, memory and frame pacing with conventional LOD on The Metropolis.
- [ ] `NEXT-02` Evaluate optional hardware ray tracing for shadows, reflections and indirect light. Measure denoising, geometry update cost after destruction and image quality against the rasterized path.
- [ ] `NEXT-03` Evaluate advanced temporal reconstruction and upscaling at several internal resolutions. Compare moving foliage, particles, silhouettes and UI with native resolution, including ghosting after history resets.
