**[Issue #126](https://github.com/TorstenDittmann/mantis/issues/126) · Hidden characters send no poses**

A character in `SkinningMode.Gpu` used to upload its joint palette for every changed pose, and a new one was deformed once wherever it stood. The renderer now finds the skins that a pass of the frame can draw before the [uploads](../../src/Mantis.Graphics/Uploads.cs). Only those send a palette and shape weights, get a deformed vertex buffer and go through the [compute pass](../../src/Mantis.Graphics/GpuSkinning.cs). The test makes the same choices as the draws. It covers the camera, each camera view, the live reflection faces drawn in the frame, every sun cascade a batch casts into and the local shadow faces that are redrawn. Scenes with camera views or live reflections used to deform every character. `Prepare` still deforms the whole scene, because its draws ignore visibility.

200 characters of three parts, animated for 240 frames before the camera turns to the hidden ones. Linux, 4 cores, Lavapipe at 320 × 180, two alternating runs per build, times as p50/p95/p99 over frames 20 to 239. Before is main at 9af4162a. A software renderer does not qualify hardware performance.

| Crowd in view | | Before | After |
| --- | --- | ---: | ---: |
| None | Palette bytes per frame | 76,800 | 0 |
| | Parts deformed in the first, later frames | 600, 0 | 0, 0 |
| | Culled parts in the first, later frames | 0, 600 | 600, 600 |
| | Deformed vertex buffers, other geometry | 2,119, 122 KiB | 0, 44 KiB |
| | CPU submission | 2.64/4.92/12.71 ms | 2.53/3.25/4.01 ms |
| | Frame | 8.35/10.69/17.62 ms | 6.97/8.33/10.33 ms |
| A tenth | Palette bytes per frame | 76,800 | 7,680 |
| | Parts deformed in the first, later frames | 600, 60 | 60, 60 |
| | Culled parts in the first, later frames | 0, 540 | 540, 540 |
| | Deformed vertex buffers, other geometry | 2,119, 122 KiB | 212, 52 KiB |
| | CPU submission | 2.86/6.26/7.81 ms | 1.94/4.93/5.80 ms |
| | Frame | 19.66/27.08/31.37 ms | 18.40/26.10/29.68 ms |
| All | Palette bytes per frame | 76,800 | 76,800 |
| | Parts deformed in the first, later frames | 600, 600 | 600, 600 |
| | Culled parts in the first, later frames | 0, 0 | 0, 0 |
| | Deformed vertex buffers, other geometry | 2,119, 122 KiB | 2,119, 122 KiB |
| | CPU submission | 9.11/10.57/12.97 ms | 9.16/10.50/12.94 ms |
| | Frame | 103.86/112.97/145.95 ms | 103.09/109.37/144.83 ms |

The frame that reveals 180 characters at once now also creates their buffers. Its CPU submission rose from 10.7 to 13.1 ms in the crowd of which a tenth was in view. All 18 compared pictures, which are both reveal frames of each crowd and the 12 frames of the new scenario, are identical to those of main.

The [skinning check](../../tests/skinning-smoke.cs) has a new scenario with characters that only the sun, a second camera or a floor mirror can see, and others that appear when the camera turns, they teleport, time jumps or the camera pans. Pictures, palette bytes, deformed parts and motion vectors are checked against the CPU deformation on the desktop and in the browser.

A character has no earlier deformed pose in the frame that reveals it. Its motion vectors then hold the motion of its placement and the camera, not that of its clip. In the pan 519 of 98,304 pixels differ from the CPU path by over a quarter pixel, and the picture does not change. Scenes without camera views or live reflections already worked this way.

```sh
dotnet run tests/skinning-smoke.cs
dotnet run tests/skinning-smoke.cs -- --cohort 200
```

Remaining: frame times on real graphics hardware.
