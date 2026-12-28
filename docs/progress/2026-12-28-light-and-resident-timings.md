**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Clustered lights, live probe buffers and resident visibility**

[Local lights](../../src/Mantis.Rendering/LocalLight.cs) keep tile cones for a matching eye and projection, measure each active distance once and store a bit per cluster and light. Low bits come first, including in a truncated list. Membership grows in powers of two from 27 to 432 KiB per active camera and retains its high-water mark. [Shadow selection](../../src/Mantis.Rendering/LocalShadowSlots.cs) finds the first request past the face budget once.

[Resident culling](../../src/Mantis.Graphics/Shaders/resident.comp.wgsl) uses one workgroup per page when every page in a list fits in 16 blocks. The group reads its own masks to emit ordered instances, attributes and both kinds of indirect draws. Larger or mixed lists keep three dispatches and use seven prefix barriers. This adds a fourth pipeline at preparation time.

Five alternating pairs of Windows Release processes on an i7-13620H and RTX 5050 Laptop GPU with Vulkan. Both versions include the previous detail and splat changes. CPU medians use normal .NET 11 tiering. GPU medians use compute timestamps at 640 × 360 with tiering off.

| Work | Before | After |
| --- | ---: | ---: |
| Moving camera with 128 lights | 191.29 µs | 115.36 µs |
| Moving camera with 1,024 lights | 1,723.10 µs | 1,035.37 µs |
| 1,024 lights overflowing the cluster texture | 9.19 ms | 3.50 ms |
| 128 pages of 64 instances | 10.845 µs | 6.685 µs |
| 32 pages of 1,024 instances | 33.336 µs | 27.222 µs |
| 32 pages of 1,025 instances | 35.453 µs | 35.410 µs |

One fixed light rose from 25.04 to 25.42 µs. At 131,072 instances the median host draw rose from 1.10 to 1.13 ms. The 8,192-instance draw p95 rose from 0.347 to 0.412 ms. All 768 lighting states and 24 captured resident images matched the previous build.

[Live lighting](../../src/Mantis.Graphics/LiveLightPass.cs) now aligns only spare capacity. Growing from 729 to 2,197 probes previously allocated four bytes too few in each 121-float buffer and repeated all 129,623 updates on the next unchanged frame. The repeat now takes zero updates.

```sh
dotnet run -c Release benchmarks/light-scaling.cs
dotnet run -c Release benchmarks/light-scaling.cs -- check
dotnet run -c Release benchmarks/resident-scaling.cs -- artifacts/resident-captures
dotnet run -c Release tests/resident-smoke.cs
dotnet run -c Release tests/hierarchy-smoke.cs
dotnet run -c Release tests/light-route-smoke.cs -- --hardware
dotnet run -c Release tests/live-light-smoke.cs
```

The hardware light route passed all 10,230 regular floor samples. The default software browser check differed from native Vulkan by 4/255 at tick 450, above 3/255. The area-light window check also missed its native reference. Both failures reproduced on the original revision. The eight route images through that tick and all twelve native area-light images matched the originals exactly. No tolerances changed.
