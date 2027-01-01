# Gameplay profiling in Oathbreaker, Slipface and Madness

The comparison starts after [PR #1625](https://github.com/TorstenDittmann/mantis/pull/1625). Use Release, seed 0, Standard quality, Windows, Vulkan and an RTX 5050 Laptop GPU. These are local measurements outside the [release candidate record](../releases.md#candidate-record).

## What changed

- Resident pages can skip submission when the entire range of projected errors falls outside a world-space detail level or its parent. The test leaves room for the dissolve, the near plane and rounding. The shader still selects individual instances. In the pass fight this reduced indirect calls from 1,079 to 507 per frame. All 150 triangle counts and eight subsequent readbacks of the visible instance count matched.
- GPU poses alternate between two vertex buffers when motion needs the preceding pose. This removed 25.0 MB of copies per frame in the eight frames after the fight interval and 19.8 MB per frame after the night haul. Pose updates, motion vectors and buffer capacity are unchanged.
- [LAND-05](https://github.com/TorstenDittmann/mantis/issues/558) ground tracks volume as integer changes, including during restore. Averaging visits the intersecting blocks and skips untouched areas while retaining the entire area in the divisor. All 6,824 Slipface ticks, 115 serialized ground checkpoints and the four sets of sampled patch values agreed with the original. Reading a full late-game state took a median of 1.22 ms instead of 26.31 ms. Gameplay only pays this cost when state is requested.
- Slipface uses `Game.Looks` to prepare one tire strip with the actual tread shader and opening lighting. Test with `MANTIS_PIPELINE_CACHE=0` from tick 0 to 330, comparing the same engine with and without the additional look in alternating order. The first frame reaching tick 250 took 509 and 468 ms before, then 7.56 and 7.77 ms with the look. This shifts compilation to loading. Observed process lifetimes were roughly half a second longer with the look. All four end states matched.

## Reproduce

Generate the desktop hosts and use `benchmark --seed 0 --width 1920 --height 1080 --quality standard` with `--trace` and a fresh path per run. For fixed frames use `DOTNET_TieredCompilation=0`. Use ticks 690 to 840 for Oathbreaker with `OATH_RUN` pointing at the `down-brisk .95 7 25` walk, 300 to 450 for Madness with `MAD_RUN=1`, `MAD_STILL=0`, `MAD_STAGE=night:haul`, and 6420 to 6685 for Slipface. The benchmark advances once before each measured frame. Compare eight consecutive frames after each interval at full resolution.

For gameplay restore default tiering, use `--windowed --tick 0` and save `FrameTrace.WriteRecent` after the desired interval. At 165 Hz the client was 1920 × 1055. Exclude loading screens when comparing play. In the warm pass fight at ticks 690–840, the median interval between present returns went from 16.93 to 16.25 ms and the median CPU recording time from 1.34 to 1.22 ms. GPU time increased slightly in that pair. Fog and opaque shading are still the largest GPU costs. Madness still has a long first simulation frame even after pipeline warm-up. Investigate that separately.

Run `dotnet test -c Release --no-build`, `dotnet run tests/resident-smoke.cs` and `dotnet run tests/skinning-smoke.cs`. All 2,849 Release tests passed. The rendering checks passed on native and browser hosts, including six poses and nine resident frames. The Slipface smoke test with an interpreted web export matched 342 states in Chromium. WebAssembly AOT was not tested.
