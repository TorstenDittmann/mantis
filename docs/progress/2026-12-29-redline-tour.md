# Redline Rally · Stage selection, cockpit and car detail

29 December 2026 · [Play in a browser](https://genius-cat-22fe.yeet.page/) · [Build, inputs and benchmarks](../../samples/Redline/README.md)

## Playing the new build

The opening camera moves slowly beside the selected vehicle. Choose the route with A/D or the on-screen arrows. The route trace samples the actual road centreline at 15 m intervals. The circles mark both timing gates. V switches cars and Shift changes handling. The player starts in Casual and in the cockpit unless a camera is explicitly selected. W starts and accelerates. R before a run selects chase.

- Esc opens settings before a stage or pauses during a run. Change graphics, blur, steering assistance, HUD density or camera. H opens the controls guide. Use Esc to return.
- R while paused retries with the selected stage, car, handling, camera and graphics. R while driving still recovers with a time penalty. X returns to selection.
- The finish summary includes sector times, penalties, impacts and best clean slide. The finish time is compared with the personal best from before the run. The profile does not affect driving.
- Directional pace notes now show an arrow and distance. Lower numbers indicate tighter corners. The map shows the car’s heading and remaining distance. Compact mode removes the clock and map while leaving essential prompts and pace notes.
- Browser hover feedback uses free-pointer coordinates and stays out of replays. Taps and clicks still translate into normal commands. The loading screen, mute and fullscreen controls and touch rail share the same visual treatment.
- Existing command tapes work. Snapshot comparisons now include the menu, pause and HUD state, so regenerate old saved verification runs with the current CLI.

## Cars and rendering

Both vehicles retain their original Sculta meshes, liveries, collision structure, physical tuning, camera mounts and weather. Extra geometry follows the existing deformable panel and material groups. The exterior changes include glass edge tint, rear window heating strips, competition numbers, side window rails, wheel shading, tyre lettering, segmented rear lamps, exhaust surrounds and fasteners. Inside, the wheel, fasteners, gloves, cuffs and cage sleeves have more detail. The cluster has larger speed and gear readouts and a live throttle bar. Two mesh transforms replace 252 individual stitch placements.

HUD text is queued and emitted together, keeping a layout per label slot. The new screen hierarchy adds work at stage selection. In driving views, fewer scene batches reach the renderer. Counts below are native geometry audits at 1920 × 1080. They do not count each GPU pass.

| View | Previous batches | New batches | Previous triangles | New triangles |
| --- | ---: | ---: | ---: | ---: |
| Timber bend | 97 | 89 | 737767 | 738295 |
| Chase | 122 | 114 | 734242 | 734766 |
| Wet cockpit | 122 | 118 | 693468 | 690939 |
| Stage selection | 97 | 110 | 756496 | 758042 |
| Rollover | 125 | 115 | 861051 | 861845 |

Seven paired captures matched the previous driving state after excluding the new interface flags. The comparison includes the new showroom composition, chase 385, timber bend 3530/3550/3580, wet cockpit 297 and rollover 456. All five geometry audits had zero errors and warnings. Shadow distances, streaming and the audio reserve are unchanged.

## Browser measurements

Windows, headless Edge 159 and RTX 5050 Laptop GPU, High with audio, fixed 1920 × 1080. Each full stage follows the same virtual controller on Timber Pass. The published build keeps adaptive resolution. Observed FPS counts new renderer frames seen on animation callbacks. Renderer submissions are reported separately. Neither measures physical display presentation.

| Run | Ready | Observed/s | Submitted/s | Median | p95 | Worst | Underruns | Missing / covered samples |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Old cockpit, historical | 23.85 s | 48.49 | 48.49 | 19.7 ms | 30.9 ms | 110.7 ms | 0 | 0 / 0 |
| Old chase, historical | 24.01 s | 46.22 | 46.22 | 20.6 ms | 32.7 ms | 90.8 ms | 0 | 0 / 0 |
| New cockpit | 39.71 s | 29.57 | 29.57 | 33 ms | 47.3 ms | 129.2 ms | 1 | 1600 / 1600 |
| New chase | 35.65 s | 29.73 | 29.73 | 32.2 ms | 48.7 ms | 162 ms | 1 | 1600 / 1600 |
| Old cockpit, paired | 38.03 s | 29.32 | 29.32 | 33.3 ms | 47.8 ms | 123.7 ms | 1 | 1088 / 1088 |
| New cockpit, paired | 33.94 s | 30.86 | 30.86 | 31.6 ms | 45.9 ms | 131.1 ms | 1 | 1600 / 1600 |

The previous player also ran considerably slower on this machine during the repeat. The paired trials ran consecutively on the same host. Timing varies enough to rule out a claim of stable 60 FPS or a reliable speedup. Browser start times include game setup and shader compilation. Audio counters cover 48 kHz sample frames. The worklet fills short gaps with a fading tail. That is not proof of perceptually continuous sound.

| Trial | Ready | Worst camera | Worst of 21 changes | Worst of 3 hits | Held draws | Underruns in windows |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Previous release, historical | 23.32 s | 53.9 ms | 60 ms | 35.6 ms | 0 | 0 |
| New build | 33.89 s | 78.5 ms | 78.5 ms | 36.1 ms | 0 | 0 |
| Previous release, paired | 33.39 s | 72.3 ms | 72.3 ms | 98 ms | 0 | 0 |
| New build, paired | 38.53 s | 61.6 ms | 61.6 ms | 42.3 ms | 0 | 0 |

Camera, stage and car switches were followed by barrier strikes in cockpit, chase and cockpit. The measurements cover the main-thread draw, including the first frame following the switch. The impact windows continue for about 1.95 seconds after contact. The remaining timing spikes need profiling under controlled host load.

## Validation

- Release build and all 2,839 unit tests passed. Outpost verified at tick 270. The reference run completed at tick 6322.
- Redline smoke, all six car/stage physics runs, keyboard steering, mixer, 42 camera combinations, four graphics presets and 360 state comparisons passed. The rendering test covers hover, settings, controls, pause, resume, retry and camera retention.
- The hosted test changed cars, stages and handling by mouse, opened the controls guide, switched HUD density, launched in cockpit, checked stationary pause, resumed and retried. It also checked steering, slide recovery, gamepad disconnect, impact, rain, braking and recovery on snow. The hosted player reached ready in 34.82 s, with 24 of 46 textures applied. All arrived with zero page errors or audio underruns.
- At 844 × 390 in Edge touch emulation the canvas occupied 844 × 333 and the 57 px rail kept the controls below it. The first test exposed overlap between mute and pause. The final archive differs from the measured export only in the narrow browser layout stylesheet. The published touch retest checked both buttons clear the HUD, selected the GT on snow and tapped pause and resume. No physical phone was tested.

Use the [sample commands](../../samples/Redline/README.md) in a fresh output folder. For comparison, run the stage benchmark with `--fixed --discrete --audio` and again with `--chase`. Use `--fixed --discrete --impacts` with the switch benchmark. Keep trials serial. Retain the two opening fog recipes in the ZIP.
