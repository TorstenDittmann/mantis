**All pages of a phase are culled together**

Part of [#115](https://github.com/TorstenDittmann/mantis/issues/115), after [the draw recording changes](2026-12-22-draw-recording.md). The idea comes from the port of No Man's Village to Mantis, adapted to dissolving detail levels and reach data, which the engine gained since.

- Culling on the GPU ran three kernels per resident page, each with buffers of its own, so every page cost several barriers. Pages of a phase now share one set of buffers in `ResidentLists.cs`, and one dispatch per kernel handles all of them. Pages tested against the depth of the early ones stay in a list of their own.
- A list ends at what one storage binding holds or at 65,535 pages. Another list follows, and an empty one is released.
- `gpuStages`, `gpuOverlaps` and `gpuLoss` have an entry `compute` with the time of culling, skinning and the hierarchical depth. It was not measured before. See [render profiling](../render-profiling.md).

The shared buffers hold copies of the instances and block records, about 80 bytes per resident instance. `residentScratchBytes` includes them.

**Measured** on Lavapipe with four CPU cores, Wilderness at 320 × 240, Standard, two runs each:

| | Before | After |
| --- | ---: | ---: |
| `compute` on the GPU timeline, ms | 88.3, 90.2 | 6.2, 6.1 |

Shadow, depth and opaque times stayed within the spread of the runs, and the draw count is the same. A software renderer pays far more per dispatch than a graphics card. No Man's Village measured 1.14 ms before and 0.31 ms after on an RTX 5050 laptop. That was an older engine, so repeat it on real hardware.
