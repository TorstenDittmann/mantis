**Rendering · A deferred warm-up builds no shader twice**

With `MANTIS_PIPELINE_WARMUP=deferred`, the [pipeline cache](../pipeline-cache.md) builds recorded pipelines behind the first frames. A loading screen that prepared one before the warm-up came to it built it itself, and the warm-up built it once more later. A prepared pipeline now leaves the warm-up's list. In `shader-stalls`, 29 recorded pipelines took 38 builds before and take 29 now.

No Man's Village found it: 49 to 60 of its pipelines were built again at a start.

```sh
dotnet run tests/shader-stalls.cs
```

It also timed two earlier changes on an RTX 5050 laptop at 1080p:

- [Moving tiles](2026-12-25-moving-tiles.md): the stage with temporal antialiasing takes 0.86 ms instead of 1.10 in rain and 0.74 instead of 1.04 in snow.
- [More threads for shaders](2026-12-25-build-threads.md) hardly help on Direct3D 12: 39 s with 13 to 14 threads and 43 s with 4. Its first picture took 57.7 s before that change, against 15.4 s on Vulkan.
