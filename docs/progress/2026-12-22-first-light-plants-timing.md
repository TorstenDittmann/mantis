**First Light goes back to one level of detail for each ground cell**

Part of [#118](https://github.com/TorstenDittmann/mantis/issues/118). This takes out [the detail of each plant on the GPU](2026-12-22-first-light-plants.md), which halved the camera triangles but did not make the film faster.

Timed on an M3 Pro at 1920 x 1080, standard quality and scale 1, before (e8a0d1b3) and after (184a9c24) that change, two runs each in the order before, after, after, before:

| ms | Before | After |
| --- | --- | --- |
| Whole film offscreen, p50 | 22.61, 22.67 | 23.05, 23.06 |
| Whole film offscreen, p95 | 29.48, 29.19 | 29.00, 29.09 |
| Opening offscreen, p50 | 23.69, 23.64 | 25.04, 25.03 |
| Opening offscreen, p95 | 30.50, 30.49 | 31.54, 31.01 |
| Window without vsync, mean | 16.36, 16.30 | 16.80, 16.67 |
| Window without vsync, p50 | 16.65, 16.65 | 16.65, 16.65 |
| Window without vsync, p99 | 32.95, 32.95 | 27.70, 26.24 |
| Window, mean GPU time | 18.24, 17.64 | 16.16, 16.06 |

Whole film offscreen, first run of each:

| ms | Before | After |
| --- | --- | --- |
| All GPU stages | 15.89 | 15.78 |
| Depth | 2.06 | 2.07 |
| Occlusion | 1.95 | 1.75 |
| Opaque | 6.23 | 6.87 |
| Opaque, overlap with earlier passes | 3.20 | 0.03 |
| Waiting for the GPU | 17.76 | 18.49 |
| Submission | 3.42 | 3.46 |

The stage times above may be too low. The offscreen benchmark may count frames in which Metal left timestamps out, which [#422](https://github.com/TorstenDittmann/mantis/pull/422) looks into. Frame times and the window's GPU time are not affected. Read the first two points below as likely, not proven.

**What it means**

- The opaque pass no longer starts behind the passes before it. Its own time and its overlap together fell from 9.4 to 6.9 ms, but the part that the frame waits for grew. The vertex work of the camera passes was therefore mostly hidden already, and removing it did not shorten the frame.
- The wait grew by 0.7 ms while the GPU stages stayed the same. `gpuStages` leaves out compute passes, so culling the plants may be that cost. This is not confirmed, and neither is the reason the opaque pass starts later.
- The change also needed about 50 MB more geometry and 73 MB of scratch buffers.
- The window had fewer long frames with the change. Its frame times still sit on multiples of the 120 Hz refresh with vsync off, so it hides small differences.

Fewer camera triangles alone will not close the gap to 16.67 and 8.33 ms on this machine.

**Verification**

```sh
git diff e8a0d1b3 -- samples/FirstLight
dotnet run -c Release --project samples/FirstLight/Checks -- detail
```

The first prints nothing, so the film matches the version that was timed as before.

**Next action**

Time the shading of the opaque pass, for example at half the render scale and with the ambient light, shadows or detail textures off. Time compute passes in `gpuStages` too, so a change like this shows its whole cost.
