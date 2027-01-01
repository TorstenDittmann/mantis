**Illustrated lighting and filtered patterns**

No roadmap ID. [Orbit](../../samples/Orbit) shows the four [vGPU primitives](../surface-shaders.md#shade-with-bands-and-stripes) in one unlit draw. The CLI embeds the GLSL and links the helpers called by each stage. Only the affected programs depend on their contents. [ShaderPrimitives](../../src/Mantis.Rendering/ShaderPrimitives.cs) provides the same calculations for CPU texture baking. The [MIT notice](../../src/Mantis.Rendering/vgpu-LICENSE.txt) travels with the prepared code, SDK and exports.

```sh
dotnet build -c Release
dotnet test -c Release --no-build --filter FullyQualifiedName~ShaderPrimitivesTests
dotnet run tests/shader-primitives-smoke.cs
dotnet run tests/examples-smoke.cs -- Orbit
dotnet run tests/smooth-motion-smoke.cs -- Orbit
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Orbit --no-aot --out artifacts/orbit
dotnet run tools/stage-web.cs -- artifacts/orbit artifacts/orbit-site
dotnet run tests/orbit-smoke.cs -- artifacts/orbit-site
```

SwiftShader Vulkan and Chromium WebGPU each matched 1,024 C# reference pixels within 0.5 of one sRGB level. The staged browser export matched the replay and repeated its opening image at tick 720. Editing the stepped gradient invalidated Orbit and left Verdigris current. The Outpost trace still matched through tick 270.

All 3,004 Release tests passed with Pillow enabled. The surface, unlit, vertex, material input, screen, Verdigris and installed SDK checks passed. The packaged CLI and checkout prepared identical bytes from the guide's shader. Physical GPU performance and phone builds remain untested.
