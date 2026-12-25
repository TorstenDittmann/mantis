# Light a scene from a panorama

The [Ornithopter film](../samples/Ornithopter) puts bright panels and dark gaps around the camera. As this environment turns, the chrome eyes show individual panels, the brass wings reflect wider bands of light and the dark dial picks up a soft fill. The camera and mechanism return to exactly the same pose at ticks 0 and 480.

For Radiance `.hdr` files, [bake with the CLI](preparation.md#bake-a-lighting-panorama). Use the following API for an array of linear RGB values.

## Bake once

A panorama is an equirectangular array of linear RGB radiance, with rows starting at the top. A value of 4 is four times as bright as 1. An ordinary image encoded for display needs sRGB decoding first. [The sample](../samples/Ornithopter/Softboxes.cs) generates floating-point values directly.

```csharp
using System.Numerics;
using Mantis.Rendering;

static void Prepare(Vector3[] radiance, int width, int height, Stream output)
{
    var studio = EnvironmentMap.Bake(width, height, radiance, size: 32, samples: 128);
    studio.Save(output);
}
```

The center of the panorama faces +X. Three quarters of the way across faces +Z. The top points along +Y. The longitude wraps at ±π. Input values must be finite and in [0, 65504]. The face size can be 1 through 256 and sample count 1 through 4096. More samples increase bake time. They do not increase GPU storage.

Bake outside the frame loop. If only the sky's color changes, bake it once and call `Tinted` for each color. It scales the filtered light, which gives the same map as baking the scaled radiance, up to rounding. For production, distribute the same saved map to all hosts. Floating-point calculations during independent bakes can vary between runtimes. The [versioned stream](../src/Mantis.Rendering/EnvironmentMap.cs) begins with `MIBL`, a little-endian 16-bit version and a 16-bit face size. A SHA-256 checksum follows the half-float pixel data. Both methods leave the stream open. Load reads a single complete map and rejects trailing bytes.

## Rotate without uploading again

Use a [lit PBR scene](materials.md#start-with-constant-factors). Load the map at initialization, keep the same object and treat its pixels as immutable.

```csharp
var studio = EnvironmentMap.Load(input);
scene.Environment = new EnvironmentLighting(studio, Rotation: MathF.PI / 2, Intensity: 1);
```

Assign a new `EnvironmentLighting` with the same map to change the angle or brightness each frame. Positive angles rotate the light field around +Y in radians. Intensity must be finite and nonnegative. Zero intensity disables indirect light while keeping the map loaded. If you raise the intensity to fill shadows, set `Reflections` to one over it, so that water and polished surfaces do not mirror a sky brighter than the drawn one. It scales only the reflections of this map, from 0 to 1, and is 1 by default. Setting `scene.Environment = null` restores the original constant ambient term and releases the texture on the next draw.

The environment illuminates PBR surfaces alongside the sun and [local lights](local-lights.md). It does not draw a visible sky, cast additional shadows or reflect objects elsewhere in the scene. Add [reflection probes and screen-space reflections](reflections.md) for local reflections, or [bake indirect light](baked-light.md) for rooms the sky does not reach. Enable [world HDR](hdr.md) to preserve bright reflections through exposure and tone mapping.

## Estimate the cost

The offline filter stores six GGX reflection levels at perceptual roughness 0.0, 0.2, …, 1.0. It also stores diffuse irradiance divided by π and a two-channel lookup for the view-dependent specular response. Each cube face has a one-texel gutter. The shader interpolates between two reflection levels and samples the diffuse and response tables. The atlas uses linear filtering and four 16-bit channels.

For face size `s`, total bytes are `6 × 8 × (s + 2)² × 8`. Size 32 costs 443,904 bytes. Rotation and intensity changes use uniforms. Replacing the map uploads its full payload. The two renderers keep one map per scene draw.

Use CLI or MCP `check` and read `environment["3d"]` for the initial dimensions, byte count, angle and intensity. Inspect `textures.environmentBytes` in the [browser profile or native last frame](render-profiling.md). The value is separate from the base atlas and render targets.

## Reproduce the comparison

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~Environment'
dotnet run tests/environment-smoke.cs -- --out artifacts/studio
```

Use the [visual test prerequisites](testing.md#visual-checks-without-hardware-acceleration) and a new output folder. The [test](../tests/environment-smoke.cs) predicts the chrome highlight position from the light and camera directions. It measures the half-peak area on polished and rough spheres, compares both sides of a matte vase and verifies that rotation, intensity changes, removal and reloading have the expected texture costs.
