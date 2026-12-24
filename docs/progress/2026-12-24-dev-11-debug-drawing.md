**Debug drawing with views of physics, routes and sight, 2026-12-24**

Closes [DEV-11](https://github.com/TorstenDittmann/mantis/issues/550).

[Debug drawing](../debug-drawing.md) puts lines, boxes, spheres, arrows and labels into the world for a frame or a number of ticks, with three ways to treat hidden parts. Views of colliders, contacts, joints, navigation meshes, routes, sight checks, sounds and lights work in any game without code for them, because they look through the game's fields.

- `mantis play`, `capture` and `sequence` take `--draw`, the MCP tools take `draw`, and web pages take `?draw=`. The receipt counts what each view found.
- `Game.DebugDraw` is null while drawing is off. The renderer then compiles, copies and draws nothing extra.
- The new code is in its own files. `GpuHost.cs` gains five lines, and no lit shader changed, so no sample has to be prepared again.
- `RigidWorld.ShapeCount` and `RigidWorld.Shape` are new public members, for the shapes of a body.

**Findings**

- Hosts now call `Game.DrawFrame`, which wraps `Draw`. A custom host that calls `Draw` keeps working without the shapes.
- With drawing on, a backward seek replays from the start. A checkpoint cannot bring back shapes that earlier ticks drew.
- SwiftShader's multisampled depth is up to 1.3% too near on a few silhouette pixels, so a line that runs along such an edge can be faint there in the software browser. The test allows for it.
- Capsules, triangle meshes, triggers and sliders came to `RigidWorld` in the same hour. The views draw them since the follow-up change.

**Verification**

- `dotnet test -c Release`: 1,858 tests passed and the optional Pillow conversion was skipped.
- `dotnet run tests/debug-draw-smoke.cs`: lines behind and on a card match the expected color within 2/255 on both hosts, with no difference between them. In a multisampled perspective scene with every shape, 30 of 4,580 shape pixels differ by more than 8/255. Frames without shapes are identical before and after. A new project's captures, traces and receipts are the same without `--draw`.
- Review captures of Watchpost, Keystone and Tumble without `--draw` are byte-identical to main.
- A trimmed and compiled web export of Keystone with `?draw=all` shows the desktop picture: 931 of 697,600 pixels differ by more than 8/255. The export grew from 20.1 to 20.3 MB.
- `debug-smoke.cs`, `soft-smoke.cs`, `framegraph-smoke.cs`, `hot-reload-smoke.cs` and `examples-smoke.cs` passed.

Pictures were checked with software Vulkan and SwiftShader. Hardware GPUs and Metal were not run.

**Remaining**

- Terrain colliders are not drawn.
