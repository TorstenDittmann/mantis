# Screen functions

**Guide:** [Screen functions](../screen-shaders.md).

**Read first:** [Template](../../src/Mantis.Graphics/Shaders/post.frag), shared with the built-in lens on the desktop and in the browser, [compiler adapter](../../src/Mantis.Cli/Projects/ShaderTools.cs), [preparation](../../src/Mantis.Cli/Projects/AssetPrep.Surfaces.cs).

**Checks:** Run `ScreenShaderTests`, then `dotnet run tests/screen-smoke.cs` with glslang and naga installed. A `post.frag` change requires `compile.sh` and the views, HDR and framegraph checks.
