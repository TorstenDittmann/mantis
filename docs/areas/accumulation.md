# Accumulation layer and resolve functions

**Guide:** [Accumulation layer and resolve functions](../accumulation.md).

**Read first:** [Host passes](../../src/Mantis.Graphics/AccumulationPass.cs), [splat program](../../src/Mantis.Graphics/Shaders/accum.frag), [resolve template](../../src/Mantis.Graphics/Shaders/resolve.frag), [effects](../../src/Mantis.Rendering/ResolveShader.cs), [compiler adapter](../../src/Mantis.Cli/Projects/ShaderTools.cs).

**Checks:** Run `AccumulationTests` and `RenderGraphTests`, then `dotnet run tests/accumulation-smoke.cs` with glslang and naga installed. A template change requires `compile.sh` and `dotnet run tests/framegraph-smoke.cs`.
