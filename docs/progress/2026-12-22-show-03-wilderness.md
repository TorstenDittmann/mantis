**The Wilderness: a forest, a clearing and a ridge on streamed ground, 2026-12-22**

Part of [SHOW-03](https://github.com/TorstenDittmann/mantis/issues/313).

[The Wilderness](../../samples/Wilderness/README.md) is a new sample. One recorded walk of 845 m leads through dense fir forest and a clearing with tall grass to a cairn on a mountain ridge, and back the same way. It joins streamed terrain, ground materials, foliage with detail levels and impostors, wind, plants that give way, shadow cascades and mist in one scene. The engine is unchanged.

- The valley, the trail and all plants are functions of the position. The trees, ferns, stones and ground pictures are CC0 scans, and [ASSETS.md](../../samples/Wilderness/ASSETS.md) has the commands that rebuild them.
- Six fixed cameras are bookmarks for comparing pictures. [tools/routes/wilderness.json](../../tools/routes/wilderness.json) is the route check.
- [tests/wilderness-smoke.cs](../../tests/wilderness-smoke.cs) runs headless and in the `scenes` shard of the visual checks.

**Streaming on the walk.** Ground is resident within 224 m. The walk loads 394 tiles and evicts as many. At most 186 are resident and at most 4 wait. The trailhead is evicted at tick 9356, restored at 14886 and has the same ground and trees as before. A tick that loads a tile takes 0.8 ms of simulation at the median and 1.7 ms at most in a warm run in a cloud container, against 0.06 ms for other ticks. This leaves out drawing.

**Triangles.** At Standard, counted on Lavapipe: 1.4 million in the forest and 1.1 million in the clearing at 720p. A frame that redraws the farthest shadow map takes 2.3 million in the clearing at 720p and 2.2 million on the climb at 1080p. The climb took 4.4 million at 720p before the distant shadows got a simpler tree.

**Engine work it takes in.** Trees and ground [blend between their detail levels](2026-12-22-land-04-pop-in.md). The sample does not use [detail streaming](2026-12-22-detail-streaming.md) yet: all plants share a few small meshes that some plant near the camera always needs, so there is little to unload.

**Findings**

- Contact shadows draw rows of dark copies beside thin blades of grass. The sample turns them off.
- `mantis audit` stops at its work limit in a scene with this many plants and exits with 1. The test accepts only that one issue.

**Verification**

```sh
dotnet run tests/wilderness-smoke.cs
dotnet run tests/smooth-motion-smoke.cs -- Wilderness
dotnet run tools/roadmap.cs -- --check
```

All pass on Linux with Lavapipe and headless Chromium.

**Remaining.** Nothing was timed on real hardware, so frame times, streaming hitches and memory there are open, and so is a review of the look. The mountains beyond the loaded ground are plain, and an interpreted build in the browser takes minutes to start.

*Later the same day:* [it was timed on an M3 Pro](2026-12-22-wilderness-timings.md).

**Next.** Run the route check on the Mac, and tune `Valley.TreeSpacing` with the measured times.
