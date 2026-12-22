**What a forest costs on an M3 Pro**

Part of [#115](https://github.com/TorstenDittmann/mantis/issues/115), for the Wilderness ([#313](https://github.com/TorstenDittmann/mantis/issues/313)). [Ridgeway](../../samples/Ridgeway) was drawn with one feature removed at a time. As shipped it is light, so most runs use a denser test wood: terrain 660 m wide, pines 3 m apart up to 260 m, grass to 75 m, four sun cascades to 120 m, and a camera 3 m above the ground.

MacBook Pro (M3 Pro, 14 GPU cores), macOS 27.2.1, mains power, 1920 × 1080, Standard, render scale 1, 120 Hz display, vsync off. All times are ms. A browser was open and seemed to play video.

- **GPU, window**: mean GPU time of the render passes, ticks 500 to 980, two runs each and three of the test wood.
- **Frame, offscreen**: median frame of ticks 501 to 740, mean of two runs, 14 of the test wood. It adds CPU and GPU, because the benchmark waits for the GPU.
- **Triangles**: all passes at tick 620, counted on Lavapipe.

| Test wood | Triangles | GPU, window | Frame, offscreen |
| --- | ---: | ---: | ---: |
| Complete, 142 triangles per pine | 0.84 M | 4.4 | 10.7 |
| Without pines | 0.47 M | 3.7 | 7.4 |
| Without grass | 0.78 M | 4.2 | 9.4 |
| Without shrubs | 0.81 M | | 9.7 |
| Without all plants | 0.38 M | 1.5 | 6.9 |
| Without ground | 0.47 M | 3.3 | 8.2 |
| Ground without its four materials | 0.84 M | 4.1 | 9.7 |
| Plants cast no shadow | 0.68 M | 4.3 | 10.7 |
| One shadow map instead of four cascades | 0.47 M | 2.8 | 7.6 |
| No wind, still shadows | 0.83 M | | 10.9 |
| Plants without surface and vertex function | 0.84 M | | 10.1 |
| Without impostors | 1.14 M | 5.1 | 10.5 |
| Without any detail levels | 1.62 M | | 11.3 |
| Every pine an impostor | 0.71 M | 4.5 | 9.9 |
| Pines 2 m apart | 1.27 M | 5.6 | 10.6 |
| Pines 4.5 m apart | 0.63 M | | 9.8 |
| Pines 6 m apart | 0.56 M | 4.0 | 9.6 |
| Pines to 130 m | 0.79 M | | 9.7 |
| Grass to 40 m, to 150 m | 0.83 M, 0.90 M | | 10.4, 10.9 |
| Pine shadows to 60 m, to 200 m | 0.78 M, 0.93 M | | 10.5, 10.7 |
| **1,410 triangles per pine** | 1.99 M | 8.1 | 13.9 |
| The same without impostors | 3.82 M | 11.9 | 18.0 |
| The same without any detail levels | 10.52 M | 23.2 | 34.7 |
| Ridgeway as shipped | 0.27 M | 2.0 and 3.0 | 6.4 to 7.7 |

**What costs the most**

1. **Triangles of detailed trees.** Ten times the triangles per pine nearly double the GPU time, even with levels and impostors. Without either it is five times as much. At 3 m spacing the detailed wood is the only one with levels and impostors that misses 120 FPS: p95 is 17 and 19 ms. Without impostors its median is 16.3 ms.
2. **Sun cascades.** Four instead of one add 1.6 ms of GPU time. Most of their triangles are ground, not plants: removing all plant shadows changes little.
3. **Ground.** 1.1 ms of GPU time and 2.5 ms of the offscreen frame.
4. Spacing matters less with cheap pines: 2 m instead of 6 m adds 1.7 ms. Grass costs about 0.2 ms, and its reach, the pines' shadow reach and wind show no clear difference.

In a window every wood of simple pines held a median of 8.33 ms, the display's refresh, with p95 under 10 ms. CPU work per frame was 1.3 to 3.7 ms.

**Limits**

- Repeats differ by up to 0.4 ms of GPU time for the test wood and 1 ms for Ridgeway as shipped. Smaller differences are noise. A GPU with spare time may run at a lower clock, which would make light scenes look dearer than they are.
- The savings do not add up. Removing all plants saves 2.9 ms of GPU time, but pines and grass alone save 0.7 and 0.2. The rest is unexplained.
- Compute passes, such as the culling of plants, are not in the GPU time. They are in the offscreen frame.
- Ridgeway has no ambient occlusion, fog, bloom or temporal anti-aliasing. They come on top.
- Tiles were loaded before the measurement, so streaming is not covered. Browsers and other GPUs were not measured.

**A fault in the offscreen GPU times.** `gpuStages` gave 0.7 to 1.5 ms for the test wood and 1.3 and 2.6 for a wood that takes 11.9 in a window. The offscreen benchmark also counted frames in which Metal had left timestamps out, which the window's trace already drops. Both now use complete frames only. That this explains the whole gap is not confirmed, because the fix has not run on Metal. *Correction, the same day:* in After the Rain no frame on the Mac had every timestamp, so that fix left it without any GPU times. The benchmark now decides per stage, and `gpuLoss` says how often a stage lacked one. On the Mac that brought most stages of After the Rain back, but the last pass of nearly every frame still lacked a valid end. [The Wilderness timings](2026-12-22-wilderness-timings.md) continue from there. The table does not use `gpuStages`. Earlier `gpuStages` from this Mac may be too low as well.

**Reproduce.** Revision [d04f989](https://github.com/TorstenDittmann/mantis/commit/d04f9890e863d0ac714b9df5d3918b0c615f045e) holds the variants, which the next commit removes. In a checkout of it, build `src/Mantis.Cli` in Release and run `bash tools/ridgeway-timing/run.sh OUT`, then `python3 tools/ridgeway-timing/table.py OUT`. It takes 14 minutes.

**Verification.** `dotnet test -c Release` passes with 1,656 tests and 1 skipped. An offscreen benchmark of Ridgeway on Lavapipe still reports all stages. Lavapipe leaves no timestamps out, so it does not exercise the fix.

**Next.** Repeat a few offscreen runs on the Mac with the fix and compare `gpuStages` with the window. Look at cheaper ground in the far cascades.
