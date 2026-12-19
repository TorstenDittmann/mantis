**Accumulation layer and project resolve functions**

Supports `ENV-03` and `VFX-02` without checking either box. Neither ships a reusable water or smoke model yet.

- Batches flagged `RenderPass.Accumulate` add `vertex color × instance color × footprint` into a half-float RGBA layer the size of the main camera. The footprint is a soft disc over the mesh UV square. Each splat is tested against the camera depth in its fragment program, so multisampled worlds need no depth resolve, and it never writes depth. `SoftDistance` fades splats near the opaque surface behind them. See [Accumulate and resolve](../accumulation.md).
- `Scene.Resolve` takes a `ResolveEffect` from a project resolve function, prepared under `resolves` in `Art/prepare.json` with glslang and naga like screen functions. The function reads the layer, scene depth, eye, per-pixel ray, sun, eight parameters and `Lighting.EyeTime.w`, and blends premultiplied color over the world. The template adds `noise3`, `noise33`, `fbm3` and `hash31`.
- The render graph gains `Accumulate` (ID 11) and `Resolve` (ID 12) after `Transparent` and before `Atmosphere`, and `AccumulationLayer` and `ResolvedColor` resources. `ForScene` now caches 16,384 plans. Both read the camera depth: the prepass when an earlier stage needs one, otherwise the opaque pass's own depth copy.
- `StaticGeometry` and `LodGroup` keep accumulation batches by camera visibility. Profiles report an `accumulation` pass.
- The engine has no waterfall code. First Light's original film drew its falls this way: splatted parcels in a fluid buffer and one full-screen pass that rebuilt the sheet. PR 59 can port them onto these primitives.

Verified on Linux with software Vulkan (lavapipe) and Chromium WebGPU over SwiftShader: `dotnet run tests/accumulation-smoke.cs` matches every pixel of both hosts with its reference within 3 of 255, and `framegraph-smoke.cs`, `screen-smoke.cs`, `atmosphere-smoke.py` and `soft-smoke.cs` pass. `dotnet test -c Release` passes. Not run on Metal, Direct3D 12 or hardware GPUs.

Next: port First Light's falls (PR 59) and measure the layer's cost at 1080p on hardware.
