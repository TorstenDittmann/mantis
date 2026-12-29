# Redline Rally on Mount Hood

[Play the six-stage build](https://learned-fish-c43a.yeet.page/) · [Explore the terrain study](https://clever-dog-1ddd.yeet.page/) · [Driving and build instructions](../../samples/Redline/README.md)

Choose Mount Hood in the Stage menu, then choose the route. Select the terrain thumbnail to see the full map. Esc during a run shows position and timing gates. From the opening Timber Pass screen, tap Space, Q or A for South, East or West respectively. Release the key and hold W. C switches the default cockpit to chase. R while paused retries. X returns to the stage menu.

| Stage | Study distance used in play | First and second splits | Lynx RS Simulation replay |
| --- | ---: | ---: | ---: |
| SS 04 · South Traverse | 21,142 m | 7,047 / 14,095 m | 15:29.88 |
| SS 05 · East Divide | 26,072 m | 8,691 / 17,381 m | 18:47.12 |
| SS 06 · West Ascent | 13,635 m | 4,545 / 9,090 m | 9:23.70 |

These three fictional time trials replace the short Mount Hood prototype. Timber Pass, Corsa Alta and Copper Ridge remain 1,800 m each. The 60,849 m total uses whole metres at each finish. Menu lengths round the original study profiles to hundredths of a kilometre. The five cars and two handling modes have separate times on each course. The cockpit trip meter now displays five digits.

## Road and terrain

The [source profiles](../../samples/Redline/HoodSurvey.cs) preserve 1,038 positions from the study over the same 512 × 512 terrain grid, about 27.5 km across. The terrain and relief map use the [local elevation asset](../../samples/Redline/ASSETS.md#mount-hood-elevation-and-corsa-alta). No remote terrain request or service key is needed.

[Terrain.cs](../../samples/Redline/Terrain.cs) samples the profiles every four metres and smooths the eight-direction grid turns with a 36 m Gaussian. A small offset on long straight segments softens the grid and one 23 m spur around 11.62 km on East Divide is cut to avoid overlapping verges. The clock, speed integration, trip meter, distance boards and finish use the study's cumulative distances. The resulting curved road measures about 20.04, 25.12 and 13.33 km respectively in plan. Expect some variation in perceived speed through the rounded corners. These are separate rally stages on shared terrain, without free driving across the map.

The driving model advances in a frame aligned with the route. It keeps lateral displacement and heading error as the road turns. Rendering, pace notes, steering, trackside objects and the replay driver use the same course. The original three sprints keep their earlier coordinate system. The region menu uses the elevation grid and route profiles to draw the map, gates and elevation traces. Flags, signs and daylight vary with the course.

## Scenery and visibility

| Preset | Detailed view ahead | Simplified terrain and firs ahead |
| --- | ---: | ---: |
| Low | 184 m | 430 m |
| Medium | 218 m | 575 m |
| High | 266 m | 745 m |
| Ultra | 335 m | 920 m |

The second distance is the total horizon for the simplified roadside geometry. The mountain extends beyond it. [Timberline.cs](../../samples/Redline/Timberline.cs) uses three intersecting branch silhouettes per distant crown, a lower strip of the same road material and simpler banks. The approach uses 100 m cells, with an extra section prepared before the detailed window advances. Retain the start for retries and release old section references as the car moves. The detailed stream's look-ahead setting went from 28 to 110 and loads from two to four. Changes between trees, shadows and near foliage can still be visible. The near models do not run out to the far distance.

On the same early long-route replay frame at 18.46 m in the Lynx, High at 1280 × 720 increased from 405 to 529 draw calls and 2.82 to 3.22 million triangles. This fills the open hillsides behind the huts and extends the track beyond the previous 190 m edge. The new layer has a real cost. A frozen frame only shows coverage. It cannot measure pop-in at speed.

## Checks

- The simulation benchmark finished all 30 car and stage combinations. The three times above exclude the selection tick and countdown at 60 Hz. The keyboard Casual tests finished without a crash when lifting or braking. The same steering on full throttle recorded 27–50 contacts on South, 25–53 on East and 8–18 on West across the five cars.
- The rendering audit inspected 210 High views at 1920 × 1080, 30 cockpits with working mirrors, long-stage cell boundaries, splits, midpoints and finishes. It also checked input, pause, retry, garage dimensions and 360 identical driving states across settings. Smoke, audio and wheel tests passed.
- The public player ran in Edge with WebGPU on the NVIDIA adapter. The browser check drove the opening of each route, expanded the map, selected a car in the garage, paused and resumed, switched cameras and checked keyboard selection. Edge reported no page errors. The landscape 844 × 390 touch emulation passed the stage, camera and pause checks. It does not measure phone GPU performance.
- The public build was ready in 39.53 s on this connection, with 7/46 full-size textures applied then and 46/46 at the end. The desktop tour reported 2 audio underruns. The fallback covered 1152 of 1152 missing frames. The touch emulation used the preceding build with identical hit targets. The earlier desktop run recorded two underruns and covered all 3,584 missing frames. Fallback coverage cannot establish that playback sounded uninterrupted.

## Browser measurements

We measured the driving runs on commit 3d2fb1a before moving terrain map preparation into startup. The final switch test uses the published build (5fb5a60). Its local startup took 30.73 s. Edge 159.0.4402.78 on NVIDIA Blackwell, hardware WebGPU, fixed 1920 × 1080 High. Local tests used Casual handling, cockpit view and audio. Each Mount Hood sample ran for 22 seconds including countdown. Timber Pass ran to the finish. FPS counts changes of renderer frame observed by browser callbacks. It does not measure monitor presentation. The downloadable player normally adjusts its render scale. The table counts full-size textures applied at GO and audio underruns during the drive.

| Stage | Ready (s) | FPS | p95 (ms) | Max (ms) | At GO | Underruns |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| South Traverse | 31.83 | 48.33 | 29.8 | 98.6 | 45/46 | 0 |
| East Divide | 30.45 | 50.09 | 29.8 | 82.2 | 46/46 | 0 |
| West Ascent | 31.66 | 46.85 | 30.6 | 110.2 | 46/46 | 1 |
| Timber Pass | 31.77 | 43.55 | 32.5 | 92.2 | 46/46 | 0 |

One texture on South Traverse finished loading after GO. All three reached 46 of 46 textures with zero misses. West Ascent recorded a 110.2 ms gap near 499 m. The audio fallback covered a 64-frame shortage during that run. The new tree line fills in the gaps behind the roadside trees, but individual details can still appear in steps.

The previous full Timber Pass run in the five-car build averaged 46.64 FPS, with a 30.7 ms p95 and 26.23 s to ready. This run on the same course averaged 43.55 FPS with 31.77 s to ready. The long routes have no equivalent in the previous build. Hardware and driver scheduling vary across runs. Stable 60 FPS remains out of reach in this test.

45 stage, camera and car switches recorded 97 ms worst main-thread draw, 0 held draws and 1 audio underrun. The fallback covered 192 of 192 frames. 3 guardrail tests recorded 30.6 ms worst main-thread draw, 0 held draws and 0 audio underruns.

On first entry to Mount Hood the original 152.1 ms draw caused a 2,496-frame audio shortage. The browser now shades the 256 × 256 map and builds the profiles with the other start scenes. In the repeat test the same first selection drew in 97 ms and recorded 1 audio underrun. Camera changes alone peaked at 59 ms and car changes at 25.7 ms. Neither group recorded an underrun. Local startup in the switch test included 16.95 s of scene preparation and 11.39 s of pipeline waiting.

## Reproduction

Use a full checkout with .NET 11, the Mantis CLI and WebGPU Edge. Start with a new output path. The [sample instructions](../../samples/Redline/README.md#build) include the CLI build. From the repository root run the following commands.

```sh
dotnet run -c Release tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release tests/redline-audio.cs
dotnet run -c Release benchmarks/redline-wheel.cs
dotnet run -c Release benchmarks/redline-physics.cs
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll export web --project samples/Redline --player --no-aot --out artifacts/hood
dotnet run -c Release tools/redline-prewarm.cs -- artifacts/hood
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/hood --fixed --discrete --audio --hood --short
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/hood --fixed --discrete --audio --east --short
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/hood --fixed --discrete --audio --west --short
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/hood --fixed --discrete --audio
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/hood --fixed --discrete --garage --impacts
```

Remove `--short` to drive to the finish. The reported WebGPU tests ran from local extractions of the corresponding player archives. The downloadable build is a static web application. Serve its extracted root over HTTPS or localhost. The export process prewarms two opening pipeline recipes. The zip verification compared every extracted file to the original export.

The next performance work should measure browser mesh generation, buffer uploads and texture changes at 100 m boundaries, particularly the 500 m mark on West. Compare GPU times for the added forest and retained mesh memory across a complete 26 km drive. The short browser runs do not establish sustained performance or memory use over an entire Mount Hood route.

The final player contains 188 files and occupies 44887261 bytes. The archive is 38009632 bytes. SHA-256 `335DA78B1C9AB13D0ED0CB12677FF63EC3A8547B88A64558ACA571D3E215C593`.
