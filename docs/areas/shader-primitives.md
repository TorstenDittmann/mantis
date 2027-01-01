# Shader primitives

**Covers** [Illustrated lighting, stepped gradients and stripes](../surface-shaders.md#shade-with-bands-and-stripes), [room mapping, film, temperature, grain and flow](../surface-shaders.md#light-a-rainy-street) and [ink, highlights and Oklab](../surface-shaders.md#illustrate-a-moving-model) in C# and prepared GLSL.

**Read first** [CPU functions](../../src/Mantis.Rendering/ShaderPrimitives.cs), [GLSL](../../src/Mantis.Graphics/Shaders/Primitives), [function selection](../../src/Mantis.Cli/Projects/VgpuFunctions.cs), [tonal art maps](../../src/Mantis.Rendering/TonalArtMap.cs) and [shader preparation](../../src/Mantis.Cli/Projects/AssetPrep.Surfaces.cs). Both the receipt and the individual program depend on the selected code.

**Checks** Run `ShaderPrimitivesTests` and `dotnet run tests/shader-primitives-smoke.cs` with the [shader tools](../surface-shaders.md#prepare-on-a-machine-with-the-compilers). The latter compares the same inputs on Vulkan and Chromium WebGPU against C#.
