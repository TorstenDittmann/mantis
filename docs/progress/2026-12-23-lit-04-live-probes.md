**LIT-04 · Live probes**

Second of four steps toward [bounced light that follows changes](https://github.com/TorstenDittmann/mantis/issues/254). `Scene.LiveLight` lights a box with probes that the GPU traces. See the [guide](../live-light.md).

- [`livelight.comp.wgsl`](../../src/Mantis.Graphics/Shaders/livelight.comp.wgsl) traces 64 rays per probe through `LightScene`, mixes them into running means and writes the texels of a baked probe. The host copies them into the image that lit programs already read, so prepared project shaders keep working.
- The first hit is exact: sun and lamps with shadow rays, emission and the sky. Later bounces read the probes of the round before. Outside the box a path goes on for up to four surfaces.
- [`LiveLightPlan`](../../src/Mantis.Rendering/LiveLight.cs) picks at most 512 probes per tick from game time. A start, a seek or `ResetHistory` settles the box in one frame, so the picture does not depend on what came before. A probe rests after 64 updates.
- A scene uses live or baked light, not both.

Verified on Linux x64 with software Vulkan and Chromium's software WebGPU: [`live-light-smoke`](../../tests/live-light-smoke.cs) compares five views of a room, by day with a sky and at night with lamps, with a bake of the same probes at 2,048 samples and eight bounces. The mean differs by at most 2.1 of 255 and 99% of the pixels by at most 10. The later bounces cause most of it: following every bounce instead brought the largest mean down to 0.6. The desktop and the browser differ by more than 4 of 255 in at most 288 of 144,000 pixels.

Not measured: time on real graphics hardware.

Next: refresh the probes near a change first and quickly, and prove how fast light follows a removed and a restored wall.
