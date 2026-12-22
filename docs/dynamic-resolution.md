# Dynamic resolution

[Render graph](render-graph.md) · [Render profiling](render-profiling.md) · [TAA guide](temporal-antialiasing.md) · [Testing](testing.md)

Dynamic resolution keeps a window near its frame budget by drawing the world into smaller targets when frames run long. The finished world is stretched over the output with bilinear filtering. Menus and the HUD draw afterwards at the output's size, so text and bars stay sharp. The output, captures and the window keep their size.

## Defaults

| Host | Default |
| --- | --- |
| Desktop window, auto preset, hardware device | Adapts: 16.7 ms budget (60 fps), scale 0.5 to 1 |
| Desktop window, review, standard or cinematic preset | Full scale |
| Browser canvas, auto preset, hardware device | Adapts like the desktop window |
| Software devices such as lavapipe, llvmpipe and SwiftShader | Full scale, since their timings say little about a player's device |
| Browser film playback, auto quality on hardware | Adapts: 16.7 ms budget, scale 0.4 to 1. The canvas keeps its size. |
| Captures, sequences, benchmarks and other offscreen hosts | Full scale, never adapts |

A software browser renderer playing a film still steps the canvas size with the display's cadence instead, as before.

## Settings

The scale applies to each axis: 0.5 draws a quarter of the pixels. Scales are multiples of 0.05, so small cost changes do not rebuild the targets.

On the desktop, set environment variables before `mantis play`:

```sh
MANTIS_FRAME_BUDGET=8.3 mantis play --project samples/Glasshouse     # aim for 120 fps
MANTIS_RENDER_SCALE=0.6-1 mantis play --project samples/Glasshouse   # never below 0.6
MANTIS_FRAME_BUDGET=off mantis play --project samples/Glasshouse     # full scale
MANTIS_RENDER_SCALE=0.75 mantis capture --project samples/Glasshouse --tick 480 --out shot.png
```

`MANTIS_FRAME_BUDGET` takes milliseconds or `off`. `MANTIS_RENDER_SCALE` takes a range or one value. One value fixes the scale. Offscreen hosts only read the scale: a fixed `MANTIS_RENDER_SCALE` renders a capture at that scale, which is useful to preview the cost and look of a scale. A budget set this way also turns adaptation on in a window with an explicit preset or a software device.

In a browser export, add the same values to the link: `?budget=8.3&scale=0.6-1`, `?budget=off` or `?scale=0.75`. Each value replaces only its own half of the default, so `?budget=8.3` on a hardware film keeps its 0.4 to 1 range and still adapts, while `?scale=0.75` fixes the scale and `?budget=off` keeps full scale.

In C#, set `GpuHost.Resolution` (also on `NativeHost`) or `WebRenderer.Resolution`. Setting it restarts the controller at the maximum scale on the next frame.

```csharp
host.Resolution = new ResolutionSettings(FrameBudgetMs: 1000.0 / 60, MinScale: .5f, MaxScale: 1);
host.Resolution = ResolutionSettings.Off;               // full scale
host.Resolution = new ResolutionSettings(null, .75f, .75f); // fixed at 0.75
```

## How it adapts

`DynamicResolution` in `Mantis.Rendering` reads the time between presented frames of lit scenes. Menus and 2D views do not move the scale.

1. After a change it skips 10 frames while targets are rebuilt and temporal history settles. Then it measures 30 frames and takes their median, or their average without the two slowest frames when that is higher. With display sync a late frame takes two refreshes, and the median hides those until half of all frames are late.
2. A median more than 5 % over the budget lowers the scale. Pixel cost grows with the square of the scale, so the new scale is the old one times the square root of budget over median, rounded down to a step.
3. A median within the budget steps the scale up as a probe. Display sync rounds frame times to the refresh and hides the headroom, so the controller has to try. Each probe that holds doubles the next step, up to 0.2. A median under 75 % of the budget shows the headroom directly and jumps to the estimated scale.
4. A probe that misses returns to the scale before it and waits twice as long before the next one, up to 16 measurements. A view that is just over budget then holds one scale instead of pulsing. When frames at that scale get 20 % cheaper than before the miss, the view has changed and the wait ends.
5. Ten consecutive frames end a measurement early when they are over budget after a probe, at least 1.5 times the budget, or under 75 % of it. A sudden expensive view, a missed probe or a return to a cheap view then costs a third of a measurement.
6. Pauses over 250 ms (or four budgets, if longer), such as a hidden window or a load, and resizes restart the measurement. Only frames that reached the window are samples. A frame that found no window image is not one, and neither is the first frame shown after it, because its interval spans the missing frames. See [hidden windows](#hidden-windows).
7. A drop that leaves the median within 5 % of the median before it bought nothing. Display sync can hide a partial gain, so the controller tries the minimum scale once. If that does not shorten the interval either, something other than pixels sets the pace: the display's refresh, the simulation tick or the CPU. The scale returns to where it was, and that interval becomes the budget it aims for, so a 120 fps budget on a 60 Hz display keeps full scale after one short dip instead of losing half the resolution. A later view whose GPU cost exceeds that pace still lowers the scale. A median 10 % faster than the pace, a pause or a resize brings the configured budget back.

Native offscreen hosts with adapting settings measure each frame until the device finishes, since they wait for it anyway. A browser page cannot block. An offscreen page that wants adaptation times its frames until `onSubmittedWorkDone` and passes the duration to `GpuHost.RecordFrameTime`.

## Hidden windows

A minimized, covered or busy window can have no image to present. The first frame that finds none was already recorded, so it is submitted without being shown. From then on `GpuHost.Draw` draws nothing: it waits, asks the surface for an image again and returns. The wait starts at 16 ms and doubles up to 100 ms, so a hidden game uses almost no CPU, its loop keeps polling input and stepping the simulation, and a restored window shows a frame within about 100 ms. A 100 ms wait is six ticks, under the eight a `LoopHost` frame may catch up, so no ticks are dropped. Frames that write a PNG, keep pixels or read motion or resident counts still draw in full. A browser page does not wait; its animation frames stop while the tab is hidden.

The first frame shown again is no sample for either controller, and after a gap over 250 ms both start a new measurement. `GpuHost.Presentation`, the `presentation` block of a frame profile and the receipts of `LoopHost` and `mantis play` count frames presented, frames and probes without an image, frames skipped, submissions, draw calls in shown and hidden frames, and the time from the last probe without an image to the frame that restored the window. `GpuHost.SurfaceStub` makes a window report a zero-sized drawable, a timeout or occlusion, so tests can check this on any machine.

[tests/window-probe.cs](../tests/window-probe.cs) runs each stub in an X11 and a Wayland window. [tests/drawable-loss-measure.cs](../tests/drawable-loss-measure.cs) draws 400 cubes for a few seconds visible, occluded and restored, and prints iterations, ticks, submissions, draw calls and process CPU time for each phase. On Lavapipe under Xvfb with 3-second phases, the occluded phase went from 744 frames, 297,600 draw calls and 2.49 CPU cores before the change to one submitted frame of 400 draw calls, 33 skipped probes and 0.007 cores, with 181 ticks simulated in both. The restored window showed its first frame after 107 ms. A software rasterizer establishes these counts, not hardware timings.

On a window with the auto preset, [adaptive multisampling](render-profiling.md) also watches the frames. It now waits until the scale reaches its minimum before it drops samples, because a lower scale recovers when the view gets cheaper and a sample drop lasts the session.

## What changes in the image

The world's targets, including temporal history, bloom, effects, reflections and the camera depth, follow the render size. When the controller changes the scale, the next frame stretches the temporal history and motion vectors to the new size, and screen-space reflections read the previous world and depth at the old size. A scale it leaves is often the one it returns to, and making a whole set of targets costs a frame of its own, so an adapting host keeps the last sets, up to 256 MB. Automatic exposure keeps its value. The picture therefore changes in sharpness, not in brightness or reflections. New settings, a new output size and camera cuts still start the history again. Screen-space effects measured in pixels, such as the SSAO radius, cover the same share of the screen. Bilinear stretching softens edges. There is no sharpening pass yet.

Receipts and profiles report the scale while the world is scaled or the host adapts. Full-scale hosts keep the original `quality` shape. `quality.renderScale`, `quality.renderWidth` and `quality.renderHeight` appear in `window.mantisProfile` and the desktop profile. `width` and `height` stay the output size. A desktop receipt adds `quality.renderScale`, and in an adapting window `quality.resolution` with the budget, limits, lowest scale, drops, raises, missed probes, `paceHolds` (returns after a drop that did not help) and, while a pace is held, `paceMs`. Profiles of adapting hosts add `quality.budgetMs`, the interval the scale currently aims for. `GpuHost.TargetBytes` includes the output copy while the world is scaled, and the sets an adapting host keeps.

## Tests

- `DynamicResolutionTests` drives the controller through a modeled crossing with and without display sync, frames that are late now and then, missed probes, pauses, fixed settings and the setting syntax. It models frames limited by the refresh, the simulation tick, the CPU and the GPU at 60, 120 and 144 Hz, and checks that only GPU-limited frames keep a lower scale. It also layers page settings over the film defaults.
- `dotnet run tests/resolution-smoke.cs` renders fixed scales on Vulkan and in the browser's WebGPU and checks the output size, exact HUD pixels and the difference from full scale. It then crosses an expensive view twice on both hosts with real frame costs, a budget halfway between the cheap and expensive views, and records the scale, response, frames within budget, scale changes, frame-to-frame change and recovery. It also lets the controller move the scale over a reflective floor and checks that no history resets and that neither change stands out. Pass `--out DIR` to keep the frames.
