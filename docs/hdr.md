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

The default tint is white. Post-processing preserves alpha. The HUD draws last on the standard display target. By default the frame goes out as eight bits per channel for a standard screen, however bright the world is. An [HDR screen](#show-highlights-on-an-hdr-screen) can show more of it.

## Show highlights on an HDR screen

Set `HdrOutput` on the host to let lamps, sparks and the sun get brighter than white. It is a player's choice, like the resolution, so it belongs to the host and not to a scene.

```csharp
host.Renderer.HdrOutput = new HdrOutput();                              // White as bright as the desktop's.
host.Renderer.HdrOutput = new HdrOutput(Brightness: 1.5f, Peak: 6);     // A settings page with two sliders.
host.Renderer.HdrOutput = null;                                         // The standard output, the default.
```

| Setting | Default | Range | Effect |
| --- | --- | --- | --- |
| `Brightness` | 1 | 0.25–4 | The brightness of white, such as menu text, as a multiple of the desktop's own white. |
| `Peak` | null | 1–100 | How many times brighter than white a highlight may get. Null takes what the screen reports, or 4 where it reports nothing. |

A game with a settings menu of its own does not need the host: override [`CommandGame.HdrOutput`](playability.md#keep-menus-responsive-during-pause) with the player's choice, and the host uses the defaults above.

A change takes effect with the next frame, without a restart. The setting can stay on: the host switches when the window reaches a screen that shows HDR, and back when it leaves or the player turns HDR off in the system settings.

For a settings page, read these properties of the host each time the page draws.

| Property | Meaning |
| --- | --- |
| `HdrScreen.Active` | Whether the window's screen shows HDR now. Hide or gray out the option while it is false. |
| `HdrScreen.Headroom` | How many times brighter than white that screen can get, or null when the system does not say. |
| `HdrOutputStatus`, `HdrOutputReason` | `off`, `active`, or `unavailable` with the reason. |
| `HdrHeadroom` | The limit the last frame used. 1 on a standard output. |

A page passes `hdr: true` to `createRenderer`, or uses `WebRenderer.Host.HdrOutput` later. Exported pages also accept `?hdr=1`. `MANTIS_HDR=1` turns the output on for any desktop game.

### What changes in the picture

- The tone curve is the same up to an exposed value of 0.5, so shadows and midtones match the standard output. Above that, highlights approach the peak instead of white. Colors keep more of their hue, since a channel clips later.
- The interface keeps its colors and blending. White stays white and never uses the headroom.
- Only scenes with `HdrExposure` have values above white. Everything else looks as before.
- [Screen functions](screen-shaders.md) and grades with a lookup table run before the output. A screen function may now read values above one. One that clamps its result to one shows no highlights.
- `Pixels`, screenshots and films stay at eight bits and clip at white. `GpuHost.HdrPixels` has the whole range as RGBA16F. [Debug views](debug-captures.md) use the standard output.

The output takes eight bytes per pixel instead of four, and one more full-screen pass writes it to the window. With `HdrOutput` null nothing is compiled, allocated or drawn for it.

### Where it works

| System | Needs | Peak and white |
| --- | --- | --- |
| macOS | A screen with extended range, such as the built-in one of a MacBook Pro. | Both follow the screen's brightness, as macOS reports them. The peak rises over the first seconds after switching. |
| Windows | HDR turned on in the display settings. | The screen's reported peak, and white from the SDR content brightness slider. |
| Linux | A driver and compositor that offer an extended linear RGBA16F surface. | Neither is reported, so set `Peak`. |
| Browser | A canvas with `toneMapping: { mode: 'extended' }`, and a page that matches `(dynamic-range: high)`. | The browser does not report the peak, so set `Peak`. |

Other combinations report `unavailable` and keep the standard output. Switching and the reported peak were checked on the built-in screen of a MacBook Pro. The colors on a real HDR screen have not been measured yet, and the output has not run on one under Windows, Linux or in a browser.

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

The chain uses `2 × levels − 1` targets, counted in `TargetCount` and `TargetBytes`. At 1920 × 1080 that is 13 targets and about 11 MB. Both hosts report the level count as `BloomLevels` on the desktop and `bloomLevels` in the browser profile. If HDR falls back to RGBA8, bloom turns off and reports zero levels. Camera views do not bloom yet.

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

Both hosts check that the device can render to a sampled RGBA16F texture and report `hdrReason` when it cannot. Both hosts can reduce multisampling independently of HDR. Changing exposure reuses the current targets. Resizing or switching HDR off and on retries a failed allocation. Check the actual sample count and [attachment bytes](render-profiling.md) when comparing devices.

## Verify the result

Run the [visual test setup](testing.md#visual-checks-without-hardware-acceleration) first. Choose an unused output directory.

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~HdrTests'
dotnet run tests/hdr-smoke.cs -- --out artifacts/hdr-grid
dotnet run tests/bloom-smoke.cs -- --out artifacts/bloom-grid
dotnet run tests/hdr-output-smoke.cs -- --out artifacts/hdr-output
```

The [numeric reference](../tests/hdr-smoke.cs) checks every pixel of a 320 × 192 interior with a gray ramp, bright panes, translucent glass and a HUD. The allowed maximum error is two levels out of 255 per channel. The HUD must remain byte-identical across exposure changes. The Linux software tests cover single and multisample rendering, and toggling HDR. These checks verify the rendering math independently of physical device qualification.

The [bloom test](../tests/bloom-smoke.cs) runs the same filter chain in double precision and compares every pixel of seven frames on both hosts, at review and 4x cinematic quality. It covers the defaults, zero intensity, lower exposure, a hard and wide setting, a pixelated lens, and turning bloom off and on. The glow must reach past a lamp strip and an LED but not lift a panel below the soft knee.

The [HDR output test](../tests/hdr-output-smoke.cs) compares eight lamps, from 0.05 to 64 times white, with the tone curve calculated in double precision. It reads the desktop frame and the browser's canvas texture, and checks that the interface, split screens and 2D canvases keep their pixels. No software renderer has an HDR screen, so check a real one by eye with `dotnet run tests/hdr-output-window.cs`. It prints what the screen reports and switches HDR on and off every three seconds.
