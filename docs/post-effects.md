# Post effects

[Color pipeline](hdr.md) · [Temporal anti-aliasing](temporal-antialiasing.md) · [Render graph](render-graph.md) · [Testing](testing.md)

Four camera effects build on the [HDR world](hdr.md): automatic exposure, color grading, depth of field and motion blur. Each has its own setting on `Scene` and turns on or off without the others. Together with [bloom](hdr.md#bloom) and manual exposure they cover the usual film controls of a game camera.

```csharp
var scene = new Scene
{
    Lighting = lighting,
    HdrExposure = 0,                                   // Required. With AutoExposure it is a compensation in stops.
    AutoExposure = new AutoExposure(),                 // Meter the view and adapt over time.
    Grading = new ColorGrading(Temperature: .2f, Contrast: 1.1f),
    DepthOfField = new DepthOfField(FocusDistance: 4), // Sharp at four meters.
    MotionBlur = new MotionBlur(),                     // 180° shutter.
    Bloom = new Bloom(),
};
```

Every effect requires `Scene.HdrExposure`, like bloom. They run on the main camera only. [Camera views](camera-views.md) and the HUD do not use them, so menus, text and overlays stay sharp and ungraded. If HDR falls back to RGBA8, the effects turn off and the frame still draws.

## Order in a frame

The post-process stage runs these steps in exposed linear light, then the tone curve:

1. [Temporal anti-aliasing](temporal-antialiasing.md) resolves its history.
2. Depth of field blurs by view depth.
3. Motion blur smears along the motion vectors.
4. Automatic exposure meters the result and adapts.
5. Bloom spreads the brightest light, after exposure.
6. White balance, contrast and saturation, the ACES curve, then lift, gain and gamma, then `PostTint`, the lens and any [screen function](screen-shaders.md).

`NativeHost.ActiveEffects` and the browser profile's `effects` list the steps that ran in the last frame: `temporal`, `depthOfField`, `motionBlur`, `autoExposure`, `bloom` and `grading`. `mantis check` reports the settings under `postEffects["3d"]`.

## Automatic exposure

Automatic exposure keeps a scene readable when the camera walks from sunlight into a dim room. The host averages log2 luminance over the frame, picks the exposure that maps that average to middle gray (0.18) and moves toward it over time.

| Setting | Default | Range | Effect |
| --- | --- | --- | --- |
| `MinStops` | −8 | −12–12 | The lowest automatic exposure, for the brightest views. |
| `MaxStops` | 8 | −12–12 | The highest automatic exposure, for the darkest views. |
| `LightAdaptation` | 3 | 0–100 | Rate per second while the view gets brighter and exposure falls. |
| `DarkAdaptation` | 1 | 0–100 | Rate per second while the view gets darker and exposure rises. |

`Scene.HdrExposure` adds a compensation on top: `+1` keeps the scene one stop brighter than the meter suggests. Adaptation is exponential. After one second at rate r, 1 − e^−r of the gap is closed, so the default eye reaches 63% of the change in a second when entering a dark room and 95% when stepping into light.

- **Time.** Adaptation follows `Lighting.EyeTime.W`, the seconds a lit scene already passes to the shaders. A paused game or a frame drawn twice at the same tick does not adapt, and a replay adapts the same way every time. One frame adapts by at most one second.
- **Cuts and seeks.** A new `Scene.CameraShot` jumps to the metered exposure, as does the first frame and turning the effect back on. `NativeHost.ResetHistory()` and `WebRenderer.ResetHistory()` do the same after a replay seek.
- **Metering.** The first pass averages log luminance in 16 × 16 pixel blocks after clamping luminance to 2^−10–2^14. Each edge block contributes in proportion to its covered pixels. Above 256 blocks, a [compute pass](../src/Mantis.Graphics/Shaders/meter.comp.wgsl) combines them into 16 weighted means. The final pass adapts the exposure in a 1 × 1 target. It can read the original blocks directly for small pictures or when the extra resources are unavailable. Bloom and grading read the result on the GPU.

`AutoExposure.Target` and `AutoExposure.Adapt` compute the same values on the CPU, for gameplay that reacts to the light or for tests.

## Color grading

`ColorGrading` changes the look of a shot without touching materials.

| Setting | Default | Range | Effect |
| --- | --- | --- | --- |
| `Temperature` | 0 | −1–1 | Positive is warmer (amber), negative cooler (blue). |
| `Tint` | 0 | −1–1 | Positive is more magenta, negative more green. |
| `Contrast` | 1 | 0–4 | Contrast around middle gray in log space. |
| `Saturation` | 1 | 0–4 | Zero is grayscale, two doubles the chroma. |
| `Lift` | (0, 0, 0) | −1–1 | Moves black toward the value per channel. |
| `Gamma` | (1, 1, 1) | 0.1–10 | Midtone power. Above one brightens midtones. |
| `Gain` | (1, 1, 1) | 0–4 | Multiplies the highlights per channel. |
| `DarkHue` | 0 | 0–1 | Keeps the hue of dark colors. Raise it for night scenes where brown steam or wood turns pure red or yellow. |

```csharp
scene.Grading = new ColorGrading(Temperature: -.3f, Contrast: 1.2f, Saturation: .7f)
{
    Lift = new(0, .01f, .03f),     // Blue-green shadows.
    Gain = new(1.05f, 1, .95f),    // Warm highlights.
};
```

White balance, contrast and saturation act on exposed linear light before the tone curve, so they respond to the whole dynamic range. `Temperature` and `Tint` move the assumed illuminant along the CIE daylight locus. `ColorGrading.Balance` gives the resulting RGB multipliers, normalized to a luminance of one. Lift, gain and gamma act on the tone-mapped result in [0, 1]: `pow(clamp(x × gain + lift × (1 − x)), 1 / gamma)`. `PostTint` still applies after the grade.

## Depth of field

`DepthOfField` keeps one distance sharp and blurs what lies in front of or behind it, like a camera lens.

| Setting | Default | Range | Effect |
| --- | --- | --- | --- |
| `FocusDistance` | 10 | > 0 | View depth of the sharpest plane, in world units. |
| `FocusRange` | 0 | ≥ 0 | Depth on each side of the plane that stays fully sharp. |
| `Radius` | 0.01 | 0–0.1 | The largest blur radius as a fraction of the output height, at most 32 pixels. |

A surface at view depth d blurs by `Radius × min(max(|d − FocusDistance| − FocusRange, 0) / d, 1)`. Distant surfaces approach the full radius, and anything nearer than half the focus distance reaches it. `DepthOfField.Blur` returns the radius in pixels. Animate `FocusDistance` for a focus pull. Depth of field reads the camera depth of every opaque surface after the world is drawn, from the opaque pass or from the prepass when another feature needs one, and needs a perspective camera.

Each pixel gathers 48 taps on a Vogel disk of the full radius (after Gustafsson's single-pass bokeh). A tap counts where its own blur reaches the pixel. Taps behind the pixel may not spread farther than twice its blur, so an in-focus subject keeps its edge against a blurred background, while a blurred foreground spreads over it. Both hosts round the same tap offsets, which `DepthOfField.FillTaps` computes on the CPU.

## Motion blur

`MotionBlur` smears moving objects and camera turns along their screen motion. `Shutter` is the fraction of the frame interval the shutter stays open: 0.5 is the common 180° shutter, 1 the longest blur.

```csharp
scene.MotionBlur = new MotionBlur(Shutter: .5f);
```

Motion blur reads the [motion vectors](temporal-antialiasing.md#turn-it-on) of temporal anti-aliasing: the camera, rigid instances updated in place or replaced, meshes that call `MarkVerticesChanged` and foliage. It works with or without `Scene.Temporal`. Without it, the motion stage runs without jitter and without history targets. A camera cut (`Scene.CameraShot`) and a replay seek draw one frame without motion.

The blur follows McGuire's reconstruction filter. A first pass finds the longest streak in each 32 × 32 tile. Each pixel then gathers 16 taps along the longest streak of its neighboring tiles. Nearer taps smear over the pixel where their own streak reaches it, and farther taps show through where the pixel's streak uncovers them. So a moving object blurs past its silhouette while still background stays sharp. Streaks are capped at 32 pixels on either side. The motion of each frame drives the blur, so the streak length follows the frame rate, like a real shutter. Transparent batches use the motion of what is behind them. The background, including a sky that skips depth, blurs with the camera's rotation.

## Cost

| Effect | Targets | Work per pixel |
| --- | --- | --- |
| Automatic exposure | RGBA16F block means and two 1 × 1 targets, plus a 256-byte buffer and 256-byte RGBA32F row for parallel reduction | One read per pixel, one per block and up to 16 intermediate means |
| Color grading | None | A few operations in the existing pass |
| Depth of field | One RGBA16F frame and the camera depth target | 49 color and 49 depth reads |
| Motion blur | One RGBA16F frame and 1/1,024 for tiles, plus the motion stage | 9 tile reads, 17 color and 17 motion reads |

`TargetCount` and `TargetBytes` on the desktop and `textures.targetBytes` in the browser profile include the effect targets. At 1920 × 1080, depth of field and motion blur add about 16.6 MB each.

The [effects test](../tests/effects-smoke.cs) with `--timings` measures each effect alone at 640 × 360 against the same frame without effects, as the median of repeated draws:

| Host | Frame without effects | Automatic exposure | Grading | Depth of field | Motion blur | All, with TAA and bloom |
| --- | --- | --- | --- | --- | --- | --- |
| SDL, software Vulkan (lavapipe) | 3.4 ms | +3.2 ms | +0.3 ms | +30.7 ms | +7.0 ms | +73.3 ms |
| Chromium WebGL (SwiftShader) | 11.1 ms | +2.2 ms | +0.0 ms | +85.4 ms | +9.2 ms | +217.4 ms |

These timings come from the earlier SDL and WebGL hosts, before both moved to WebGPU. They are software timings on a shared CPU and vary by about a third between runs. Depth of field includes the camera depth prepass it turns on. For hardware measurements of exposure see the [renderer benchmark](progress/2026-12-27-renderer-scaling.md).

## Verify

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~PostEffectTests'
dotnet run tests/effects-smoke.cs -- --timings
```

The [effects test](../tests/effects-smoke.cs) draws a [fixture](../tests/effects-fixture.cs) of emissive quads at known view depths on the desktop and in the browser, at review and 4x cinematic quality, and recomputes every frame on the CPU:

- **Indoor transition.** A bright exterior, then a room 32 times dimmer over four seconds, a +1 compensation, the way back out and a camera cut. The meter, the adaptation and the half-float storage are recomputed per frame.
- **Grades.** A warm grade with more contrast and saturation, and a faded cool grade with lift, gamma and gain.
- **Focus pull.** From a near card to a box to the far wall, then a wide focus band. The box interior stays identical to the frame without depth of field when it is in focus.
- **Motion blur.** A card moving at two shutter angles and a camera pan, recomputed from each host's own motion vectors.
- **All together.** Every effect with TAA and bloom, then all off again, which must match the first frame exactly.

[`PostEffectTests`](../tests/Mantis.Tests/PostEffectTests.cs) cover validation, render graph plans, the exposure target and adaptation, white balance, the circle of confusion, the taps and the depth reconstruction. Metal shaders are generated with SPIRV-Cross and have not been run on Apple hardware.
