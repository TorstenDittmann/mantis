**[SCALE-03](https://github.com/TorstenDittmann/mantis/issues/262) · Weather playback and clouds**

[WeatherTimeline](../../src/Mantis.Rendering/WeatherTimeline.cs) stores wind travel at each key. A seek finds its interval by binary search, then integrates only the partial interval. It still rounds the end velocity of each completed interval as before. The surface and snow cursors keep the latest exact state between the existing 600-tick checkpoints. Backward seeks can return to a checkpoint, and the order of the fixed steps is unchanged. Initial seeks still step from tick zero.

[WindField](../../src/Mantis.Core/WindField.cs) shares its noise calculation with the timeline so sampling conditions no longer allocates a field. Strike windows need just the storm strength. The final partial window no longer wraps, and a range starting at the minimum signed tick includes early strikes. [Snow tracks](../../src/Mantis.Rendering/SnowTracks.cs) cache the cumulative renewal at first use and forget it on rewind. [Roof drips](../../src/Mantis.Rendering/RainSplashes.cs) now return when rain restarts at the same camera after a dry frame.

[CloudPass](../../src/Mantis.Graphics/CloudPass.cs) keys the shadow map on the inputs that build it. Every slot is initialized. A change in applied strength alone can reuse the map. The [cloud fragment](../../src/Mantis.Graphics/Shaders/clouds.frag) groups depth reads and interleaves the four height bands without reordering the sum within each band. The [shared march](../../src/Mantis.Graphics/Shaders/clouds.glsl) spells out the six sun samples, retaining fine detail for the first two. Regenerate both cloud and fog WGSL when editing that file.

Five alternating pairs on Windows with .NET 11 Release, an i7-13620H and RTX 5050 Laptop Vulkan. The baseline includes the preceding reflection and sky work. CPU rows use default tiering. GPU times cover Atmosphere with tiering off. Earlier shadow generation falls outside this stage.

| Work | Before | After |
| --- | ---: | ---: |
| Build timeline, 256 keys | 5.34 µs | 9.99 µs |
| Sequential Render, 16 keys | 27.32 µs | 1.38 µs |
| Sequential Render, 256 keys | 207.51 µs | 1.47 µs |
| Scattered seeks, 16 keys | 26.81 µs | 38.14 µs |
| Scattered seeks, 256 keys | 194.97 µs | 41.30 µs |
| Snow depth with 40 contacts, 256 keys | 620.19 µs | 2.95 µs |
| Fair skies, 640 × 360 | 1.829 ms | 1.777 ms |
| Fair skies, 959 × 539 | 3.216 ms | 3.059 ms |
| Within clouds, 959 × 539 | 1.246 ms | 1.176 ms |
| Storm, 959 × 539 | 3.466 ms | 3.316 ms |

Construction retains 16 extra bytes per key for the wind prefix plus fixed overhead. The 16-key seek regressed in all five default-tiering pairs. With tiering off it went from 28.30 to 12.31 µs. The 640-wide fair sky is variable across runs. Use the reported stage times for these scenes only.

All 2,892 Release tests passed. Nine weather hashes and the Outpost trace matched. Of 72 benchmark captures, 51 matched exactly. In the others, 128 pixels across 26,902,836 changed by at most one 8-bit level, all in fair and storm scenes. A second capture of the updated version reproduced every image. Cloud shadow fades agree with a forced rebuild on desktop and web.

The separate doorway check in tests/atmosphere-smoke.cs exceeds its desktop 48-step limit of 2 by 0.0524 on both versions. The browser error was 1.88. A diagnostic copy that defers the failure until after both platforms captured all 80 frames. Every image matched its counterpart. The original test and threshold are unchanged.

```sh
dotnet run -c Release benchmarks/weather-scaling.cs
dotnet run -c Release benchmarks/weather-scaling.cs -- check
dotnet run -c Release benchmarks/cloud-scaling.cs
dotnet run -c Release benchmarks/cloud-scaling.cs -- artifacts/cloud-frames
dotnet run -c Release tests/clouds-smoke.cs
dotnet run -c Release tests/weather-smoke.cs
dotnet run -c Release tests/snow-tracks-smoke.cs
dotnet run -c Release tests/storm-effects-smoke.cs
dotnet run -c Release tests/wind-smoke.cs
dotnet run -c Release tests/season-smoke.cs
dotnet run -c Release tests/fog-box-smoke.cs
dotnet run -c Release tests/atmosphere-smoke.cs -- --repeats 3
```
