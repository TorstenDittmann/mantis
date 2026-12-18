# Progress and handoff

[Roadmap and checklists](roadmap.md) · [Contributor instructions](../AGENTS.md) · [Test selection](maintainers.md#select-tests-by-change)

The checklists track current status. This log preserves what was verified at each milestone. Add new entries at the top and keep earlier results tied to the revision or fixture tested.

## Current handoff

**0.4.0-beta.3.** This release updates the tool version and installation pins and includes the engine work merged since beta.2. The tagged workflow validates the candidate. For beta.3 use the ZIP and checksum from the same [GitHub prerelease](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.3) after publication.

**IMPORT-02 · [Prepared textures](preparation.md#prepare-large-textures).** A recipe `textures` section turns every scene image into a `.mtex` file with offline mip chains in BC7/BC5, ASTC 4x4, ETC2/EAC RG or RGBA8, chosen per target. Mask cutouts keep alpha-test coverage per level, normal maps are renormalized and stored as two channels, and samplers get anisotropy. SDL and WebGL upload the first supported chain and decode the first chain to RGBA8 otherwise. They no longer generate mipmaps for prepared images. Reports and metadata give disk, download, resident GPU and fallback bytes per file. Settings, source digest, role and cutoff name each file, so unchanged images are reused across runs and targets.

The Release suite passed 674 tests on Linux. Software encoders were checked against SwiftShader's GPU decoding of all five block formats within 1/255. The [texture test](../tests/textures-smoke.py) passed 21 texture sets at 2K, 4K and 8K on lavapipe Vulkan and Chromium WebGL: far cutouts kept 0.22–0.24 coverage against 0.28 at full size, where runtime mips fell to 0.02–0.07; anisotropic floors kept 10.3–11.3 contrast where isotropic sampling kept 0.06; far floors settled to the checker average without noise, against 85–88 noise unfiltered. BC frames on both hosts agreed within 0.1 luminance. SDL has no ETC2 formats and used the fallback. Metal shaders were regenerated but not run on Apple hardware. Physical GPU and mobile browser coverage are still needed.

**[Camera views and lenses](camera-views.md).** `Scene.Views` takes up to eight `CameraView` cameras. Each draws the scene's batches, lights and shared shadow maps into a `RenderTexture` before the main camera. Materials sample `RenderTexture.Image` through `SurfaceMaps`, so a CCTV feed can glow on an in-room monitor. A view skips HUD overlays and any draw that samples its own target. `Lens` adds pixelation, scanlines and a vignette to the main camera through `Scene.Lens` or to any view. The render graph gains a `Views` stage (ID 6) between `Shadow` and `Opaque`, with 32 cached plans.

The Release suite passed on Linux, including the new [view tests](../tests/Mantis.Tests/CameraViewTests.cs). The [pixel regression](../tests/views-smoke.py) checked 11 frames per backend, every pixel except the lit frame, at review and 4x cinematic quality on SDL software Vulkan and Chromium WebGL. It covers orientation, both lenses, a kept image, the self-view skip, release and reallocation, HDR grading, and a local light that only the view's own clusters can reach. SDL and WebGL differed by at most 2/255. The framegraph, HDR, mapped and surface regressions passed. `local-lights-smoke.py` failed at WebGL parity frame 8 with the same values on the unmodified base, as recorded below. The post shaders were regenerated. Their Metal output was not run on Apple hardware.

**Haze on physical materials.** `Lighting.Haze` now fades metallic-roughness, mapped and surface-shader materials with the legacy extinction and sun-facing glow. The shader decodes the haze color and blends it in linear light before exposure. A zero `Haze.W` leaves the output unchanged. See [materials](materials.md#lighting-model-and-limits). Glasshouse, Crossing and Outpost set a haze, so their physical meshes now fade with the legacy surfaces.

The [PBR regression](../tests/pbr-smoke.py) adds two hazy lights, one facing the sun. All four matched the double-precision reference within 1/255 on SDL Lavapipe and Chromium WebGL. The Release suite passed 651 tests. The surface, mapped, HDR, geometry, native, Crossing, Glasshouse and Verdigris checks passed. Verdigris was re-prepared for the new template. Metal output was generated but not run on Apple hardware.

**LIT-01 · [Cascaded sun shadows](sun-shadows.md).** `Scene.SunShadows` splits the camera frustum into one to four cascades in a single depth atlas. `SunCascades.Fit` encloses each slice in a sphere and snaps the map to whole texels, so rotation never rescales a map and translation never moves texels relative to the ground. Neighboring cascades blend across a configurable band. Twelve fixed Poisson taps soften edges with a receiver-plane bias. A camera depth prepass, the new `Depth` render stage, adds contact shadows. `Scene.LocalShadowBudget` keeps local shadows for the lights nearest the eye. Both hosts report per-cascade draws and triangles. Removing a cascade replaces the atlas, and turning off contact shadows releases the prepass target. [Meridian](../samples/Meridian) walks a sundial yard at noon and at sunset with 1–5 cm fence pickets, pergola slats, a gnomon and a wire.

The Release suite passed 678 tests on Linux after merging main. The [cross-host test](../tests/cascades-smoke.py) passed on SDL software Vulkan (llvmpipe 20.1) and Chromium WebGL (SwiftShader). Between 7,923 and 8,978 floor pixels per frame matched an analytic ray cast with a largest channel error of 0 on SDL and 1/255 on WebGL, with at least 683 in every cascade. It covered noon and sunset with two, three and four cascades. Moving the camera one pixel per frame changed no shifted pixels with snapped texels, against 32–118 without. Contact shadows darkened 44 pixels at the base of resting casters and brightened none. At most 79 of 38,801 pixels differed by more than 5/255 between SDL and WebGL. The framegraph, PBR, HDR, mapped, surface, pose, examples, Verdigris and `gpu-timer.mjs` checks passed. `environment-smoke.py` and `local-lights-smoke.py` failed at the same frames as before this change. The lit template changed, so Verdigris was prepared again. Metal output was regenerated by an older SPIRV-Cross and not run on Apple hardware. Every cascade still draws every caster. Hardware cost per cascade remains unmeasured.

**LIT-02 (partial) · [Many local lights](local-lights.md#light-many-lamps).** Scenes now accept 1,024 local lights instead of four. Each frame `LocalLightBuffer` assigns lights to a 16 × 9 × 24 cluster grid of screen tiles and exponential eye-distance slices, trimmed by per-tile cones for perspective cameras. Both hosts upload the records and cluster lists as one RGBA32F texture, and `lit.frag` loops over the current cluster only. Shadows stay at four requests and four atlas rows, now assigned in request order. Mapped material samplers moved up one binding to make room. Verdigris was re-prepared for the new template.

The Release suite passed with new cluster tests that cast a ray per pixel through a 64-lamp corridor and found no missing light, with 4.4 listed lights per pixel against 2.5 in range. The new [hall regression](../tests/many-lights-smoke.py) matched the analytic sum of 117 lamps with 0/255 error at 21 probes on SDL software Vulkan and Chromium WebGL, and the two hosts differed by at most 1/255 without shadows. `local-lights-smoke.py` produced images identical to unmodified main, including the WebGL parity failure at frame 8 that already exists there. GPU time on hardware and a route past hundreds of lights are still open.

**PLAY-11 · [Looping and controllable sound](audio.md#loop-beds-and-machines).** A game overrides `Loops` to keep keyed sounds playing after each tick. Leaving a key out fades its voice out. Every `SpatialSound` now has a `Pitch` from 1/8 to 8. Volume and pitch follow tick state, so a bed cross-fades with `AudioMixer.CrossFade` and a fan sags by lowering its pitch over ticks. `SoundClip.Hum` builds seamless loops. Loops use 16 slots after the 16 one-shot voices. The SDL mixer ramps gain and pitch across each block and resamples with linear interpolation. The browser smooths `playbackRate` with the gains. Both hosts release loops while playback holds a tick, and the next played tick restarts them. [Outpost](../samples/Outpost/Game.cs) fades wind into a hangar hum as the shutter opens and spins up the pad fan after the pickup. Its trace and outcome are unchanged.

The Release suite passed 659 tests on Linux, including the new [loop tests](../tests/Mantis.Tests/LoopingAudioTests.cs) for slot reuse, restarts, determinism after a seek and the desktop resampler. The [browser regression](../tests/loops-web-smoke.py) played the Outpost replay twice with Chromium. It saw the cross-fade, 45 rising fan pitch changes with one fan start, the release at the end and identical commands in both runs. `project-web-smoke.py` still passed. The desktop export built, but live SDL playback was not run because this machine has no display or audio device. Nothing was checked on speakers.

**EDIT-02 · [Object picking and camera bookmarks](picking.md).** `pick` intersects a ray with every triangle of a drawn frame on the CPU and reports the object ID, source asset, material and visibility decision at a pixel, plus up to two surfaces behind it. `--map` writes the whole frame for review pages, which can now pick the same pixel in the before and after runs at one tick. Values that differ between runs are highlighted next to a sphere and swatch preview of the material factors. `Batch.Id` and `ModelPose.Label` name objects, and meshes from `Assets` carry a `MeshSource`. Threshold labels its door leaf with the `door` state key. Named cameras live in the project's `cameras.json` and work with `pick`, `audit` and `capture`. The MCP server adds `pick` and `bookmark` tools and accepts `beforePickId` and `afterPickId` in `review`.

The Release suite passed 654 tests on Linux with `MANTIS_TEST_PILLOW=1`. [ScenePickerTests](../tests/Mantis.Tests/ScenePickerTests.cs) cover every decision, mirrored single-sided instances, depth ties, source inheritance and identical results from single picks and maps at every pixel. The [Threshold regression](../tests/pick-smoke.py) found the door and the archivolt with identical layers from MCP, the CLI and Chromium 158 reading the review page. It then roughened the archivolt from 0.392 to 0.82 and the review highlighted only that value. At 640 × 360 and tick 0 the Threshold pick map matched the object silhouettes of a Lavapipe capture by inspection. Picks ignore shader displacement such as foliage sway and sample masks at the nearest texel. The material preview does not run surface functions or sample maps.

**ENV-03 · [First Light](../samples/FirstLight).** The standalone Apple Silicon viewer uses Mantis for the simulation, Sculta for the original solids and a sample-local Metal pass for water. The [water checks](../samples/FirstLight#verification) cover trajectories, crest travel times and pool wave superposition. The water clock now runs at 43.5% speed. At the fixed overlook, nine pairs of frames separated by four ticks showed median downward motion of 6 pixels versus 13 in the previous build. The Metal filter now rejects water behind foreground surfaces. Switching the falls and spray off left all knight pixels unchanged before post-processing at ticks 1830, 2155, 2909 and 2915. On Apple Silicon, the two 120-frame gorge samples measured 78.4 and 79.5 FPS offscreen at 1920 × 806. The camera held through the five-second replay extension while hair and cloth moved. All 645 Release tests passed with Pillow enabled and 121 paired models regenerated without changes. SDL and WebGL do not run this custom host. Engine water qualification remains open.

**Smooth motion on fast displays.** Gameplay stays at a fixed 60 Hz. `FixedClock.Blend` reports the fraction of a tick since the last step, and a game that sets `Interpolates` receives it in `Draw(is3D, aspect, yaw, blend)`. Desktop live play and the browser player now draw every display refresh for such games. Paused, finished and pinned views draw a blend of 1. [Astrolabe](../samples/Astrolabe) evaluates its camera at a fractional tick. See [smooth motion](projects.md#smooth-motion-on-fast-displays).

The Release suite passed 651 tests on Linux, including the new [interpolation tests](../tests/Mantis.Tests/InterpolationTests.cs). `astrolabe-smoke.py` and `project-web-smoke.py` passed with Chromium and SwiftShader. Driving the Astrolabe export at a simulated 144 Hz produced 28 distinct images over 13 ticks. The desktop export built, but live SDL play was not run because this machine has no Vulkan driver. `web-smoke.py` stopped at its native capture for the same reason.

**MAT-01 · [Surface shaders](surface-shaders.md).** A project writes a GLSL `surface()` function under `Art/` and declares up to four named parameters in `prepare.json`. `prepare` compiles it against the engine's lit template with glslang and SPIRV-Cross into SPIR-V, Metal source and a validated WebGL form. Unchanged recipes reuse the prepared file without either compiler. `ShaderMaterial` instances are immutable and `With` derives variants. `Instance.Color` reaches the function as a per-draw override. [Verdigris](../samples/Verdigris) draws polished and weathered copper from one vertex array, plus a single batch whose coverage runs from 0 to 1.

The Release suite passed 645 tests on Linux with `MANTIS_TEST_PILLOW=1`. The [pixel regression](../tests/surface-smoke.py) matched a double-precision reference within 1/255 on SDL software Vulkan and Chromium WebGL for 16 instances of four material instances under two lights. It also checks compile diagnostics by source line and tool-free reuse. The [Verdigris browser check](../tests/verdigris-smoke.py) passed at ticks 0 and 360. The pbr, mapped, HDR, framegraph and example regressions passed. `environment-smoke.py` failed at `('initial', 37)` and `local-lights-smoke.py` at WebGL parity frame 8. Both failures reproduced identically on unmodified 7521819 with Chromium 158 and llvmpipe 20.1, so they predate this change. Metal output was generated but not run on Apple hardware. The existing SPIR-V is byte-identical, and the committed Metal files for existing shaders are unchanged.

**ART-01 through ART-07 · [Sample gallery](../README.md#study-a-scene).** The 14 visual samples now include 120 original Sculta sources. Thirteen samples load 119 checked-in GLBs. [Astrolabe](../samples/Astrolabe) prepares its named scene separately. Follow the [regeneration guide](sculta.md#edit-a-sample-model) and keep third-party credits, the Pelagic skeleton, the Threshold import fixtures and the original gameplay traces intact. The [visual workflow](../.github/workflows/visuals.yml) compares the checked-in GLBs with fresh compiler output.

The Release suite passed 639 tests on Linux. Native software Vulkan captures covered all 14 samples, including the key pickup and single-chunk breach. The new [arcade](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/index.html) and [Crossing](https://clever-tree-13ae.yeet.page/crossing-f63246fdf301/index.html) links point to versioned WebGL builds. These captures are for visual review. ART-08 and the [showcase qualification checklist](roadmap/11-showcases.md) still need physical device evidence. The gallery changes follow the beta.2 tag.

**REL-07 · [Published beta.2 and rebuild evidence](beta-2-record.md).** All 11 jobs passed on the annotated tag. Both release assets matched the tested workflow artifact. Two independent local packages differed only by ZIP timestamps. The normalized kit matched all 783,838 bytes of the published distribution. Hardware qualification and stable release review remain open.

**0.4.0-beta.2.** This release updates the tool version and installation pins after the annotated-tag fix. The [original test record](beta-record.md) applies only to beta.1. For beta.2 use the ZIP and checksum from the same [GitHub prerelease](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.2).

**REL-07 · Annotated tags.** For v0.4.0-beta.1 the GitHub commits API rejected the short tags/ path with HTTP 422. Checking the full refs/tags/ path resolved the expected merge commit bb0f7bf. The [release job](../.github/workflows/release.yml) and [simulation](../tests/release.py) now use the full reference. Never move the original tag to change its workflow.

**REL-07 · Release automation.** The [release workflow](../.github/workflows/release.yml) reuses the headless and visual checks. Manual runs and PRs changing release.yml rehearse the handoff. A new matching version tag publishes the tested ZIP and checksum to GitHub Releases. See the [release guide](releases.md). Local tests covered tag matching, stable and prerelease arguments, moved tags, duplicate releases and corruption. Repackaging the original beta rebuild reproduced the [recorded ZIP](beta-record.md) byte for byte. No public tag was created for this change. REL-07 still needs a real tagged candidate and rebuild evidence.

**0.4.0-beta.1 developer kit.** The [beta checklist](beta.md) passed for the [recorded ZIP](beta-record.md) built from fd495ae. BETA-03 passed with a fresh coding agent using only the kit. It verified the change, took control at tick 15 and finished the game in 3D. Its cold check took 124 seconds with no progress messages on a busy worker. Consider progress notifications for long builds. Use DEV-09 for fixed-runner measurements. No public release or stable hardware qualification has been recorded. Keep all development in Mantis. No Man’s Village migration waits for production readiness.

## Developer beta 0.4.0-beta.1

- BETA-01 and BETA-02 fix the dev.20 installation guide and unify version reporting. The [installed package test](../tests/sdk-smoke.py) passed on Debian 13 x64, .NET 10.0.405, with no display. The CLI and project MCP server diagnose a stale engine override without revealing the path. New projects include [agent instructions](../templates/game/AGENTS.md). Linux passed 639 Release tests with Pillow enabled.
- BETA-03 passed the [automated first session](../tests/agent-iteration-smoke.py). In Tidepool, seed 17 completed at tick 210. The compiler reported CS0103 at Game.cs(32,37). The original recording stayed byte-identical. After repair the first difference was goal.rescued at tick 15. Chromium 156 with SwiftShader matched that tick and switched to live play offline.
- BETA-04 compared 211 states after [dev.20 upgrade recovery and rollback](upgrades.md). Both comparisons were equal. Web and desktop exports retained their license notices. BETA-05 adds [known issues](beta-compatibility.md#known-issues) and a [report form](../.github/ISSUE_TEMPLATE/beta-bug.yml). Fixed-runner budgets, device testing, tagging and the [release audit](roadmap/06-release.md) remain open.

## Development SDK 0.4.0-dev.20

[Sculta-Pipe](sculta.md) is now a direct optional input for `scenes` and `meshes`. The authoring workflow extends IMPORT-03 and IMPORT-05. The roadmap counts are unchanged. Mantis and the game player remain independent of the external compiler.

- [Astrolabe](https://genius-rain-1b0f.yeet.page/astrolabe-c4071149/index.html) is a 16-second loop built from an [original text model](../samples/Astrolabe/Art/astrolabe.sculta). The 65 nodes and eight material slots survive preparation. The rotating group is named `Carrier`. The [CLI and MCP test](../tests/sculta-smoke.py) edits one source, checks cache reuse, reduces a flat mesh, validates collision and rolls back failed imports. Linux passed 636 Release tests with Pillow enabled.
- At 1280 × 720 the opening and closing software Vulkan frames were byte-identical. The [WebGL test](../tests/astrolabe-smoke.py) checked ticks 0, 240, 480, 720 and 960 against CPU state. The exported player used 6,512,809 bytes in 29 files without the modeler. Web publishing removes linked debug symbols to avoid shipping build-machine paths.
- A root-path deployment returned six stale script or style files. Use a fresh versioned path for the whole static bundle, then compare all files and verify playback. All 29 files at the linked address matched the local export. [PR #18](https://github.com/TorstenDittmann/mantis/pull/18) and [PR #19](https://github.com/TorstenDittmann/mantis/pull/19) passed all 14 jobs each.

## Development SDK 0.4.0-dev.19

IMPORT-06 passed with an optional Blender 4.3.2 script. The engine APIs also work with GLBs from other tools. [Named material overrides](reimport.md) share geometry and leave other instances unchanged. `FindBone` resolves a pose by name after a reimport.

- The [railway signal](../tests/blender-reimport-smoke.py) changed the foot from 600 to 900 mm and the paddle from 150 to 225 mm. All 61 lamp positions agreed. Renamed bones, sockets and clips and missing parts produced diagnostics while preserving the working GLBs. SDL software Vulkan and WebGL both played the edited animation.
- Linux passed 628 Release tests with Pillow enabled. The [standalone Python tests](../tests/reimport-smoke.py) run without Blender. The exporter handles named static scenes and single-mesh rigs separately.
- A parallel CI run exposed intermittent allocations in the first diagonal collider query batch. The [allocation regression](../tests/Mantis.Tests/MeshColliderTests.cs) now runs in isolation and warms the same workload before measuring 1,000 queries. The zero-byte requirement stays in place.

## Development SDK 0.4.0-dev.18

IMPORT-03 passed on Linux with 624 Release tests including the optional Pillow cases. [Prepared static meshes](mesh-details.md) support signed tangent frames, conservative reductions and an optional full-resolution ray collider. Existing mesh paths still load directly.

- The [turned vessel comparison](../tests/mesh-details-smoke.py) submitted 9,216, 4,608 and 1,844 camera triangles. At the distant camera the count below one pixel fell from 3,333 to 191. Across two cameras and three levels, SDL software Vulkan and Chromium WebGL matched all six silhouette masks at 640 × 360. The largest change from the full silhouette was 15 of 6,207 pixels (0.242%). All 121 replay samples hit original triangle 4,655. These checks establish correctness on software renderers.
- Real assets can reduce less. A trial on Crossing's voxel aircraft retained every triangle because of protected seams. Check the levels actually produced. The [preparation tests](../tests/Mantis.Tests/MeshPreparationTests.cs) compare every corner of the aircraft and crate at full resolution and exercise mirrored UVs, failure recovery, variant selection and cache reuse.
- The feature applies to static single-UV meshes. The mapped GPU shaders still derive frames from screen-space gradients. Building proxies for distant groups, measuring transition cost and streaming levels remain open under SCALE-02 and SCALE-03.

## Development SDK 0.4.0-dev.17

The Linux Release build passed 575 tests with Pillow enabled. This update contributes to PLAY-10. The physical checks remain open.

- The [embedded Outpost test](../tests/command-web-smoke.py) used a Chromium frame with pointer lock and gamepad access denied. It took over a saved replay at tick 68, dragged to aim, released fire outside the frame and returned to the original replay. The [device checklist](playability.md#check-a-physical-device) covers the remaining physical observations.
- [Duck Patrol](../tests/project-web-smoke.py) finished silently with a pending audio request. After a simulated permission rejection and explicit retry, only the fresh event played. The regression also checks silent autoplay, offline takeover, mute and rejection of a corrupt trace.
- The [dev.16 audit](https://github.com/TorstenDittmann/mantis/pull/15) passed the local ten-game replay suite. Two independent builds of ea8fc7f produced equal SDK payloads. Only ZIP timestamps differed before normalization.

## Development SDK 0.4.0-dev.16

The Linux Release build passed 575 tests with Pillow enabled. Release qualification stays at 46 of 52. Ten of 75 high-end checks have evidence.

- **EDIT-04.** [CLI and MCP](../tests/audit-agent-smoke.py) inspected the same saved frames, including segmented recordings. A bad index, missing texture, invalid normal, incomplete scan, simulation mutation and edited trace each produced a diagnostic. [Signal Box](../tests/audit-smoke.py) changed one flat tile from 32,768 triangles to two. Both software Vulkan and WebGL measured 33,796 → 1,030 triangles and 1,336,944 → 12,080 geometry bytes for the full frame. All 121 snapshots matched. Each renderer preserved its own tick 60 RGB image exactly.
- **Sample cleanup.** At tick 60 the [example regression](../tests/examples-smoke.py) checks for new geometry warnings. At 1280 × 720, Lamplighter, Foundry, Clerestory and Pelagic matched the old images exactly on software Vulkan. Glasshouse saved 32,992 triangles and changed two pixels by one color level. Ornithopter eliminated 3,544 triangles at the poles. Nine frames from tick 0 through 960 at stride 120 changed at most 13 pixels each by at most one level. The public films retain their original builds.
- **Tooling.** [Asset targets](https://github.com/TorstenDittmann/mantis/pull/14/checks) passed all 14 CI jobs. Two clean builds of ecb648c produced equal dev.15 SDK payloads and the same unsigned package after normalizing ZIP timestamps.

## Development SDK 0.4.0-dev.15

The Linux Release build passed 548 tests with Pillow enabled. Release qualification stays at 46 of 52. Nine of 75 high-end checks have evidence.

- **IMPORT-05.** [Target selection](preparation.md#select-assets-for-an-export) works through the CLI and MCP. The [export regression](../tests/asset-targets-smoke.py) rejected stale or mismatched assets, detached the source project and verified both replays. The 640 × 360 WebGL and software Vulkan frames each contained 115,200 pixels of the selected variant and 115,200 matching shared pixels. The unused model and source art were absent from each bundle.
- The [process interruption regression](../tests/prepare-recovery-smoke.py) stopped publication at 15 points and interrupted four rollbacks. Recovery retained a complete generation and refused modified transactions. This covers process exits on Linux. Power loss remains untested.
- [Scene import](https://github.com/TorstenDittmann/mantis/pull/12/checks) and [pose reuse](https://github.com/TorstenDittmann/mantis/pull/13/checks) each passed all 14 CI jobs. Two clean dev.13 builds produced the same normalized unsigned package. An isolated installation passed CLI, MCP, desktop, web and scene import checks.

## Development SDK 0.4.0-dev.14

The Linux Release build passed 531 tests with Pillow enabled. This update reduces allocations in animation and preserves the IMPORT-01 reference. It adds no new roadmap checkmarks.

- [Reusable model poses](gltf.md#reuse-a-pose-for-animation) update changed subtrees and share one instance buffer across each node's material slots. The [21-frame regression](../tests/pose-smoke.py) matched at every RGB pixel on software Vulkan and WebGL. It measured 80 bytes per changed node, zero for unchanged draws and complete eviction on removal.
- The [Threshold CPU benchmark](../benchmarks/Mantis.ThresholdBench/Program.cs) compared three warmed 960-tick runs at [391c1f6](https://github.com/TorstenDittmann/mantis/commit/391c1f60d2b94a5fad2b11b3fea2c90c2abacf9f) with three after reusing the pose, droplets, pollen and wave coefficients. Each run counted 38,400 world draws and 188,577,600 submitted triangles. Managed allocation on the game thread fell from 15,271,880 bytes to zero. The benchmark excludes graphics drivers and startup. Shared runner timings remain informational.
- All 13 native 1280 × 720 frames matched the previous PNG files byte for byte. Reproduce the comparison using the [same capture command](../samples/Threshold#measure-an-animation-loop) in both revisions. The [live film](https://clever-wave-3434.yeet.page/) remains the dev.13 export.

## Development SDK 0.4.0-dev.13

The Linux Release build passed 524 tests with optional Pillow coverage enabled. Release qualification stays at 46 of 52. Eight of 75 high-end checks have evidence.

- **IMPORT-01.** [Mantis and Blender](../tests/reimport-blender.py) read the same original scene from both GLB and loose glTF. The [reference](../tests/courtyard-reference.json) checks 10 nodes, 13 unique primitive slots, eight materials, two UV sets, five decoded texture hashes and closed and open bounds. The [import guide](gltf.md) covers limits, source layout and using the hinge.
- **[Threshold](https://clever-wave-3434.yeet.page/).** Thirteen native 1280 × 720 frames spanned ticks 0 through 960 in 80-tick increments. The endpoints matched byte for byte. The [browser regression](../tests/threshold-smoke.py) compares ticks 0, 160, 480 and 800 to the CPU trace and checks five resident mip chains. The demonstration covers the doorway. SHOW-01 still needs a playable route and physical hardware evidence.
- **IMPORT-05.** The [preparation test](../tests/scene-assets-smoke.py) covered cached and invalid inputs through CLI and MCP, first without Python in the engine path, then with JPEG and indexed PNG conversion. Sorting the receipt by output name fixed a difference between clean and incremental builds after a single texture changed.
- **Renderer follow-up.** A hidden batch still owns its instance storage until removed. Skipping upload bookkeeping for hidden batches broke the [geometry regression](../tests/geometry-smoke.py). Restoring that behavior passed all 14 [mapped material checks](https://github.com/TorstenDittmann/mantis/pull/11/checks).

## Development SDK 0.4.0-dev.12

The Linux Release build passed 459 tests and the [MCP command regression](../tests/commands-smoke.py). The material work contributes to IMPORT-01 and MAT-02. Both remain open.

- [Independent material textures](surface-maps.md) support two UV channels, per-map samplers, alpha masks, blended surfaces and two-sided lighting. CLI and MCP report the bindings. Runtime profiles count live texture storage including mip levels.
- [Thirteen software Vulkan and WebGL frame pairs](../tests/mapped-smoke.py) matched at every RGB pixel. The mixed shadow test covers all six faces of a local point light. Removing the per-face pipeline reset produced (183, 62, 62) instead of the expected shadow (62, 62, 62). Material storage returned to zero after eviction. Metal shaders were generated. A physical Metal run is still required.
- The [panorama importer](https://github.com/TorstenDittmann/mantis/pull/10/checks) passed all 14 jobs. Two isolated builds of 1fd6746 produced the same unsigned package after timestamp normalization.

## Development SDK 0.4.0-dev.11

The Linux Release build and 443 tests passed. The following work contributes to IMPORT-05. The general dependency and recovery check remains open.

- The [Radiance importer](preparation.md#bake-a-lighting-panorama) prepares reusable, versioned environment maps on a CPU. [CLI and MCP](../tests/environment-assets-smoke.py) tested the local checkout and an installed package. A bad edit preserved the previous output. Correcting it changed the embedded lighting value from 2 to 3 and the rebuilt game replayed 210 ticks successfully.
- A real 1024 × 512 [Studio Small 09](https://polyhaven.com/a/studio_small_09) source by Sergej Majboroda ([CC0](https://polyhaven.com/license)) produced a 443,944-byte file at size 32 and 128 samples. The next preparation reused the map. The source file stays outside the repository.
- All 14 checks passed for [local lighting](https://github.com/TorstenDittmann/mantis/pull/7/checks) and again for [environment lighting](https://github.com/TorstenDittmann/mantis/pull/8/checks). Hardware validation remains open.

## Development SDK 0.4.0-dev.10

The Linux Release build and 399 tests passed. The release checklist remains at 46 of 52. Seven of 75 high-end 3D checks have evidence.

- **GFX-05.** [Environment lighting](environment-lighting.md) uses an HDR atlas for diffuse and roughness-dependent specular response. The [studio probe](../tests/environment-smoke.py) checked ten frames per renderer with at most 1/255 RGB difference. The chrome highlight moved 41.5 pixels. Its half-peak area at center was 254 pixels compared with 791 on satin metal. Rotating and dimming the 259,584-byte map did not upload it again.
- **[Ornithopter](https://bright-storm-726c.yeet.page/).** [Camera, crank and wings](../tests/ornithopter-smoke.py) match at ticks 0 and 480, with the light field rotated by π radians. Initial and final desktop images were byte-identical. The reflections use a procedural panorama. The enamel tint is an approximation.
- **Test isolation.** One Linux job measured 7,752 bytes in the local-light test during parallel execution. [The revised probe](../tests/Mantis.Tests/LocalLightTests.cs) warms all paths, uses a dedicated thread and keeps the zero-byte limit. The 389-test suite on that revision passed three consecutive runs in an isolated tree.

## Development SDK 0.4.0-dev.9

The Linux Release build and 389 tests passed. The release checklist remains at 46 of 52. Six of 75 high-end 3D checks have evidence.

- **GFX-04.** [Point and spot lights](local-lights.md) share a depth atlas. [Sixteen 193 × 129 frame pairs](../tests/local-lights-smoke.py) matched exactly between software Vulkan and WebGL. All 192 analytical probes per renderer agreed to the nearest RGB level. Both hosts released the atlas twice. The GPU still submits the full caster list per face. Tiled culling and larger light budgets remain open.
- **[Lamplighter](https://fresh-star-6209.yeet.page/).** The [browser test](../tests/lamplighter-smoke.py) compared four lighting combinations with CPU snapshots at ticks 0, 240, 480 and 720. It measured seven, six, one and zero local shadow faces. The 960-tick native loop closed on the same pixels.
- **Release evidence.** The normalized dev.8 tool passed isolated install, game edit, web and desktop export. All 14 checks passed for each of [HDR](https://github.com/TorstenDittmann/mantis/pull/5/checks) and [reproducibility tools](https://github.com/TorstenDittmann/mantis/pull/6/checks). The reference check on Linux CI still uses software Vulkan.

## Release evidence tools

These tools cover parts of ART-08, REL-06 and REL-07. The release checklist still has six open items.

- The [desktop reference tool](hardware-references.md) captured Clerestory twice at tick 480 under software Vulkan. All 230,400 RGBA pixels matched exactly at 640 × 360. The tool recorded 7,880,704 attachment bytes for each frame and classified llvmpipe as software. The [four test groups](../tests/hardware-reference.py) cover differences, receipt consistency and the review record. Hardware review remains open.
- Two clean [0.4.0-dev.8 builds](https://github.com/TorstenDittmann/mantis/commit/73f53f5a88c1daafefbfb6c0c4b30db8f8a71fe3) differed only in ZIP timestamps. [Normalizing the unsigned packages](reproducibility.md#produce-a-normalized-sdk-for-distribution) produced one SHA-256, `79160369c85e5365c832fabab64fe7ddb2731818ee8456c8ecaba7ecfac60cdf`. All [nine package comparison tests](../tests/reproducibility.py) passed. An approved candidate tag is still needed to repeat this for release.

## Development SDK 0.4.0-dev.8

The Linux Release build and 379 tests passed. The release checklist remains at 46 of 52. Five of 75 high-end 3D checks have evidence.

- **GFX-03.** [HDR rendering](hdr.md) keeps lit colors and transparency linear through the world pass. The [reference comparison](../tests/hdr-smoke.py) checked 40 frames at 320 × 192 on software Vulkan and WebGL. Both used RGBA16F at one and four samples. WebGL also ran with float extensions hidden. The largest error was 1/255. HUD bytes stayed identical through exposure changes. Native allocation fallback and physical GPUs still need device testing.
- **[Clerestory](https://stupid-cloud-0bf1.yeet.page/).** The [film](../samples/Clerestory) returns to the same native image after 960 ticks. The [browser check](../tests/clerestory-smoke.py) verified the two-stop exposure change, color detail in the panes and dark shelves. MCP at tick 480 reported eight materials, 18 draws, 216,311 submitted triangles and 38,016 uploaded bytes in the 640 × 360 review profile. The lamp pools and colored light on the floor are painted into the emission map.
- **NET-06.** All 14 [branch and PR jobs](https://github.com/TorstenDittmann/mantis/pull/4/checks) passed, including the managed private network deployment.

## Managed multiplayer deployment

The release checklist now has 46 of 52 checks verified. High-end 3D remains at four of 75.

- **NET-06.** [PrivateRelay](../samples/PrivateRelay) deployed the authority and players in separate containers on an internal Docker network. Rejected credentials and malformed commands left zero accepted inputs and a zero score. The two-tick queue filled exactly, an over-budget session closed, and one pending input was discarded at disconnect. After rotation the retired leaf was denied and the new player scored one point. The [deployment regression](../tests/private-relay-smoke.py) uses a local Docker daemon and no published ports. The [loopback regression](../tests/secure-relay-smoke.py) also passed. This evidence covers managed clients on one private host.
- **REL-07.** Both clean packages for [7f4fb3c](https://github.com/TorstenDittmann/mantis/commit/7f4fb3c7cd1a7a1cdb6751f06d3f3d32aad3e403) contained identical payloads. ZIP timestamps differed. The first package passed the isolated install, game edit, web and desktop export checks. All 14 [branch and PR jobs](https://github.com/TorstenDittmann/mantis/pull/3/checks) passed. No production tag was created.

## Development SDK 0.4.0-dev.7

The Linux Release build and 367 tests passed. The release checklist remains at 45 of 52. Four of the 75 high-end 3D checks have evidence.

- **GFX-02.** [Metallic-roughness materials](materials.md) support color, normal, occlusion, roughness, metallic and emission inputs. The [software rendering comparison](../tests/pbr-smoke.py) checked every RGB channel of 327,680 pixels across two lights and both backends. The maximum difference from the independent double-precision reference was 1/255. The [frame graph fixture](../tests/framegraph-smoke.py) passed again on all 56 frames. Apple hardware remains unqualified.
- **[Foundry](https://fresh-cat-7217.yeet.page/).** The [browser check](../tests/foundry-smoke.py) verified a 720-tick replay, one fixed camera, light moving across nine specimens and the CPU material report. The native first and last frames were byte-identical. Copper has a stationary emissive fill. Environment lighting remains open.
- **REL-07.** Two clean SDK builds of [3c9f46c](https://github.com/TorstenDittmann/mantis/commit/3c9f46c54c34233efb2f49affd0fbfaf14bf8255) had identical uncompressed content. Only ZIP timestamps differed. The installed development tool exported desktop and web builds with their notices. The [branch and pull request checks](https://github.com/TorstenDittmann/mantis/pull/2/checks) all passed. Candidate tagging and stable release approval remain open.

## Development SDK 0.4.0-dev.6

The Linux Release build and 357 unit tests passed. Graphics checks used software Vulkan and Chromium WebGL 2. The release checklist remains at 45 of 52, and three of the 75 high-end 3D checks now have evidence.

- **GFX-01.** The [render graph](render-graph.md) drives both backends. The [frame fixture](../tests/framegraph-smoke.py) checked seven pixel locations on 56 frames at 1× and 4× sampling, including resize, target release, transparent depth and a HUD unaffected by the world tint. The [scheduler tests](../tests/Mantis.Tests/RenderGraphTests.cs) cover all 16 scene combinations, missing inputs and cycles.
- **PROD-01.** [Two nested door instances](../tests/Mantis.Tests/PrefabTests.cs) picked up one shared handle edit, preserved their local colors and retained the last working output after a cycle. [Prefab source files](prefabs.md) currently place static meshes and sprites.
- **PROD-02.** [MCP profiling](../tests/commands-smoke.py) reproduced the recorded Outpost door opening at tick 69 with one measured frame and with three. SDL reports GPU times as unavailable. [WebGL timer tests](../tests/gpu-timer.mjs) cover delayed results and query cleanup.
- **[Glasshouse](https://brilliant-wind-c995.yeet.page/).** The [control-free film](../samples/Glasshouse) closes its loop at tick 960. The [browser regression](../tests/glasshouse-smoke.py) checks two pinned frames and live playback against the CPU replay. At [tick 480](https://brilliant-wind-c995.yeet.page/?tick=480&quality=review&profile=1), the native 640 × 360 review frame submitted 17 draws and 334,929 triangles, including 147,968 shadow triangles and a single post-processing triangle.

## Development SDK 0.4.0-dev.5

The Release build and 311 unit tests passed on Linux. The local tool package includes the optional transport source. Command game recordings retain the existing format when no text is entered.

- **ART-07.** [Render profiles](render-profiling.md) expose simulation, scene, submission and pass timings through MCP, the desktop benchmark and browser exports. Both hosts opened the Outpost door at tick 69. Software WebGL returned timer results at one sample for review and standard and four for cinematic. SDL keeps queue waits separate and labels hardware timestamps unavailable.
- **PLAY-08.** The [Harbor watch regression](../tests/playability-smoke.py) exercised keyboard-only and controller-only menus, pause, restart, a Unicode name, resize and controller loss while firing. The Linux run used Xvfb and virtual controllers. The browser used Chromium with software WebGL at device scale 2. Physical devices remain under PLAY-10.
- **WORLD-08.** The [three visibility probes](visibility.md) saw 0, 0 and 2 groups before a wall edit and 1, 2 and 3 afterwards. All three full-detail casters remained in the light draw list. Tests cover a narrow opening, transparent cells, negative coordinates, near clipping and evicted chunks.
- **WORLD-09.** Both [Floodwall routes](world-budgets.md#software-results) passed resource and timing limits in strict mode after concurrent builds stopped. The 3,072 m run recorded 12,513 cell writes. Steady frames uploaded zero bytes. Recheck the timing under an isolated software renderer when changing streaming or GPU buffers.
- **PLAY-09.** The [published Starfall build](https://cool-dog-128c.yeet.page/?view=2d) restored the exact docked flight state after a reload and resumed on Space. The [recorded win](https://cool-dog-128c.yeet.page/?view=3d&tick=1290) remained isolated from the live save.
- **NET-07.** A [macOS run](https://github.com/TorstenDittmann/mantis/actions/runs/50108668485/job/154499426430) reported 7,136 unexpected bytes while the same revision passed on another macOS runner. A first-rejoin warmup on a dedicated worker passed three focused Linux runs, but the same 7,136 bytes appeared on [Linux in the full suite](https://github.com/TorstenDittmann/mantis/actions/runs/50109348510/job/154501810863). The [soak test](../tests/Mantis.Tests/NetworkSoakTests.cs) now runs in isolation with a full 180,000-tick warmup and an equally long measured run. Two full Linux suites each passed all 311 tests and recorded zero steady-state allocations. The zero-allocation assertion is unchanged.
- **NET-06.** The optional [TLS transport](transport.md) runs independently of the browser and game assemblies. No unauthorized or invalid request entered the authority queue during the loopback test. Four accepted commands scored four points. Verify deployment, certificate rotation and reconnection under realistic network conditions before closing NET-06.
- **REL-07.** [Rebuild checks](reproducibility.md) on revision [981c81a](https://github.com/TorstenDittmann/mantis/commit/981c81a8a9befdd28fc8d1e8923c9539eda58eea) found the same 112 uncompressed files in two isolated packages. Only ZIP timestamps differed. This SDK also removes the platform-specific benchmark executable from the tool package. The [dev.5 rebuild](https://github.com/TorstenDittmann/mantis/commit/000dd571868d8617f23a1016f484046f12c9e248) reproduced all 120 files with only ZIP timestamp differences. Repeat from a candidate tag before qualification.
- **DEV-09.** Five measured trials on that revision gave medians of 36.13 s for a new game build and replay, 11.29 s with no changes, 22.62 s after a C# edit and 437 ms for late inspection. The shared worker exceeded the variability limit for cached asset preparation. Keep these observations out of fixed-runner baseline comparisons.

## High-end 3D roadmap

The [high-end 3D plan](roadmap.md#high-end-3d) adds 75 open checks across five tracks. Release criteria remain in checklists 01–06. Start the graphics work with the [courtyard doorway](roadmap/11-showcases.md#the-courtyard) and capture one material under two sun directions for `GFX-02`. All quality targets await hardware measurements. The roadmap totals and local links passed `python3 tools/roadmap.py --check`.

## Development SDK 0.4.0-dev.4

The local Release build and all 286 tests passed. The new controller regressions used virtual devices. Qualification on physical hardware remains open.

- **DEV-09 and DEV-10.** [Historical fixtures](compatibility.md) cover the original gate, both project input formats, segment archives, MCP negotiation and unsupported-version diagnostics. `python3 tests/compatibility-smoke.py` rebuilt old game sources unchanged. The [edit-loop benchmark](iteration.md) validates each timed result. A dedicated repeatable performance baseline remains open.
- **PLAY-07 and PLAY-09.** [Remapping](bindings.md) covers conflicting assignments, persistent changes and resets. Native and browser command tests replayed the same original trace. `python3 tests/game-loop-smoke.py` verified Starfall victory at 1290, defeat at 1834 and resumed victory at 1350, plus a cold profile upgrade without modifying live saves.
- **WORLD-06 and WORLD-07.** The [district traversal](../tests/Mantis.Tests/VoxelEditTests.cs) restored boundary edits and reproduced the same hash with reversed load order. [Contact tests](physics.md#verify-a-change) cover stairs, moving boxes, elevator reversals, ramp boundaries and headroom. The Chromium export matched the CPU recording on all 61 snapshots.
- **NET-05.** `python3 tests/relay-smoke.py` restarted one client, rejected an old command and matched the final hash in both clients, the authority, a C# replay and an independent Python implementation. [Relay](../samples/Relay) remains local to the machine.
- **NET-07.** The [50-minute stress test](../tests/Mantis.Tests/NetworkSoakTests.cs) survived 17 rejoins and over a million rejected commands. Both queues drained and replay matched the authority. `python3 tests/project-web-smoke.py` loaded the static export, switched Chromium offline and finished a recorded rescue under live control without a multiplayer server.
- **REL-05.** `python3 tests/sdk-upgrade.py artifacts/packages` upgraded a Linux game from 0.4.0-dev.1. A forced first-build interruption preserved the prior SDK hint. The next run refused a stale host, repaired a damaged generated file, and matched all 211 frames. The [upgrade guide](upgrades.md) covers replay comparison and recovery.

## Project coordination in 0.4.0-dev.3

[e12aeb1](https://github.com/TorstenDittmann/mantis/commit/e12aeb163ca4106daeab462c42e41e2e1a4af220) · [Headless and packaging](https://github.com/TorstenDittmann/mantis/actions/runs/50098871294) · [Rendering](https://github.com/TorstenDittmann/mantis/actions/runs/50098871210) · All five jobs passed.

**DEV-08.** Project MCP sessions accept [cancellation notifications](agents.md#cancel-a-project-build). Builds for the same game now share a lock. Each run has its own staging directory. On Linux, `python3 tests/agent-cancel-smoke.py` cancelled a real compile, checked the process group for surviving workers and verified that the previous recording stayed intact. Two agents then completed 211-frame traces for seeds 31 and 47 with no mixed frames or partial files. All 254 Release tests passed locally. The child-process probe uses Linux `/proc`. Native hosts already running may finish after cancellation.

## Development SDK 0.4.0-dev.2

[009e4e5](https://github.com/TorstenDittmann/mantis/commit/009e4e5cd0f665e0b524b2f996c7d1eee1647916) · [Headless and packaging](https://github.com/TorstenDittmann/mantis/actions/runs/50097398861) · [Rendering](https://github.com/TorstenDittmann/mantis/actions/runs/50097398765) · All five jobs passed.

- **DEV-07.** `python3 tests/agent-iteration-smoke.py` kept a single MCP connection open. A deliberately missing symbol reported CS0103 with the correct file, line and column. Inspection still returned the previous result while the game was broken. After repair the first change was a rescue at tick 15. The original trace stayed byte-identical.
- **ART-06.** The [Pelagic film](https://quick-cat-48e8.yeet.page/) ([source](../samples/Pelagic)) completed a 1,440-tick loop with six wingbeats. `python3 tests/pelagic-smoke.py` compared the same three poses under Mesa Lavapipe and Chromium SwiftShader. The maximum per-channel RMS differences after 4×4 tile averaging were 2.41, 2.38 and 2.15 out of 255 at ticks 0, 60 and 120. Rewind and a fresh native capture passed. These measurements describe image agreement on software renderers.
- **ART-02 through ART-05.** [Asset preparation](preparation.md) validates and packs source files. [Skinning](animation.md) adds clips, blending, rig-space bounds and reusable vertex buffers. The imported manta has 7,978 vertices, 12,878 triangles and two four-second clips. Body motion and camera poses use the same simulation clock.
- **NET-01 through NET-04.** [Network tests](../tests/Mantis.Tests/NetworkSessionTests.cs) cover a simulated two-player session with packet loss and reconnect plus an actual loopback exchange. A full deployed transport and separate-process recovery remain open.
- **Verification.** All 250 tests passed with `dotnet test -c Release --no-build` after a [Release build](testing.md#correctness). Use `python3 tests/geometry-smoke.py` for real buffer lifecycle and `python3 tests/pelagic-smoke.py` for cross-host pose checks. See the [graphics prerequisites](../tests/native-ci.md).

## Standalone development package

[dc6743c](https://github.com/TorstenDittmann/mantis/commit/dc6743cb51a855c8c7fc37b94e253d6f18d100b2) · REL-01 through REL-04

The development tool bundled the SDK, host templates and required runtime sources. A clean installation created and edited a new project, rebuilt its generated SDK and exported desktop and browser builds. All 218 tests and five CI jobs passed at this revision. [Headless results](https://github.com/TorstenDittmann/mantis/actions/runs/50092144027) · [Rendering results](https://github.com/TorstenDittmann/mantis/actions/runs/50092143909)

## Continuous input, streamed geometry and Outpost

[8596202](https://github.com/TorstenDittmann/mantis/commit/859620213398be63891d42d9552bb26033e3a5a0) · DEV-03 through DEV-06, PLAY-02 through PLAY-06, WORLD-02 through WORLD-05

[Outpost](../samples/Outpost) exercises movement, interaction, editable ice, a jump and extraction. A CPU-only recording verified an hour of commands, including a quiet object's last change at tick 240 when inspected at tick 215,999. The first graphics CI run failed to build a temporary probe. The following revision pinned SDK selection and reran both backends successfully.

## Handoff format

Use a short entry containing the affected checklist IDs, the change and why it matters, a reproducible verification command and its result, any remaining failures and the next action. Link a commit or CI run when available. For hardware claims, link the [candidate record](roadmap/06-release.md#candidate-record). Never mark a missing external result as passed.
