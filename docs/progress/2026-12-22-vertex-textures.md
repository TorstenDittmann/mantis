**Vertex functions read 2D textures**

- A [vertex function](../surface-shaders.md#read-textures-in-a-vertex-function) can read the surface's own `"2d"` and `"color"` textures and the project's global textures with `textureLod`. No Man's Village needs it for rain drops and splashes that look up where the rain stops.
- `prepare` declares only the textures the function names, in bind group 0 of the vertex stage ([AssetPrep.Surfaces.cs](../../src/Mantis.Cli/Projects/AssetPrep.Surfaces.cs)). The engine templates did not change, so no project or sample needs a fresh `prepare`.
- [SurfaceInputs.cs](../../src/Mantis.Graphics/SurfaceInputs.cs) binds them in the color, transparent, shadow, camera depth, motion and accumulation passes. A function without textures binds nothing new.
- 3D textures and `Batch.Data` still do not reach the vertex stage. The motion pass reads this frame's textures for both frames.


Verification on Linux with Lavapipe and Chromium's SwiftShader WebGPU:

- `dotnet run tests/vertex-smoke.cs` draws its meadow a further way: the strength of each column of blades comes from a surface texture and the lift from a global one. Frames and motion vectors match the parameter-driven bend on the desktop, and frames match in the browser, with cascaded shadows, ambient occlusion, contact shadows and TAA on.
- `dotnet run tests/accumulation-smoke.cs` scales a splat by a texture in its vertex function and still matches the reference on both hosts.
