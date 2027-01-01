**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Detail selection, transparent order and small splat draws**

[Detail planning](../../src/Mantis.Graphics/DetailStreaming.cs) keeps the image and its color space together in a value key. It scans mip chains directly, builds an eviction order only when needed and tracks the remaining excess as it evicts. [Selection](../../src/Mantis.Rendering/DetailStream.cs) keeps stable ties by including the original index in each priority. [Transparent order](../../src/Mantis.Rendering/TransparentOrder.cs) reuses temporary storage on large lists and leaves projected decals in their original slots.

[Splat uploads](../../src/Mantis.Graphics/SplatPass.cs) read selected blocks as a span and reuse the first offset for each cloud instance. Up to sixteen tiles fit in a single scan group, saving two dispatches per radix round. The first group uses a zero base even if larger draws left sums in the buffer. The [sort](../../src/Mantis.Graphics/Shaders/splatsort.comp.wgsl) always writes the final values and skips the unused final keys.

Five alternating pairs of Release processes on Windows with .NET 11, i7-13620H, RTX 5050 Laptop, native Vulkan and tiered compilation disabled. Both builds include the preceding frame timing changes.

| Median operation | Before | After |
| --- | ---: | ---: |
| Plan 2,048 stored meshes with no upload budget | 479.00 µs | 281.93 µs |
| Plan 2,048 images used in two color spaces | 1,504.95 µs | 842.85 µs |
| Reorder 2,048 transparent batches | 83.65 µs | 68.15 µs |
| GPU stage for 1,024 splats at 1080p | 0.10041 ms | 0.08754 ms |
| GPU stage for 16,384 | 0.21957 ms | 0.20667 ms |
| GPU stage for 16,385 | 0.22006 ms | 0.22011 ms |

The CPU rows exclude disk reads and uploads. With normal .NET tiering and eight warm-up batches, the 256-mesh and 256-image planning medians increased from 80 to 117 µs and 88 to 139 µs. The larger GPU cases changed little. Synchronous draw p95 rose from 2.00 to 2.27 ms at 262,144 splats. All 36 separately captured PNG pairs were identical.

```sh
dotnet run -c Release benchmarks/detail-scaling.cs
dotnet run -c Release benchmarks/splat-scaling.cs -- --edges
dotnet run -c Release benchmarks/splat-scaling.cs
dotnet run -c Release tests/detail-streaming-smoke.cs
dotnet run -c Release tests/decals-smoke.cs
dotnet run -c Release tests/splats-smoke.cs
```

Set `DOTNET_TieredCompilation=0` for the table. Append a capture directory to either splat command for image comparisons. The edge cases include a partial tile and a smaller draw after growing the buffers. Unit tests check priority ties against stable sorting and decal placement across the stack allocation limit.
