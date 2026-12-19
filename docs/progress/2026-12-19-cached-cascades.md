**Sun cascades keep static casters cached and draw only moving casters each frame**

Follows [LIT-01](../roadmap/07-rendering.md#materials-lighting-and-shadows). Every caster used to be drawn into every cascade every frame.

- [SunShadows](../../src/Mantis.Rendering/SunShadows.cs) gains `CacheMargin` (default 0.1) and `CacheStatic` (default on). Each map is 10% wider than its slice and holds still until the slice reaches the margin. The scene keeps the last maps, so culling and both hosts fit the same ones. A temporal frame fits the unjittered camera the game culled with. A new sun direction or new settings refit every map. `CacheMargin = 0` gives the earlier maps.
- `Batch.StaticShadow` is true for immutable instances, unchanged vertices and no vertex sway. A static caster that arrives with the same arrays in two consecutive frames is drawn into a second atlas, per cascade, only when that cascade's map or the static set changes. Each frame copies that atlas into the sampled one and draws the moving casters on top. A hand-written [fill.vert.wgsl](../../src/Mantis.Graphics/Shaders/fill.vert.wgsl) resets one tile. Profiles add `redrawn` and `cachedTriangles` per cascade.
- Cost: one more depth atlas while static casters exist (48 MiB for First Light's three 2048 tiles), plus one atlas copy per frame.

Verification:

- `dotnet test -c Release`: 822 passed. New `SunShadowTests` walk and turn a camera for 200 frames and check that held maps keep each slice and its caster reach inside, and that a refit matches a fresh fit.
- `python3 -B tests/cascades-smoke.py`: on Lavapipe and on SwiftShader WebGPU, eight cached frames (camera moving, holding, refitting, a moving pole, a static plate added late) match the uncached frames exactly. Redraw masks per step are `[0, 15, 1, 0, 0, 3, 15, 15]` on both.
- First Light on PR #59's branch, CPU replay of one draw per tick with the host's rules (3 cascades): ticks 0–1080, where the camera walks and the sun holds, go from 18.8M to 6.1M shadow triangles per frame. Ticks 1980–2400 at the sunrise hold go from 24.6M to 1.3M. Ticks 1080–1980 gain nothing, because the sun turns every frame.
- Same branch on Lavapipe at 320×180: tick 2100 median frame 20.1 s uncached and 3.3 s cached (52.7M to 29.2M triangles per frame). Tick 300 median 24.7 s and 9.9 s. Software timings only. Hardware has not been measured.

Open: First Light culls shadow casters against the camera, so its static set changes about once every five frames during the walk and redraws every tile. Selecting them against the cascades (`StaticGeometry` style) cut the walk to 3.9M triangles per frame in the CPU replay. Engine per-cascade culling would also shrink each redraw.
