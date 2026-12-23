**Fewer stalls and less CPU work per draw**

From the findings of the No Man's Village port to Mantis, after [moving arrays and the submit thread](2026-12-22-moving-and-submitting.md).

- Water that leaves the view and terrain that starts to move no longer build pipelines in the middle of a frame. See the [pipeline cache](../pipeline-cache.md).
- `UiInput.Button` passes every press and release in order, so a quick click between two frames is not lost. See [interfaces](../ui.md).
- Upload memory is mapped again after its frame instead of being allocated for each one, on the desktop.
- A draw looks each of its buffers up once, and uniforms and bind groups that are already in place are not set again.
- Vertex, index and instance buffers up to 8 MB that keep their contents share larger ones of 4 to 64 MB. Draws reach their part through the first index, the base vertex and the first instance, so the buffers stay bound from one mesh to the next. Edited arrays, skins and what compute passes read keep buffers of their own. `sharedBuffers`, `sharedChunks` and `sharedChunkBytes` in the [frame profile](../render-profiling.md) count them.

A scene of 1,000 different meshes with 4,003 draws took 37 ms in `Draw` before the last three changes, 21 ms with the two before the shared buffers and 12 ms with all of them. That is a Release build with Mesa's software driver on a shared cloud machine.

A shared buffer gives its memory back only when all its parts are gone. A game that streams small meshes for a long time can hold more memory than its meshes need.

Not tested: a real GPU, Windows and macOS.
