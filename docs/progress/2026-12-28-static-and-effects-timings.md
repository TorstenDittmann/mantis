**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Static scenes and post-processing**

[Static geometry](../../src/Mantis.Rendering/StaticGeometry.cs) partitions centers, radii and indices. Only leaves copy the instance, lightmap chart and custom data. Unsplit batches reuse their arrays. Order-sensitive batches keep input order. The camera can append a whole group when visibility is the only test and every box is inside.

A split previously kept the original data array and failed length validation. Clusters now refresh their own data on the first visible frame after `InstanceData.MarkChanged`. This keeps the source and an index per entry in addition to each cluster's values. Explicit bounds apply to every split. Overlays survive camera culling. Static draws no longer borrow another draw's transform history. The [motion pass](../../src/Mantis.Graphics/TemporalPass.cs) uses previous data for animated vertices on fixed transforms while immutable indirect draws reuse their current compacted order.

[Ground mist](../../src/Mantis.Rendering/GroundMist.cs) computes rolling means in the output grid with one line of column sums and clamps the radius before integer conversion. [Depth of field](../../src/Mantis.Rendering/PostEffects.cs) reuses 48 disk directions. The [fragment shader](../../src/Mantis.Graphics/Shaders/effects.frag) groups independent loads for exposure, depth of field and motion blur, keeping addition order and the first maximum on ties.

Five alternating pairs of Release runs on Windows, .NET 11, i7-13620H and RTX 5050 Laptop Vulkan. The baseline includes the earlier baking and canvas changes. CPU rows use default tiering. GPU rows use post-process timestamps with tiering off.

| Work | Before | After |
| --- | ---: | ---: |
| Build 65,536 opaque instances | 11.09 ms | 8.69 ms |
| Build 65,536 blended instances | 6.24 ms | 3.01 ms |
| Build 4,096 instances in groups of 16 | 165.85 µs | 181.78 µs |
| Full camera traversal, 65,536 instances | 108.88 µs | 90.93 µs |
| Mist at 1,024 × 1,024, radius 16 | 21.16 ms | 9.60 ms |
| All three, pan at 960 × 540 | 0.906 ms | 0.666 ms |
| Motion blur, pan at 1919 × 1079 | 1.025 ms | 0.812 ms |
| Depth of field at 1919 × 1079 | 1.510 ms | 1.340 ms |
| All three, pan at 1919 × 1079 | 2.710 ms | 2.309 ms |

The slower construction case won two pairs at default tiering and all five with tiering off. The large mist grid allocated 8.39 MB, down from 29.36 MB. All 85 CPU checks and 36 native image pairs matched. Separate tests cover split data, editing, chart order, stationary transforms with animated vertices and culling the first block of a resident page.

```sh
dotnet run -c Release benchmarks/static-scaling.cs
dotnet run -c Release benchmarks/static-scaling.cs -- check
dotnet run -c Release benchmarks/effects-scaling.cs
dotnet run -c Release benchmarks/effects-scaling.cs -- artifacts/post-frames
dotnet run -c Release tests/inputs-smoke.cs
dotnet run -c Release tests/vertex-smoke.cs
dotnet run -c Release tests/effects-smoke.cs
dotnet run -c Release tests/ground-mist-smoke.cs
dotnet run -c Release tests/temporal-smoke.cs
dotnet run -c Release tests/accumulation-smoke.cs
```
