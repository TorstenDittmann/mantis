**First Light loads the next shot's meshes before a camera cut**

Advances [#118](https://github.com/TorstenDittmann/mantis/issues/118) and follows [the detail levels](2026-12-22-first-light-levels.md), which made the frame at the gorge cut 30 ms longer.

The cut at tick 1620 brought 398 new buffers with 24.6 MB into one frame, and the renderer also ordered their triangles for the vertex cache there. The film now finds what the first frame after a cut shows and submits it a few meshes at a time in the 1.5 seconds before, where the camera cannot see it. The cut frame uploads 2.2 MB in 64 buffers, the same as an ordinary frame of that shot.

Verify with the first command. It fails if the cut at tick 600 or 1620 shows a mesh that the frames before it did not submit, or if a cell draws twice:

```sh
dotnet run -c Release --project samples/FirstLight/Checks -- detail
dotnet run -c Release --project samples/FirstLight/Checks -- verify
```

Both pass. Upload sizes come from a temporary log in `GpuHost.Upload` on Lavapipe at 320x180. The CPU time of the upload at the cut, without shader compiles, fell from about 90 to 5 ms there. Captures at ticks 590 and 1619, at 1080p with standard quality, are identical to main at 4d58a67.

The [benchmark from tick 1500](2026-12-22-first-light-levels.md) still has a slow frame at the cut. It skips the forest shots, so 20 specialized pipelines compile when the overlook first appears. A desktop game keeps compiled pipelines between launches.

Remaining: hardware timing on the M3 Pro. The Mac was busy, so no frame times are claimed here.

Next: time the cut from tick 1500 and from the start of the film.
