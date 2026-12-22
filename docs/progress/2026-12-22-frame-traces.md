**Every window records why its slow frames were slow**

Roadmap: [#127](https://github.com/TorstenDittmann/mantis/issues/127), frame pacing traces, and the refresh rate report of [#122](https://github.com/TorstenDittmann/mantis/issues/122). Both stay open until the runs on Metal and Vulkan hardware are recorded.

- `GpuHost.Trace` keeps the last 256 frames and the 17 frames around each of the 8 slowest moments. Each frame has its tick, steps, blend, result, present interval and a time for every phase, with compiles, JIT and garbage collection beside them. Windowed hosts always record, without a GPU readback that waits.
- `--trace FILE.json` on `play`, `benchmark` and `LoopHost` writes the trace, with GPU stage times matched to their own frame and pose changes. `pacing` in the receipts names the slowest frames and the likely cause of each. Pages have `window.mantisFrameTrace()`, and crash reports hold the last 60 frames. See [frame traces](../frame-traces.md).
- `mantis benchmark --windowed` plays a replay in real time in a window. The offscreen benchmark works as before.
- Present times are labelled estimated, because neither wgpu-native nor a page reports when the display showed a frame. `unsupported` lists what a host cannot measure.

| Check | Result |
| --- | --- |
| `dotnet test -c Release` | 1,457 passed, 1 skipped, before the merge with crash reports. The 25 crash and trace tests passed again after it |
| `dotnet run tests/crash-smoke.cs` | Passed |
| `dotnet run tests/frame-trace-smoke.cs` (new, in the visuals workflow) | Three deliberate stalls of 200 to 300 ms in a window on Lavapipe are each blamed on the right phase |
| `dotnet run tests/smooth-motion-smoke.cs -- Outpost`, ticks 1 to 240 on the CPU | 60 Hz: 242 frames, 241 unique poses. 120 Hz: 483 and 483. 144 Hz: 579 and 577. The same final state at every rate |
| `dotnet run tests/project-web-smoke.cs` in Chromium with SwiftShader | Passed, with the page's trace |

Outpost's web export in Chromium with SwiftShader, played from tick 100 for half a second with `tests/refresh-report.cs`. The refreshes are simulated at exact times, so this shows what a page draws at each rate, not how fast a device is:

| Refresh | Ticks | Presented | Unique poses | Repeated | Skipped draws |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 60 Hz | 30 | 31 | 31 | 0 | 0 |
| 120 Hz | 29 | 61 | 61 | 0 | 0 |
| 144 Hz | 29 | 73 | 73 | 0 | 0 |

Next: run Outpost and Threshold in a window on Metal and Vulkan at a documented refresh rate, record the trace's overhead there, and explain the p95 and p99 frames in the issue.
