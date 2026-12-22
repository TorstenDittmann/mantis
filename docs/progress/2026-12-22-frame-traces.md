**Every window records why its slow frames were slow**

Roadmap: [#127](https://github.com/TorstenDittmann/mantis/issues/127), frame pacing traces, and the refresh rate report of [#122](https://github.com/TorstenDittmann/mantis/issues/122). The runs on Metal and Vulkan hardware are below.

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

**On Metal.** MacBook Pro Mac15,6 (M3 Pro, 14 GPU cores), macOS 27.2.1, mains power, DELL U2724DE at a fixed 120 Hz, 1920 by 1080, Standard. Other programs were running, so the machine was not quiet. Times are the median, p95, p99 and worst frame in milliseconds, the first frame left out:

| Run | Ticks | Presented | Unique poses | Frame ms | GPU ms |
| --- | ---: | ---: | ---: | --- | ---: |
| Outpost offscreen, two runs | 240 | | | 4.84 / 7.16 / 8.33 / 16.85 and 4.35 / 5.76 / 9.28 / 16.27 | 2.99 and 2.86 |
| Outpost in a window, warm cache | 268 | 480 | 480 | 8.33 / 20.91 / 25.68 / 67.97 | 4.17 |
| The same without `--trace`, two runs | 262 and 266 | 480 | not recorded | 8.33 / 20.46 / 25.13 / 29.88 and 8.33 / 20.02 / 25.13 / 25.82 | |
| Outpost capped at 60, vsync off | 247 | 240 | 240 | 16.65 / 16.65 / 16.65 / 113.30 | 5.31 |
| Outpost capped at 120, vsync off | 248 | 480 | 480 | 8.33 / 8.88 / 16.47 / 58.55 | 3.62 |
| Outpost capped at 144, vsync off | 270 | 529 | 529 | 8.24 / 11.28 / 18.36 / 53.55 | 3.60 |
| Threshold in a window | 273 | 480 | 480 | 8.33 / 20.02 / 24.86 / 169.14 | 6.11 |

- **Cold stall, synchronization:** frame 3 is the slowest of almost every windowed run. It waits 35 to 157 ms in `queueWait` for the first submissions to finish. No pipeline compiles in that frame, and what the GPU or driver does meanwhile is not known.
- **Synchronization:** the p95 and p99 frames wait 16 to 38 ms in `acquire` for a window image, two or three refreshes, often about 40 frames apart. The GPU needs 4 to 8 ms for those frames, and simulation, scene and recording stay under 5 ms together. They occur without `--trace` too. With vsync off and a 120 fps cap, p95 falls from about 20 to 9 ms. Whether Mantis, wgpu or the macOS compositor holds the images back is unresolved.
- **144 frames a second:** the 120 Hz display held the capped run to about 119, so this is not a measurement at 144 Hz.
- **Overhead:** about 0.006 ms of CPU time per frame always, and 0.05 to 0.11 ms with `--trace`.
- **Partial GPU times:** a few frames reported only their shadow stage, because Metal left timestamps out. The trace now gives no GPU time for a frame with a missing timestamp. Three other frames had an unusually short opaque stage, which this may not explain. The fix has not run on Metal yet.

**On Vulkan.** Acer Nitro ANV15-52 (i7-13620H, RTX 5050 Laptop GPU, driver 610.91), Windows 11 Pro 10.0.26300, mains power, Mantis at 198aa53. The built-in 1920 by 1080 display runs at 165 Hz, 6.06 ms per refresh, and hangs on the Intel GPU. Every desktop run used Vulkan on the RTX 5050 without being told to. Windows drew 1920 by 1055, because the title bar did not fit. Times as above:

| Run | Ticks | Presented | Unique poses | Frame ms | GPU ms |
| --- | ---: | ---: | ---: | --- | ---: |
| Outpost offscreen | 240 | | | 2.59 / 4.03 / 5.82 / 17.31 | 1.45 |
| Threshold offscreen | 240 | | | 5.28 / 8.24 / 11.78 / 20.14 | 4.25 |
| Outpost in a window, empty Mantis cache | 175 | 480 | 479 | 6.08 / 7.89 / 9.28 / 35.39 | 1.46 |
| Outpost in a window, warm cache, two runs | 174 and 174 | 480 | 480 | 6.02 / 6.63 / 8.79 / 22.29 and 6.08 / 6.42 / 8.06 / 30.10 | 1.46 and 1.45 |
| The same without `--trace` | 176 | 480 | not recorded | 6.08 / 8.33 / 12.16 / 20.18 | |
| Outpost capped at 60, vsync off | 270 | 273 | 272 | 16.65 / 16.65 / 16.65 / 25.47 | 1.40 |
| Outpost capped at 120, vsync off | 240 | 480 | 479 | 8.33 / 8.33 / 8.33 / 26.43 | 1.43 |
| Outpost capped at 144, vsync off | 200 | 480 | 480 | 6.93 / 6.93 / 7.00 / 24.17 | 1.45 |
| Threshold in a window, empty Mantis cache | 176 | 480 | 479 | 6.08 / 6.71 / 7.80 / 48.97 | 4.14 |
| Threshold in a window, warm cache | 176 | 480 | 479 | 6.08 / 6.42 / 9.18 / 43.63 | 3.89 |
| The same without `--trace` | 175 | 480 | not recorded | 6.08 / 6.63 / 9.18 / 36.91 | |

- **Start-up, CPU:** frame 1 is the slowest of every windowed run, at 20 to 49 ms. In the traced runs its time is CPU work in `upload`, `host` and `submit`, with 5.5 to 9.1 ms of JIT and no pipeline compiled. What the rest of it does is unresolved. The Mac's stall in frame 3 did not appear.
- **Synchronization:** with vsync, later slow frames mostly wait in `acquire`, up to 12 ms with `--trace` and twice about 18.5 ms without. They follow no regular distance, and what holds the image back is unresolved here too.
- **CPU:** Threshold has one JIT stall of 9 to 11 ms in `prepare`.
- **144 frames a second:** the cap held, but on a 165 Hz display. No display at 144 Hz was available.
- **Overhead:** about 0.01 ms per frame always, and 0.05 to 0.17 ms with `--trace`. No frame had incomplete GPU stages.
- **Limits:** the NVIDIA driver's own shader cache may have been warm in the runs with an empty Mantis cache. Both traced Threshold windows started soon after high CPU load. Only the frames around the 8 slowest moments are kept, so smaller patterns could be missed.

**In a browser on hardware.** Outpost's web export in Edge 159 on the same laptop. Edge used the Intel GPU, a canvas of 1910 by 698 and the interpreted build, not the ahead-of-time one, so these runs do not compare with the windows above:

| Run | Ticks | Presented | Unique poses | Frame ms |
| --- | ---: | ---: | ---: | --- |
| First load | 270 | 340 | 340 | 12.16 / 23.81 / 35.93 / 2435.20 |
| Second load | 270 | 324 | 324 | 12.30 / 24.33 / 28.93 / 84.70 |

Four of the eight slowest frames of the first load stay unresolved. Some warm loads reported -1 garbage collections for frame 2, because the browser's runtime can count a collection only in its older generation. The trace now never goes below zero.

Next: find out who holds the window images back, by comparing a fullscreen window and a lower frame latency. Repeat the partial GPU time check on Metal, and the pose report on a real 144 Hz display when one is available.
