**LIT-04 · Undercroft and tools**

Last of four steps toward [bounced light that follows changes](https://github.com/TorstenDittmann/mantis/issues/254). See the [guide](../live-light.md).

- [Undercroft](../../samples/Undercroft) lights its cellar with `Scene.LiveLight`, 210 probes that trace the scene as drawn, rubble included. It ships no bakes any more. A switch in `Game.cs` brings them back for comparison.
- The `probes` [debug capture](../render-debug.md) paints each surface with the light of its nearest probe and marks probes inside walls. It works for live and baked light on both hosts.
- `mantis check` counts probes, traced objects and triangles without a GPU. The profile counts probe updates, rays, unsettled probes and memory of each frame.

Verified on Linux x64 with software Vulkan and Chromium's software WebGPU:

- [`undercroft-light-smoke`](../../tests/undercroft-light-smoke.cs) plays 15 ticks around the breach and 15 around the repair and compares the bounced light with a bake of 16 bounces. The mean differs by at most 0.22 of 255 and 99% of the pixels by at most 3, from the first tick after each change.
- [`live-light-smoke`](../../tests/live-light-smoke.cs) compares the probe view of live and baked light. It shows the one block that holds a probe.

In this film the storeroom lamp adds little light to the sunny cellar. The [change test](../../tests/live-light-change-smoke.cs) uses closed rooms, where the light is all or nothing.

Not measured: time on real graphics hardware.
