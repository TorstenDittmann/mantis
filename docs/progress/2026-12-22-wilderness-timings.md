**The Wilderness runs at 21 to 45 FPS on an M3 Pro**

Part of [SHOW-03](https://github.com/TorstenDittmann/mantis/issues/313) and [#115](https://github.com/TorstenDittmann/mantis/issues/115). It includes a repair of the GPU times ([#128](https://github.com/TorstenDittmann/mantis/issues/128)).

MacBook Pro (M3 Pro, 14 GPU cores), macOS 27.2.1, mains power, 1920 × 1080, Standard, render scale 1, in a window with vsync off. Times are ms per frame: median / 95th / 99th percentile, for two runs each. "Before" is revision d305295f. "After" is be84fb98, which places new plants on worker threads ([#431](https://github.com/TorstenDittmann/mantis/pull/431)).

| Place, ticks | Before | After |
| --- | --- | --- |
| Forest, 1500 to 1900 | 44.14 / 48.13 / 77.52, 44.14 / 47.61 / 49.72 | 44.62 / 48.66 / 86.38, 44.14 / 48.13 / 49.19 |
| Ferns, 2300 to 2700 | 47.10 / 48.66 / 56.62, 47.10 / 48.66 / 57.86 | 47.10 / 48.13 / 57.24 twice |
| Clearing, 4300 to 4700 | 41.36 / 42.73 / 66.61, 41.36 / 42.27 / 63.78 | 42.27 / 43.66 / 61.08, 41.81 / 43.19 / 62.42 |
| Climb, 7500 to 7900 | 28.01 / 29.56 / 32.59, 28.01 / 29.56 / 34.41 | 28.01 / 29.89 / 33.30, 28.01 / 29.56 / 32.95 |
| Ridge, 11900 to 12300 | 22.31 / 25.13 / 32.95, 22.31 / 23.55 / 29.56 | 22.55 / 23.81 / 33.30, 22.55 / 24.07 / 30.87 |
| Clearing to climb, 5900 to 9400 | 28.01 / 35.16 / 36.72 twice | 28.31 / 35.16 / 37.11, 28.31 / 35.16 / 36.72 |

The GPU sets the pace: the CPU spends 6 to 8 ms per frame submitting work and then waits. Resident memory peaked at 2.2 to 2.5 GB on the long stretch.

**What could be saved**, median ms

| Change | Forest | Ferns | Climb |
| --- | ---: | ---: | ---: |
| As shipped | 44.1 | 47.1 | 28.0 |
| `Valley.TreeSpacing` 4 m instead of 3.2 | 35.2 and 35.5 | 38.3 | |
| Without `FoliageLayer.Blend` | 36.3 | | 24.3 |

In an offscreen benchmark of the forest and the climb, these stages took the most GPU time: motion 12.6 and 7.4 ms, opaque 11.6 and 7.4, depth 6.9 and 3.9. The motion pass draws all geometry again. `GpuHost.FuseMotion` can [write motion in the depth prepass](../temporal-antialiasing.md) instead. No sample uses it yet, and it was not tried here.

**Pauses.** The clearing stops for 61 to 67 ms at tick 4644 to 4646 and the ferns for about 57 ms at tick 2657 to 2658, before and after #431. About 40 to 47 ms of that is the game's scene code. The cause is unknown. Of the eight slowest frames in each run of the long stretch, most do not fall on a tick that loads ground. They wait for the GPU. A frame of 37 to 39 ms at tick 8335 is no longer among them after #431.

**Limits.** Other apps were open. The short runs after #431 were made about 30 minutes later than those before it, on a quieter machine. The GPU times per frame in the windowed traces were too incomplete to quote.

**The last pass of a frame had no GPU time.** With raw timestamps from the Mac, the last render pass had an end of zero, or one from an older frame, in 98% or more of the frames of After the Rain and the Wilderness and 92% in Ridgeway. The timestamps were read back in the command buffer that wrote them, and [wgpu has a report of the same fault on Metal](https://github.com/gfx-rs/wgpu/issues/11237). The engine now reads them in a second command buffer, submitted after the GPU has finished the frame. Up to eight frames can be on their way instead of four, because results arrive later.

**Verification.** On Lavapipe a benchmark of Ridgeway times all stages with `gpuLoss` 0, as before. Lavapipe never had the fault, so the repair is unproven until it runs on Metal.

**Next.** Run a short offscreen benchmark on the Mac and check that `gpuLoss` of `postProcess` falls from 0.97 to about 0. The first shadow pass of After the Rain never reported an end either, and that may have another cause. In the Wilderness, try `FuseMotion` first.
