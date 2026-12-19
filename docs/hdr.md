# Expose a scene in stops

[Clerestory](../samples/Clerestory) moves from dim bookshelves to a bright stained-glass window. The camera takes eight seconds to approach the window while reducing exposure by two stops. The scene keeps its light and material settings throughout the shot.

## Enable HDR

Start with a lit scene such as the [copper cube](materials.md#start-with-constant-factors). Set the following on its existing `Scene` before returning it from `Draw`.

```csharp
scene.HdrExposure = -1f;                       // Half as much light reaches the tone curve.
scene.PostTint = new Vector3(1f, .96f, .92f); // Optional warm grade.
```

- `HdrExposure = null` is the default. A value of `0` requests HDR with a multiplier of one. Each additional stop doubles the multiplier. The render graph accepts finite values from −12 through +12.
- Supply `Scene.Lighting` and a [PBR material](materials.md) on every visible opaque and transparent world mesh. Older surface effects write display colors, so the graph rejects those combinations before submission. A shadow-only draw can use plain geometry. Draw the HUD with ordinary overlay batches.
- Supply linear RGB for clear color in HDR and for material, vertex and instance factors. Base color and emission textures store sRGB. The shader decodes RGB only. Normal, occlusion, roughness, metallic and alpha values are data and pass through without a transfer function.
- To return to direct rendering, clear both `HdrExposure` and `PostTint`. A tint on its own keeps the original display-space grading behavior.
- For [automatic exposure, color grading, depth of field and motion blur](post-effects.md), keep `HdrExposure` set. With automatic exposure it becomes a compensation in stops.

## Trace a pixel

The lit shader multiplies the sum of direct light, ambient and emission by `SunExposure.W` and stores the result in an RGBA16F world buffer. A channel can exceed one, up to the half-float limit of 65,504. Transparent objects blend back to front in that same linear space. Multisampled frames resolve before post-processing.

The [post shader](../src/Mantis.Graphics/Shaders/post.frag) applies this approximation of the ACES tone curve independently to each channel.

```text
x = max(world, 0) * 2^stops
mapped = clamp(x * (2.51*x + 0.03) / (x * (2.43*x + 0.59) + 0.14), 0, 1)
display = linearToSrgb(mapped * tint)
```

The default tint is white. Post-processing preserves alpha. The HUD draws last on the standard display target. The internal HDR buffer still produces an SDR image for a screenshot, browser or desktop window. This path uses manual exposure and does not negotiate an HDR display mode.

## Bloom

Set `Scene.Bloom` to make bright light spill past its edges. Emissive strips, LEDs and lamps then glow into the surrounding dark, the way Godot's glow treats anything above an HDR threshold of one.

```csharp
scene.HdrExposure = 0;
scene.Bloom = new Bloom();                                  // Threshold 1, intensity 0.8.
scene.Bloom = new Bloom(Threshold: 1.5f, Intensity: 1.2f);  // Only the hottest sources, brighter.
```

| Setting | Default | Range | Effect |
| --- | --- | --- | --- |
| `Threshold` | 1 | 0–64 | Exposed linear brightness where glow starts. The brightest channel of a pixel is compared. |
| `Intensity` | 0.8 | 0–16 | Multiplier on the glow added to the world. |
| `Scatter` | 0.7 | 0–1 | Small values keep a tight halo. One spreads light across the frame. |
| `Softness` | 0.5 | 0–1 | Width of the fade-in below the threshold, as a fraction of it. Zero cuts hard at the threshold. |

Bloom requires `HdrExposure`, since an RGBA8 world never exceeds one. The threshold applies after exposure, so a source at radiance 4 stops glowing at −2 stops. To make a material glow, give it an emission above the threshold, for example `Emissive: new Vector3(6, 1.2f, .4f)` for a red strip.

The glow runs inside the post-process stage, on the main camera only. It first thresholds the resolved world into a half-resolution RGBA16F target. Then it halves that target up to seven times, while each level stays at least two pixels tall, with a 13-tap filter. On the way back up, each level blends a 3 × 3 tent of the smaller level with its own image, weighted by `Scatter`. The half-resolution result is added to the exposed world before the tone curve, so glow saturates like any other light. With a `Lens` pixel size above one, each block repeats the glow at its center along with the world.

The chain uses `2 × levels − 1` targets, counted in `TargetCount` and `TargetBytes`. At 1920 × 1080 that is 13 targets and about 11 MB. Both hosts report the level count as `BloomLevels` on SDL and `bloomLevels` in the WebGL profile. If HDR falls back to RGBA8, bloom turns off and reports zero levels. Camera views do not bloom yet.

## Other post effects

[Automatic exposure, color grading, depth of field and motion blur](post-effects.md) run in the same stage. Depth of field and motion blur blur the world before bloom, metering reads the result, and the grade wraps the tone curve.

## Temporal anti-aliasing

[Temporal anti-aliasing](temporal-antialiasing.md) resolves in the world format before bloom and the tone curve. Bright pixels are weighted down while blending, so a lamp edge does not leave a halo of history. Switching between HDR and RGBA8 storage resets the history.

## Check the actual format

`mantis check --project samples/Clerestory` reports the requested exposure under `hdrExposure["3d"]` and the planned passes under `renderGraph["3d"]`. This works without a graphics device. For the selected device, inspect the desktop capture receipt, [MCP profile](agents.md) under `measurements.lastFrame` or `window.mantisProfile` with `?profile=1`.

| `hdrStatus` | `worldFormat` | Meaning |
| --- | --- | --- |
| `off` | `rgba8` | No request. World lighting outputs encoded colors. |
| `active` | `rgba16f` | Exposure, tone mapping and a linear grade run before sRGB encoding. |
| `fallback` | `rgba8` | Read `hdrReason`. Exposure has no effect. Highlights may clip. Any tint runs in display space. |

SDL checks for a sampleable half-float render target. WebGL 2 needs `EXT_color_buffer_float` or `EXT_color_buffer_half_float` and a complete framebuffer. Both hosts can reduce multisampling independently of HDR. Changing exposure reuses the current targets. Resizing or switching HDR off and on retries a failed allocation. Check the actual sample count and [attachment bytes](render-profiling.md) when comparing devices.

## Verify the result

Run the [visual test setup](testing.md#visual-checks-without-hardware-acceleration) first. Choose an unused output directory.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~HdrTests'
node tests/gpu-timer.mjs
python3 -B tests/hdr-smoke.py --out artifacts/hdr-grid
python3 -B tests/bloom-smoke.py --out artifacts/bloom-grid
```

The [numeric reference](../tests/hdr-smoke.py) checks every pixel of a 320 × 192 interior with a gray ramp, bright panes, translucent glass and a HUD. The allowed maximum error is two levels out of 255 per channel. The HUD must remain byte-identical across exposure changes. The Linux software tests cover single and multisample rendering, toggling HDR, and a WebGL context with both float color extensions hidden. These checks verify the rendering math independently of physical device qualification.

The [bloom test](../tests/bloom-smoke.py) runs the same filter chain in double precision with NumPy and compares every pixel of seven frames on both hosts, at review and 4x cinematic quality. It covers the defaults, zero intensity, lower exposure, a hard and wide setting, a pixelated lens, and turning bloom off and on. The glow must reach past a lamp strip and an LED but not lift a panel below the soft knee.
