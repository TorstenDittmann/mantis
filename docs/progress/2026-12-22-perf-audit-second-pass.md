# Performance audit, second pass: builds, startup and preparation

Part of [issue #115](https://github.com/TorstenDittmann/mantis/issues/115). The [first pass](2026-12-21-perf-audit.md) covered frame hot paths. This one measured what a person or an agent waits for, and First Light, the most expensive sample on the CPU.

| Path | Before | After |
| --- | --- | --- |
| `mantis run` with nothing changed, agent session | 3.3 s | 0.2 s |
| `mantis run` after one source edit, agent session | 5.3 s | 2.0 to 2.5 s |
| Starter game from executable to first captured frame | 0.55 s | 0.19 s |
| First Light, load and first draw | 5.5 s | 3.3 s |
| First Light, median tick | 3.3 ms | 2.5 ms |
| First Light, cold `mantis prepare` of scenes and textures | 11.0 s | 6.1 s |

These are timings on a shared 4-core Linux container and compare two builds. They do not describe a player's hardware.

- `mantis` records the inputs and outputs of each generated host in `obj/mantis/<host>/build.json` and starts the previous build again when none changed. Projects with custom targets, linked files or their own host always build. See [projects](../projects.md).
- Desktop exports of generated hosts are precompiled. The starter's executable grows from 16.8 to 29.5 MB, and Threshold's from 357 to 370 MB. Set `<PublishReadyToRun>false</PublishReadyToRun>` in `Game.csproj` to opt out.
- First Light builds its meshes in parallel, and its mesh reducer only looks again at triangles near the last collapse. Cloth and hair settle in chains that keep the order of the old solver.
- `mantis prepare` finds the nearest palette entry in vectors, converts embedded JPEG and PNG images side by side, and measures download sizes while the next texture encodes.

Outputs did not change. First Light's mesh data, 1,400 ticks of cloth, and every prepared file hash the same as on `main`. An exported build renders the same frame as before, and two exports of one project are byte-identical.

Found and left alone: samples with per-frame instance counts create a new GPU buffer each frame (issue #125), and the generated finishes embed 321 MB in Threshold's export and 193 MB in Outpost's. Lockstep transport reuses its buffers and has no per-frame allocation, by reading the code. Storing the cloth in SIMD vectors gained only 5%, so it was dropped.

`dotnet test -c Release` passes with 1,251 tests, 13 of them for the build stamp. The project, export, agent, example, asset preparation, geometry and mesh detail smoke tests pass on the same container. The remaining visual suites run in CI. Smoke tests that build hosts must not run at the same time in one checkout: exports leave out debug symbols and share the engine's `bin` folders with other builds.

Hardware timing on Metal, Direct3D and a real browser GPU is still unmeasured. The next action is the acceptance suite of issue #119 on the Mac.
