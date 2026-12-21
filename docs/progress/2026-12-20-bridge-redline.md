# The Bridge Wakes · Redline

[CAM-02, ANIM-05 and AUDIO-01](../high-end-3d.md#characters-physics-and-gameplay-systems) remain open. This cut uses the existing 75-second replay, based on [b7f32ae](https://github.com/TorstenDittmann/mantis/commit/b7f32aee4b0ca6a81eb57f12e378531cb51878d3).

* [Interchange.cs](../../samples/BridgeWakes/Art/Interchange.cs) shares an arc between each track and the five independently turning train cars. The camera sees them on the approach and in the final pullback. [City.cs](../../samples/BridgeWakes/Art/City.cs) connects maintenance piers to service landings, places shopfronts over the lower road and carries the foot tracks down to the street. A [travelling power surge](../../samples/BridgeWakes/Art/grid.glsl) follows the roar at 36.25 seconds. Building lights recover by circuit.
* [Foundry.cs](../../samples/BridgeWakes/Art/Foundry.cs) groups whole city primitives by finish and location. The camera tests the padded bounds before any colour, depth or velocity work. The opening shots omit the distant machine but keep the cables. At tick 80 the previous and current geometry audits counted 1,921,222 and 1,078,828 triangles across the whole scene. The current city contributes 395,718. Across the 53 ticks shared by the Wrath and Redline audits the mean fell from 1.88 M to 1.20 M triangles, while mean batches rose from 435 to 456. Each tick has equal weight. The climb uses a new camera angle. The audit counts submitted geometry. GPU time also depends on draw calls and shading.
* [Hunt.cs](../../samples/BridgeWakes/Hunt.cs) schedules the claws, four foot placements and two changes of support. At ticks 1597 and 1644 the loaded feet follow the brackets as they deflect. [Colossus.cs](../../samples/BridgeWakes/Art/Colossus.cs) rolls the hips and delays eight abdominal joints. The side shot holds through tick 1774.
* [SoundDesign.cs](../../samples/BridgeWakes/Art/SoundDesign.cs) prints 26 stereo effects and stems using an original score and [17 CC0 recordings](../../samples/BridgeWakes/CREDITS.md#sound). [Sound.cs](../../samples/BridgeWakes/Sound.cs) maps a 12,000 RPM loop to the ride, including six gear changes shared with exhaust and rider movement. The same motor loop carries the five upshifts and one rev-matched downshift. The replay checks for lost engine level, extra impact sounds, RPM changes and the throttle blip. Use `--bike` to regenerate only the motor loop.

## Checks

* Release build, preparation with `--check`, project validation, the 4,500-tick verified run and all 993 Release tests passed with `LANG=en_US.UTF-8 LC_ALL=en_US.UTF-8 MANTIS_TEST_PILLOW=1`. The [focused replay](../../tests/bridge-wakes.cs) passed at 30 and 120 Hz. It checks the train curve and velocity, early culling, bracket contact, rigid leg lengths, rear drag, gear changes and the earlier combat, traffic and jump checks.
* On the M3 Pro, [held poses](../../tests/bridge-history.cs) at 1280 × 720 had peak luma differences of 1.2/255 with temporal AA and 0.9/255 with it off. Moving highlights still need visual review. The 1920 × 1080 geometry audit completed 90 sampled frames without errors or warnings.
* Rebuilt the AOT export, poster and breakdown media. [Chrome WebGPU](../../tests/bridge-browser.cs) matched 97 CPU checkpoints through tick 4500. The test covers audio, pause, backgrounding, replay, induced delay and fallback controls. One blocked request is deliberate. The production website checks passed.
* [Playback options](../../website/README.md#the-bridge-wakes) isolate TAA, the post-processing preset and the internal size. The default remains Standard with temporal AA and adaptive resolution. Earlier 75-second hardware profiles in headless Chrome 159 averaged 39.70 FPS at fixed 1920 × 1080 with TAA off and 49.27 FPS with adaptive resolution and TAA on. An intermediate culling build reached 55.14 FPS with reduced post-processing and TAA off at fixed size. These profiles predate the new city. No final three-run qualification or other hardware/platform tests were performed. The offline movie uses four samples and a fixed 60 Hz timeline. See the [candidate record](../releases.md#candidate-record).

## Dynamic resolution on the M3 Pro

Chrome 159 used hardware WebGPU on Metal with sound enabled, one 1920 × 1080 canvas, a 16.67 ms budget and internal sizes from 1440 × 810 to 1920 × 1080. Both measurements cover all 75 seconds of the current map. The standard run preceded the audio revision. The second run used the revised audio, disabled temporal AA, motion blur, depth of field and screen-space reflections, and reduced fog from eight steps to four. These are single runs. The difference cannot be attributed to any one feature.

| Playback | Mean FPS | Missed | 95th percentile | Longest interval |
| --- | ---: | ---: | ---: | ---: |
| Standard | 50.37 | 16.04% | 33.8 ms | 626.7 ms |
| Reduced effects | 59.08 | 1.51% | 17.8 ms | 83.2 ms |
| Reduced, 0–15 s | 59.61 | 0.56% | 17.6 ms | 45.4 ms |
| Reduced, 15–30 s | 59.67 | 0.56% | 17.6 ms | 83.2 ms |
| Reduced, 30–55 s | 59.56 | 0.73% | 17.8 ms | 76.1 ms |
| Reduced, 55–75 s | 57.66 | 3.92% | 19.3 ms | 36.8 ms |

Run `dotnet run tests/bridge-browser.cs -- website/build --measure --fast --no-taa` to repeat the second measurement. Omit both visual flags to time the default. The reduced pass drew 4,433 frames. Mean render scale was 83.4%, with 35.9% of measured intervals at the 75% floor. The 60–61 second interval averaged 48.03 FPS during the jump. Review that angle first for sustained load. Six intervals exceeded 50 ms, the longest at 24.52 seconds. The pass missed the 1% and 50 ms limits. The default is unchanged.
