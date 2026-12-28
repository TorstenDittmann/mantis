**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · CPU time spent recording GPU buffers**

A vertex buffer can leave a short gap before the next instance buffer because their elements have different sizes. A [shared chunk](../../src/Mantis.Gpu/Api.SharedBuffers.cs) remembers the largest gap in the prefix already searched. Only a larger request can skip that prefix. Returning any part invalidates it. Releasing a part beside the free tail needs no binary search. The last chunk of a kind still survives a scene change.

A [uniform slot](../../src/Mantis.Gpu/Api.Objects.cs) keeps the longest binding size in its command buffer. When a smaller block follows, only the previously written bytes beyond it need clearing. Reusing staging memory after a reset starts with zero valid bytes. Placement still clears destination padding.

Medians of five process pairs on an i7-13620H, .NET 11 Release with default compilation and Vulkan on an RTX 5050 laptop. Times measure CPU calls with a live GPU device.

| Operation | Before | After |
| --- | ---: | ---: |
| Create 3,000 pairs of 48-byte vertex and 80-byte instance buffers | 19.538 ms | 0.425 ms |
| Return those parts in reverse order | 0.392 ms | 0.474 ms |
| Create 3,000 equal-stride pairs | 0.415 ms | 0.452 ms |
| Managed allocation for 6,000 parts through release | 480,056 B | 336,000 B |
| Repeat an 80-byte block after a 4,096-byte block | 69.024 ns | 5.830 ns |
| Change an 80-byte block after an 80-byte block | 8.646 ns | 6.984 ns |

The improvement is concentrated in fragmented chunks. With tiered compilation disabled, the mixed return took 0.426 ms before and 0.359 ms after. Equal-stride creation still cost more. Both benchmarks exclude uploads, shader execution and presentation.

```sh
dotnet run -c Release benchmarks/shared-buffer-scaling.cs
dotnet run -c Release benchmarks/uniform-scaling.cs
dotnet test -c Release --filter 'FullyQualifiedName~SharedBufferTests|FullyQualifiedName~UniformGroupTests'
dotnet run -c Release tests/mesh-memory-smoke.cs
dotnet run -c Release tests/resident-smoke.cs
dotnet run -c Release tests/vertex-smoke.cs
```

The first-fit test compares every allocation with a byte occupancy map across 10,000 mixed operations. The uniform test covers shorter, repeated, empty and growing pushes and reuse across encoders. The native and browser checks passed. All 88 mesh fixture images matched the preceding revision.
