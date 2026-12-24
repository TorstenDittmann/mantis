**Captured scenes draw as Gaussian splats, together with models**

Roadmap: [#559](https://github.com/TorstenDittmann/mantis/issues/559) (IMPORT-07, captured scenes).

**Change.** A `splats` section in the recipe imports a capture from PLY or from glTF with `KHR_gaussian_splatting`, places and crops it, takes boxes to collide with and packs it with up to three coarser levels. `assets.Splats(id)` reads it and `Scene.Splats` draws it. Compute shaders sort the visible splats in every frame. A stage of its own draws them after the opaque meshes, tests them against the depth of those and writes depth where they cover. Splats of several clouds sort together. The [guide](../splats.md) has the settings and limits.

Verification: `dotnet run tests/splats-smoke.cs` compares the renderer with the same splats drawn one by one on the CPU, from four sides and with meshes in front, inside and behind. `dotnet run tests/splat-scan-smoke.cs` compares splats of the CC0 boulder in Kopje with the scan itself from seven places. Both also compare the browser with the desktop. `SplatTests` and `SplatAssetTests` cover both file formats, damaged files, packing, levels, colliders, recipes and credits.

**Limits.** No free capture of an old town was found, so the test cloud is made from a photo scan with `tools/scan_to_splats.py` rather than trained from photos. No file of a real trainer has been checked, only files written in the same layout. Times on a graphics card are not measured. Splats cast no shadows, camera views do not show them, and a cloud loads whole.

Next: a walk through a scanned old town as a sample, and streaming of single groups when a scene no longer fits in memory.
