**Cheaper contact shading, 2026-12-22**

Part of [#312](https://github.com/TorstenDittmann/mantis/issues/312).

Contact shading took 3.2 to 3.3 ms of a 1080p After the Rain frame on an M3 Pro at commit cfd2071, before this change.

- `AmbientOcclusion.HalfResolution` traces one pixel in each 2 x 2 block. The depth-aware blur still runs for every pixel. It is off by default. After the Rain turns it on.

Verification:

- `dotnet run tests/reflections-smoke.cs` on llvmpipe and in Chromium. The floor beside the block darkens by 13.3 of 255 at full resolution and 9.3 at half, so contact is softer up close. Open floor, the block's top and the wall stay within 2 of 255 of no occlusion.
- After the Rain at 960 x 540, ticks 1050 and 1960: half resolution differs from full by 0.30 and 0.47 of 255 on average. No occlusion at all differs by 0.96 and 1.56.

Remaining: no GPU time on the M3 Pro yet for this change, so the saving is not known.

Next action: time full, half and no contact shading and the reflection settings on the M3 Pro when it is free.
