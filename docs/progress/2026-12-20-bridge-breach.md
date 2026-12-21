**The Bridge Wakes · Breach**

[CAM-02, ANIM-05 and PHYS-03](../high-end-3d.md#characters-physics-and-gameplay-systems) remain open. This directed sequence builds on [b7f32ae](https://github.com/TorstenDittmann/mantis/commit/b7f32aee4b0ca6a81eb57f12e378531cb51878d3). See the [sample checks](../../samples/BridgeWakes/README.md#reproduce) and [premiere setup](../../website/README.md#the-bridge-wakes).

* [Tracking.cs](../../samples/BridgeWakes/Tracking.cs) adds uneven lateral sweeps, brief holds and a second lean before the pounce. The head turns toward the animated helmet independently of thorax roll. The roar lifts the gaze. As the rider passes underneath, a steering limit keeps the head clear of the collar.
* [Armor.cs](../../samples/BridgeWakes/Armor.cs) mounts a plate and two edge pieces at each of eight joints. [Salvo.cs](../../samples/BridgeWakes/Salvo.cs) uses the same moving mounts to target the wing cases, forelegs, thorax and cheeks on both sides. The 24 pieces inherit motion from the joint and tumble independently. Moving rods, spinning fans, plumbing and intermittent arcs remain visible after the strikes.
* [Game.cs](../../samples/BridgeWakes/Game.cs) pulls back at launch and holds one moving shot from tick 1972 through 2141. All eight impacts occur in that shot. Review the last plate at tick 2136, then compare the rider and head positions at ticks 3223 and 3334. The premiere breakdown replays the volley alongside the direct lighting pass.

**Verification**

* Preparation, project validation and the verified 4,500-tick run passed. All 140 geometry audits completed at 1920 × 1080 with zero warnings and errors. The desktop render produced 4,500 frames with sound.
* `dotnet run tests/bridge-wakes.cs` passed at 30 and 120 Hz. The added checks cover peering, gaze direction, plate separation, drive motion, visibility of every explosion and simultaneous framing of the rider and head. The [held-frame test](../../tests/bridge-history.cs) on M3 Pro Metal measured at most 1.2/255 peak brightness change across five regions.
* `dotnet build -c Release` and `LANG=en_US.UTF-8 LC_ALL=en_US.UTF-8 MANTIS_TEST_PILLOW=1 dotnet test -c Release --no-build` passed with 993 tests.
* After `dotnet run website/export.cs -- --bridge` and `dotnet run website/bridge-media.cs`, both `bun run check` and `bun run build` passed in the website directory. From the repository root, `dotnet run tests/bridge-browser.cs -- website/build --port 48175` matched 76 CPU checkpoints in Chrome WebGPU. Sound, pause, replay, the breakdown, automatic resolution reduction under induced delay and the recording fallback passed. The missing-script test intentionally blocked one request.

The releases are specific to these eight mounts and this timeline. Arbitrary armor fracture and a reusable targeting rig remain open. The browser test advances the clock for pose comparisons. Sustained frame pacing and mobile WebGPU still need qualification.
