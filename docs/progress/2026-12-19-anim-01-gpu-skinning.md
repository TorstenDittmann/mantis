**Rigs load several mesh parts and can deform on the GPU, with bounds that culling and cached shadows trust.** This closes `ANIM-01` in [characters](../high-end-3d.md#characters-physics-and-gameplay-systems).

A rig is now a list of `SkinPart`s. Every mesh node in the active scene becomes a part, in node order: a skinned node uses its skin's palette, and a node without a skin becomes a rigid part bound to its parent node. Up to 64 mesh nodes and 64 skins, one million vertices and three million indices load. `AssetInfo.Parts` names the parts, and `SkinPose.Meshes` and `AddTo` draw them with one shared instance array. The old single-mesh constructor and `pose.Mesh` still work.

`CreatePose(SkinningMode.Gpu)` (or `pose.Mode`) keeps sampling on the CPU but only produces the joint palette. Each part's mesh carries a `GpuSkin` with the bind vertices, packed weights and palette. The host uploads bind data once, the palette when its revision changes, and runs one compute pass ([skin.comp.wgsl](../../src/Mantis.Graphics/Shaders/skin.comp.wgsl)) after uploads that writes the existing 48-byte vertex layout, so no draw shader changed. `Mantis.Gpu` gained compute pipelines and storage buffers on wgpu-native and in `gpu.js`. A pose whose palette did not change is neither uploaded nor dispatched. A changed skin that neither the camera, any sun cascade, the single sun map nor a local shadow face can see is skipped until it becomes visible (`skinsCulled`).

Bounds are conservative: each palette joint stores the bind-space box of the vertices it influences, and a pose's box is the union of those boxes under its palette. `InstanceBlocks`, transparent sorting and culling use them. A mesh with a GPU skin is never a cached static shadow caster, so cascades redraw it every frame and keep static casters cached. Temporal antialiasing copies the previous deformed buffer for motion vectors. Picking and geometry audits call `GpuSkin.Deformed()`, a CPU copy computed on request.

**Verification** on Linux with Lavapipe and Chromium SwiftShader only:

- `dotnet test -c Release`: 849 passed, 1 skipped. New: `GpuSkinningTests` (CPU match, bound containment and tightness, revisions, mode switching, shadow cache exclusion, shared instances, picking) and a multi-mesh case in `AssetRigTests`.
- `dotnet run tests/skinning-smoke.cs` with a 3-part synthetic rig (tube body, arm on its own palette, rigid hat), 10 characters, two cascades, AO and TAA:
  - Desktop and browser GPU frames match CPU frames (0.00% of pixels differ, at most 12/255) and differ 15.8–16.9% from the bind pose, so the poses are really applied.
  - Uploads per moving frame: 3,840 B against 108,480 B on the CPU. A held frame deforms nothing. The far character is culled on every pass. Static cascade redraws and cascade triangles equal the CPU run.
  - Motion vectors: 0 pixels differ by over a quarter pixel.
  - Removing the `StaticShadow` exclusion makes frame 3 differ in 2.3% of pixels, so the check catches frozen cached shadows.
- Crowd of 300 at 640×360 (software numbers, not a hardware budget):
  - Synthetic rig: pose 2.1 ms and 113 KiB uploads per frame on the GPU, against 17.2 ms and 3.1 MiB on the CPU. 884 parts deformed, 16 culled. The browser reports the same counts.
  - Pelagic manta (10,820 vertices): pose 3.2 ms and 263 KiB per frame against 77 ms and 149 MiB. The GPU keeps 149 MiB of deformed buffers resident.

**Open**

- No hardware GPU has run this yet. Measure frame time and memory on a discrete and an integrated GPU before setting crowd budgets.
- Every GPU pose has its own deformed buffer even when two characters share a pose. Sharing them, or skinning in the vertex shader for distant characters, would cut resident memory.
- Joint boxes overestimate bounds for long limbs with spread weights; the unit test bounds the overestimate at 80% of the box.
