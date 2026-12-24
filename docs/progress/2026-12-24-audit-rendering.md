**Engine audit, rendering, December 24, 2026.**

The part of the engine audit about the renderer, as far as it needs no shader changes. Those wait for the lighting and fog branches.

- A frame that the GPU gave up on is an error now. On a Mac whose memory was full, a film render wrote black frames and reported success, because wgpu-native does not pass on that Metal dropped the work. Every readback now ends with a mark that the GPU writes last.
- The motion pass of temporal anti-aliasing leaves out instances that the camera cannot see. 20,000 balls behind the camera cost 109 ms per frame on Lavapipe, and now 10 ms.
- A project's own sky stays put while the camera walks. Its box counted as near, so temporal anti-aliasing smeared the stars.
- Live light rests while the sun crawls. It used to gather in every tick of a running day.
- Debug views leave out resolve functions, which painted over the object colors.
- Letters from fonts with overlapping strokes have no seams. Of 233 fonts on this machine 29 had them, among them Outfit, Work Sans and Instrument Sans.
- `AntialiasLitScenes` and the new `Anisotropy` can change between frames, for a settings screen.

```sh
dotnet run tests/temporal-smoke.cs
dotnet run tests/settings-smoke.cs
dotnet run tests/live-light-change-smoke.cs
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~FontTests|FullyQualifiedName~RenderDebugTests'
```

All pass on Linux with Lavapipe, and the first and third also in Chromium with SwiftShader. The motion check fails without the fix. Not tested: a Mac whose graphics memory really fills up. The mark was checked only as far as every other capture still arrives.

Next: reversed depth, a depth range for the first-person layer, and time in the shader of a waterfall.
