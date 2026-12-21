**Hidden windows skip the world; startup is split into measured phases**

Roadmap: [#131](https://github.com/TorstenDittmann/mantis/issues/131) (skip world encoding and pacing samples without a drawable), [#132](https://github.com/TorstenDittmann/mantis/issues/132) (cold and warm startup through the first usable present).

**#131.** `GpuHost.Draw` used to record the whole world, find no window image, skip only the blit, submit and feed the interval to dynamic resolution and adaptive multisampling. Now the first frame without an image marks the window lost. Later frames wait 16 ms, doubling to 100 ms, ask the surface again and return without encoding or submitting anything. A probe that finds an image draws into that image. Captures, kept pixels and motion or resident-count readbacks still draw in full. Only shown frames are pacing samples; the first frame after a loss is not, and a gap over 250 ms restarts both controllers. `GpuHost.Presentation` counts presented, missed and skipped frames, submissions, draw calls in shown and hidden frames and the restore time; `GpuHost.SurfaceStub` (`Api.SetGPUSwapchainStub`) simulates a zero-sized drawable, a timeout or occlusion. See [dynamic resolution](../dynamic-resolution.md#hidden-windows).

Verification on Lavapipe:

- `dotnet test -c Release --filter PresentTrackerTests`: 4 passed.
- `dotnet run tests/window-smoke.cs`: each stub skips 8 frames in about 606 ms on X11 and Wayland, still writes a capture while hidden and restores in 101–105 ms.
- `xvfb-run -a dotnet run tests/drawable-loss-measure.cs -- 3` with `VK_DRIVER_FILES` set to Lavapipe: the occluded phase dropped from 744 frames, 297,600 draw calls and 2.49 CPU cores (measured on the parent commit with only the stub added) to 1 submitted frame of 400 draws, 33 skipped probes and 0.007 cores. Both simulated 181 ticks. First restored frame after 107 ms.

Not measured: hardware backends (Metal, Direct3D 12, Vulkan on a GPU), a real minimize or occlusion rather than the stub, and device loss.

**#132.** `GpuHost.Startup` splits process start, device, cache open with warm-up, host, first draw with its first-use compiles, and first frame shown. Pipeline stats add `served`, `unused`, `maxCompileMs`, `slowCompiles`, `pending` and `deferred`, on the desktop and in the browser. `MANTIS_STARTUP_FRAMES=N` ends `mantis play` after N shown frames and reports their median, p95, p99, worst and stalls. `MANTIS_PIPELINE_WARMUP=deferred` and the browser's `pipelineCache: { defer: true }` compile recorded pipelines after the host opens instead of before; eager remains the default. Lavapipe runs of Outpost cold, warm, deferred and uncached are in [the pipeline cache guide](../pipeline-cache.md#measure-startup). They check the counters only.

Next: run the four launches of Outpost at 1920 × 1080 Standard on the Windows and macOS hardware references and in a browser export, then decide on the warm-up policy and close #132. Close #131 after a hardware run of `tests/drawable-loss-measure.cs` and a real minimize.
