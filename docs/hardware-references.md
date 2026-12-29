# Compare fixed desktop frames

Use the [reference tool](../tools/hardware_reference.cs) to collect a repeatable desktop capture for [ART-08](maintainers.md#assets-animation-and-rendering) and preserve measurements for [REL-06](releases.md#release-criteria). Only capture needs a renderer. Import, review and comparison run offline with the .NET SDK.

A match means the pixels met the stated bounds for one view. Device support, performance budgets and release approval require separate decisions. The scripts and fixtures here supply no physical-device results.

## Collect a frame

Use a trusted, already [exported desktop game](projects.md#ship-a-build). The tool invokes that executable directly or calls `dotnet` for a supplied desktop DLL. The example uses an Outpost export. Set `REVISION` to the full source revision, `DEVICE_OS` to the OS version and architecture, and `DRIVER_VERSION` to the installed graphics driver version or the platform graphics build. Use new output directories.

```sh
dotnet run tools/hardware_reference.cs -- capture artifacts/desktop/Desktop \
  --revision "$REVISION" --os "$DEVICE_OS" --driver-version "$DRIVER_VERSION" \
  --quality review --width 1280 --height 720 --view 3d --yaw 0 \
  --seed 0 --tick 69 --frames 30 --out artifacts/door-a
```

Run the same command with `--out artifacts/door-b` for the candidate. On Windows use `Desktop.exe`. To replay a particular recording, replace `--seed 0` with `--from PATH` on both runs. Keep that trace with the evidence. Default playback uses the build's authored replay. Set a fixed `review`, `standard` or `cinematic` preset. The actual sample count and shadow size come from the desktop host.

- The driver label provides the backend and adapter. The tool labels recognized software and virtual adapters `software` and treats other adapters as `unverified`. For a reviewed comparison, **first verify the physical adapter and driver independently**, then include `--confirm-physical` on both collections. This records the operator's assertion. Known software renderers and unidentified adapters cannot use this switch. No string check can prove which device rendered an image.
- The current receipt records HDR status, fallback reason and target format. For an HDR request, also supply `--exposure STOPS` in the range −12 to 12, including `--exposure 0` at unity. The value records the game's setting at this tick. It does not change rendering. Verify the exact value from the scene or replay. The tool checks consistency with HDR mode. Omission means HDR is off.
- `--frames 30` runs a separate benchmark starting at tick 39. Its 30 measured frames end at the captured tick 69. The benchmark must agree with the capture on device, state, settings, builds and replay. Omit this option to skip measurements, including at tick zero. See [native frame timing](render-profiling.md#native-cli-or-mcp) for warmup and rewind behavior.

For an existing desktop `mantis capture` PNG, keep its original filename and adjacent `.png.json` sidecar. An optional `--benchmark` accepts the JSON stdout of the matching desktop benchmark.

```sh
dotnet run tools/hardware_reference.cs -- import artifacts/door.png \
  --revision "$REVISION" --os "$DEVICE_OS" --driver-version "$DRIVER_VERSION" \
  --benchmark artifacts/door-timing.json --out artifacts/door-import
```

Each directory contains `frame.png` and a `record.json` with the capture receipt, PNG SHA-256, optional benchmark and operator metadata. The receipt's original path is provenance only and may name a temporary file. Inspect the recorded paths and game state before sharing. An imported sidecar does not authenticate the original pixels. Keep inputs together from acquisition onward. Older receipts without the HDR fields require recapture.

## Diagnose differences

```sh
dotnet run tools/hardware_reference.cs -- compare artifacts/door-a artifacts/door-b \
  --diagnostic 2 2 2 0 --out artifacts/door-diff
```

Tolerances are inclusive absolute differences in decoded 8-bit red, green, blue and alpha values. The example allows two levels in each color and requires exact alpha. It is illustrative. No resampling, color conversion or alpha masking occurs. One pixel exceeding any channel limit fails the comparison. The diagnostic path works for software renderers and carries no human approval.

| Result | Interpretation |
| --- | --- |
| Exit 0 | All pixels are within tolerance. |
| Exit 1 | At least one pixel exceeded a bound. Read `failedPixels`, `failedBounds` and `channels`. |
| Exit 2 | An input, metadata check, command or review failed. Resolve this before comparing pixels. |

The JSON report goes to stdout. Optional `--out DIR` writes `comparison.json` and `difference.png` even for exit 1. The difference image uses red for failed pixels, green for the largest absolute error over RGBA and blue for absolute alpha error. Bounds are left, top, right and bottom in pixels, excluding right and bottom.

The tool checks source revision, game and renderer builds, seed, recording ID, tick, complete serialized state, completion flags, view, yaw, dimensions, preset, actual samples, shadow resolution, stages, exposure, format and HDR mode. An exact reference benchmark also requires the same frame count and camera matrix. A changed build needs a new reference. OS, adapter and driver changes require an explicit `--cross-device` comparison. Both device records remain visible.

The operator's `--revision` identifies the game source. The receipt's `sourceRevision` identifies the engine commit when known. Even at the same commit, a changed Native, Graphics or Gpu module ID in `rendererModules` requires a new reference. The Native ID must match `rendererBuild`. The capture and its benchmark, and both sides of a comparison, must agree on these fields even with `--cross-device`. Two legacy receipts can omit the same fields. A missing `sourceRevision` and an explicit null are distinct.

## Record a human decision

After a person inspects the actual reference image, confirms the device and chooses tolerances, record that decision on the physical reference. Supply the real reviewer identity. Use the thresholds that person authorized.

```sh
dotnet run tools/hardware_reference.cs -- review artifacts/door-a \
  --reviewer "$REVIEWER" --tolerance 2 2 2 0
dotnet run tools/hardware_reference.cs -- compare artifacts/door-a artifacts/door-b \
  --review "$REVIEW_SHA256" --out artifacts/door-reviewed
```

Between the two commands, preserve the printed `reviewSha256` in an independently controlled review record. Use that pinned value for `REVIEW_SHA256`. The review binds the human's name, timestamp, tolerances, metadata and image hash. The tool refuses to overwrite an existing decision. A checksum detects changes. It does not authenticate the reviewer. Reviewed comparisons require operator confirmation on both devices and reject HDR fallback. Software or synthetic tests cannot establish hardware support.

## Read memory and timing evidence

A supplied benchmark populates `profile` on each side and `measurementDelta` gives candidate minus reference in bytes and milliseconds. A missing measurement set is null. Process peak working set includes CPU allocations. Geometry capacity, atlas bytes and estimated render attachment bytes describe engine resources. Summing them does not measure physical GPU residency. The first frame excludes process startup. Record startup, download size, physical memory pressure and any agreed budget results independently in the candidate record.

The tool accepts a positive `peakWorkingSetBytes` or a null value with a nonempty `peakWorkingSetReason`. Recapture older benchmarks that reported zero. If both peaks are unavailable, their delta is null and each profile explains why. Comparing a measured peak with an unavailable one exits with code 2.

To compare a whole showcase route rather than one frame, and to find the first frame or render stage a revision changed, use [route checks](route-checks.md).

A future browser collector should pin the exported artifact, browser build, renderer string, canvas size, [browser profile](render-profiling.md#browser), replay snapshot and image from the same draw. Keep those records separate. The desktop importer expects a native desktop receipt.

Run `dotnet run tests/hardware-reference.cs` for [synthetic checks](../tests/hardware-reference.cs) of image thresholds, metadata, review pins, simulated capture arguments and timing correlation.
