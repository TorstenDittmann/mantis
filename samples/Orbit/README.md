# Orbit

[Shader primitives](../../docs/surface-shaders.md#shade-with-bands-and-stripes) · [Unlit materials](../../docs/surface-shaders.md#write-an-unlit-function)

A ringed planet above a lake at dusk. The light moves over twelve seconds and returns to its starting point. [Game.cs](Game.cs) draws one quad. [The shader](Art/orbit.glsl) builds the landscape and the reflection from the same coordinates.

| Look at | Try changing |
| --- | --- |
| Sharp bands of light crossing the planet | Move the three thresholds of `vgpuBandedDiffuse`. Repeat the last brightness to lose a band. |
| Blue shadows and a warm day side | Change the blue and yellow amounts in the first two components of the settings for `vgpuWarmCoolTone`. |
| Strips of color in the sky and cloud layers | Reduce the level count of `vgpuSteppedGradient`. |
| Fine lines in the rings and lake | Increase the frequency passed to `vgpuStripeMask`. The lines fade where the spacing falls below two pixels. |

## Run

From a checkout with a Release build, use the local CLI. The prepared shader ships with the sample. After editing the shader, run `mantis prepare --project samples/Orbit` with the [shader tools](../../docs/surface-shaders.md#prepare-on-a-machine-with-the-compilers).

```sh
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis play --project samples/Orbit
mantis capture --project samples/Orbit --tick 0 --width 1280 --height 720 --out artifacts/orbit.png
mantis export web --project samples/Orbit --out artifacts/orbit
dotnet run tests/orbit-smoke.cs -- artifacts/orbit
```

The [browser check](../../tests/orbit-smoke.cs) compares the replay with the CPU, samples the day and night sides, checks the moving light and compares the first and last frames. Run `dotnet run tests/examples-smoke.cs -- Orbit` for the headless replay and geometry audit.

The original scene uses the repository's [MIT license](../../LICENSE). The four shader functions adapt [vGPU primitives](https://vgpu.sh/primitives) under their [MIT license](../../src/Mantis.Rendering/vgpu-LICENSE.txt).
