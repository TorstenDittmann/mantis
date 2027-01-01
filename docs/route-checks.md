# Check a showcase route for regressions

The [route tool](../tools/route_check.cs) renders a showcase route twice, once at a known-good revision and once at a candidate, and reports the first place they differ. It walks the route in order. For pixels it names the first frame, its tick and the channel that changed: the final frame or a [debug channel](render-debug.md) such as `shadows`. For cost it names the first segment whose render stage grew past the timing thresholds. Each comparison keeps both hardware records next to its report.

Recording needs the same native renderer as [frame profiling](render-profiling.md): Vulkan, Metal or Direct3D 12, including [software Vulkan](../tests/native-ci.md) on Linux. Comparing runs offline with the .NET SDK.

## Describe a route

A route is a JSON file. It lists segments of the default replay, or of a trace named by `from`, in tick order. The checked-in routes are [Glasshouse](../tools/routes/glasshouse.json), [First Light](../tools/routes/first-light.json), [The Courtyard in rain](../tools/routes/courtyard.json), [After the Rain](../tools/routes/after-the-rain.json), [The Wilderness](../tools/routes/wilderness.json) and [The Metropolis](../tools/routes/metropolis.json).

```json
{
  "format": "mantis.route/1",
  "name": "glasshouse",
  "project": "../../samples/Glasshouse",
  "quality": "review",
  "width": 1280,
  "height": 720,
  "passes": ["shadows", "direct"],
  "segments": [
    { "name": "entrance", "tick": 0, "until": 60, "stride": 30 },
    { "name": "approach", "tick": 300, "until": 390, "stride": 15 }
  ],
  "tolerance": [2, 2, 2, 0],
  "failedPixels": 0,
  "timing": { "ratio": 0.25, "minMs": 1.0 }
}
```

| Field | Meaning |
| --- | --- |
| `project` | The game, relative to the route file. `record --project` replaces it, for example with a scratch copy. |
| `quality`, `width`, `height`, `view`, `yaw` | A fixed preset and frame size. `view` defaults to `3d` and `yaw` to 0. |
| `seed` or `from` | The replay. Without either, seed 0 and the game's own replay. `from` is a trace relative to the route; the record keeps its SHA-256. |
| `passes` | Debug channels drawn for every frame of the route, besides the frame itself. Any [capture pass](render-debug.md#capture-a-pass) except `motion`. |
| `segments` | `tick` to `until` inclusive, a frame every `stride` ticks. One benchmark measures every tick of the segment, so a segment is also the unit of timing. |
| `tolerance`, `failedPixels` | Inclusive absolute RGBA differences per pixel, and how many pixels of one image may exceed them. |
| `timing` | A stage regresses when it grows by more than `ratio` of its baseline time **and** by more than `minMs`. A stage that only the candidate draws regresses above `minMs`. |

Keep a segment's ticks inside the replay. A route that runs past the end of the replay is refused rather than silently shortened.

## Record a revision

Build the CLI in Release, then record each revision to a new directory. The tool runs `mantis sequence` for the frames and each debug channel and `mantis benchmark` for each segment.

```sh
dotnet build src/Mantis.Cli -c Release
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
dotnet run tools/route_check.cs -- record tools/routes/glasshouse.json --cli "$cli" --out artifacts/routes/glasshouse-main
# check out or build the candidate, then
dotnet run tools/route_check.cs -- record tools/routes/glasshouse.json --cli "$cli" --out artifacts/routes/glasshouse-candidate
```

The revision is the checkout's commit, with `+dirty` when tracked files differ. Outside Git, pass `--revision`. `--width` and `--height` override the route's size, which keeps a software run affordable. `--note` stores a sentence about the run.

`record.json` holds the route settings, every frame's path and SHA-256, each sequence receipt and a summary of each segment's benchmark: frame median, p95, p99, worst time and its tick, CPU submission time, upload counters, renderer module IDs, GPU sample counts, the time of each stage, and draw calls and triangles per pass including the final frame’s shadow cascades. The full benchmark output is stored beside it as `benchmark.json`. The hardware record names the OS, architecture, processor, logical processors and memory, and from the renderer the driver string, backend and adapter. Supply `--driver-version` for the installed graphics driver. Like the [frame references](hardware-references.md), the tool labels llvmpipe and other known software adapters `software` and other adapters `unverified`. After you have checked the physical device yourself, add `--confirm-physical` to record `operator-confirmed`. No string can prove which device rendered a frame.

## Compare two records

```sh
dotnet run tools/route_check.cs -- compare artifacts/routes/glasshouse-main artifacts/routes/glasshouse-candidate \
  --out artifacts/routes/glasshouse-review
```

| Exit | Meaning |
| --- | --- |
| 0 | Every frame and channel is within the tolerance, and no stage grew past the thresholds. |
| 1 | At least one frame, channel or stage regressed. Read `firstFrame` and `firstPass`. |
| 2 | The records follow different routes, come from different devices, or a frame changed after recording. |

The JSON report goes to standard output and, with `--out`, into `comparison.json` beside a short `summary.md`.

- `firstFrame` names the segment, tick and channels of the first frame in route order with a pixel over the tolerance, and for each channel the failed pixel count, the bounding box and the largest error per channel. `visual` lists every such frame. The output keeps a difference image for each one, red where a pixel failed and green for the largest error, and the baseline and candidate images of the first.
- `firstPass` names the first segment with a regressed stage and, within it, the stage that grew the most: baseline and candidate milliseconds, their ratio, and the draw calls and triangles both sides submitted in that pass. `timing` lists every stage of every segment.
- `firstStateChange` names the first segment whose game state differs at its end. A changed state means the replay itself changed, so look at the [trace comparison](replay.md) before the pixels.
- `baseline-record.json` and `candidate-record.json` are verbatim copies of both records, including the hardware, so the review stands on its own after the recordings are deleted.

Stage times are GPU times where the device reports [timestamps](render-profiling.md#native-cli-or-mcp) on both sides and CPU recording times otherwise. Two records from different devices or drivers are refused. `--cross-device` compares their pixels and reports the timings without judging them, because a slower device is not a slower revision. `--tolerance`, `--failed-pixels`, `--ratio` and `--min-ms` override the route's thresholds for one comparison.

Read the channel list to place a visual change. A missing shadow changes `shadows` and the frame. A darker frame with unchanged `shadows` and `direct` points past the lighting, for example at post-processing. A slower stage with unchanged triangles points at shading cost. A slower stage with more triangles points at what was submitted.

## Software runs and noise

On a 4-core Linux runner with Lavapipe, recording the [smoke test's](../tests/route-check-smoke.cs) short Glasshouse route at 320 × 180 takes about a minute and a half. An unchanged revision recorded twice matched every pixel, and every stage stayed within 11 % of its first time. The default 25 % and 1 ms thresholds leave room for that. On shared runners, record both revisions on the same machine one after the other, and record again before acting on a stage that only just crossed a threshold. Hardware timing still needs a [physical device](testing.md#performance).

## Tests

- `dotnet run tests/route-check.cs` checks recording, the first frame and channel, the first and new stages, thresholds, device refusal, tampered frames and route validation against a simulated CLI. It needs no GPU.
- `dotnet run tests/route-check-smoke.cs` records a short Glasshouse route on the native renderer, then injects two regressions into a scratch copy of the sample. In the first the armillary stops casting its shadow once the camera is within 7.5 m. The comparison must name tick 345 of the approach, the first frame closer than that, in both `frame` and `shadows`, and nothing at the entrance. In the second the shadow pass draws the armillary 24 more times. The comparison must find no changed pixel and name the shadow stage of the first segment with more triangles. Add `-- --out DIR` to keep the records and comparisons.

The First Light segment `sunrise-approach` starts the benchmark at tick 1500 and measures the next 240 draws. The two picture checks are at ticks 1501 and 1740. Regenerate both recordings when comparing with an older route definition. Run `dotnet run -c Release --project samples/FirstLight/Checks -- tally` for the sampled CPU estimate by mesh and cascade. The tally also reports vertex bytes per rebuild and the size of the hair guide positions. These estimates exclude packing, staging and GPU execution.
