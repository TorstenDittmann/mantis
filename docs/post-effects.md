# Post effects

[Color pipeline](hdr.md) · [Temporal anti-aliasing](temporal-antialiasing.md) · [Render graph](render-graph.md) · [Testing](testing.md)

The [HDR world](hdr.md) supports automatic exposure, color grading, depth of field, motion blur and flow-guided ink lines. Each has its own setting on `Scene` and turns on or off without the others. Together with [bloom](hdr.md#bloom) and manual exposure they cover the usual film controls of a game camera.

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

The post-process stage starts in linear light and finishes in display color.

1. [Temporal anti-aliasing](temporal-antialiasing.md) resolves its history.
2. Depth of field blurs by view depth.
3. Motion blur smears along the motion vectors.
4. Automatic exposure meters the result and adapts.
5. Bloom spreads the brightest light, after exposure, and [lens flares](#lens-flares) are added to it.
6. White balance, contrast and saturation, the ACES curve, then lift, gain and gamma, then `PostTint` and the display transfer.
7. [Flow XDoG](#flow-xdog-lines) traces ink lines before the lens and any [screen function](screen-shaders.md).

`NativeHost.ActiveEffects` and the browser profile's `effects` list the steps that ran in the last frame: `temporal`, `depthOfField`, `motionBlur`, `autoExposure`, `bloom`, `lensFlares`, `grading` and `flowXdog`. `mantis check` reports the settings under `postEffects["3d"]`.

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

## Lens flares

A lamp that shines into a camera makes glare between the glass elements of its lens. Turn flares on for the scene and choose the lamps that make them:

```csharp
scene.LensFlares = new LensFlares { Sun = .3f };                      // Zero, the default, leaves out the sun
headlamp = headlamp with { Flare = 1, FlareRadius = .07f };           // The size of its glass in world units
```

A flare has the color and strength of the light that reaches the camera: the cone and the [pattern](local-lights.md#shape-the-light-of-a-lamp) of the lamp, its distance, fog and exposure all count. The range of a lamp does not limit it.

| Setting | Default | Range | Effect |
| --- | --- | --- | --- |
| `Strength` | 1 | 0–1000 | Scales all flares. |
| `Sun` | 0 | 0–1000 | Scales the flare of the sun. |
| `SunRadius` | .01 | 0–0.5 | Radius of the sun in radians, for what covers it. |
| `Elements` | `Spherical` | 16 parts | What one light draws. `Anamorphic` has the long streaks of a film lens. |

Each `FlareElement` is a glow, streak, star, ghost or ring with a size, a color and a place on the line from the light through the middle of the picture. `Place` 0 stands on the light, 1 in the middle and 2 opposite the light.

- **Covered lights fade.** The host compares 32 points on the disk of each light with the depth of the picture, so a post that covers half a lamp takes half of its flare. Transparent surfaces do not cover a light, and clouds dim the sun.
- **No flicker.** With [temporal anti-aliasing](temporal-antialiasing.md) the camera moves by parts of a pixel each frame. The share of a light that is free is then averaged over frames, and follows at once when something really moves in front of it.
- **Limits.** A frame draws the 32 strongest flares. A light outside the picture makes none. `FlareRadius` has to reach past the mesh of the bulb, or the bulb covers its own light.

[Lacquer](../samples/Lacquer) drives the camera past a post that covers two headlamps one after the other.

![Two headlamps with glows, stars, rings and ghosts, one just beside a post](lacquer.jpg)

## Flow XDoG lines

[Flow XDoG](https://vgpu.sh/primitives/flow-xdog-lines) traces the edges of the graded picture. To ink a colored scene as in [Etch](../samples/Etch), set a strength between zero and one.

```csharp
scene.HdrExposure = 0;
scene.FlowXdog = new FlowXdog(Sigma: .95f, Sharpen: 12, FlowSigma: 1.7f,
    Threshold: .34f, Strength: .48f, PreserveColor: true);
```

`new FlowXdog()` gives black lines on white. Use `PreserveColor: true` to darken the original. Alpha stays unchanged. Set the effect to `null` or its strength to zero to skip the passes and release the scratch textures. A screen function that calls `screenColor` sees the inked picture.

| Setting | Default | Range | Effect |
| --- | --- | --- | --- |
| `Sigma` | 1.4 | 0.5–8 | Width of the narrow Gaussian across an edge, in pixels |
| `Ratio` | 1.6 | 1–3 | Width of the second Gaussian relative to the first |
| `Sharpen` | 20 | 0–200 | Amplification of the difference between the two averages |
| `FlowSigma` | 3 | 0.5–20 | Smoothing distance along the edge, in pixels |
| `Threshold` | 0.45 | 0–1 | Higher values ink more of the image |
| `Sharpness` | 8 | 0–200 | Steepness of the transition to black |
| `Strength` | 1 | 0–1 | Blend from the original picture to the result |

The [five passes](../src/Mantis.Graphics/Shaders/flowxdog.frag.wgsl) estimate local edge directions from RGB gradients, smooth the tensor horizontally and vertically, filter brightness across each edge, then follow the curve in both directions before thresholding. The threshold uses display values after the tone curve and transfer. A signed intermediate keeps the dark side of a line through the last smoothing step.

For a custom filter, `vgpuXdogSharpen(narrow, wide, amount)` gives the signed response and `vgpuXdogThreshold(value, threshold, sharpness)` gives the final brightness. The C# equivalents are `ShaderPrimitives.XdogSharpen` and `ShaderPrimitives.XdogThreshold`.

## Cost

| Effect | Targets | Work per pixel |
| --- | --- | --- |
| Automatic exposure | RGBA16F block means and two 1 × 1 targets, plus a 256-byte buffer and 256-byte RGBA32F row for parallel reduction | One read per pixel, one per block and up to 16 intermediate means |
| Color grading | None | A few operations in the existing pass |
| Depth of field | One RGBA16F frame and the camera depth target | 49 color and 49 depth reads |
| Motion blur | One RGBA16F frame and 1/1,024 for tiles, plus the motion stage | 9 tile reads, 17 color and 17 motion reads |
| Lens flares | RGBA16F frames of half the width and height, shared with bloom, and two of 32 × 1 pixels | One blended draw that covers only the flares. 32 depth reads for each light |
| Flow XDoG | Two RGBA16F frames plus the graded picture shared with screen functions | Five passes. Wider kernels take more samples. |

`TargetCount` and `TargetBytes` on the desktop and `textures.targetBytes` in the browser profile include the effect targets. At 1920 × 1080, depth of field and motion blur add about 16.6 MB each. Flow XDoG stores the response and edge direction together. It adds 33.2 MB if a screen function already needs the graded picture, or 49.8 MB otherwise. At 4K these amounts quadruple.

The [effects test](../tests/effects-smoke.cs) with `--timings` measures the four photographic effects and Flow XDoG at 640 × 360 against the same frame without effects, as the median of repeated draws:

| Host | Frame without effects | Automatic exposure | Grading | Depth of field | Motion blur | All, with TAA and bloom |
| --- | --- | --- | --- | --- | --- | --- |
| SDL, software Vulkan (lavapipe) | 3.4 ms | +3.2 ms | +0.3 ms | +30.7 ms | +7.0 ms | +73.3 ms |
| Chromium WebGL (SwiftShader) | 11.1 ms | +2.2 ms | +0.0 ms | +85.4 ms | +9.2 ms | +217.4 ms |

These timings come from the earlier SDL and WebGL hosts, before both moved to WebGPU. They are software timings on a shared CPU and vary by about a third between runs. Depth of field includes the camera depth prepass it turns on. For hardware measurements of exposure see the [renderer benchmark](progress/2026-12-27-renderer-scaling.md).

## Verify

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~PostEffectTests'
dotnet run tests/effects-smoke.cs -- --timings
dotnet run tests/coat-pattern-flare-smoke.cs
```

The [effects test](../tests/effects-smoke.cs) draws a [fixture](../tests/effects-fixture.cs) of emissive quads at known view depths on the desktop and in the browser, at review and 4x cinematic quality, and compares the photographic effects with a CPU reference.

- **Indoor transition.** A bright exterior, then a room 32 times dimmer over four seconds, a +1 compensation, the way back out and a camera cut. The meter, the adaptation and the half-float storage are recomputed per frame.
- **Grades.** A warm grade with more contrast and saturation, and a faded cool grade with lift, gamma and gain.
- **Ink.** Horizontal and vertical edges darken on white and in color. Flat areas retain their color in preserve mode. Both zero strength and removing the effect restore the original pixels, target count and memory use.
- **Focus pull.** From a near card to a box to the far wall, then a wide focus band. The box interior stays identical to the frame without depth of field when it is in focus.
- **Motion blur.** A card moving at two shutter angles and a camera pan, recomputed from each host's own motion vectors.
- **All together.** The four photographic effects with TAA and bloom, then all off again, which must match the first frame exactly.

[`PostEffectTests`](../tests/Mantis.Tests/PostEffectTests.cs) cover validation, render graph plans, the exposure target and adaptation, white balance, the circle of confusion, the taps and the depth reconstruction. Metal shaders are generated with SPIRV-Cross and have not been run on Apple hardware.
