# The Bridge Wakes · One volley and an empty span

[CAM-02](../roadmap/10-characters.md) remains open. The [75-second film](https://wise-rain-5641.yeet.page/) uses a camera path and event sequence specific to this scene. Start at the [rockets](https://wise-rain-5641.yeet.page/?salvo=1) or the [final jump](https://wise-rain-5641.yeet.page/?jump=1). Replay returns to the same point.

## Staging

- One [camera move](../../samples/BridgeWakes/Game.cs) covers ticks 1818–2141. It swings around the opening launcher, climbs above the suspension cables and tracks the lead rocket before circling the mantis. The [other seven](../../samples/BridgeWakes/Salvo.cs) close the gap in flight. The first impact lands at tick 1980 and the last at 2093.
- The [tail clamps](../../samples/BridgeWakes/Ejector.cs) open at 3435. A 192 mm ram pushes the charge out of the housing at 3492. The blades close on the charge at 3606 and hold it for 48 ticks.
- The camera pulls back above the road. From tick 3696 to 3822, a [world-space vertex function](../../samples/BridgeWakes/Art/tidal.glsl) draws the blades, head and body into a spiral. Distance sets the delay across the mesh. At tick 3776 an abdominal link spans about 16 m, up from 4 m, while the tip remains over 50 m from the ring. The [CPU field](../../samples/BridgeWakes/Singularity.cs) moves the lamps and supports replay checks.
- Five [hinged slabs](../../samples/BridgeWakes/Art/Collapse.cs) and two bearings lift from the bridge, the stays recoil and the [near walkway](../../samples/BridgeWakes/Damage.cs) breaks away in pairs. The [disk](../../samples/BridgeWakes/Art/negative.glsl) expands beyond the frame and closes before the wave at tick 3864. Four piers remain.
- [How we made it](https://wise-rain-5641.yeet.page/?making=1) uses 27 stills from one native replay. The first five sliders compare render passes at matching ticks. The sixth compares the moment before the pull with the empty span afterwards. Opening the story after playback adds this run’s frame times and resolution scale.

## Verification

Run `dotnet run tests/bridge-wakes.cs -c Release` and `dotnet run tests/bridge-history.cs -c Release`. The replay test checks the uninterrupted volley, all eight hits, the hold, the last visible pose of each major joint, the absence of wreckage and the position of the piers. Eleven samples check deformed vertices against the frame edges. The test also measures head and tail separation, the length and angle of the coils, the walkway and bearing lift, and the staggered loss of the road panels. The 30 and 120 Hz replays and five Metal history checks passed on an Apple M3 Pro. The Release suite passed 1,009 tests. The asset checks and 4,500-tick verification passed.

Follow [the website instructions](../../website/README.md#the-bridge-wakes), then run `dotnet run tests/bridge-browser.cs -c Release -- website/build`. Chrome matched 120 reference states, started while the detail files were held back and applied all 24 BC refinements. The test also exercises both entry points, sound recovery, pause, replay and all six comparisons. The public build uses 19,595,612 bytes across three startup files. Public playback requested no video. The direct story worked at 320, 390, 768 and 1440 CSS pixels.

[The site export](../../website/export.cs) uses tick 3768 for its second warmup draw. The original sample just before the blades closed left the vertex shaders to compile during the pull. In a 1440 × 810 Chrome jump replay on the M3 Pro, the largest interval over ticks 3696–3719 dropped from 167 ms to 25 ms. All 24 frames rendered on the repeat run.

The 16.67 ms frame budget remains a target. Run `--qualify` on an idle machine to check frame pacing. ASTC hardware playback remains untested. CAM-02 still needs a reusable timeline, clip controls and a return to gameplay.
