**Primitives and CPU improvements from the Unreal Engine source review**

The [source review](../unreal-engine-review.md) links Unreal Engine 5.9.0 at `57158df66100`, describes the measurements and ranks three proposals for the next pass. Related work includes [AI-03](https://github.com/TorstenDittmann/mantis/issues/539), [PLAY-12](https://github.com/TorstenDittmann/mantis/issues/133), [GEO-01](https://github.com/TorstenDittmann/mantis/issues/547) and [PHYS-06](https://github.com/TorstenDittmann/mantis/issues/548).

* [Target selection](../ai.md#choose-a-visible-target) skips rays for worse candidates. [Room hearing](../ai.md#hear-around-corners) follows indexed exits and remembers the strongest arrival on each side of a portal.
* [Tap or hold](../game-loop.md#tap-or-hold-a-button) handles both edges in one frame. Binding indexes preserve summation order. [Picket](../../samples/Picket/Controls.cs) caches button names and only fills a payload array when needed.
* [Sectors](../shapes.md#make-a-shape) use the existing outline and collider builders. Nearest-point searches skip distant cubic pieces and reuse chord endpoints.

```sh
dotnet build -c Release
MANTIS_TEST_PILLOW=1 dotnet test -c Release --no-build
dotnet run -c Release tests/examples-smoke.cs -- Watchpost
dotnet run -c Release tests/command-native-smoke.cs
dotnet run -c Release tests/game-loop-smoke.cs
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/engine-queries.cs
dotnet run tools/roadmap.cs -- --check
```

The Release build was clean. All 157 focused tests passed. The suite passed 2,725 tests with one optional image test skipped. That test passed separately with Pillow enabled. A first run under simultaneous build and browser load missed the pending-command threshold in `WebRoomPaceTests`. The isolated rerun used the original limits. The build stamp tests used a temporary directory under `obj` as in the [first pass](2026-12-26-engine-primitives.md).

Watchpost, the game loop and SDL input passed. Xvfb used Mesa Lavapipe after SwiftShader could not present a window. The [Picket check](../../tests/picket-smoke.cs) passed through Linux asset-pack export. A temporary copy omitted only the live shader edit, which needs glslang and naga.

Temporary copies of the browser checks used `export web --no-aot` in Chromium. [Solids](../../tests/solids-smoke.cs) matched 22 shape digests and every ball tick. [Marble Run](../../tests/marble-run-smoke.cs) completed 40 CPU races and matched 1,913 ticks on the web. The [rooftop chase](../../tests/physics-web-smoke.cs) matched ticks 0–1,500 including both focus IDs and hearing through a door. Only the chase ran from that script. The [menu and controller checks](../../tests/playability-smoke.cs) passed on SDL and web.

[Profile](../../tests/profile-smoke.cs) passed on SDL and in Chromium, including reload, recovery and replay isolation. The first browser export overlapped a desktop publish and failed to copy a build symbol file. Rerunning the web case separately passed. The roadmap check passed.

Next, test slot reservations for simultaneous interactions and stale releases. Hardware GPU timing, other operating systems and ahead-of-time WebAssembly remain untested for this pass.
