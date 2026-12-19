**Docs follow the WebGPU hosts; macOS windows survive an occluded surface**

Follows the [platform layer](2026-12-19-platform-layer.md) and [WebGPU browser](2026-12-19-webgpu-browser.md) handoffs.

- Current guides, roadmap entries and sample READMEs now say "desktop" and "browser" where they said SDL and WebGL, drop the WebGL-only GPU timer, texture extension and attachment notes, and point the attachment table at [FrameTargets](../../src/Mantis.Graphics/FrameTargets.cs). Software timings measured on the earlier hosts are labelled as such rather than rewritten. Handoffs, beta records and hardware records keep their original wording.
- The MCP `profile` description, the desktop template's `gpuReason`, the website showcase label and the player frame titles no longer name SDL or WebGL.
- `mantis play` on macOS exited within a few seconds with "The window surface could not provide an image." wgpu-native reports an occluded surface with its extension status `0x00030001` while the window is covered or not yet on screen. [Api.Present.cs](../../src/Mantis.Gpu/Api.Present.cs) now skips that frame like a timeout.

Verified on macOS arm64 (Metal): First Light, Astrolabe, Clerestory, Crossing, Foundry, Gaslight, Glasshouse, Lamplighter, Meridian, Ornithopter, Pelagic, Threshold, Undercroft, Verdigris, Breakwater, Starfall and Outpost stay open under `mantis play`. `python3 tools/roadmap.py --check` passes and every relative Markdown link resolves.

Open: [website/site.js](https://github.com/TorstenDittmann/mantis/blob/a026696b001b4730cc82c2c9cb7586e3e5c4de3c/website/site.js) still detects a missing player through `webglcontextlost`, and [website/smoke.cjs](https://github.com/TorstenDittmann/mantis/blob/c15dcdd02fcd7ae945da4d6a06a073aa899db656/website/smoke.cjs) hides `webgl2` to test it; both should move to WebGPU. `ShaderTools.cs` still validates a WebGL 2 form of project surface functions.
