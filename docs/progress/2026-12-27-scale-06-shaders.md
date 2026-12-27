**[SCALE-06](https://github.com/TorstenDittmann/mantis/issues/1648) · Fewer shaders at a change of scene**

[Preparation](../pipeline-cache.md) used to eliminate one look only when another already covered it. Now two queued programs can become one that keeps the runtime-tested features of both. This leaves the material, render state, sun texture dimension, depth, lightmap and other specialization choices intact. Each actual texture and vertex layout is still planned separately. A draw without preparation, an in-flight compile and the native and per-game browser cache keys keep their old behavior.

### Reproduce

Build `samples/Courtyard/Game.csproj` and `samples/Undercroft/Game.csproj` with `dotnet build -c Release`. Run [shader-route.cs](../../tests/shader-route.cs) twice per game, with a new cache directory for each game and build. Use the same directory for the second visit. For example, on Linux with Lavapipe:

```sh
export DOTNET_TieredCompilation=0 LP_NUM_THREADS=4
export MESA_SHADER_CACHE_DIR="$PWD/obj/mesa-courtyard"
dotnet run tests/shader-route.cs -c Release -- Courtyard obj/cache-courtyard obj/cold
dotnet run tests/shader-route.cs -c Release -- Courtyard obj/cache-courtyard obj/warm
```

Compare the same probe and build tracking with [ShaderFeatures.cs at the baseline](https://github.com/TorstenDittmann/mantis/blob/bf8023c7d6432281f3c922eb600319bc7d988abf/src/Mantis.Graphics/ShaderFeatures.cs) for existing reuse. For the exact-only control set `Tested` there to `UnusedFeatures.None`. This keeps specialization but removes subset reuse. The third case combines queued looks.

The scripted Courtyard route prepares dry stone at tick 0 and rain at 2600 with screen reflections switched off in the hall. It plays those looks, then cuts to rain with reflections at 71, dry at 2003 and dry in the hall. Seeds are 3 for dry and 2 for rain. This is a settings and weather transition test. The sample itself does not prepare this sequence. Undercroft uses its ordinary opening looks and visits 0, 120, 420 and 540, including a breach and repair. Both show a clear menu between shots.

### Results

One cold and warm pair per configuration, Debian Linux, .NET 11.0.101, wgpu-native 29.0.1.1, Mesa 25.0.7 llvmpipe Vulkan, four CPUs, Standard, 192 × 108, single sample. All times are ms. The load column counts builds before play, including eager cache warm-up on return. Plan includes game setup for the looks. Build includes waiting for preparation and writing the cache. Warm is the cache warm-up time in the constructor. Draw and present use `GpuHost.Startup`, with present measured to the first playable offscreen submission from host construction, including loading. Late counts builds over 16.67 ms during play.

| Route | Visit | Load | Plan | Build | Warm | Draw | Present | Late | Worst cut/menu | GPU median | Frame p95 | p99 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Courtyard exact | cold | 24 | 7760 | 3272 | 0 | 58 | 12195 | 8 | 9704 | 214 | 5896 | 9704 |
| | warm | 32 | 6231 | 6 | 3105 | 40 | 10121 | 0 | 1094 | 182 | 966 | 1094 |
| Courtyard reuse | cold | 24 | 8992 | 1570 | 0 | 52 | 11688 | 4 | 9228 | 264 | 1403 | 9228 |
| | warm | 28 | 5208 | 8 | 2280 | 39 | 8377 | 0 | 1810 | 216 | 1103 | 1810 |
| Courtyard combined | cold | 20 | 8358 | 1352 | 0 | 55 | 10771 | 0 | 1302 | 229 | 974 | 1302 |
| | warm | 20 | 5084 | 7 | 1085 | 56 | 6917 | 0 | 1667 | 254 | 1213 | 1667 |
| Undercroft reuse | cold | 9 | 1673 | 593 | 0 | 99 | 2766 | 0 | 2118 | 35 | 818 | 2118 |
| | warm | 9 | 1047 | 6 | 799 | 120 | 2244 | 0 | 1174 | 22 | 741 | 1174 |
| Undercroft combined | cold | 9 | 1645 | 602 | 0 | 113 | 2850 | 0 | 1913 | 33 | 1055 | 1913 |
| | warm | 9 | 1229 | 7 | 744 | 129 | 2403 | 0 | 985 | 34 | 769 | 985 |

Frame percentiles cover 12 frames per shot excluding the opening frame, including GPU waits and excluding seeks, menu frames and extra PNG draws. Worst includes each return to the menu and the next shot's first frame. GPU spans sum timestamped stages and gaps on the last seven frames per shot. The short samples and shared CPU make timings noisy. Warm Courtyard GPU median and p95 rose. Keeping more branches can cost steady time on software. No work moved into loading. Cold Courtyard builds over budget during loading fell from 11 to 7, with four more eliminated in play.

### Which programs changed

- Courtyard had four expensive RGBA16F programs per look. One lit program used fragment signature `0x136`. Two opaque mapped programs with prepass depth, with and without back-face culling, and one transparent mapped program used `0x2216`. All kept cascades, contact shadows, local lights and probes. Opaque draws kept occlusion, transparent draws transmission. Exact-only needed four sets for weather and reflections, current reuse three, and the combined plan one. Each of the four formerly late builds took 436–616 ms. All remaining builds happened during loading.
- Undercroft kept five RGBA16F programs with local lights and baked light. Lit, ribbon, particles and distortion used `0x136`, transparent culled mapped used `0x2216`. The latter, particles and distortion kept transmission. No late builds. Both games used vertex signature zero. The only cold build never drawn in either route was the eager RGBA8 scene program because the menu only clears. All warm recipes were requested and there were no new warm builds.
- Five Courtyard PNGs across six runs and four Undercroft PNGs across four runs matched byte for byte at each corresponding shot.
- As a control, the ordinary unprepared CLI benchmark (`--project samples/Courtyard --seed 2 --tick 0 --frames 12 --width 320 --height 240 --quality standard`, Mantis cache off) compiled 18 pipelines on the first draw and 20 total on both revisions. Tick 12 state and 3,027,072 uploaded bytes matched. The driver cache was shared for this control, so its shorter repeat draw cannot be attributed to the planner.

### Verification

- Release built cleanly. All 2,838 tests passed with `MANTIS_TEST_PILLOW=1`, `DOTNET_PROCESSOR_COUNT=2` and `TMPDIR` under the worktree's ignored `obj` directory. The first run encountered a timing-sensitive audio assertion and an empty Git metadata directory above the sandbox temporary projects. Outpost verified and completed at 270.
- `dotnet run tests/shader-stalls.cs -c Release` and `dotnet run tests/lighting-transitions.cs -c Release` passed on Lavapipe. The new case prepares rain and a lamp with glass in both orders and compares each combination with separate native draws within 1/255.
- `dotnet run tests/shader-stalls-web.cs -c Release` passed on Chromium SwiftShader. The non-AOT web export used the loading calls from a paused menu. Five shots, including rain, local lights, refraction, a menu return and a camera cut, compiled nothing after preparation. Mean channel differences from native were 0.079–0.333/255.
- `dotnet run tests/pipeline-cache-smoke.cs -c Release` passed on both backends. The surface edit rebuilt only one pipeline and changing the driver stamp invalidated all 28. A second game on the same origin opened with an empty record. All 13 steps after browser preparation drew without a held frame or another compile.
- `dotnet run tests/courtyard-smoke.cs -c Release` verified the headless route and compared six native and exported web frames at 640 × 360. Mean differences were 0.80–1.80/255 against a limit of 3. The roadmap and CI discovery checks passed.

[Issue update](https://github.com/TorstenDittmann/mantis/issues/1648#issuecomment-8128613165) · Repeat the paired route on a physical GPU with a window before drawing conclusions about display latency and steady shading cost. Hardware, other operating systems, Firefox and Safari remain untested.
