**First Light loads meshes before a camera cut and bakes its sky light once**

Advances [#118](https://github.com/TorstenDittmann/mantis/issues/118) and follows [the detail levels](2026-12-22-first-light-levels.md), which made the frame at the gorge cut 30 ms longer.

The cut at tick 1620 brought 398 new buffers with 24.6 MB into one frame, and the renderer also ordered their triangles for the vertex cache there. The film now finds what the first frame after a cut shows and submits it a few meshes at a time in the 1.5 seconds before, where the camera cannot see it. The cut frame uploads 2.2 MB in 64 buffers, the same as an ordinary frame of that shot.

Eight other frames took about 80 ms each, between ticks 1181 and 1640. The film baked its environment map again at each of eight steps of the sunrise. Only the sky's color changes, so it now bakes one map at load and scales it with the new `EnvironmentMap.Tinted`.

Verify the cuts with `detail`. It fails if the cut at tick 600 or 1620 shows a mesh that the frames before it did not submit, or if a cell draws twice:

```sh
dotnet run -c Release --project samples/FirstLight/Checks -- detail
dotnet run -c Release --project samples/FirstLight/Checks -- verify
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~EnvironmentMap"
```

All pass. Captures at 1080p with standard quality match the version before each change: identical at ticks 590 and 1619 for the cuts, and within 1 of 255 at ticks 1300 and 1740 for the light. Upload sizes come from a temporary log in `GpuHost.Upload` on Lavapipe.

Timed on the M3 Pro at 1080p, main at 4d58a67 against the loading change alone at e4f6d7c:

| ms | main | new |
|---|---|---|
| Gorge cut, whole film (one run each) | 71.7 | 39.6 |
| Forest cut, whole film (one run each) | 53.7 | 30.4 |
| Worst frame from tick 1500 (three runs each) | 166 | 127 |
| p95 from tick 1500 (three runs each) | 38.4 | 40.5 |

The p95 rise did not repeat over a longer window from tick 1250, where runs of one version differ by more than the two versions do. Loading over 3 or 5 seconds instead of 1.5 did not shorten the cut further. The run from tick 1500 skips the forest shots, so it also compiles 20 pipelines at the cut that the whole film has compiled before.

Remaining: the light change is not timed on hardware yet, and browser timings are open.
