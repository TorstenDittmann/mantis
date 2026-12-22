**Cheaper ambient occlusion in First Light**

Part of #118.

On an M3 Pro at 1920 x 1080, ambient occlusion took 4.5 ms of a First Light frame, the largest GPU stage after the opaque pass once the fog was halved.

**What changed**

- First Light sets `AmbientOcclusion.HalfResolution`, so it traces one of each 2 x 2 pixels.
- The blur in `ssao.frag` compares neighbors by their distance along the view direction instead of their distance from the eye. That needs one division per neighbor instead of a matrix product and a square root. It runs for every full pixel, so every scene with ambient occlusion gains, with either resolution. The tolerance keeps its size.

**Results**

`mantis benchmark --project samples/FirstLight --frames 24 --quality standard` in lavapipe, occlusion stage, one run each:

| | ms |
| --- | --- |
| Before | 97.0 |
| Half resolution | 53.6 |
| Half resolution and the cheaper blur | 40.8 |

The other stages were about 10% faster in the last run, so part of its gain is noise.

Captures at 1920 x 1080, standard quality, against main c22955d2:

| Tick | Mean difference of 255 | Pixels that differ by more than 8 |
| --- | --- | --- |
| 300 | 0.446 | 0.307% |
| 1300 | 0.102 | 0.000% |
| 1740 | 0.163 | 0.051% |

The blur alone changes these by 0.002 at most. The differences are in grass and leaves, where thin blades lose a little contact shading.

**Verification**

- `sh src/Mantis.Graphics/Shaders/compile.sh`
- `dotnet run tests/reflections-smoke.cs` (desktop and Chromium)
- `dotnet run tests/after-rain-smoke.cs` (headless, desktop and Chromium)
- `dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~Reflect|FullyQualifiedName~RenderGraph|FullyQualifiedName~Shader"`

**Remaining**

The saving is not measured on hardware. Before this change the whole film had a p50 of 24.3 ms and a p95 of 32.5 ms on the M3 Pro, so it will still miss 16.67 ms.

**Next action**

Time First Light on the M3 Pro before and after, then look at the opaque pass (5.3 ms).
