**The Wilderness places its plants in the background, 2026-12-22**

Part of [SHOW-03](https://github.com/TorstenDittmann/mantis/issues/313), after the [first version of the scene](2026-12-22-show-03-wilderness.md).

Worker threads now place the plants of new tiles, through [`TerrainFoliage.Background`](../terrain.md#place-plants-on-workers). They start 16 m before a tile comes into reach. For this the firs reach 208 m instead of 224 m, while the ground stays at 224 m, so no more tiles are resident than before. The first frame, captures and seeks wait for all plants.

**CPU time to build a frame** at ticks 5300 to 9400, where 89 tiles load. A cloud container without a GPU, three runs before and three after, in ms:

| Frames | Before | After |
| --- | ---: | ---: |
| Without a new tile, median | 0.3 | 0.3 |
| Without a new tile, p99 | 2.1 | 0.9 to 1.5 |
| Without a new tile, longest | 36 to 59 | 14 to 17 |
| With a new tile, median | 2.0 | 2.0 |

A frame with a new tile still builds the mesh of its ground at once, which is the likely reason for its 2 ms. What causes the longest frames that remain is not known.

Verification: `dotnet run tests/wilderness-smoke.cs` passes headless, on Lavapipe and in Chromium.

Remaining: frame times on real hardware. Next action: tune `Valley.TreeSpacing` with the times from the Mac.
