**Engine primitives from a review of two Unreal games**

The [review](../unreal-game-review.md) links the C++ examples, ranks six follow-ups and compares Mantis with `40de48b81`. Related work includes [PHYS-06](https://github.com/TorstenDittmann/mantis/issues/548), [PLAY-15](https://github.com/TorstenDittmann/mantis/issues/551), [CAM-02](https://github.com/TorstenDittmann/mantis/issues/310), [PLAY-05](https://github.com/TorstenDittmann/mantis/issues/197) and [GEO-01](https://github.com/TorstenDittmann/mantis/issues/547).

Use [boolean queries](../physics.md#ask-the-world) for visibility and clearance, [tick timers](../game-feel.md#cooldowns-and-repeating-timers) for repeating effects and [the rigid camera probe](../cameras.md) for a moving camera. Nearest sweeps keep one hit. Hull meshes allocate their final arrays once, timelines skip expired work and the mixer skips unused buses without cutting off effects.

```sh
dotnet build -c Release
dotnet test -c Release --no-build
dotnet run -c Release tests/portcullis-smoke.cs
dotnet run -c Release --project benchmarks/Mantis.PhysicsBench -- --check
dotnet run -c Release tests/rigid-stress-web-smoke.cs
dotnet run -c Release tests/gauntlet-smoke.cs
DOTNET_TieredCompilation=0 dotnet run -c Release benchmarks/primitives.cs
dotnet run tools/roadmap.cs -- --check
```

The Linux Release build had zero warnings and all 2,712 tests passed, including 132 focused tests. The build stamp tests needed a temporary folder inside the checkout because the host's default temporary path had an empty Git directory above it. Run with Pillow on the path and `MANTIS_TEST_PILLOW=1` to include image conversion. The roadmap check passed.

Portcullis reached the same state after 60 skips and six seeks. Outpost's 270-tick recording matched the baseline. Holdfast's 2,521 ticks matched before and after extracting its camera probe. Overland's native 320 × 180 capture at tick 5 was byte-identical on SwiftShader.

All 17 physics benchmarks reproduced. In Chromium with ahead-of-time compilation, the 12 rigid scenes matched all 13,021 tick digests and query answers, plus every save byte. Gauntlet matched all 1,313 ticks.

The [game feel](../../tests/game-feel-web-smoke.cs) export exceeded its 300-second build limit. Temporary copies of the browser checks using `export web --no-aot` matched ticks 0 through 240 for game feel and all 2,521 ticks for [Holdfast](../../tests/holdfast-smoke.cs). The [audio check](../../tests/loops-web-smoke.cs) also used the interpreter and needed a longer page timeout on SwiftShader. Both replays sent identical commands and sound reached the AudioWorklet.

Next, try the review's target selector with a centered but occluded pickup and two equally good alternatives. Check stable selection before and after restoring the game. Hardware performance and other operating systems remain untested.
