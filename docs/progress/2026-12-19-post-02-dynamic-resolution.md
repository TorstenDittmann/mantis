**POST-02: dynamic resolution follows a frame budget at a fixed output size**

Windows had two fixed costs once a view got expensive: the full window resolution, and 4× MSAA until [adaptive multisampling](2026-12-19-adaptive-msaa.md) turned it off for the rest of the session. Dynamic resolution now scales the world's render targets to meet a frame budget and scales back up when the view gets cheaper.

- [DynamicResolution](../../src/Mantis.Rendering/DynamicResolution.cs) chooses the scale from the time between presented frames: a proportional drop when the median misses the budget by 5 %, probes back up with growing steps, a doubling wait after a missed probe, and early decisions after ten frames far over, over after a probe, or well under budget. `ResolutionSettings` holds the budget and the scale limits.
- [GpuHost](../../src/Mantis.Graphics/DynamicScale.cs) keeps `Width` and `Height` as the output. Every world target uses `RenderWidth` and `RenderHeight`. While scaled, the finished world is stretched with a bilinear blit into an output-sized texture before the HUD, which draws at the output size. At scale 1 the targets and draw counts are unchanged.
- Defaults: hardware windows with the auto preset adapt between 0.5 and 1 at 16.7 ms. Explicit presets, software devices and offscreen hosts keep full scale. `MANTIS_FRAME_BUDGET` and `MANTIS_RENDER_SCALE`, the page's `?budget=` and `?scale=`, and `GpuHost.Resolution` or `WebRenderer.Resolution` change it. Browser film playback on hardware keeps the canvas size and adapts from 0.4. Software films still resize the canvas.
- Adaptive multisampling now waits until the scale reaches its minimum, so the reversible change comes first.
- Receipts add `quality.renderScale` and, in adapting windows, `quality.resolution`. Profiles add `quality.renderScale`, `renderWidth` and `renderHeight`. See the [guide](../dynamic-resolution.md).

Verification on Linux x64 with lavapipe and Chromium's SwiftShader WebGPU (both software):

- `dotnet test -c Release`: 851 passed, 1 skipped, including the new [controller tests](../../tests/Mantis.Tests/DynamicResolutionTests.cs).
- `dotnet run tests/resolution-smoke.cs`: at fixed scales 0.5 and 0.75 both hosts keep 320 × 180 output, the HUD bar edges and a one-pixel HUD line are the exact full-scale pixels, and the world differs from full scale by a mean of 1.8 to 7.7 levels, with desktop and browser within 6 of each other. Crossing an expensive view twice with a budget halfway between the views: on the desktop (13 ms cheap, 46 ms expensive, 29 ms budget) the scale dropped to 0.80–0.95 within 30 frames, the held scale's median frame was 97–105 % of the budget (63–98 % of single settled frames within 15 % of it, since a missed probe costs about 20 frames), there were at most 3 scale changes per 120 frames, frames between changes moved by a mean of 0.23 levels, and full scale returned 10 frames after turning back. In the browser (56 ms, 200 ms, 128 ms budget) the scale dropped to 0.80 and returned 10 frames after the turn.
- `tests/framegraph-smoke.cs`, `tests/hdr-smoke.cs` and `tests/temporal-smoke.cs` pass unchanged.

Not tested: hardware GPUs, macOS and Windows, and a live window under display sync. Those paths use the same controller, which the unit tests drive with refresh-rounded intervals, but the response on a real 60 Hz or 120 Hz display still needs a run with `mantis play` on Glasshouse or Threshold.

Next: a sharpening or temporal upscale pass instead of the bilinear stretch, and a candidate-record run on hardware.
