# Etch

[Illustration shaders](../../docs/surface-shaders.md#illustrate-a-moving-model) · [Flow XDoG](../../docs/post-effects.md#flow-xdog-lines) · [Ornithopter](../Ornithopter)

![A brass dragonfly with enamel wings lifts off a technical drawing](../../docs/etch.jpg)

A leather field book opens on a pen drawing. Color spreads from the two pivots out to the wingtips, the gears turn and the dragonfly lifts off the page. Fourteen seconds later the book is closed again.

## Watch the loop

The prepared materials and artwork ship with the sample. From the repository root with the Release CLI built, run the film or capture a frame.

```sh
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis play --project samples/Etch
mantis capture --project samples/Etch --tick 420 --quality cinematic --width 1280 --height 720 --out artifacts/flight.png
mantis export web --project samples/Etch --no-aot --out artifacts/etch-web
```

Use `?tick=180` or `?tick=420` on the web export to compare the drawing and the flight.

| Tick | What to look for |
| --- | --- |
| 0 | The cover, spine, endpaper and page block are separate surfaces. The moving cover casts a shadow across the desk. |
| 180 | The dragonfly sits flat against the page. A [tonal art map](../../src/Mantis.Rendering/TonalArtMap.cs) supplies six densities of pen strokes. Flow XDoG follows the contours of the graded picture. |
| 270 | An Oklab blend moves across the model as the wing hinges start working. The contour effect fades to zero. |
| 420 | A view-dependent tone ramp and shaped highlights pick out the enamel and brass. Watch the wing shadows change as the insect banks. |
| 840 | The clock wraps exactly to the opening pose. |

[Game.cs](Game.cs) evaluates the camera, hinge, wing drive and color wash from a single fractional tick. The mechanical parts stay in local space until the last transform flattens or lifts the model. [Book.cs](Book.cs) builds the book and fountain pen. [The specimen shader](Art/specimen.glsl) keeps the ink attached to each moving part.

## Check the sample

After the web export above, run these checks from the repository root. The browser test serves the files locally and compares the WebGPU build with the CPU replay.

```sh
dotnet run tests/examples-smoke.cs -- Etch Ornithopter
dotnet run tests/smooth-motion-smoke.cs -- Etch
dotnet run tools/stage-web.cs -- artifacts/etch-web artifacts/etch-site
dotnet run tests/etch-smoke.cs -- artifacts/etch-site
```

## Edit the art

After editing the GLSL, run `mantis prepare --project samples/Etch` with the [shader tools](../../docs/surface-shaders.md#prepare-on-a-machine-with-the-compilers). The cover mask and page art are original SVGs. To refresh their PNGs with Inkscape and the URW Base 35 fonts C059 and Z003, run the following in this directory.

```sh
inkscape Art/cover.svg --export-filename=Assets/cover.png
inkscape Art/plate.svg --export-filename=Assets/plate.png
```

Etch and the shared [Ornithopter models](../Ornithopter/Art), wings and linkage are original Mantis work under the MIT license. Keep the two sample directories beside each other. The five [vGPU primitives](https://vgpu.sh/primitives) and Björn Ottosson's Oklab matrices are covered by the [MIT notices](../../src/Mantis.Rendering/vgpu-LICENSE.txt).
