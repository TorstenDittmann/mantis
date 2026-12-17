# Editable voxel worlds

[Outpost's ice drifts](../samples/Outpost/Drifts.cs) use one grid for torch hits, movement collisions and rendering. Headless runs need only `Mantis.Core`. The optional mesh cache lives in `Mantis.Rendering`.

## Address cells

`VoxelWorld` stores axis-aligned cubes. Material 0 is air. Materials 1 through 255 are solid and opaque. Cell (x, y, z) starts at `new Vector3(x, y, z) * world.CellSize`. Use `world.CellAt(position)` for floor conversion, including negative coordinates.

A `VoxelChunk` is an integer key in chunks, each 16 × 16 × 16 cells. For example, cell (−1, 0, 16) maps to chunk (−1, 0, 1), local cell (15, 0, 0). The 4,096-byte payload has X fastest, then Y, then Z. `VoxelChunk.Index(x, y, z)` works for local or global cell coordinates.

```csharp
using Mantis.Core;
using System.Numerics;

var world = new VoxelWorld(cellSize: .25f, capacity: 64);
world.Set(-1, 0, 16, 3);
if (world.Raycast(new(-1, .125f, 4.125f), Vector3.UnitX, 2, out var hit))
{
    var p = hit.Cell;
    world.Set(p.X, p.Y, p.Z, 0);
}
```

`Set` returns true only for an actual change. Placing a solid in a missing chunk creates it. Empty chunks stay resident until `Unload`. `Load(key, data)` copies a complete chunk. `Cells(key)` borrows its read-only storage until the next mutation and returns an empty span for a missing chunk. Loading beyond `Capacity` throws. Missing cells count as air, so games should keep a margin around the player or pause movement while the next window loads.

## Query the same data

`Raycast` takes a nonzero direction and an inclusive distance in world units. It clips the ray to resident chunk bounds and walks only crossed cells inside those chunks. It returns the nearest hit with cell, material, distance, position and outward face normal. A ray starting inside a solid hits immediately with zero normal. On a boundary the direction selects the entering cell. At an exact edge or corner, the walk steps all tied axes at once and skips cells touched only at that edge.

`Query` appends occupied runs along X to a reusable list. Bounds are closed, so a floor touching the bottom of the query is included. For a sweep, cover the entire path and leave room for contact resolution. Gather again after edits. A game can combine these results with conventional collision boxes.

```csharp
// Keep this list across ticks.
var solids = new List<PhysicsBox>();

void Move(ref Vector3 center, ref Vector3 velocity, Vector3 halfSize)
{
    solids.Clear();
    var end = center + velocity * Physics3D.TickSeconds;
    var extent = halfSize + new Vector3(.01f);
    var bounds = PhysicsBox.FromBounds(Vector3.Min(center, end) - extent,
        Vector3.Max(center, end) + extent);
    world.Query(bounds, solids);
    Physics3D.Move(ref center, ref velocity, halfSize,
        System.Runtime.InteropServices.CollectionsMarshal.AsSpan(solids));
}
```

## Render and edit

Create one `VoxelGeometry` for the world's lifetime. Its palette maps a material byte to an RGBA vertex tint. A scene with the default white atlas displays the tints directly.

```csharp
using var geometry = new Mantis.Rendering.VoxelGeometry(world, id =>
    id == 3 ? new Vector4(.39f, .78f, .93f, 1) : Vector4.One);

// Each frame, after setting scene.ViewProjection and optional scene.Lighting
geometry.AppendVisible(scene);
```

The cache merges adjacent exposed faces of the same material into rectangles. A uniform isolated solid chunk needs six quads. Empty or enclosed chunks produce no draw. `AppendVisible` considers camera and shadow frusta independently. `Append` skips culling. Both reuse the same mesh and instance arrays until invalidated.

The synchronous `Changed` event invalidates the edited chunk and only those face neighbors whose solid faces were exposed or covered. Loading and evicting chunks use the same rule. Handlers should only mark caches dirty. Avoid mutating the world, drawing or throwing from a handler. Many edits before a draw result in one rebuild per affected visible chunk. Use `geometry.Clear()` after palette changes and dispose the cache when finished.

## Stream a bounded window

Keep the live grid and mesh cache on one owner thread. A source reads independent 4,096-byte buffers asynchronously, using a file, generator or game-specific format. The following window contains 5 × 3 × 5 chunks, so the resident capacity must be at least 75.

```csharp
var map = new VoxelWorld(cellSize: .25f, capacity: 75);
using var stream = new VoxelStream(map, async (key, token) =>
{
    var name = $"{key.X}_{key.Y}_{key.Z}.bin";
    return await File.ReadAllBytesAsync(Path.Combine("chunks", name), token);
}, concurrency: 4);

var center = map.CellAt(playerPosition).Chunk;
Task loading = stream.RequestAsync(center, radiusXZ: 2, radiusY: 1);
// Retain the task and observe cancellation or source failures via await.
await loading;
// On the world owner thread at a simulation boundary
bool applied = stream.TryApply();
```

`RequestAsync` stages only missing chunks. A later request cancels and supersedes an earlier one. The concurrency bound includes old reads still winding down. Sources must tolerate concurrent calls, observe cancellation and avoid touching the live world. The stream does not start worker threads for synchronous sources.

`TryApply` publishes the latest successful window once. Call it from the simulation thread, even if I/O completed elsewhere. It returns false for pending, canceled, failed or already consumed requests. If a retained chunk was manually unloaded during the read, request the window again. If a missing chunk was created locally meanwhile, its current contents win. A failed or stale read cannot evict the current window. `Cancel()` discards pending work and `Dispose()` ends the stream.

Resident chunks are bounded by capacity. Budget separately for staged bytes, temporary meshing memory and host GPU buffers. Eviction discards edits. Persist game-owned changes before eviction if they should survive a round trip. For deterministic replays, preload required regions or record when each completed window is applied. I/O completion time alone cannot determine a simulation tick.

## GPU residency

Submit the current frame's batches, clearing an existing scene before repopulating it. Both hosts retain unchanged geometry across consecutive frames. Buffers for absent geometry are recycled or released during the next draw. An empty scene releases all geometry buffers. A chunk culled from both passes can require a new upload when it becomes visible again.

The cache follows array identity. Voxel edits can change topology, so the voxel mesher replaces the affected arrays. For a mesh with fixed topology, update its vertex array in place and call `mesh.MarkVerticesChanged()` before submitting the scene. Meshes wrapping the same array share its `VertexRevision`. Repeated edits between draws require one vertex upload. Indices and instance arrays stay immutable and can be shared across poses. Use separate vertex arrays for independently animated meshes and keep their bounds current.

| Host | Geometry after a draw | Other retained storage |
| --- | --- | --- |
| SDL GPU | One exact-size buffer per distinct vertex, index or instance array | Upload staging is bounded by the larger of 4 MiB and twice the frame's upload payload. |
| WebGL 2 | One buffer per distinct vertex, index or instance array. Each buffer's capacity is at most twice its current payload. | At most one vertex array object per distinct instance array. Vacated slots retain reusable integer IDs. |

`SdlHost.GeometryBuffers`, `GeometryBytes` and `StagingBytes` expose requested storage. The WebGL renderer reports `geometryBuffers`, `geometryBytes` and `vertexArrays` on its stats object. These figures exclude textures, render targets, allocator overhead and copies still in flight. Set world capacity and view distance for the expected worst visible scene. No fixed GPU memory ceiling is imposed on an active draw list.

Run `python tests/geometry-smoke.py` with the [native test dependencies](../tests/native-ci.md), Pillow, Playwright and Chromium. The same fixture exercises a dense voxel load, a stable frame, downsizing, eviction, overlapping windows and an empty scene in both hosts. It also checks rendered pixels and upload sizes after in-place vertex changes, buffer resizing and index replacement.
