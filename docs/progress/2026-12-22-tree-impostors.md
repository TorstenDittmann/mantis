**Far trees drawn as impostors, and light through leaves**

- `Impostor.Bake` draws meshes from 48 directions into textures with color, normal, depth, thinness and material, and returns a card of twelve triangles, a shadow hull and the error at which to switch ([guide](../impostors.md)). It serves as the last level of a `FoliageLayer`, which had no cheap form for a wood of leafy trees. It follows [LAND-02](https://github.com/TorstenDittmann/mantis/issues/282) and bends with the wind of [LAND-03](https://github.com/TorstenDittmann/mantis/issues/283). No Man's Village asked for both parts.
- The card is lit by the ordinary lit program, so it takes the sun, local lights, shadows, haze, wetness and snow. The bake is a CPU rasterizer. It needs no preparation, gives the same result on every host and writes nothing.
- `PbrMaterial.Translucency` and `TranslucencyDepth` let light through [leaves, grass and cloth](../materials.md#let-light-through-leaves-and-cloth). Surface functions set `s.translucency`. A material without it looks as before.
- The draw block grew. A surface prepared before still draws, but stops with a request to run `prepare` when its material has `Translucency`. The samples and the embedded surfaces are prepared again.
- [Ridgeway](../../samples/Ridgeway) uses both. Its pines end in an impostor instead of a third mesh, and its plants let the low sun through.

Verification on Linux with Lavapipe and Chromium's SwiftShader WebGPU:

- `dotnet run tests/impostor-smoke.cs` compares three trees with their impostors in front light, back light, from above, under snow, at night and in wind on both hosts. Outlines overlap by 79 to 93 %. Mean colors differ by at most 6.7 of 255. It also checks motion vectors and measures the light that passes a thin sheet.
- The same test times a wood of 2,400 trees at 1920 × 1080 on llvmpipe with four cores: 398 ms with full meshes, 150 ms with the simplest leafy meshes and 72 ms with impostors.
- `dotnet test -c Release` passes, with new tests in `ImpostorTests` and `PbrMaterialTests`.

Not tested: a hardware GPU, macOS and Windows. The timings come from a software renderer and only compare the three forms with each other. The card has flat depth, so trees that touch cut each other along a straight line. Next: time the wood on a GPU with `mantis benchmark`, and try the card in No Man's Village.
