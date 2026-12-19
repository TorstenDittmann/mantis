**Single-sided mapped materials cull back faces in the rasterizer**

Single-sided `SurfaceMaps` materials hid their back faces only with a fragment discard, because one draw can mix mirrored and unmirrored instances. Every pipeline used `CullMode = None`. The hidden fragments still ran, and on Apple's tile-based GPUs a program that can discard also loses hidden surface removal. In Glasshouse that cost more than half of each frame.

- [InstanceBlocks](../../src/Mantis.Rendering/InstanceBlocks.cs) gains `Orientation`: 1 when no instance mirrors the mesh, -1 when all do and 0 when they mix. It refreshes with the block bounds.
- [FaceCulling.cs](../../src/Mantis.Graphics/FaceCulling.cs) keeps culled variants of the mapped color, transparent, camera prepass and shadow cutout programs. [DrawBatches](../../src/Mantis.Graphics/GpuHost.cs) picks back-face culling for unmirrored batches and front-face culling for mirrored ones. Mixed batches and double-sided materials keep the unculled program. The shader test then never fails, so the image is the same.
- `MANTIS_CULL_FACES=0` turns it off. [Visibility](../visibility.md#back-faces-of-single-sided-materials) describes it.

Verification on macOS arm64 (Metal), `mantis benchmark --quality auto --tick 0 --frames 120 --width 2560 --height 1440`, median ms with and without culling: Glasshouse 17.6 and 38.7, Threshold 26.1 and 29.7, Foundry 9.4 and 12.0, Clerestory 28.5 and 34.9. Cinematic captures of Glasshouse, Threshold, Foundry, Clerestory and Meridian are pixel-identical with and without culling. `dotnet test -c Release` passes, with two new orientation tests. One run had a single failure that did not repeat in five reruns, which matches the known skinning allocation flake.

Open: surface shader programs are not culled yet. A batch with both windings could be split by winding instead of falling back.
