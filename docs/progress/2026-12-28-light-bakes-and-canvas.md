**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Offline light baking and 2D lighting**

[LightBaker](../../src/Mantis.Rendering/LightBaker.cs) projects rays onto 36 fixed directions, reuses each surface sample's frame and writes straight into the result arrays. One-off bakes skip recording voxel masks. Incremental bakes clip rays across three axes together where possible and keep the original parallel-axis rules. A ray inside one cell marks it and stops. Cached charts alternate two pairs of buffers for three smoothing steps.

[LightTracer](../../src/Mantis.Rendering/LightTracer.cs) invalidates the full range of all four area lamp samples. Previously a wide lamp could change while a probe near one end kept its old result. Version-one caches containing local lights rebuild on the next bake because the old records cannot identify a removed area lamp. Other caches and the finished file format are unchanged. Force a fresh bake if a previously exported scene may already contain stale lighting. The [ground probe](../../src/Mantis.Core/GroundProbe.cs) also rejects an empty result when its lower limit overflows to negative infinity.

[Sharp lamps](../../src/Mantis.Graphics/Shaders/light2d.frag.wgsl) sample one pair of blockers and retain the order of addition for dithering. [Sprites](../../src/Mantis.Graphics/Shaders/sprite.frag.wgsl) skip unlit lookups. Lit sprites use screen coordinates directly in the matching canvas target.

Five alternating pairs of Release runs on Windows with .NET 11, Intel Core i7-13620H and RTX 5050 Laptop Vulkan. Both builds include the earlier local light and resident visibility work. The CPU rows use default tiering. GPU rows use timestamps for the HUD stage at 960 × 540 with tiering off.

| Work | Before | After |
| --- | ---: | ---: |
| 729 probes, one worker | 197.07 ms | 110.20 ms |
| 729 probes recording a new cache | 196.85 ms | 121.19 ms |
| 2,744 probes reusing a cache | 2.42 ms | 1.72 ms |
| Four workers, charts and probes | 23.32 ms | 16.53 ms |
| Ten unlit sprite layers | 144.42 µs | 113.06 µs |
| 24 sharp lamps | 416.58 µs | 206.93 µs |
| 24 soft lamps | 416.94 µs | 417.02 µs |

The no-shadow and soft-light host draw p95 increased 8.2% and 5.7% respectively. All 36 native image pairs matched. The eight distinct benchmark scenes produced identical light files and caches with one and four workers. They use no local lamps. A separate test checks a wide lamp through additions, edits and removal.

```sh
dotnet run -c Release benchmarks/bake-scaling.cs
dotnet run -c Release benchmarks/bake-scaling.cs -- check
dotnet run -c Release benchmarks/canvas-scaling.cs
dotnet run -c Release benchmarks/canvas-scaling.cs -- artifacts/canvas-frames
dotnet run -c Release tests/canvas-smoke.cs
dotnet run -c Release tests/baked-light-smoke.cs
dotnet run -c Release tests/bake-agent-smoke.cs
```
