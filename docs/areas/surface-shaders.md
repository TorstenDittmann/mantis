# Surface shaders

**Guide:** [Surface shaders](../surface-shaders.md).

**Read first:** [Template](../../src/Mantis.Graphics/Shaders/lit.frag), [vertex templates](../../src/Mantis.Graphics/Shaders/lit.vert) and [motion](../../src/Mantis.Graphics/Shaders/motion.vert), [compiler adapter](../../src/Mantis.Cli/Projects/ShaderTools.cs), [preparation](../../src/Mantis.Cli/Projects/AssetPrep.Surfaces.cs), [programs per pass and material state](../../src/Mantis.Graphics/SurfacePipelines.cs), [material state](../../src/Mantis.Rendering/MaterialState.cs), [textures, globals and instance data](../../src/Mantis.Rendering/MaterialInputs.cs) and [their bindings](../../src/Mantis.Graphics/SurfaceInputs.cs). A vertex function finds `Batch.Data` in the last row of the transforms, which `DataInstances` writes there.

**Checks:** Run `SurfaceShaderTests`, then `dotnet run tests/surface-smoke.cs`, `dotnet run tests/vertex-smoke.cs`, `dotnet run tests/unlit-smoke.cs` and `dotnet run tests/inputs-smoke.cs` with glslang and naga installed, and `dotnet run tests/verdigris-smoke.cs` on a [Verdigris](../../samples/Verdigris) web export. A template change requires `compile.sh` and fresh `prepare` runs for samples.
