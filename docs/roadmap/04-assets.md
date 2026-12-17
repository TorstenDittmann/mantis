# Assets, animation and rendering

[Roadmap](../roadmap.md) · [Runtime formats](../assets.md) · [Preparation](../preparation.md) · [Skeletal animation](../animation.md)

**Goal.** Prepare the same game content reproducibly, inspect it without a GPU and render it consistently on both hosts.

## Checklist

- [x] `ART-01` Load PNG, OBJ, VOX and static GLB assets via the manifest API. Reject unsupported resources with file context. [Asset tests](../../tests/Mantis.Tests/AssetTests.cs), [VOX tests](../../tests/Mantis.Tests/CinematicTests.cs) and [GLB tests](../../tests/Mantis.Tests/AssetGlbTests.cs)
- [x] `ART-02` Prepare a padded atlas, sprite coordinates, tint materials and licensed model dependencies. Reuse unchanged textures and protect hand-edited output. [Preparation regressions](../../tests/Mantis.Tests/AssetPrepTests.cs)
- [x] `ART-03` Import a GLB joint palette and inverse binds, resolve parents independently of file order and validate animation accessors. [Rig tests](../../tests/Mantis.Tests/AssetRigTests.cs)
- [x] `ART-04` Sample step, linear and cubic tracks. Blend local transforms, calculate deformed bounds and reuse buffers after warmup. [Skinning tests](../../tests/Mantis.Tests/SkinningTests.cs)
- [x] `ART-05` Upload changed vertices once while preserving shared indices across poses and unchanged frames. [SDL and WebGL geometry probe](../../tests/geometry-smoke.py)
- [x] `ART-06` Compare a real animated model in SDL and WebGL across three poses, replay rewind and a fresh render. [Pelagic comparison](../../tests/pelagic-smoke.py)
- [x] `ART-07` Expose comparable quality settings and pass timings. Report simulation, CPU submission and available GPU timings separately. Label unavailable measurements. [Presets and timings](../render-profiling.md), [native report](../../tests/commands-smoke.py), [WebGL report](../../tests/command-web-smoke.py) and [timer lifecycle](../../tests/gpu-timer.mjs)
- [ ] `ART-08` Capture fixed views with those settings on supported hardware. Compare to reviewed references and record tolerances with the driver and device.

## Compare a capture

Collect [desktop reference bundles](../hardware-references.md) with a device record, tolerance and review hash. Use [render profiles](../render-profiling.md) to pin the preset and report actual samples and shadow resolution. Keep software verification separate from reviewed hardware captures. For ART-08, record adapter, OS, driver, output size, tick, gameplay state, exposure and an explicit tolerance alongside each reference.

## What to preserve

Keep the prepared format explicit. The runtime currently accepts a single skinned mesh, four influences per vertex and one texture atlas. Preserve static imports while extending the format. Use [Pelagic](../../samples/Pelagic) to detect stale deformation and [The Crossing](../../samples/Crossing) for lit geometry, shadows and static GLB regression coverage.
