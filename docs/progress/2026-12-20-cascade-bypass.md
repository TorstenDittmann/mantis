**Skip static depth copies during sustained cascade changes**

[#117](https://github.com/TorstenDittmann/mantis/issues/117) follows up on LIT-01 and SHOW-03. On consecutive full invalidations the renderer draws every caster into the sampled atlas. It tracks the latest fits, invalidates the retained texture, then refills it as soon as a tile holds. See [sun shadows](../sun-shadows.md#cache-static-casters) for the profile fields.

`dotnet run tests/cascades-smoke.cs` passed on SDL/Metal and Chrome/SwiftShader. Counters matched in all 51 frames. On each host all 15 cache steps matched uncached color and full D32 atlas bytes, including a late plate, camera turn, moving sun, refill and reuse. The browser also checked actual depth copy commands. Snapped pans changed zero pixels in the shimmer check.

The profiler now reports the static triangles that survived culling when each tile was filled. The fixture separates near and far poles and checks that each tile draws and reuses as many triangles in total as it draws with caching disabled.

Local M3 Pro results outside the [candidate record](../roadmap/06-release.md#candidate-record). Run the [First Light route](https://github.com/TorstenDittmann/mantis/issues/117) at 1920 × 1080 Standard, scale 1, three 2048 tiles and AO. Seek to tick 1500 with seed and yaw zero, warm with six draws, then time each step through offscreen draw for ticks 1501–1740. Nearest-rank frame times in ms, order AB, BA, AB. These timings predate the profiler correction.

| Run | Before p95 | After p95 | Before p99 | After p99 |
| --- | ---: | ---: | ---: | ---: |
| 1 | 62.87 | 59.70 | 96.63 | 86.72 |
| 2 | 64.53 | 83.35 | 86.62 | 129.40 |
| 3 | 64.83 | 61.86 | 98.32 | 93.66 |

The baseline rebuilt all three tiles and copied 48 MiB on each of 240 frames. Each new run copied once and bypassed 239 times. All runs issued 291,904 draws and averaged 14.78 million shadow triangles per frame. Timings varied too much to establish a consistent speedup. [#118](https://github.com/TorstenDittmann/mantis/issues/118) tracks the remaining geometry work.
