**SIMD for compact mesh indices and terrain material maps**

[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) and [NEXT-01](https://github.com/TorstenDittmann/mantis/issues/264) share the [index packer](../../src/Mantis.Graphics/CompactGeometry.cs). The width check stops at the first index above 65,535 and reuses one of two immutable results. Each SIMD step narrows two vectors of 32-bit indices, then the scalar loop finishes the tail. [Cluster uploads](../../src/Mantis.Graphics/Clusters.cs) use the same code, including zero padding to the end of the group.

For [LAND-01](https://github.com/TorstenDittmann/mantis/issues/281), [terrain material maps](../../src/Mantis.Rendering/TerrainGeometry.cs) pack four normalized weights into one RGBA texel at a time. Filtering, edge matching and rounding still use the same arithmetic. Both paths keep scalar implementations for machines without SIMD.

## CPU measurements

Release on Linux x64, AMD EPYC 9V74, .NET 11.0.1, `DOTNET_TieredCompilation=0`. Each column takes the median of three processes. Each process alternated the original and updated assemblies over nine timed rounds after warmup.

| Operation | [Original](https://github.com/TorstenDittmann/mantis/commit/bf8023c7d6432281f3c922eb600319bc7d988abf) | Updated |
| --- | ---: | ---: |
| Check 262,144 indices that all fit in 16 bits | 242.37 µs | 19.54 µs |
| Pack the same indices into a reused buffer | 73.34 µs | 21.44 µs |
| Prepare a compact grid with 4,225 vertices and 24,576 indices | 282.35 µs | 264.61 µs |
| Prepare a compact grid with 65,536 vertices and 390,150 indices | 6.29 ms | 6.22 ms |
| Filter and pack all levels of a 129 × 129 weight map | 507.15 µs | 409.91 µs |
| Build that map including smoothing, blending and texture creation | 1,255.12 µs | 1,126.21 µs |

The first width check per store allocated 24 bytes before and zero after. Packing three indices took 7.7 then 8.0 ns. The 32-bit copy stayed within 1% across the two control buffers.

The grid runs used [PackMesh](../../src/Mantis.Graphics/DetailStreaming.cs) with fresh arrays, validation and vertex packing, without sorting, welding, disk or GPU work. The largest grid varied too much to claim a reliable gain. Complete four-material map builds took 6–10% less time over four sizes from 33 to 257 texels per side.

## Checks

Release built without warnings. All 2,841 tests passed. The first run hit 11 CLI build stamp failures because an empty Git directory above the temporary projects lacked a HEAD. The rerun used a separate temporary directory under an initialized repository. The focused checks also passed with AVX2 disabled and with all hardware intrinsics disabled. In both SIMD and scalar runs, the terrain mip chains matched all 32,819,024 bytes from the original build over 16 detail settings and four input patterns.

Mesh memory, clusters, detail streaming, ground materials and terrain passed on Linux software Vulkan and Chromium WebGPU. Ridgeway verified. The Outpost replay matched the original through tick 270. Other platforms and hardware GPU performance remain untested.

```sh
dotnet build -c Release
MANTIS_TEST_PILLOW=1 dotnet test -c Release --no-build
DOTNET_EnableHWIntrinsic=0 dotnet test tests/Mantis.Tests -c Release --no-build --filter 'FullyQualifiedName~NarrowIndices|FullyQualifiedName~AWideIndex|FullyQualifiedName~WeightMapsRoundAllFour'
dotnet run -c Release tests/mesh-memory-smoke.cs
dotnet run -c Release tests/clusters-smoke.cs
dotnet run -c Release tests/detail-streaming-smoke.cs
dotnet run -c Release tests/ground-smoke.cs
dotnet run -c Release tests/terrain-smoke.cs
dotnet run -c Release tests/examples-smoke.cs -- Ridgeway
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Outpost --verify --expect-complete
```

The next measurement is a full frame on target hardware during a large mesh upload or a terrain stream. The [candidate record](../releases.md#candidate-record) describes how to report hardware results.
