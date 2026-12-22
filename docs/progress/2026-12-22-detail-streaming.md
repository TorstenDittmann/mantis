**Mesh levels and texture levels load as the camera moves**

Roadmap: [#262](https://github.com/TorstenDittmann/mantis/issues/262) (streaming within budgets), for [#313](https://github.com/TorstenDittmann/mantis/issues/313) (the Wilderness scene).

**Change.** `Scene.Details` takes a `DetailStream` with a budget for graphics memory and one for processor memory. Stored mesh levels and the sharper levels of prepared textures load on worker threads, what is in view and near first. The next coarser mesh or the texture's preview draws meanwhile. Loads stop when the camera no longer needs them, and the longest unused detail makes room. Prepared meshes opt in with `"stream": true`, textures with `Assets.StreamedImage`, and both read parts of their file, also inside an asset pack. The [guide](../detail-streaming.md) has the rules and the measurements.

**Simulation.** Nothing in a tick can see what has loaded. Colliders stay in memory. With `DetailStream.Wait`, a frame loads what it needs before it draws, for captures, seeks and paused frames.

Verification: `dotnet run tests/detail-streaming-smoke.cs` compares a walk out and back with everything in memory, on native and browser WebGPU. Every picture at rest is identical: with waiting frames, with background loads, with room for a third of the lane, and after jumps that stop loads. It also checks the budgets and a file that cannot be read. `DetailStreamTests` cover the order of loads, the texture levels, reads from folders and packs, and preparation.

**Limits.** Frame times come from a software renderer, not a graphics card. Textures inside a glTF scene still load whole. A browser loads on the page's thread, one detail per frame. Web exports with separate files keep their own texture streaming, without a memory budget.

Next: place plants for new terrain tiles on a worker, then turn this on in the Wilderness scene and measure its route on real hardware.
