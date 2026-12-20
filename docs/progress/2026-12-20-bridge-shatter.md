# The Bridge Wakes · Tail release and destruction

[CAM-02](../roadmap/10-characters.md) remains open. The [film](https://clever-storm-ce50.yeet.page/) uses a directed camera path and a deterministic timeline specific to this scene. [Start at the jump](https://clever-storm-ce50.yeet.page/?jump=1) or [open the breakdown](https://clever-storm-ce50.yeet.page/?making=1).

## What changed

- The [tail rig](../../samples/BridgeWakes/Ejector.cs) opens at tick 3435. A 192 mm ram pushes the cell out of the housing. The release at 3492 preserves the bike’s transform. Both blades meet the charge at 3606.
- The [field](../../samples/BridgeWakes/Implosion.cs) waits 48 ticks before pulling in rain, fragments and light. At 3756 the pressure wave moves back out. The [wreck](../../samples/BridgeWakes/Wreck.cs) uses the pose at 3786 so seeking and replaying show the same broken surfaces. The face splits first, followed by the reactor at 3818. Four bridge piers remain in place.
- [How we made it](../../website/src/lib/Breakdown.svelte) presents six chapters and 24 stills with interactive pass comparisons. The direct link loads without a game instance. Visiting after playback shows frame times and resolution scale from that run.

## Verification

Run `dotnet run tests/bridge-wakes.cs -c Release` and `dotnet run tests/bridge-history.cs -c Release`. The 30 and 120 Hz checks passed, including attachment, separation, blade contact and fragmentation. All five close-up history checks passed on Apple M3 Pro using Metal. The Release suite passed 994 tests. The prepared assets, project checks and 4,500-tick verification passed.

Follow [the website build instructions](../../website/README.md#the-bridge-wakes), then run `dotnet run tests/bridge-browser.cs -c Release -- website/build`. Chrome 159 matched 108 reference states, started with refinements held back, applied all 24 BC detail files and passed pause, resume, replay, sound recovery and the six comparisons. The three startup files total 19,373,836 bytes. The public jump run made zero video requests. Direct reading worked at 320, 390, 768 and 1440 CSS pixels.

The 16.67 ms frame budget remains a target. The tests above check functionality. Run the separate `--qualify` pass on a quiet machine for a performance result. The ASTC path still needs a hardware playback check. The next engine step for CAM-02 is a reusable timeline with clip controls and a return to gameplay.
