**Redline Rally — keyboard steering, throttle control and earlier scenery**

Continuation of the [forest and controls work](2026-12-28-redline-forest.md) at the player's request. No associated roadmap issue. [Play the verified export](https://warm-star-388f.yeet.page/) or read the [controls](../../samples/Redline/README.md).

## Driving

[90e31eb](https://github.com/TorstenDittmann/mantis/commit/90e31eb) restores the Casual steering response, power, drag and high-speed cornering limit from before the speed increase. Full throttle under hard cornering now produces mild understeer. At 27 m/s and 72% steering over 16 ticks, lifting increased the change of direction from 7.03° to 7.64° in the Lynx and from 7.07° to 7.52° in the Kestrel. Half throttle also tightened the line. The full-throttle keyboard driver peaked at 127 and 133 km/h respectively on Timber Pass.

In Simulation, reversing a fully held direction unwinds without carrying the high return rate through centre. A full stick reversal shares this behaviour. Partial stick changes and handbrake catches retain the old response. In both modes the gloves and wheel now follow the driver's steering. The old display multiplied the physical tyre angle, including automatic corrections, by 5.4. The new rotation runs at the fixed tick rate even outside the cockpit, interpolates on display and resets on recovery. The Casual chase camera uses the same smooth signal for its turn preview.

Four alternating eight-tick key presses at 18 m/s and 40% throttle gave these cockpit angles in degrees. Both tests ended centred. At a lower draw rate a frame can span several ticks.

| Mode | Peak before / now | Largest tick before / now | Total travel before / now |
| --- | ---: | ---: | ---: |
| Simulation | 41.4 / 20.3 | 10.2 / 3.2 | 248.4 / 75.6 |
| Casual | 63.2 / 23.9 | 16.4 / 3.2 | 342.0 / 91.5 |

## Scenery and textures

[0613f5d](https://github.com/TorstenDittmann/mantis/commit/0613f5d) narrows the station intervals that control changes of model. Draws still combine compatible meshes. The nearest observed transitions on High moved from 6.4 to 28.5 m for detailed firs, 15.4 to 25.4 m for grass and gravel and 34.5 to 63.4 m for rocks. The largest group of trees switching together dropped from 38 to 10. Forward range increased from 165 to 190 m. Across 5,941 replay frames, average submitted batches increased from 108.5 to 110.5, visible triangles by about 2.2% and managed allocations by roughly 6 KB per frame. Potential shadow triangles fell by about 2.4%.

[5f7613c](https://github.com/TorstenDittmann/mantis/commit/5f7613c) opts this player into `data-prepare-textures`. Separate-file browser exports use the page's own queue. Changing the native stream distance would not make these files arrive earlier. Workers read and decode compressed core textures with one available encoding during scene setup. Small jobs go first. On eight or more logical processors a temporary pair of workers handles the larger surfaces. The renderer picks device formats for the other assets. Preview fallback, content checks, retries and paced application after startup remain available.

On localhost, the prior player had applied 0 of 46 sharp textures at ready, 4 by 1.2 s and 15 at the end of the short test. The new player applied 43, 44 and 45 respectively. The counter records availability to the next draw. A late road or wrap can still sharpen after play starts. These local launches took 29.94 and 28.60 s.

## Browser checks

Local [candidate record](../releases.md#candidate-record) observations in headless Edge 159 on Windows with an RTX 5050 Laptop GPU. High, 1920 × 1080 fixed for the switch and stage tests. The published player adapts resolution. The switch test saw zero held draws and zero audio underruns across 21 selections and three impacts. The first cockpit draw took 49.8 ms. Worst selection and impact draws were 60.0 and 32.5 ms. These are main-thread times.

A virtual controller completed 1800 m of Timber Pass with 0 impacts. Ready took 25.84 s. The benchmark observed 45.57 updates/s, with median 21 ms, p95 31.3 ms and maximum 87.1 ms. It logged one audio underrun, 384 missing frames and 384 covered by the fading tail. The previous run measured 46.79 updates/s. Callbacks sample frame-counter changes and can miss rendered frames. System load varied between runs. Stable 60 FPS remains unproven.

The hosted check reached ready in 34.84 s. It exercised keyboard reversals in Simulation cockpit view, a Casual drift, controller disconnect, both cars, three stages, independent pedals, impact and recovery. It reported 0 page errors, 0 audio underruns and 46/46 textures applied by the end. On that first hosted launch 4 of 46 sharp textures were applied at ready. A second fresh browser reached ready in 31.62 s with 38 applied, then 44 by 1.2 s and all 46 by 6.96 s. The network and host cache can change between launches. The worklet counters and submitted signal levels cannot guarantee perceived sound quality.

## Reproduce

Use the [Release export and prewarm commands](../../samples/Redline/README.md), then run from the checkout root.

```sh
dotnet run -c Release tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release benchmarks/redline-physics.cs
dotnet run -c Release benchmarks/redline-wheel.cs
dotnet run -c Release benchmarks/redline-textures.cs -- artifacts/redline-web
dotnet run -c Release benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete --impacts
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
```

The smoke test, steering checks, 12 deterministic car, stage and mode runs, rollover, recovery, 42 High camera audits and 360 paired driving states passed. Five native comparison frames matched the previous vehicle states with no geometry errors or warnings. All 180 files matched after ZIP extraction. The ZIP has 35,675,414 bytes and SHA-256 `56BBE9562175D3F7AC47B99A544A734B33DB2E5031887A771475F79024B8BE8E`.

Next, profile the final high-resolution surface uploads on a slower connection and measure transitions during a sustained drive through Copper Ridge. Check the increased triangle count in the rollover view when adjusting the far range.
