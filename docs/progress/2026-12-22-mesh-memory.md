**2026-12-22: compact meshes and streamed uploads (part of SCALE-03)**

Affects [SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262), which stays open. This is its first step: less memory per mesh, and uploads that spread over frames.

- `GpuHost.CompactGeometry` stores static vertices in 24 to 32 bytes instead of 48, and indices in 16 bits where they fit. Positions stay exact, so depth, shadows and motion vectors do not change.
- `Mesh.CompressCpuCopy` keeps the arrays compressed without loss and still readable. `Mesh.DropCpuCopy` gives them up. Picking, decals, simplification and rain maps then reload them or fail with an error that names the mesh.
- `GpuHost.Stream` uploads an area within `StreamBytesPerFrame` and reports when it is ready. `Preload` still uploads everything at once.
- Caches key on the shared identity of an array (`GeometryStore`) instead of the array, so they do not keep it in memory.

All of it is off by default. See the [guide](../mesh-memory.md).

RESULTS

Verify with `dotnet test -c Release --filter MeshMemoryTests`, `dotnet run tests/mesh-memory-smoke.cs` and `dotnet run tests/vertex-smoke.cs`. The existing rendering smokes also passed once with `CompactGeometry` forced on, except two checks in the hierarchy smoke that expect 32-bit index sizes.

Not measured: physical GPUs. Every number here comes from a software Vulkan driver and SwiftShader. Next: stream whole areas from storage in the background, including their build, which is the rest of SCALE-03.
