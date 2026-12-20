**SCALE-02 · Projected mesh and group detail**

[Resident ranges and hierarchical proxies](../visibility.md#screen-space-error) now accept geometric error thresholds. The main and secondary cameras use their render dimensions, projection and `Scene.LodPixelError`. The CPU and resident shader select a single interval, with the coarser level owning a tie. The packed record still occupies 64 bytes. A view adds one vector of camera data. Projection or budget changes refresh compaction without repacking the tree.

Each [sun cascade](../sun-shadows.md#cheaper-casters-in-far-cascades) can use its own texel footprint with `SunShadows.LodTexelError`. Zero keeps the source. Pure projected ranges can stay in the static cache through camera motion. Distance tests and eye-dependent vertex programs still track the eye. The camera budget defaults to one pixel and applies only to projected ranges. Existing distance-only scenes keep their switches.

### Hardware results

The [same external district](2026-12-20-opaque-depth.md) ran on an Apple M3 Pro, macOS Metal, Release, standard quality, temporal AA, hierarchical depth, shared depth and motion, four 2048² sun cascades and layered depth reuse. Both builds use the same prepared materials. The reference is `1af1e49`.

The candidate opted into four camera pixels and four sun texels. It registered local cutoffs for small details, clustered distant vegetation, used cheaper tree meshes and grouped static casters into spatial pages. Ordinary static geometry used grid proxies when snapping removed at least 20% of its triangles. These measurements include the registrations and proxy choices. Upgrading alone leaves the scene unchanged.

Two uncapped 1600 × 857 window runs each covered eight fixed views and three moving segments. Each interval measured 144 frames after 20 warmups, draining the GPU queue at the interval boundaries. The combined rate rose from 56.3 to 84.2 FPS. All 22 segment means met 60 FPS. In a separate stress check, all 60 groups of 12 frames averaged at most 16.67 ms per frame. The slowest group averaged 16.58 ms. These are throughput measurements. They do not establish a per-frame deadline.

| Window segment | Reference FPS | Run 1 | Run 2 | Combined FPS |
|---|---:|---:|---:|---:|
| Aerial overview | 38.1 | 78.9 | 75.2 | 77.0 |
| Street walk A | 51.4 | 84.3 | 79.3 | 81.7 |
| Street walk B | 54.3 | 85.3 | 68.3 | 75.9 |
| Rooftop flight | 34.8 | 69.8 | 63.3 | 66.4 |

A second check followed the first 880 measured frames without resetting the host, including the camera cut at frame 600. With a GPU drain every ten frames, throughput rose from 44.0 to 69.0 FPS. The walk averaged 73.1 FPS and flight averaged 62.3. Five of 88 intervals missed 16.67 ms. The cut was slowest at 23.15 ms per frame. A sustained 60 FPS floor remains unproven.

Separate 1600 × 900 offscreen runs waited for GPU completion every frame. The table compares two runs of 84 timed frames per camera. Triangle counts came from separate 24-frame samples with indirect readback. Cached shadow triangles are excluded. GPU pass times can overlap.

| View | Opaque M | Shadow M | Opaque ms | Depth ms | Shadow ms | Frame ms |
|---|---:|---:|---:|---:|---:|---:|
| Spawn street | 2.88 → 1.50 | 0.00 → 0.00 | 4.73 → 2.71 | 4.91 → 2.57 | 0.00 → 0.00 | 24.90 → 21.80 |
| Street walk A | 2.92 → 1.49 | 2.44 → 0.70 | 5.54 → 3.49 | 0.46 → 1.08 | 4.77 → 1.20 | 28.67 → 22.02 |
| Street walk B | 2.71 → 1.36 | 2.03 → 0.97 | 5.10 → 3.14 | 0.37 → 1.11 | 4.06 → 1.21 | 27.05 → 21.68 |
| Rooftop flight | 5.51 → 2.16 | 1.96 → 0.92 | 10.43 → 5.06 | 3.78 → 1.55 | 4.79 → 1.39 | 36.57 → 23.95 |
| Aerial overview | 6.49 → 2.13 | 0.00 → 0.00 | 9.84 → 2.86 | 8.95 → 2.81 | 0.00 → 0.00 | 35.50 → 21.18 |

The peak reported window geometry rose from 396.5 to 423.9 MB and compact buffers from 147.6 to 211.1 MB. The latter includes 67.1 MB of shadow buffers at peak. Excess lists fall back to direct runs. In five matched endpoint captures, 26,382 of 7.2 million pixels (0.366%) differed by more than 8/255 in at least one RGB channel. The largest difference was 156/255. Grid displacement and authored cluster errors are estimates. Foliage, thin silhouettes and shadows can change visibly, and the switches are discrete.

The three-pixel preset averaged 74.8 FPS and passed 54 of 60 short intervals. Its five captures had fewer large pixel changes (0.229%). The four-pixel preset has more headroom. Some of the difference reflects variation between runs, especially on the street where the triangle counts are close.

### Verification

- Run `dotnet test -c Release` and [the hierarchy fixture](../../tests/hierarchy-smoke.cs) with `dotnet run tests/hierarchy-smoke.cs`. The fixture compares hand-selected levels with CPU and indirect draws, changes only the budget, zooms, resizes a native target and exercises cached and redrawn sun tiles.
- Keep the external workload out of the engine test dependencies. See the [candidate record](../roadmap/06-release.md#candidate-record) for broader qualification.
- On macOS the Release build and all 1,047 unit tests passed. Outpost completed at tick 270. Sample replays, the roadmap and prepared asset checks passed. Native Metal and Chrome WebGPU matched manual selection in the new fixture at review and cinematic quality. The resident, camera views, cached cascade, frame graph and standalone browser export checks passed with the macOS launchers. Windows and Linux remain unverified.
- Inspect hard switches during sustained motion before adopting the coarse preset in a game. Use a frame capture on target hardware to verify presentation pacing and compact-buffer headroom.
