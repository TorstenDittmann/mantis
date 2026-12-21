# High-end 3D rendering

[Roadmap and quality tiers](../roadmap.md#high-end-3d) · [Production tools](08-production.md) · [Showcases](11-showcases.md) · [Performance protocol](../testing.md#performance)

**Goal.** A material authored once looks convincing in sunlight, rain and a dim interior. A player can move continuously between those conditions without distracting flicker, missing shadows or stalls.

The [scene](../../src/Mantis.Rendering/Scene.cs) supports a shared atlas and [independent surface maps](../surface-maps.md). The [lighting model](../../src/Mantis.Rendering/Lighting.cs) exposes a sun and a flash. [Local lights](../local-lights.md) add point and spot sources for PBR meshes. The [lit shader](../../src/Mantis.Graphics/Shaders/lit.frag) handles specific surfaces such as wet streets. Keep existing games working as the new path grows. Use `ART-07` and `ART-08` for timing and reference captures.

## First playable courtyard

Start with a small set of reference objects and a single camera path. Develop these critical capabilities alongside [asset preparation and diagnostics](08-production.md). Keep each test reproducible with fixed light positions, exposure, time and material inputs.

Issues: [`GFX-01`](https://github.com/TorstenDittmann/mantis/issues/242) · [`GFX-02`](https://github.com/TorstenDittmann/mantis/issues/243) · [`GFX-03`](https://github.com/TorstenDittmann/mantis/issues/244) · [`GFX-04`](https://github.com/TorstenDittmann/mantis/issues/245) · [`GFX-05`](https://github.com/TorstenDittmann/mantis/issues/246)

## Materials, lighting and shadows

Issues: [`MAT-01`](https://github.com/TorstenDittmann/mantis/issues/247) · [`MAT-04`](https://github.com/TorstenDittmann/mantis/issues/248) · [`MAT-02`](https://github.com/TorstenDittmann/mantis/issues/249) · [`MAT-03`](https://github.com/TorstenDittmann/mantis/issues/250) · [`LIT-01`](https://github.com/TorstenDittmann/mantis/issues/251) · [`LIT-02`](https://github.com/TorstenDittmann/mantis/issues/252) · [`LIT-03`](https://github.com/TorstenDittmann/mantis/issues/253) · [`LIT-04`](https://github.com/TorstenDittmann/mantis/issues/254)

Start with image-based lighting, then ambient occlusion, baked lightmaps and probes. Reserve dynamic bounce lighting for scenes that need it. Compare [Godot's GI options](https://docs.godotengine.org/en/stable/tutorials/3d/global_illumination/index.html), [Unity's probe volumes](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/probevolumes-concept.html) and [Unreal's Lumen](https://dev.epicgames.com/documentation/unreal-engine/lumen-global-illumination-and-reflections-in-unreal-engine) against the same constraints on edits and moving objects.

## Image quality in motion

Issues: [`GFX-06`](https://github.com/TorstenDittmann/mantis/issues/255) · [`GFX-07`](https://github.com/TorstenDittmann/mantis/issues/256) · [`POST-01`](https://github.com/TorstenDittmann/mantis/issues/257) · [`POST-02`](https://github.com/TorstenDittmann/mantis/issues/258)

## Dense worlds

Build on [world visibility and traversal](03-worlds.md) checks `WORLD-08` and `WORLD-09`. Use the same camera path with optimizations disabled for the visibility reference.

Issues: [`GFX-08`](https://github.com/TorstenDittmann/mantis/issues/259) · [`SCALE-01`](https://github.com/TorstenDittmann/mantis/issues/260) · [`SCALE-02`](https://github.com/TorstenDittmann/mantis/issues/261) · [`SCALE-03`](https://github.com/TorstenDittmann/mantis/issues/262) · [`SCALE-04`](https://github.com/TorstenDittmann/mantis/issues/263)

## Long-term experiments

Use the same scenes, output resolution and reference devices for baseline and candidate. Publish measured quality, frame time, memory and portability tradeoffs before adopting any approach. Keep a working fallback on unsupported hardware.

Issues: [`NEXT-01`](https://github.com/TorstenDittmann/mantis/issues/264) · [`NEXT-02`](https://github.com/TorstenDittmann/mantis/issues/265) · [`NEXT-03`](https://github.com/TorstenDittmann/mantis/issues/266)
