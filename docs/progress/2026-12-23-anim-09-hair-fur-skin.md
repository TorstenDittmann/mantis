**ANIM-09 · Hair, fur and skin**

- [Issue #300](https://github.com/TorstenDittmann/mantis/issues/300). `PbrMaterial.Scatter` and `ScatterDepth` draw skin, and `PbrMaterial.Hair` draws strands and fur that catch light from behind. See the [guide](../hair-fur-skin.md).
- [`HairStrands`](../../src/Mantis.Rendering/HairStrands.cs) and [`FurShells`](../../src/Mantis.Rendering/FurShells.cs) build the meshes, with cheaper forms for far away. Nothing needs sorting.
- For both, a shadow fades with the distance to what casts it. It works in the single sun map, the cascades and the shadows of local lights.
- [Onsen](../../samples/Onsen) is a moving portrait in front light, in backlight and from afar.
- Only programs that draw skin or hair contain their code. The lit template changed, so all samples with surface functions were prepared again. Other projects with surface functions need one `mantis prepare`.

@@COST@@

Verified on Linux x64 with llvmpipe and Chromium's SwiftShader: `HairTests`, `PbrMaterialTests` and `dotnet run tests/hair-skin-smoke.cs`, which compares both models with a scalar reference on both hosts.

Not done: scattering across the screen, hair that simulates or collides by itself, and physical hardware.
