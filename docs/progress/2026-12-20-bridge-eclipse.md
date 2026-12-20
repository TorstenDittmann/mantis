# The Bridge Wakes · One volley and an empty span

[CAM-02](../roadmap/10-characters.md) remains open. The [75-second film](https://wise-moon-5aae.yeet.page/) uses a camera path and event sequence specific to this scene. Start at the [rockets](https://wise-moon-5aae.yeet.page/?salvo=1) or the [final jump](https://wise-moon-5aae.yeet.page/?jump=1). Replay returns to the same point.

## Staging

- One [camera move](../../samples/BridgeWakes/Game.cs) covers ticks 1818–2141. It swings around the opening launcher, climbs above the suspension cables and tracks the lead rocket before circling the mantis. The [other seven](../../samples/BridgeWakes/Salvo.cs) close the gap in flight. The first impact lands at tick 1980 and the last at 2093.
- The [tail clamps](../../samples/BridgeWakes/Ejector.cs) open at 3435. A 192 mm ram pushes the charge out of the housing at 3492. The blades close on the charge at 3606 and hold it for 48 ticks.
- The camera swings out to about 45 m from the bridge as the [field](../../samples/BridgeWakes/Implosion.cs) draws in rain, steel and light. The mantis rears back. At tick 3696 the [linked body](../../samples/BridgeWakes/Singularity.cs) pitches into the charge. The head goes first, the feet leave the supports in sequence and a bend travels along the abdomen. The lights follow their sockets into the ring. The [disk](../../samples/BridgeWakes/Art/negative.glsl) stays small through the dive, then grows beyond the frame as the camera returns to the rider. By tick 3774 the entire creature is gone. Four piers stay fixed as the pulse crosses the gap at 3816.
- [How we made it](https://wise-moon-5aae.yeet.page/?making=1) uses 27 stills from one native replay. The first five sliders compare render passes at matching ticks. The sixth compares the moment before the pull with the empty span afterwards. Opening the story after playback adds this run’s frame times and resolution scale.

## Verification

Run `dotnet run tests/bridge-wakes.cs -c Release` and `dotnet run tests/bridge-history.cs -c Release`. The replay test checks the uninterrupted volley, all eight hits, the hold, the last visible pose of each major joint, the absence of wreckage and the position of the piers. Six samples of the wide shot check projected mesh vertices against the frame edges. Two of those samples also check the distances from the head and tail to the charge. The 30 and 120 Hz replays and five Metal history checks passed on an Apple M3 Pro. The Release suite passed 1,007 tests. The asset checks and 4,500-tick verification passed.

Follow [the website instructions](../../website/README.md#the-bridge-wakes), then run `dotnet run tests/bridge-browser.cs -c Release -- website/build`. Chrome matched 111 reference states, started while the detail files were held back and applied all 24 BC refinements. The test also exercises both entry points, sound recovery, pause, replay and all six comparisons. The public build uses 19,326,636 bytes across three startup files. Public playback requested no video. The direct story worked at 320, 390, 768 and 1440 CSS pixels.

The 16.67 ms frame budget remains a target. Run `--qualify` on an idle machine to check frame pacing. ASTC hardware playback remains untested. CAM-02 still needs a reusable timeline, clip controls and a return to gameplay.
