# Assets, animation and rendering

[Roadmap](../roadmap.md) · [Runtime formats](../assets.md) · [Preparation](../preparation.md) · [Skeletal animation](../animation.md)

**Goal.** Prepare the same game content reproducibly, inspect it without a GPU and render it consistently on both hosts.

## Issues

[`ART-01`](https://github.com/TorstenDittmann/mantis/issues/216) · [`ART-02`](https://github.com/TorstenDittmann/mantis/issues/217) · [`ART-03`](https://github.com/TorstenDittmann/mantis/issues/218) · [`ART-04`](https://github.com/TorstenDittmann/mantis/issues/219) · [`ART-05`](https://github.com/TorstenDittmann/mantis/issues/220) · [`ART-06`](https://github.com/TorstenDittmann/mantis/issues/221) · [`ART-07`](https://github.com/TorstenDittmann/mantis/issues/222) · [`ART-08`](https://github.com/TorstenDittmann/mantis/issues/223) · [`ART-09`](https://github.com/TorstenDittmann/mantis/issues/224)

## Compare a capture

Collect [desktop reference bundles](../hardware-references.md) with a device record, tolerance and review hash. Use [render profiles](../render-profiling.md) to pin the preset and report actual samples and shadow resolution. Keep software verification separate from reviewed hardware captures. For ART-08, record adapter, OS, driver, output size, tick, gameplay state, exposure and an explicit tolerance alongside each reference.

## What to preserve

Keep the prepared format explicit. The runtime currently accepts a single skinned mesh, four influences per vertex and one texture atlas. Preserve static imports while extending the format. Use [Pelagic](../../samples/Pelagic) to detect stale deformation and [The Crossing](../../samples/Crossing) for lit geometry, shadows and static GLB regression coverage.
