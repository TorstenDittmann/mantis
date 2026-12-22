**Where the rest of First Light's frame time goes**

Part of #118.

Timed on an M3 Pro over the whole film at 1920 x 1080, standard quality and scale 1, before (9fcf759a) and after (a2b63f09) the cheaper ambient occlusion, two runs each:

| ms | Before | After |
| --- | --- | --- |
| Frame p50 | 24.00, 24.13 | 22.71, 22.76 |
| Frame p95 | 30.83, 30.86 | 28.91, 30.95 |
| GPU occlusion | 4.59, 4.61 | 1.95, 1.99 |
| GPU opaque | 5.23, 5.32 | 6.20, 6.48 |
| All GPU stages | 17.53, 17.62 | 15.84, 16.33 |

**The frame is 6 to 7 ms longer than the GPU stages because the offscreen benchmark does not overlap the two processors.** It waits for the GPU after every frame, so a frame costs the CPU time plus the GPU time. Earlier receipts on the same machine at ticks 1501 to 1740 show the parts: simulation 1.2, scene 1.2 and submission 4.7 to 5.4 ms on the CPU, then a wait of 28.4 to 29.2 ms for 27 ms of GPU stages. In a window the CPU prepares a frame while the GPU draws the one before, so the longer of the two should set the pace. That is not measured yet.

**The opaque pass probably did not get slower.** Apple GPUs run a pass's vertex work while earlier passes still shade, and `gpuStages` counts only the time after the previous pass ended. The opaque pass has about 3 million triangles of vertex work, part of which ran behind occlusion. With occlusion 2.6 ms shorter, more of it is uncovered. This is not confirmed.

**What changed**

- `mantis benchmark` reports `gpuOverlaps`, the time each stage ran before the previous pass ended, also as `GpuHost.GpuOverlapMs`. If the opaque overlap shrinks by as much as its stage grew, its own work is the same.
- `AnimationAndRevisionLookupsAllocateNothingAfterWarmup` failed once on macOS with 4,984 bytes, although no other test runs beside it. It and the local light check now accept one clean call of three, as `MeshColliderTests` does. An allocation in the measured code shows in every call. The failure did not reproduce here, with or without another thread collecting garbage.

**Verification**

- `dotnet test tests/Mantis.Tests -c Release`
- `mantis benchmark --project samples/FirstLight --frames 6 --quality review --width 320 --height 180` reports `gpuOverlaps`, all zero on lavapipe, which runs passes one after another.

**Next action**

On the M3 Pro, compare `gpuOverlaps` with occlusion at full and half resolution, and run `mantis benchmark --windowed`. If the opaque pass is limited by its vertices, fewer triangles save more than cheaper shading.
