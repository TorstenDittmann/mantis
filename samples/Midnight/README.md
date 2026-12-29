# Midnight

[Shader primitives](../../docs/surface-shaders.md#light-a-rainy-street) · [Live reflections](../../docs/reflections.md#live-reflections) · [Unlit materials](../../docs/surface-shaders.md#write-an-unlit-function)

![A yellow taxi passes the neon diner in the rain](../../docs/midnight.jpg)

A yellow cab passes an all-night diner in the rain. At five seconds it crosses the door. Four seconds later the camera dips to the reflection of the sign in an oil slick. The shot loops after twelve seconds.

## Run the sample

The prepared shaders ship with the sample. Run these commands from a checkout with a Release build.

```sh
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis play --project samples/Midnight
mantis capture --project samples/Midnight --tick 300 --width 1280 --height 720 --out artifacts/cab.png
mantis sequence --project samples/Midnight --tick 0 --until 718 --stride 2 --width 1280 --height 720 --out artifacts/midnight-frames
```

After editing the GLSL, run `mantis prepare --project samples/Midnight` with the [shader tools](../../docs/surface-shaders.md#prepare-on-a-machine-with-the-compilers).

## Find the five primitives

| Look at | How it works | Try changing |
| --- | --- | --- |
| [The windows](Art/glass.glsl) | `vgpuInteriorMapping` traces from the glass to the walls of a virtual room. The panes of the diner share one room and panorama. | Halve the depth and watch the back wall as the camera passes. |
| [The puddle](Art/road.glsl) | `vgpuThinFilmFresnel` computes the RGB reflectance of oil over water. The shader uses it to tint the material and adds the color difference to the light from a live floor mirror. | Change the thickness in nanometres. A constant thickness leaves only the angle-dependent change. |
| [The street lamps](Art/front.glsl) | `vgpuBlackbodyColor` gives the glowing bulbs their color. [The light on the pavement](Diner.cs) uses the same temperature in C#. | Change both 2350 K values to 5100 K to match the headlights. |
| [The steam](Art/steam.glsl) | `vgpuCurlNoise` bends two rising layers of vapor. The shader samples a closed path through the velocity field so the motion repeats. | Change the first two components of the position scale to adjust the size of the swirls. |
| [The steel below the counter](Art/front.glsl) | `vgpuBrushedGrain` changes the surface normal, color and roughness. A pixel-width fade keeps distant strokes from sparkling. | Turn the strokes by changing the direction to `vec2(0., 1.)` and apply the slope along X. |

[Game.cs](Game.cs) keeps the camera, wheels, lights and shader clock on the same fractional tick. The [rain](Art/fall.glsl) repeats a whole number of times per shot. The taxi returns to its starting point outside the camera and the mirror.

## Check the loop

```sh
dotnet run tests/examples-smoke.cs -- Midnight
dotnet run tests/smooth-motion-smoke.cs -- Midnight
mantis export web --project samples/Midnight --no-aot --out artifacts/midnight-web
dotnet run tests/midnight-smoke.cs -- artifacts/midnight-web
```

The [headless check](../../tests/Examples/Midnight.cs) verifies the taxi crossing and audits the geometry. The [browser check](../../tests/midnight-smoke.cs) compares the replay with the CPU, checks the mirror and the colors of the sign and oil, and compares the first and final frames.

## Credits

The original diner, scene and shaders use the repository's [MIT license](../../LICENSE). [Game.csproj](Game.csproj) shares the house builder, model reader, taxi, asphalt maps, panoramas and shop signs with [The Metropolis](../Metropolis). Its [credits](../Metropolis/ASSETS.md) list the CC0 assets, authors and fonts. The floor mirror follows [Kerbside](../Kerbside).

The five functions adapt [vGPU](https://vgpu.sh/primitives) under the [MIT license](../../src/Mantis.Rendering/vgpu-LICENSE.txt). The noise implementations use [improved Perlin noise](https://vgpu.sh/primitives/improved-perlin-noise), [simplex noise](https://vgpu.sh/primitives/simplex-noise) and the single-input [PCG hash](https://vgpu.sh/primitives/pcg-hash). The film integrates 32 wavelengths with the [Wyman, Sloan and Shirley color matching functions](https://jcgt.org/published/0002/02/01/).
