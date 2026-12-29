# Redline Rally · Mount Hood, Corsa Alta and the five-car garage

29 December 2026 · `codex/redline-performance-realism` · [Play the WebGPU export](https://bold-star-5888.yeet.page/) · [Open the elevation study](https://clever-dog-1ddd.yeet.page/)

## What to try

Tap A once from Timber Pass, release it and hold W to launch Mount Hood in the cockpit. A and W pressed together on the first tick retain the original wet replay shortcut. D from Timber Pass goes to Corsa Alta. The snow race has been removed. The mountain has an alpine cap, but the playable road is dry gravel.

The stage screen shows the road shape, split gates, car, personal best and camera. Select Garage or press S to inspect the five cars. F changes the inspection angle. The Strada 400 is rear-driven, the Vortex RX is a short AWD hatch and the Atlas Raid is heavier with a roof spare. They have distinct body profiles, cabin details, gearing and audio mixes. They still share running gear, source sound layers and donor parts. The main preview renders live. The nine small photos are generated from the actual game with `tools/redline-tiles.cs`.

The new HUD, compact option, controls guide, pause, retry and results use the same inputs as the keyboard and controller. Pointer targets cover the cards and buttons. The browser retains its separate touch controls. Timing keys separate cars, stages and handling modes. Existing Timber Pass and Copper Ridge records retain the original car keys.

## Geography and stage construction

The map study uses four zoom 11 Terrarium tiles. The first study failed on some browser canvas readbacks with “Unexpected DEM”. The replacement embeds the decoded numeric heights, checked with pixel readback disabled. The study spans about 756 km² and shows three route concepts. Only a 1.8 km stage is playable in the game.

The game includes the same 512 × 512 grid as 331,250 compressed bytes. The grid covers 686–3,415 m. The visual mesh uses variable sample spacing and one colour batch outside the shadow passes. The summit retains its real elevation relative to the foothills. A separate road profile samples 37 points along the northbound traverse. Cross slopes come from the east and west samples. Smoothing and 76% vertical scale keep it drivable. The fictional centreline condenses the South Traverse idea, with hand-shaped bends and chicanes. Road, verge and guardrails use the same profile as wheel contact. See [data credits and rebuild instructions](../../samples/Redline/ASSETS.md#mount-hood-elevation-and-corsa-alta).

Corsa Alta is a fictional Group B–inspired asphalt climb with two steep reversals above the first split. It has generated asphalt colour and normal maps, stiffer damping, higher grip, less road rumble and different tyre scrub. Timber Pass and the wet Copper Ridge remain on the original profiles. Keep the old snow masters for authoring.

## Verification

- The five-car milestone at `d34a1e0` built in Release with zero warnings or errors. All 2,839 engine tests passed. The Outpost CLI replay completed. Subsequent stage work is limited to Redline, its tools, benchmarks and sample checks.
- The four-stage checks covered all 140 High car, camera and road combinations at 1920 × 1080, 20 cockpit mirrors, five garage bodies, all graphics presets and 360 matching driving states. The Redline smoke test included retry, wet replay compatibility, both guardrails, rollover and recovery. The mixer test passed with a peak of 0.7449.
- The physics benchmark completed all 20 combinations in Simulation and all 20 with braking in Casual. On Corsa Alta the keyboard driver logged 16–21 contacts at full throttle, 1–3 when lifting, and zero with 6.75–10.35 s of braking. Mount Hood produced 19–30, 2–3 and zero respectively, with 8.25–11.10 s of braking. These are scripted comparisons.
- The before and after native captures have identical vehicle state for chase tick 385, Copper Ridge cockpit 297, the demo at 3550 and 6322, and rollover 456. Tick zero compares two different menu layouts.
- The hosted build passed keyboard, mouse, gamepad, 844 × 390 touch emulation, pause, restart, braking, impact, steering, recovery and menu tests. All 46 streamed textures arrived with no page errors. The desktop run reached the menu in 32.47 s with ten textures applied. Another GPU capture process was active during loading. One 2,496-frame audio shortage occurred during menu work. All 52 ms were filled by the fallback, with no further shortage on the impact. This does not establish inaudibility.
- The deployed directory was extracted from the 37,972,272-byte ZIP and compared by SHA-256 with all 188 original files, 44,828,375 bytes total. ZIP SHA-256 `E3550ED968A139EBBBDE59E36E2B0042DF807FE7FC1896AA779B56D10BA49ACF`.

## Browser measurements

Edge 159, NVIDIA Blackwell WebGPU, fixed 1920 × 1080 High, Casual, cockpit, Lynx RS, virtual gamepad and audio. The old player is `7f7eff2`. The new player is `5edf584`. The first Mount Hood startup overlapped the touch test, so the standalone repeat is the reference. The Corsa Alta run covers 22 s including countdown. Times in the three gap columns are milliseconds. FPS counts renderer changes observed by browser animation callbacks. Actual display presentation can differ.

| Route | Ready | Distance | FPS | Median | p95 | Worst | Over 100 ms | Audio underruns |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Timber Pass · old | 24.28 s | 1800 m | 46.55 | 20.8 | 30.8 | 93.9 | 0 | 0 |
| Timber Pass · current | 26.23 s | 1800 m | 46.64 | 20.4 | 30.7 | 93.7 | 0 | 0 |
| Mount Hood | 29.27 s | 1800 m | 54.74 | 17.2 | 27.1 | 84.5 | 0 | 0 |
| Corsa Alta · 22 s | 27.43 s | 465 m | 51.12 | 18.5 | 28.5 | 69.7 | 0 | 0 |
| Mount Hood · first run | 34.99 s | 1800 m | 54.54 | 17.3 | 27 | 83.9 | 0 | 0 |

The same-course difference on Timber Pass was +0.09 FPS, within ordinary variation. Its 95th percentile was 30.7 ms. Ready time increased by 1.94 s. Stable 60 FPS at fixed 1080p remains open.

The switch test reached the menu in 26.21 s. Setup took 1.76 s, scene preparation took 13.15 s and waiting for pipelines took 11.04 s. The 37 stage, car and camera changes registered 0 held draws and 0 audio underruns. The worst CPU draw was 81.2 ms. Three separate guardrail trials recorded 0 held draws and 0 audio underruns, with a maximum CPU draw of 34.3 ms. The slowest draw was in the window after selecting the Strada 400 on Corsa Alta. The maximum in a camera-only change was 49.4 ms. These CPU timings are separate from the full frame gaps above.

## Reproduce

Use the [build and prewarm steps](../../samples/Redline/README.md#build) before running the browser checks. Use a clean export directory for each pass.

```sh
dotnet run -c Release tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-audio.cs
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release benchmarks/redline-physics.cs
dotnet run -c Release benchmarks/redline-wheel.cs
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio --hood
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio --corsa --short
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete --impacts --garage
```

Keep the scene and pipeline timers separate when testing faster startup. A useful next experiment is to schedule the secondary stage starts during idle menu frames and measure an immediate first selection on a cold cache. The distant forest is still sparse and the transition between the detailed road corridor and the wider elevation grid needs more vegetation. The browser can still sharpen textures after the menu appears.
