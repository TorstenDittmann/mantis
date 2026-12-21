# The Bridge Wakes · One volley and an empty span

[CAM-02](../high-end-3d.md#characters-physics-and-gameplay-systems) remains open. The [75-second film](https://smart-sun-179d.yeet.page/) uses a camera path and event sequence specific to this scene. Start at the [rockets](https://smart-sun-179d.yeet.page/?salvo=1) or the [final jump](https://smart-sun-179d.yeet.page/?jump=1). Replay returns to the same point.

## Staging

- One [camera move](../../samples/BridgeWakes/Game.cs) covers ticks 1818–2141. It swings around the opening launcher, climbs above the suspension cables and tracks the lead rocket before circling the mantis. The [other seven](../../samples/BridgeWakes/Salvo.cs) close the gap in flight. The first impact lands at tick 1980 and the last at 2093.
- The [tail clamps](../../samples/BridgeWakes/Ejector.cs) open at 3435. A 192 mm ram pushes the charge out of the housing at 3492. The blades close on the charge at 3606 and hold it for 48 ticks.
- The camera pulls back above the road. From tick 3696 to 3822 the [thorax](../../samples/BridgeWakes/Singularity.cs) drops, heaves back and turns into depth. The forelegs lift clear of the rider. [Opposing hooks](../../samples/BridgeWakes/Art/Colossus.cs) close under the track and stay attached as the hips move. Each leg solves two rigid links between the moving hip and the clamp. The abdominal links stay 4.02 m long.
- Five [hinged slabs](../../samples/BridgeWakes/Art/Collapse.cs) lift first. At 3724 and 3747 the front feet take two 12 m spans with their bearings. The two rear feet tear out 24 m trusses at 3760 and 3777. Each release has a sound cue. Follow the last leg on the right as it pulls up the near guardrail, its lamp and the edge of the [landing](../../samples/BridgeWakes/Art/Bridge.cs). The [disk](../../samples/BridgeWakes/Art/negative.glsl) hides the full rig before the wave at 3864. Four stumps and a narrower landing remain.
- [How we made it](https://smart-sun-179d.yeet.page/?making=1) uses 27 stills from one native replay. The first five sliders compare render passes at matching ticks. The sixth compares the moment before the pull with the empty span afterwards. Opening the story after playback adds this run’s frame times and resolution scale.

## Verification

Run `dotnet run tests/bridge-wakes.cs -c Release` and `dotnet run tests/bridge-history.cs -c Release`. The replay test checks the uninterrupted volley, all eight hits, the hold, the last visible pose of each major joint, the absence of wreckage and the position of the piers. Thirteen samples check the silhouette against the frame edges. The tests cover the counterpull, hook closure, rigid link lengths, attachment of each truss and shoulder to its foot, the staged loss of road panels and the final silhouette inside the disk. The 30 and 120 Hz replays and five Metal history checks passed on an Apple M3 Pro. The Release suite passed 1,009 tests. The asset checks and 4,500-tick verification passed.

Follow [the website instructions](../../website/README.md#the-bridge-wakes), then run `dotnet run tests/bridge-browser.cs -c Release -- website/build`. Chrome matched 126 reference states, started while the detail files were held back and applied all 24 BC refinements. The test also exercises both entry points, sound recovery, pause, replay and all six comparisons. The public build uses 19,337,267 bytes across three startup files. Public playback requested no video. The direct story worked at 320, 390, 768 and 1440 CSS pixels.

[The site export](../../website/export.cs) samples tick 3768 during the poster warmup to prepare the materials for torn concrete, sparks and the disk. The obsolete deformation shaders and mesh subdivision step have been removed. One isolated 1440 × 810 Chrome jump on the M3 Pro drew 126 frames during ticks 3696–3821. The mean interval was about 17 ms and the longest was 24 ms. With another browser test running, the mean for ticks 3720–3821 rose to 23 ms.

The 16.67 ms frame budget remains a target. Run `--qualify` on an idle machine to check frame pacing. ASTC hardware playback remains untested. CAM-02 still needs a reusable timeline, clip controls and a return to gameplay.
