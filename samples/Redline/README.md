# Redline Rally

Six point-to-point time trials. Timber Pass, Corsa Alta and Copper Ridge are 1.8 km sprints. Mount Hood adds three gravel routes across the Oregon terrain study with 60.85 km of timed stages. Each car, stage and handling mode has its own best time. See the [Mount Hood handoff](../../docs/progress/2026-12-29-redline-cascades.md) for driving checks and browser measurements.

## Play

[Play the browser build](https://calm-dog-d47b.yeet.page/). Casual and cockpit view are selected at launch. Click or tap the Mount Hood photo. Choose South Traverse, East Divide or West Ascent next to the relief map. Compare their elevation profiles, tap the map to expand it or pause on the road to check your location. The Garage tab lets you compare the five cars without changing the route. Press R at the menu for chase or F to preview other cameras. Select Start Stage or hold W to launch. After a click, hold W or use the throttle to accelerate. Before a tight bend, release W and tap S while the car is straight. Ease off the brake as you turn, then roll back onto the throttle on exit. Q or the left trigger lets you brake while holding the throttle. Space pulls the rear handbrake. A short tap tightens your line. Hold it while turning to lock the rears, then release and steer back to settle the car. Watch for the clean drift distance when you straighten up. Press Shift before starting for Simulation. From Timber Pass, tap Space for South Traverse, Q for East Divide, A for West Ascent or E for Copper Ridge. Release the key, then hold W. Left and throttle on the same tick preserve the original wet replay shortcut.

Use a WebGPU-capable browser with hardware acceleration. Serve the extracted player over HTTPS or localhost with `.wasm` mapped to `application/wasm`. One local option is `python -m http.server 8437 --bind 127.0.0.1` in the extracted directory, then open [the player](http://127.0.0.1:8437/). The high-performance player occupies about 55.8 MB. The browser prepares the cabin, cars and stage starts during loading. This player compiles the rendering assemblies and runtime core library ahead of time. Follow the [mixed build instructions](#build) to reproduce it. Workers begin decoding the forest, road and car textures during loading. Large textures can still sharpen after the start on slower hardware or connections. High draws detailed scenery about 266 m ahead and a simpler layer of trees and road out to about 745 m on Mount Hood. The roadside firs use the same root positions across the far silhouettes and the coarse and detailed scans. Each tree has its own switch distance. Background groves, ferns and gravel use simpler geometry. Some detail changes can still be visible. Use landscape orientation for touch controls.

| Keyboard | Standard gamepad | Action |
| --- | --- | --- |
| A / D or left / right | Left stick left / right | Cycle the six stages or the five garage cars, then steer |
| V | D-pad up | Switch cars before the start |
| Shift | Press the left stick | Switch between Casual and Simulation before the start. Tap the current handling mode on the Stage screen. |
| W or up | Right trigger | Start the countdown, then accelerate |
| Esc | Start | Open settings before launch. Pause and resume during the run. Back out of the controls guide. |
| H | D-pad right | Show or hide the controls guide at stage selection or while paused |
| V in settings | D-pad up | Toggle the full or compact HUD |
| R while paused | West button | Restart in the same car, stage, camera and handling mode |
| S on the Stage or Garage screen | Pull the left stick back | Open the garage or return to the stage |
| S or down during a run | Left stick down | Brake, then hold at a stop to reverse |
| Q | Left trigger or left bumper | Apply the service brake independently of the throttle |
| Space | South button | Jump three stages in selection. Pull the handbrake when driving |
| C | East button | Toggle cockpit and chase |
| F | North button | Cycle four inspection angles in the garage. Elsewhere cycle chase, wide chase, roof, bonnet, bumper, cockpit and orbit |
| R | West button | Select chase on the menu. During a run recover with a one-second penalty in Casual or three in Simulation |
| X | D-pad down | Return to stage selection |
| Z | Press the right stick | Cycle countersteering assist through Standard, Reduced and Off |
| G | Back / View | Cycle Low, Medium, High and Ultra graphics |
| B | — | Toggle motion blur above 14 m/s on Medium or higher |

For left-foot braking, squeeze both triggers or hold W and tap Q. Each trigger has a 5% dead zone. The left bumper gives the same full brake request as Q. To reverse with the triggers, release the throttle and hold the left trigger firmly at a stop. The left stick also controls acceleration and braking vertically, so keep it level when steering with the triggers. Returning to selection keeps the handling, graphics, blur and steering assist settings for this session.

Press Esc or use the pause icon to change graphics, blur, steering assistance, HUD and camera. Compact keeps the pace notes and warnings and hides the timer, speed panel and map. On a touch screen, use the separate pause button below the game. The keyboard and controller rows in the guide refer to the standard bindings.

Lower numbers in the pace notes indicate tighter turns. The clock starts on GO. The finish screen shows the total, times for three equal sectors, penalties, contacts and best slide. Penalties are included in their sector. The browser's Stage select button takes you back to the menu. Red and graphite arches mark the splits and finish. Use R to recover if you get stuck. The Kestrel has stiffer springs and a different power curve. From chase view, press C then F for an orbit around the car. In cockpit view the wheel follows steering input, the dashboard shows speed and gear, and the mirror renders the road behind you.

## Stages

| Stage | Surface | Driving notes |
| --- | --- | --- |
| SS 01 · Timber Pass | Gravel | Learn the steering and braking on the original forest run. |
| SS 02 · Corsa Alta | Tarmac | Brake on the straights before the linked bends. The painted edges, roadside walls, pennants and villages evoke a Group B hill stage. |
| SS 03 · Copper Ridge | Wet clay | Allow more room to stop. The wipers and windscreen spray are visible from the cockpit. |
| SS 04 · South Traverse | Gravel | 21.14 km. Orange flags mark the route. Watch for changes of direction under the canopy. |
| SS 05 · East Divide | Gravel | 26.07 km. Look for blue flags and brake before the tight turns in the middle sector. |
| SS 06 · West Ascent | Gravel | 13.63 km. Follow the gold markers on the shortest Mount Hood run. |

[Explore the Oregon terrain study](https://clever-dog-1ddd.yeet.page/) to inspect the full 27.5 km square and three route concepts. The three stages follow the fictional routes from that study over the same public elevation grid. Timing, kilometres and split locations use the study distances. The road curves through the grid points with rounded turns and a few local deviations. This is a set of timed routes with roadside recovery. There is no open-world driving between them. See [terrain sources and rebuild steps](ASSETS.md#mount-hood-elevation-and-corsa-alta).

## Garage

Use the Garage tab or S. Select a thumbnail, use A/D or cycle forward with V. Use F to see the front, profile and both rear angles. Launch the selected stage with W or Start Stage. The garage uses the same car meshes, suspension hard points and wheels as the race. Its level floor has separate lighting. The thumbnail strip is generated from those scenes.

| Car | Power | Mass | Drive | Character |
| --- | ---: | ---: | --- | --- |
| Lynx RS | 316 hp | 1220 kg | AWD | Quick turn-in with a balanced torque split |
| Kestrel GT | 354 hp | 1220 kg | AWD | Stiffer coupe with more rear torque |
| Strada 400 | 275 hp | 1140 kg | RWD | Light classic sedan with a drilled wheel and extra lamps |
| Vortex RX | 375 hp | 1200 kg | AWD | Short, powerful hatch with a shift-light bridge |
| Atlas Raid | 340 hp | 1490 kg | AWD | Heavier wagon with a roof spare and roll gauge |

Keyboard shortcuts for graphics and handling apply on the Stage screen. In Garage, G, B, Z, Shift and R map to the five car tiles in order. Esc opens settings from either screen. The personal best key includes the car, stage and handling mode. The first two cars retain their previous record keys on Timber Pass and Copper Ridge.

## Handling

Casual uses a 1.2 second countdown, quicker acceleration, progressive steering and more forgiving impacts. Tap a key for a small correction or hold it for a tighter turn. At speed, holding full throttle in a bend makes the front run wide, especially in the Lynx. Steering alone sheds little speed. Lift for a gentle bend or brake early for a tighter corner. Sliding along a guardrail costs speed. The Lynx turns in quickly and the Kestrel holds a longer slide on the power. Handbrake pressure builds over ten ticks. Rear grip drops progressively with wheel slip. Release it and ease off the throttle to catch the slide. Light braking holds a stop. Hold more than half brake for about 0.22 seconds near a stop to engage reverse, then feather the brake to back up. The car never steers itself toward the next corner. A clean slide of at least three metres counts toward your best drift of the run. A collision or reset cancels the current attempt. R keeps some forward momentum. The browser spreads the work of bending panels across frames. Casual snapshots the body once per impact after a short settling delay. The web player deforms the panels in small steps and uploads the finished panels together on a later frame. Visible dents can lag the hit. The contact solver still runs each step.

The cockpit wheel follows driver input through a limited rate of rotation in both modes. Automatic corrections still act at the tyres. In Simulation a change from one steering key to the other unwinds the wheel more gradually outside a slide.

Simulation keeps the three-second countdown, tire and suspension tuning, split-axle torque, permanent wheel misalignment and rollovers of the previous version. The included reference replays press Sprint on the first tick to select it. For older JSON input tapes, include `"sprint"` in `input.pressed` on the first tick before driving. For an exterior start, also include `"reload"` on the first tick as in the chase and rollover tapes. Simulation retains the old record keys. Casual has separate records for each car and stage. Return to selection with X to change mode.

## Sound

Click the player or press a key to enable browser audio. The speaker button mutes it. Idle, exhaust and intake crossfade with revs and throttle, with separate shift and turbo cues. The Kestrel has a lower engine note. Gravel, wet clay and tarmac change the rolling layer. Tire scrub follows slip and handbrake pressure, rain plays on Copper Ridge and the cockpit filters the outside sounds. The [audio check](../../tests/redline-audio.cs) can write a short stereo mixer capture to a new WAV file. Redline queues 128 ms of audio ahead of playback. A key or pointer press and the impact event that drives controller rumble can each briefly raise the target to 168 ms. The queue grows after a shortage and returns towards its usual size after stable playback. The queue refills after simulation, including when the browser skips a draw. If a slow frame still starves the queue, the worklet briefly blends recent samples and fades to silence within 340 ms. This can soften interruptions. Long stalls remain audible.

## Simulation model

The car takes three physics steps per 60 Hz game tick. Each wheel follows the road on its own spring and damper. Anti-roll bars, bump stops and weight transfer change how much load each tire carries. The shoulder reduces grip, and braking leaves less grip for cornering. The Lynx sends 51% of its drive demand to the front axle and the Kestrel sends 41%. The independent service brake requests 64% at the front.

Each wheel tracks its own rotation. Excess drive torque can spin a tire, and the handbrake can lock the rears while the fronts keep rolling. Rear cornering force falls as the wheels lock. Countersteering assist fades as you pull the handbrake. Reduced halves the correction and Off leaves speed-sensitive steering in place.

Roadside impacts can act at two separated points in one physics step. The 45-node, 232-beam structure runs at 540 Hz while active. Permanent shifts in the lower suspension mounts can change wheel alignment and pull the car off line. R puts you back on the road with the damage and misalignment intact. X starts a fresh run.

The tire model approximates slip and uses fixed axle splits. Tumble pitch is limited, wheels and panels stay attached, and the structure does not simulate detailed fracture. The cockpit is a separate mesh. The spring network uses softer crush zones at both ends. Beams that pass their yield threshold retain a permanent change in length. The deformed nodes drive both the collision envelope and the exterior. The instrument panel does not deform.

For the crash replay, run these commands from the repository root after building the CLI.

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Redline --replay samples/Redline/Replays/rollover-inputs.json --until 610 --verify --save run.json
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll capture --project samples/Redline --from run.json --tick 456 --out rollover.png
```

## Build

From a Mantis checkout with .NET 11, use a fresh output directory for each export. The published build uses the Mono browser workload from SDK 11.0.101. Install `wasm-tools` first. Scope the two environment variables to this export so other games keep their own compilation settings.

```sh
dotnet build -c Release
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
CustomAfterMicrosoftCommonTargets="$PWD/tools/redline-graphics.targets" \
WasmStripILAfterAOT=false \
dotnet "$cli" export web --project samples/Redline --player --aot --out artifacts/redline-web
dotnet run -c Release tools/redline-prewarm.cs -- artifacts/redline-web
dotnet "$cli" play --project samples/Redline
dotnet run tests/examples-smoke.cs -- Redline
```

The [renderer build target](../../tools/redline-graphics.targets) selects Mantis.Gpu, Mantis.Graphics, Mantis.Rendering and System.Private.CoreLib. It uses internal MSBuild items from the .NET 11.0.1 browser SDK. Recheck generated module registrations and browser startup when moving to a new SDK. For a smaller, slower build without the workload, use `--no-aot` and omit both environment variables. Compiling every assembly ahead of time previously stalled during the first scene in Edge.

The optional [prewarm step](../../tools/redline-prewarm.cs) needs Playwright and a WebGPU browser. It opens a fresh Redline export and writes the two opening atmosphere pipeline recipes to `opening.bin` beside the player. Keep this file next to `index.html` when packaging. The player can also compile these during its usual preparation if the file is absent. Run the step only once per fresh export.

The Lynx RS and Kestrel GT bodies and shared wheels are original Sculta models. [BodyPress](BodyPress.cs) builds three additional bodies from original procedural sections, trim, glass and racing graphics. [Exterior](Exterior.cs) adds the glass, lamp, body and tyre details as the meshes are assembled, keeping them in the existing material groups. [Cabin trim](CabinTrim.cs) adds wheel and driver details. These changes use the same source models and wraps. Source and GLBs are included under the Mantis MIT license. The 4096 × 2048 wraps and 4096 × 4096 road retain their source dimensions. Clearcoat flake and cockpit twill repeat at the same physical pitch using 1024 × 1024 tiles. See [asset credits](ASSETS.md) for the CC0 forest and surface scans and the [SIL Open Font License](Assets/fonts/OFL.txt) for Chakra Petch Bold Italic.

Follow the [Sculta setup](../../docs/sculta.md), then run `dotnet run tools/sample_models.cs -- --project Redline --write` from the repository root to rebuild the models.

## Timber Pass surfaces

From a full Mantis checkout, run `dotnet run tools/redline-road.cs` with ImageMagick 7 installed to regenerate the two forest road maps. The generator uses the Redline and Touchdown source scans. Rebake edited masters with `dotnet run -c Release tools/redline-textures.cs`. The checked-in textures are ready to play. The texture covers a 9.1 m section, with UV variation along the course. Tyre impressions in the texture are static. The vehicle adds its own separate skid marks as it slides.

The driving-view example uses the included chase-inputs.json. Run the following from the checkout root with the CLI variable above.

```sh
dotnet "$cli" run --project samples/Redline --replay samples/Redline/Replays/chase-inputs.json --until 385 --save chase.json
dotnet "$cli" capture --project samples/Redline --from chase.json --tick 385 --out chase.png
```

## Graphics settings

High is the default. Press G twice from High to reach Low. This keeps the weather, temporal antialiasing, working cockpit mirror and physics. B switches speed-dependent motion blur separately. Browser resolution scaling runs independently of these presets.

| Preset | Sun cascades | Fog steps | Ambient occlusion | Screen reflections |
| --- | --- | --- | --- | --- |
| Low | 2 × 512 | 8 | Off | Off |
| Medium | 2 × 1024 | 12 | Half resolution, 10 samples | Copper Ridge only |
| High | 3 × 1024 | 16 | Half resolution, 10 samples | 12 steps |
| Ultra | 4 × 2048 | 32 | Full resolution, 16 samples | 28 steps |

## Reflections and weather

On High and Ultra, chase, wide chase, roof, bonnet and orbit use 64-pixel cube faces along the road at 32 m intervals, with a fade toward the cell boundary. The stage selector uses a 128-pixel probe on Medium and above. The left cockpit mirror crops the rear-view feed. On the web both panes share the most recent picture between updates, up to 30 Hz on Low through High and every draw on Ultra. Exterior mirror glass uses material reflections. Close vegetation and vehicle geometry are excluded from these captures. Shadow tiles and static strip transforms are reused as the car moves. On High, direct sun shadows fade out over the last 32 m of their 116 m range.

Wheel slip, shoulder travel, stage surface and grounded distance affect the `soiling` value in the replay state. This controls a transparent layer on the body that follows the deforming panels. The dry tarmac produces less debris than gravel. The pattern is a precomputed mask. Individual stones do not deposit paint-sized marks.

Choose Copper Ridge with E from the opening screen and keep the default cockpit for the rain view. Press W to drive. Watch water gather around the outer reaches of the blades, fresh beads appear in the cleared arcs and trails drift rearward on the side glass as speed builds. Two transparent instanced batches use normal maps and highlights to approximate the effect of refraction without a screen copy. The included `samples/Redline/Replays/rain-inputs.json` demonstrates the wipers while stationary. Use tick 297 for a capture. For the forest bend, use the standard demo at tick 3550.

## Check the driving and cameras

Run these from the repository root after the Release build.

```sh
dotnet run tests/examples-smoke.cs -- Redline
dotnet run -c Release tests/redline-rendering.cs
dotnet run -c Release tests/redline-audio.cs
dotnet run -c Release tests/redline-worklet.cs -- artifacts/redline-web
dotnet run -c Release benchmarks/redline-physics.cs
```

The [smoke test](../../tests/Examples/Redline.cs) checks the Timber Pass finish, independent braking, a handbrake slide, both guardrails, a rollover and recovery. The [CPU audit](../../tests/redline-rendering.cs) inspects all 210 car, stage and camera combinations at 1080p on High, checks both cockpit mirror panes, animated rain and the orientation of dust and skid marks and compares 360 driving states while graphics settings change. The [physics benchmark](../../benchmarks/redline-physics.cs) drives all 30 car and stage combinations and times the Lynx on Timber Pass and in the rollover replay. In Casual it compares full throttle, lifting and braking with the same keyboard steering rule. See the [braking and shadow tests](../../docs/progress/2026-12-28-redline-braking.md). Physics timings exclude rendering and replay generation. Set `DOTNET_TieredCompilation=0` for paired measurements.

For a repeatable loading and frame pacing check, run `dotnet run benchmarks/redline-web.cs -- artifacts/redline-web` on the exported directory. It uses installed Edge or the Chromium executable in `CHROMIUM_PATH`. Check the adapter and software flag before comparing results. Use the stage benchmark for sustained runs.

```sh
dotnet run benchmarks/redline-switch.cs -- artifacts/redline-web --fixed --discrete --impacts
dotnet run benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio
dotnet run benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --rain
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio --east --short
dotnet run -c Release benchmarks/redline-stage.cs -- artifacts/redline-web --fixed --discrete --audio --west --progress
```

See the [mixed AOT comparison](../../docs/progress/2026-12-30-redline-velocity.md), [earlier West Ascent run](../../docs/progress/2026-12-30-redline-forest.md) and [earlier six-stage measurements](../../docs/progress/2026-12-29-redline-cascades.md). The switch test checks 33 changes between the original cars, all stages and all camera modes. Add `--garage` to cycle the other cars, toggle cockpit on each and return to the Lynx for 45 changes total. It reports browser draw time and audio underruns. It injects timing into the served script in memory. Add `--impacts` to test three guardrail strikes after switching views. They have separate draw and audio counters. The impact report includes the number of audio reserves triggered and the target lead at contact and after settling. The stage driver steers from the current vehicle state using a virtual gamepad. It defaults to Casual in the cockpit. Add `--chase` to compare against previous exterior runs. Add `--simulation` to run the original handling. Use `--audio` to activate the mixer and collect audio health before the countdown and at the end. Subtract the two readings to compare total missing frames (`starvedFrames`) with frames supplied by the short fallback (`coveredFrames`). Select Corsa Alta with `--corsa`, wet Copper Ridge with `--rain` or the Mount Hood runs with `--hood` (South), `--east` and `--west`. The default driver runs to the finish. Use `--progress` to print kilometre checkpoints to standard error. The JSON report includes the worst gap per 100 m, memory checkpoints, and any audio shortages with the nearest sampled distance. Add `--short` for a 22 second run including countdown or `--metres=2550` to stop beyond the previous 2.21 km hitch. Use `--fixed --profile` in a separate run to sample CPU submission and pass times every tenth driving observation and whenever the gap exceeds 40 ms. The report includes the full draw time, upload volume, shadow redraw count and cumulative managed allocation and collection counters on current players. Profiling adds overhead. `--fixed` overrides the player’s resolution option in memory for a full 1920 × 1080 scene. Omit it to test the shipped adaptive player. `--discrete` requests the high performance GPU for this browser process. Check the actual adapter in the report. The stage report counts renderer submissions and measures renderer progress sampled by browser callbacks. Neither measures presentation to the display. Check the slowest gaps as well as the average. The switch report separates initial setup, opening scene preparation and the remaining wait for shaders. See the [cockpit and rendering measurements](../../docs/progress/2026-12-29-redline-cockpit.md), the [loading and braking handoff](../../docs/progress/2026-12-28-redline-forest.md), the [camera and pacing handoff](../../docs/progress/2026-12-28-redline-switching.md), the [handling and audio handoff](../../docs/progress/2026-12-28-redline-casual.md) and the [rain and performance handoff](../../docs/progress/2026-12-28-redline-rain.md) for local measurements and limits.
