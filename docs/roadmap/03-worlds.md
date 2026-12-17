# Worlds and physics

[Roadmap](../roadmap.md) · [Voxel API](../voxels.md) · [Performance protocol](../testing.md#performance)

**Goal.** A game can traverse, change and revisit a large world within known resource limits, with repeatable collision and visibility results.

## Checklist

- [x] `WORLD-01` Resolve thin walls, sliding, impacts, impulse response and sleeping debris across repeat runs. [Physics tests](../../tests/Mantis.Tests/PhysicsTests.cs)
- [x] `WORLD-02` Make edits affect rays, collider runs and neighbor faces at the same coordinates, including negative positions. [Voxel tests](../../tests/Mantis.Tests/VoxelWorldTests.cs)
- [x] `WORLD-03` Bound concurrent reads and reject failed, cancelled and superseded chunk windows. [Stream tests](../../tests/Mantis.Tests/VoxelStreamTests.cs)
- [x] `WORLD-04` Cache local meshes and cull camera and light passes independently. [Voxel geometry](../../tests/Mantis.Tests/VoxelGeometryTests.cs) and [static batches](../../tests/Mantis.Tests/StaticGeometryTests.cs)
- [x] `WORLD-05` Reuse stable arrays and release evicted geometry on both rendering backends. [Measured buffer lifecycle](../../tests/geometry-smoke.py)
- [x] `WORLD-06` Traverse a generated district with a bounded window, edit a boundary, evict it, then return. Reapply saved changes and verify rays, collision, meshes and a replay hash across the round trip. [District replay](../../tests/Mantis.Tests/VoxelEditTests.cs)
- [x] `WORLD-07` Add regression scenes for moving platforms, steps, slopes and moving-body contacts. Document contact tolerances and repeat high-speed cases on each supported runtime. [Contact rules](../physics.md), [C# cases](../../tests/Mantis.Tests/TraversalTests.cs) and [WebAssembly checks](../../tests/physics-web-smoke.py)
- [x] `WORLD-08` Select distance-based detail and indoor visibility without dropping visible casters. Compare indoor, doorway and distant views before and after a wall edit. [Visibility checks](../../tests/Mantis.Tests/VisibilityTests.cs) and [draw-list results](../visibility.md)
- [x] `WORLD-09` Measure long traversal and repeated edits at fixed quality. Report peak CPU memory, GPU resources, bytes uploaded, load latency and worst stalled frame against explicit budgets. [Floodwall benchmark](../../benchmarks/Mantis.WorldBench/Program.cs) and [strict results](../world-budgets.md#software-results)

## Keep coverage current

Use the [traversal benchmark](../world-budgets.md) to compare geometry and staging limits as walls change. Verify uploads return to zero on a steady frame. Keep editable geometry separate from any coarse representation. The loader treats missing chunks as air and retains edits only when [sparse persistence](../voxels.md#keep-edits-across-eviction) is enabled.
