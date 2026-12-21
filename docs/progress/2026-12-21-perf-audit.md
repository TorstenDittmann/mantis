# Performance audit of the engine's hot paths

Part of [issue #115](https://github.com/TorstenDittmann/mantis/issues/115), and the managed allocation part of [issue #119](https://github.com/TorstenDittmann/mantis/issues/119). An audit of `main` at 56b4eb4 measured every hot path without a display and fixed the ones whose output could stay identical.

| Path | Before | After |
| --- | --- | --- |
| Managed allocation per rendered frame, one cube | 1,030 KiB | 6 KiB |
| Managed allocation per rendered frame, 1,000 materials | 4,224 KiB | 6 KiB |
| Garbage collection pause over 120 frames, 1,000 materials | 89 ms | 0 ms |
| Upload of one 16-instance dynamic batch | 0.20 ms | 0.03 ms |
| Block bounds when four meshes share 2,048 instances | 23.9 µs | 0.03 µs |
| `UiScreen.Update`, 100 idle rows | 2.47 ms, 2.8 MB | 0.19 ms, 32 KB |
| `TextLayout.Create`, per character | 1.25 µs | 0.16 µs |
| `RigidWorld.Step`, everything asleep beside 2,000 static bodies | 0.40 ms, 23 KB | 0.08 ms, 0 B |
| `VoxelWorld.Raycast`, 8 m through 256 chunks | 3.9 µs | 0.5 µs |
| `Physics3D.Move` against 1,000 boxes | 17.7 µs | about 4 µs |
| `Perception.Look` against 1,000 boxes | 5.9 to 9 µs | 2 µs |
| `ReadPng`, per pixel | 23.1 ns | 16.9 ns |

These are medians on a shared 4-core Linux container with tiered compilation off and Lavapipe at 64 × 64, so they compare the two builds and do not describe hardware. Uniform chunks return to a pool on the device after submission. The queue orders later writes after the submission that read them, so a chunk is safe to refill at once. Vertex and fragment slots are now placed one by one, so a new material no longer copies the lighting block.

A dense pile of 1,000 awake boxes stays at about 8 ms. Its cost is the contact solver at the limit of scalar code. Keeping velocities in locals, reordering the body and vectorizing the cross product changed nothing measurable, so none of that was kept.

`PerformanceShortcutTests` compares each fast path with the plain algorithm. `dotnet test -c Release` passes with 1,222 tests. The digests of four rigid-body piles match the previous build, and so do the pixels, draw calls and triangles of three ticks in each of the 21 samples with a single game project, rendered with Lavapipe. The geometry, physics, frame graph, fonts, skinning, glass, decals and rigid-stress smoke tests pass on desktop and in Chromium. `native-smoke` stopped at its keyboard step because `xdotool` is missing in that container, and `particles-smoke` could not start because `glslangValidator` is missing, so both are left to CI.

Hardware timing on Metal, Direct3D and a real browser GPU is unmeasured, including the acceptance suite of issue #119. The next action is to run that suite on the Mac.
