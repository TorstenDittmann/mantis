**LIT-02, PROD-02 · GPU times per pass in the browser**

For [#128](https://github.com/TorstenDittmann/mantis/issues/128), the browser now times render and compute passes with optional WebGPU timestamp queries, as the desktop does since [#106](https://github.com/TorstenDittmann/mantis/issues/106). A page with `?profile=1` reports them in `mantisProfile`, and one with `?trace-frames=1` in its [frame trace](../frame-traces.md). The page reads them back after the GPU has finished the frame and never waits. See [render profiling](../render-profiling.md#browser) for the fields.

Each result names the frame, tick and plan that submitted it. Both hosts also report why times are missing, how many frames were timed, and that copies are not measured on their own. Missing times are null. A browser can round a short pass to a real zero.

## Evidence

All runs used Linux, Lavapipe on the desktop and SwiftShader in headless Chromium. They show that the times belong to the right frames. They say nothing about the speed of a real graphics card.

| Check | Result |
| --- | --- |
| `dotnet run tests/gpu-timing-smoke.cs` | Three pictures with different passes took turns. Every result on both hosts matched its frame, tick and plan, also after a burst that used up the eight timing buffers. A browser without timestamp queries reported `unsupported` and no zeros. |
| The same check, cost to the page | The median draw call took 1.7 ms with timestamps and 2.0 ms without, over 200 draws each. The difference is noise. |
| `dotnet run tests/light-route-smoke.cs` | All 10 frames were timed on both hosts, before it was 8 on the desktop and none in the browser. 10,230 floor probes still match the uncapped sum. |

## Next

Run `dotnet run tests/light-route-smoke.cs -- --hardware --out DIR` and `dotnet run tests/gpu-timing-smoke.cs -- --hardware` on a physical graphics card and archive `route.json`. It now holds the GPU times of both hosts beside the pixel comparison, overflow, light bytes and shadow redraws. The cost of the queries on hardware is not measured yet.
