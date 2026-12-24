**Rendering · Less work per frame for large resident scenes, and less memory while they load**

Findings from a game with about 1,050 batches per frame, most of them pages of a [`ResidentScene`](../visibility.md#resident-scenes). Games need no change, except to opt into `now: true`.

- [`CompressCpuCopy(now: true)`](../mesh-memory.md#keep-the-cpu-copy-compressed) compresses a mesh before the call returns. Without it, up to four threads now serve the queue instead of one, and the welded depth indices are compressed too.
- Meshes that call `MarkVerticesChanged` keep their triangle order. A new index array no longer costs a sort on the drawing thread. See [vertex reuse](../render-profiling.md#vertex-reuse).
- Indirect draws carry their start in shared buffers, so neighboring pages need no new vertex and index bindings. This uses `indirect-first-instance` and falls back without it.
- `ResidentScene.AppendTo` copies its pages in one piece, and `RenderGraph.ForScene` checks a page once for each kind of scene.
- Pages outside every sun cascade are no longer visited by the shadow, depth and color passes, and no longer force the moving-caster pass.

Measured on a 4-core Linux container with lavapipe, 1,047 batches, medians of 120 frames or more. These are CPU times of the software renderer's host, not hardware results.

| | Before | After |
| --- | ---: | ---: |
| `RenderGraph.ForScene`, in a loop | 49 µs | 17 µs |
| Appending the scene, in a frame | 130 µs | 49 µs |
| `submissionMs` | 3.2 ms | 2.8 ms |
| Heap after loading 400 meshes of 60,000 vertices | 1,236 MB | 326 MB with `now: true` |

```sh
dotnet test tests/Mantis.Tests -c Release
dotnet run tests/resident-smoke.cs
dotnet run tests/mesh-memory-smoke.cs
```

Not done: one multi-draw call for many pages. The arguments of the pages lie between other data, and browsers have no such call.

Next: measure on Windows hardware, and compare Direct3D 12 with Vulkan there.
