**First Light picks its mesh detail by pixel and texel error**

Advances [#118](https://github.com/TorstenDittmann/mantis/issues/118), part of [#115](https://github.com/TorstenDittmann/mantis/issues/115).

First Light drew its source meshes in five passes, about 23.7 million triangles a frame on the benchmark route. Every repeated mesh and every terrain tile now has levels with a measured error. The camera takes the coarsest level within three quarters of a pixel. The sun cascades take the levels within 4, 12 and 55 mm of the source, whatever the camera does. The near cascades group standing casters by ground cell and the last cascade draws them whole. `MeshReducer.ShadowProxy` now accepts long thin faces, so twigs reduce to almost nothing.

Verify the scene and the renderer:

```sh
dotnet run -c Release --project samples/FirstLight/Checks -- detail
dotnet run -c Release --project samples/FirstLight/Checks -- verify
dotnet run -c Release --project samples/FirstLight/Checks -- tally
dotnet test --project tests/Mantis.Tests -c Release
mantis export web --project samples/FirstLight --out /tmp/first-light && dotnet run tests/first-light-smoke.cs -- /tmp/first-light
```

All pass. `detail` compares placed instances with the reference during turns, zooms, resolution changes and return trips, and checks that casters stay the same. The browser smoke test covers tick 120 on Lavapipe.

Timed on an M3 Pro with 14 GPU cores, macOS 27.2.1 and AC power, three runs each of main at 1e5423a and commit e6014309 in the order main, new, new, main, main, new:

```sh
MANTIS_RENDER_SCALE=1 mantis benchmark --project samples/FirstLight --quality standard --width 1920 --height 1080 --tick 1500 --frames 240
```

| Mean of three runs, ms | main | new |
|---|---|---|
| Median frame | 38.1 | 33.1 |
| p95 frame (range) | 41.3 (41.2 to 41.4) | 37.8 (37.5 to 37.9) |
| p99 frame | 79.7 | 73.7 |
| Worst frame | 134 | 164 |
| CPU submission | 2.8 | 3.9 |
| GPU shadow | 9.1 | 2.9 |
| GPU depth | 1.3 | 1.5 |
| GPU occlusion | 4.9 | 4.3 |
| GPU opaque | 5.5 | 6.1 |
| GPU atmosphere | 8.3 | 8.4 |

| Last frame, draws / triangles | main | new |
|---|---|---|
| Near cascade | 112 / 2,336,782 | 160 / 1,347,268 |
| Middle cascade | 186 / 3,681,976 | 278 / 1,565,477 |
| Far cascade | 404 / 4,738,870 | 99 / 2,030,314 |
| Depth, and color again | 297 / 6,173,416 | 460 / 3,164,441 |
| Whole frame | 1,316 / 23,682,378 | 1,477 / 11,849,859 |

Single runs from tick 300 went from 39.0 to 33.1 ms p95, and from tick 1900 from 40.2 to 35.4 ms.

At 1080p on Lavapipe, 1.1 to 1.6 % of pixels differ from the source meshes by more than 8 of 255 at ticks 207, 300, 1740 and 1859, on the outlines of conifers and grass. Less than one cell changes level per tick on average. Tick 207 has one of the largest changes inside a shot, and the step from 206 to 207 differs from the full detail step no more than a step from 300 to 301.

Remaining:

- p95 is 21.1 ms above 16.67 ms and 29.4 ms above 8.33 ms. The atmosphere, at 8.4 ms, is now the largest GPU stage.
- CPU submission, GPU depth and GPU opaque rose slightly, since the camera draws more and smaller cells.
- The worst frame falls between ticks 1600 and 1660, which holds the cut at tick 1620, and is 30 ms longer than on main. More than 20 pipelines compile there in both versions. The new levels first upload there too, which is the likely cause of the rise but is not confirmed.
- The first frame arrives after 3.3 s instead of 1.5 s, since the levels are built at load. Geometry takes 213 MB instead of 171 MB.
- Browser frame times, browser load time and a review in motion on a real GPU are open.

Next: load the gorge's levels and pipelines before the cut, then reduce the atmosphere's cost.
