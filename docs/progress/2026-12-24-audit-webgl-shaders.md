**Engine audit, the last WebGL shader code, December 24, 2026.**

- The browser has run the same WGSL as the desktop since it moved to WebGPU, but every shader source still carried a WebGL form that nothing compiled for a game. Those branches are gone, about 600 lines. `WGPU` and `WEB` no longer exist as defines.
- `mantis prepare` no longer compiles a WebGL form of each project function only to throw it away. It starts glslang half as often for surface, screen and resolve functions.
- The prepared files of the engine and the samples have new names, because the name covers the template. A game prepares its functions again the next time it runs `prepare`. Older prepared files keep working.

```sh
sh src/Mantis.Graphics/Shaders/compile.sh
dotnet run tools/particle-shaders.cs -- --check
dotnet run tests/surface-smoke.cs
dotnet run tests/screen-smoke.cs
dotnet run tests/accumulation-smoke.cs
dotnet run tests/textures-smoke.cs
dotnet run tests/unlit-smoke.cs
dotnet run tests/vertex-smoke.cs
```

No picture changes. `compile.sh` writes byte for byte the same WGSL files as before, and the WGSL in all 67 prepared surfaces of the samples and the engine is identical too.

Preparing BridgeWakes needs `--target web` and the Sculta compiler from [docs/sculta.md](../sculta.md). The other samples use the default target.
