**[GFX-10](https://github.com/TorstenDittmann/mantis/issues/1646) · One copy of each resident instance on the graphics card**

A large resident world had each visible instance up to three times on the graphics card: in the page's own buffer, in the buffer that the culling reads, and as an 80-byte copy in the list of survivors. Now it has one.

- The compacted list names a survivor by its place in the shared buffer, in 4 bytes instead of 80. The vertex stage reads the transform and tint from there. An instance that dissolves takes 16 bytes, because it brings its part of the pattern along. Pipelines get this as a variant with a rewritten entry point, like [compact vertices](../../src/Mantis.Gpu/Api.VertexLayout.cs), so prepared shaders keep working. See [Api.InstanceIndices.cs](../../src/Mantis.Gpu/Api.InstanceIndices.cs).
- A page that the camera's lists hold gives up its own instance buffer. Direct draws, such as shadows without `GpuDrivenShadows`, bind their part of the shared buffer. A page that starts in view never gets its own buffer. With `UploadCacheLimit`, a page that leaves the scene gets one back from the shared buffer, so its return still uploads nothing.
- `Prepare` no longer drops the lists of the scene on screen, since their instances would have to be uploaded again.

Pages whose vertex function reads `Batch.Data` keep a buffer of their own, because their transforms can change in place. A page behind the depth pyramid that also casts GPU-driven shadows is still in two shared buffers, one for each list.

`dotnet run tests/resident-smoke.cs` now fails when resident instances take more than 100 bytes each on the graphics card. In its world of 345,000 instances they take 95, and the first frame makes 31 MB of shared buffers instead of 125 MB. The new unit test rewrites every instanced vertex program that the engine ships. `dotnet run -c Release benchmarks/resident-memory.cs` measures bytes and pass times of a larger world and runs unchanged on older checkouts.

The [scratch limits](../visibility.md#resident-shadow-casters) count the smaller lists, so many more pages fit into the same `ShadowScratchLimit` and `ViewScratchLimit` before they draw directly.
