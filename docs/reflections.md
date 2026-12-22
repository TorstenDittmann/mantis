# Ambient occlusion and reflections

[Render graph](render-graph.md) · [Environment lighting](environment-lighting.md) · [Temporal anti-aliasing](temporal-antialiasing.md) · [Testing](testing.md)

Three features ground lit PBR surfaces in their surroundings. Screen-space ambient occlusion (SSAO) darkens indirect light where surfaces meet. Reflection probes give rooms and streets their own environment maps. Screen-space reflections (SSR) mirror what the camera already sees on wet stone, polished floors and windows, and fall back to the probes and the scene environment where the screen has no answer.

## Turn them on

```csharp
var scene = new Scene
{
    Lighting = new Lighting(),
    Environment = Assets.Load<EnvironmentMap>("sky"),
    AmbientOcclusion = new AmbientOcclusion(),        // Radius .5 m, intensity 1
    Reflections = new ScreenReflections(),           // 24 m rays
};
scene.ReflectionProbes.Add(new ReflectionProbe(Assets.Load<EnvironmentMap>("hall"),
    Center: new Vector3(0, 2, 0), Extents: new Vector3(6, 2, 8), Blend: 1.5f));
```

Each feature is independent and requires `Scene.Lighting`. They affect batches drawn with [PBR materials](materials.md). Unlit and `Lambert` batches are unchanged.

- `AmbientOcclusion(Radius, Intensity, Samples)` searches `Radius` meters around each pixel. `Intensity` runs from zero to `AmbientOcclusion.MaxIntensity` (4). One darkens a fully enclosed corner to black. `Samples` is up to 16 points per pixel. Zero picks 8, 12 or 16 for review, standard and cinematic quality. Set `HalfResolution` to trace one of each 2 x 2 pixels and spread it to neighbors at the same distance, for slightly softer contacts. Only the indirect light (environment, sky and haze terms) is darkened, so sunlight and local lights keep their own [shadows](sun-shadows.md).
- `ScreenReflections(Intensity, MaxDistance, Steps, Thickness, MaxRoughness)` weights traced reflections over the fallback with `Intensity` (0 to 1) and traces rays up to `MaxDistance` meters. `Steps` is up to 64 depth tests per ray. Zero picks 16, 32 or 48 by quality. `Thickness` is how deep a surface in the depth buffer is assumed to be, so a ray more than that far behind it passes. With `VarySteps` the steps shift by pixel and frame, so temporal anti-aliasing can average fewer of them, but thin objects speckle while the view moves fast. Traced reflections fade out toward `MaxRoughness` (default 0.6). Rougher surfaces use the probes and environment only.
- `ReflectionProbe(Map, Center, Extents, Blend, Intensity)` is a box of half-size `Extents` around `Center` with a prepared [environment map](environment-lighting.md) captured at `Center`. Up to `ReflectionProbe.Limit` (4) probes are allowed, every map must match the size of `Scene.Environment`, and probes require `Scene.Environment`.

## How it is drawn

The render graph adds an `Occlusion` stage (ID 10). Both features need the camera depth prepass, so the `Depth` stage runs when either is set. SSR also turns on post-processing.

1. **Occlusion.** After `Depth`, a full-screen pass rebuilds each pixel's position and normal from the camera depth. It tests a fixed hemisphere of points, rotated by a 4 × 4 pattern, against the depth buffer and fades occluders that are farther than the radius. A second pass averages each 4 × 4 block with depth-aware weights, which removes the pattern. The `AmbientOcclusion` resource is read only by the opaque pass. Glass, camera views and the transparent pass keep their own ambient term.
2. **Probes.** Probe maps are stacked below the scene environment in one atlas, eight rows per map, uploaded once per set of maps. Each lit pixel weighs the probes in list order: a probe's weight is one inside its box by at least `Blend` meters, falls linearly to zero at its faces and takes only what earlier probes left. The remainder goes to `Scene.Environment`. Reflection rays are box-projected, so the map is read where the ray leaves the box, not along the ray from the capture point. Diffuse irradiance uses the same weights.
3. **Screen reflections.** The opaque and transparent lit shaders march the mirror direction through the camera depth prepass in quadratically growing steps, then refine the hit with six bisection steps. The hit is shaded from the previous frame's world color, reprojected with the previous camera, and blurred for rough surfaces. Confidence falls near the screen edge, with ray length, with roughness and for rays that point toward the camera. The rest comes from the probe and environment result.

The previous frame's world color is copied at the start of post-processing, before tone mapping, so reflections stay in the world's HDR range. The camera depth prepass alternates between two images, so each frame also has the previous depth.

### Fallback

A ray falls back to the probes and then the environment when it:

- leaves the screen or reaches `MaxDistance` without a hit,
- passes behind geometry by more than `Thickness`,
- lands on a surface that the previous frame did not see. The hit's reprojected depth is compared with the previous depth, so a pillar that just moved does not leave its old reflection behind.

### Reset the history

Hosts reset the reflection history on the first frame, a new output size or fixed scale, a change between HDR and RGBA8 storage, a camera cut (`Scene.CameraShot`), a call to `NativeHost.ResetHistory()` or `WebRenderer.ResetHistory()`, a change of reflection settings and a failed frame. A reset frame draws exactly as it would without SSR, with probes and the environment only, and tracing resumes on the next frame. When [dynamic resolution](dynamic-resolution.md) moves the scale, tracing continues with the previous frame at its old size. The desktop and web templates already call `ResetHistory()` after a replay seek. `NativeHost.ReflectionResets` and `ReflectionResetReason` report the count and the last reason (`start`, `resize`, `format`, `cut`, `request`, `settings` or `failure`), as do `WebRenderer.ReflectionResets` and `ReflectionResetReason`.

## Check the status

`NativeHost.OcclusionStatus` reads `off` or `active`. `NativeHost.ReflectionStatus` reads `off`, `active` or `reset`, where `reset` is a frame drawn without history. `ReflectionProbes`, `ReflectionSteps` and `OcclusionSamples` give what the last frame used. The browser profile reports the same values as `occlusionStatus`, `reflectionStatus`, `reflectionProbes`, `reflectionSteps`, `occlusionSamples` and `reflectionBytes`. `mantis check` reports `reflections["3d"]` with the occlusion, screen reflection and probe settings, or null. Native benchmark receipts include `occlusionStatus`, `reflectionStatus` and `reflectionResets`. Desktop `FrameTimings` include `OcclusionMs`.

## Cost

Occlusion tests 8–16 depth samples per pixel and blurs 16 more. `HalfResolution` tests them for a quarter of the pixels. Reflections add up to 64 depth tests and six refinements per lit pixel that traces, and probes add one or two atlas reads per probe in reach. Memory per pixel is two RGBA8 occlusion images (8 bytes), plus a history copy in the world format and a second 32-bit depth for reflections (12 bytes with HDR, 8 without). A 1920 × 1080 HDR frame with both adds about 41 MB, which `NativeHost.TargetBytes` and the profile's `textures.targetBytes` include. Each probe adds one environment map to the atlas. Hardware timings are not measured yet.

## Verify

```sh
dotnet run tests/reflections-smoke.cs
```

The [reflection test](../tests/reflections-smoke.cs) draws a [fixture](../tests/reflections-fixture.cs) on the desktop and in the browser at review and cinematic quality: a red lamp post on a mirror or wet stone floor in front of a wall with a glass pane, a gray block for contact occlusion, and a metal panel where a warm and a cool probe meet. It checks:

- Contact darkening on the floor beside the block, and that open floor, the block's top and the wall change by at most 2/255.
- That the traced reflection of the lamp post covers at least 60% of its mirrored silhouette below the post, with no red outside it and none without tracing.
- The offscreen fallback: with the post above the screen edge the floor shows the probe and environment, equal to a frame without SSR.
- Disocclusion: after an occluder moves, revealed pixels show the fallback, not the old object, and trace again on the next frame.
- Resets: the first SSR frame in SDR and HDR, the first frame with the post offscreen, and a replay seek with `ResetHistory()` (reason `request`) draw within 1/255 of the same frame without SSR. The traced frames after them report `active`.
- A probe transition: nine positions across the blend band must match the linear blend of the two probes within 0.02.
- HDR history, and a six-frame pan across wet stone with TAA, AO, SSR and probes together. The desktop and browser must agree on every shot within 12/255 at the 99th percentile.

[`ReflectionTests`](../tests/Mantis.Tests/ReflectionTests.cs) cover plans, validation, probe weights, box projection, the atlas, history resets and the uniform layout.

## Limitations

- Probes use prepared maps. There is no runtime capture yet, so a probe does not see moving objects.
- Reflections show the previous frame, so a fast object reflects one frame late.
- SSR sees only what the camera depth prepass sees: the back of an object, anything offscreen and anything behind the glass is the fallback.
- Only lit PBR surfaces reflect and receive occlusion. Camera views draw without either.
- Metal shaders are generated with SPIRV-Cross and have not been run on Apple hardware.
