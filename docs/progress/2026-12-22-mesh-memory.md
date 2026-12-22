**2026-12-22: compact meshes and streamed uploads (part of SCALE-03)**

Affects [SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262), which stays open. This is its first step: less memory per mesh, and uploads that spread over frames.

- `GpuHost.CompactGeometry` stores static vertices in 24 to 32 bytes instead of 48, and indices in 16 bits where they fit. Positions stay exact, so depth, shadows and motion vectors do not change.
- `Mesh.CompressCpuCopy` keeps the arrays compressed without loss and still readable. `Mesh.DropCpuCopy` gives them up. Picking, decals, simplification and rain maps then reload them or fail with an error that names the mesh.
- `GpuHost.Stream` uploads an area within `StreamBytesPerFrame` and reports when it is ready. `Preload` still uploads everything at once.
- Caches key on the shared identity of an array (`GeometryStore`) instead of the array, so they do not keep it in memory.

All of it is off by default. See the [guide](../mesh-memory.md).

Results on a four-core Linux machine with a software Vulkan driver:

- A generated area with 4.65 million vertices went from 331 to 166 MB on the GPU, and the managed heap from 439 to 5 MB once drawn. Its worst frame went from 2,375 ms with `Preload` to 14 ms with `Stream`, which never uploaded more than 2.2 MB in a frame of its 4 MiB budget and was ready after 136 frames.
- The Saint-Roch slice of No Man's Village holds 7,100 vertex arrays, mostly detail levels of trees that keep shader data in colors and U. With `CompactGeometry` and compressed CPU copies for all of them, vertices went from 2,094 to 906 MB and indices from 697 to 37 MB, CPU and GPU together. On the GPU alone, vertices went from 128 to 74 MB. The managed heap went from 4.5 to 2.7 GB.
- A frame of its fixed camera route at 640x360 differed in 555 of 230,400 pixels, 5 of them by more than 1 of 255 and one by 12. Two runs with full vertices were identical.

Verify with `dotnet test -c Release --filter MeshMemoryTests`, `dotnet run tests/mesh-memory-smoke.cs` and `dotnet run tests/vertex-smoke.cs`. The existing rendering smokes also passed once with `CompactGeometry` forced on, except two checks in the hierarchy smoke that expect 32-bit index sizes.

Not measured: physical GPUs. Every number here comes from a software Vulkan driver and SwiftShader. Next: stream whole areas from storage in the background, including their build, which is the rest of SCALE-03.
