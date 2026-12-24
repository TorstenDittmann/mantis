# Maintainer guide

Use this guide when changing the engine. For game authors, start with [projects](projects.md). For MCP client setup, use [agents](agents.md). For the current plan, read the [roadmap](https://github.com/users/TorstenDittmann/projects/2) and [handoff](progress.md).

## Find the owning code

| Area | First files to read | Responsibility |
| --- | --- | --- |
| Simulation | [Simulation](../src/Mantis.Core/Simulation.cs), [FixedClock](../src/Mantis.Core/FixedClock.cs), [Replay](../src/Mantis.Core/Replay.cs) | Tick and event lifecycle, pacing, ordered inputs |
| Project API | [Game](../src/Mantis.Game/Game.cs), [PlayerCommand](../src/Mantis.Game/PlayerCommand.cs), [GameSession](../src/Mantis.Game/GameSession.cs) | Reset, replay, live takeover, seeking and snapshots |
| CPU runs | [GameRunner](../src/Mantis.Headless/GameRunner.cs), [TraceArchive](../src/Mantis.Game/TraceArchive.cs), [TraceWriter](../src/Mantis.Headless/TraceWriter.cs) | Verification, assertions, stop conditions, recordings |
| Development tools | [Command](../src/Mantis.Cli/Command.cs), [GameProject](../src/Mantis.Cli/Projects/GameProject.cs), [AgentTools](../src/Mantis.Cli/Agent/AgentTools.cs) | CLI dispatch, trusted project builds, MCP schema and artifact paths |
| Build coordination | [Project inbox](../src/Mantis.Cli/Agent/ProjectInbox.cs), [project lock](../src/Mantis.Cli/Projects/ProjectLease.cs), [child processes](../src/Mantis.Cli/Hosts.cs) | Request ordering and cancellation, shared output protection, process cleanup |
| Publishing | [Hosts](../src/Mantis.Cli/Hosts.cs), [InstalledSdk](../src/Mantis.Cli/Projects/InstalledSdk.cs), [ReviewPage](../src/Mantis.Cli/Review/ReviewPage.cs) | Native and web bundles, SDK staging, pinned comparisons |
| Game hosts | [Headless](../templates/hosts/headless/Program.cs), [desktop](../templates/hosts/desktop/Program.cs), [browser](../templates/hosts/web/Program.cs) | The launch code used for a game created with `mantis new` |
| Rendering | [Render graph](../src/Mantis.Rendering/RenderGraph.cs), [Scene](../src/Mantis.Rendering/Scene.cs), [native host](../src/Mantis.Native/NativeHost.cs), [platform layer](../src/Mantis.Platform/README.md), [GpuHost](../src/Mantis.Graphics/GpuHost.cs), [WebRenderer](../src/Mantis.Web/WebRenderer.cs), [browser WebGPU](../src/Mantis.Gpu/Browser/gpu.js) | Shared draw lists, backend buffers, lighting, readback |
| Asset pipeline | [Prefabs](prefabs.md), [Preparation](../src/Mantis.Cli/Projects/AssetPrep.cs), [Assets](../src/Mantis.Game/Assets.cs), [GLB](../src/Mantis.Game/Assets.Glb.cs), [rigs](../src/Mantis.Game/Assets.Rig.cs) | Offline preparation, runtime manifest and resource validation |
| Animation | [Skinning](../src/Mantis.Rendering/Skinning.cs), [clips](../src/Mantis.Rendering/MotionClip.cs), [animator](../src/Mantis.Rendering/Animator.cs), [motion matching](../src/Mantis.Rendering/MotionMatcher.cs), [full-body IK](../src/Mantis.Rendering/BodyIk.cs), [foot placement](../src/Mantis.Rendering/FootPlanter.cs), [retargeting](../src/Mantis.Rendering/Retargeter.cs), [morph targets](../src/Mantis.Rendering/MorphTarget.cs), [faces](../src/Mantis.Rendering/Faces/Face.cs), [root motion](../src/Mantis.Rendering/RootMotion.cs), [Pelagic](../samples/Pelagic), [Drillyard](../samples/Drillyard) | Pose sampling, blending, state machines, blend spaces, layers, foot sliding, deformation, bounds |
| World and physics | [Physics3D](../src/Mantis.Core/Physics3D.cs), [rigid bodies](../src/Mantis.Core/RigidWorld.cs), [joints](../src/Mantis.Core/RigidJoints.cs), [bodies on terrain](../src/Mantis.Core/GroundCollision.cs), [meshes](../src/Mantis.Core/MeshCollision.cs), [queries](../src/Mantis.Core/RigidQueries.cs), [triggers](../src/Mantis.Core/RigidTriggers.cs), [CharacterMotor](../src/Mantis.Core/CharacterMotor.cs), [traversal](../src/Mantis.Core/Traversal.cs), [world](../src/Mantis.Core/VoxelWorld.cs), [stream](../src/Mantis.Core/VoxelStream.cs) | Contacts, movement, mutable chunks and publication |
| Game AI | [BehaviorTree](../src/Mantis.Core/BehaviorTree.cs), [Perception](../src/Mantis.Core/Perception.cs), [SoundRooms](../src/Mantis.Core/SoundRooms.cs), [Watchpost](../samples/Watchpost) | Behavior trees, sight and hearing, target memory and decision traces |
| Navigation | [NavMesh](../src/Mantis.Core/NavMesh.cs), [cells](../src/Mantis.Core/NavMeshCells.cs), [paths](../src/Mantis.Core/NavMeshPaths.cs), [links](../src/Mantis.Core/NavMeshLinks.cs), [NavCrowd](../src/Mantis.Core/NavCrowd.cs), [agents on links](../src/Mantis.Core/NavCrowdLinks.cs), [resting bodies](../src/Mantis.Core/RigidObstacles.cs), [Shortcut](../samples/Shortcut) | Walkable surfaces, tile updates, obstacles, shortest paths, jumps, climbs and drops, and crowd avoidance |
| Generated levels | [Rules and reports](../src/Mantis.Core/LevelRules.cs), [reachability](../src/Mantis.Core/LevelGraph.cs), [dungeons](../src/Mantis.Core/DungeonBuilder.cs), [their boxes](../src/Mantis.Core/DungeonShell.cs), [towns](../src/Mantis.Core/TownBuilder.cs), [tiles](../src/Mantis.Core/PieceSolver.cs), [Castellan](../samples/Castellan) | Rooms, streets and fitting tiles from a seed |
| Street traffic | [RoadMap](../src/Mantis.Core/RoadMap.cs), [Traffic](../src/Mantis.Core/Traffic.cs), [StreetCrowd](../src/Mantis.Core/StreetCrowd.cs), [Crosstown](../samples/Crosstown) | Lanes, turns, signals and crossings, vehicles that keep their distance and people who wait at the kerb |
| Terrain | [Terrain](../src/Mantis.Core/Terrain.cs), [noise](../src/Mantis.Core/TerrainNoise.cs), [edits](../src/Mantis.Core/TerrainEdits.cs), [rays and triangle walks](../src/Mantis.Core/TerrainQueries.cs), [character contact](../src/Mantis.Core/TerrainFooting.cs), [navigation patches](../src/Mantis.Core/TerrainPatch.cs), [roads and riverbeds](../src/Mantis.Core/TerrainPath.cs), [materials](../src/Mantis.Core/TerrainMaterials.cs), [scattering](../src/Mantis.Core/TerrainScatter.cs), [placed plants](../src/Mantis.Core/PlacedPlants.cs), [foliage](../src/Mantis.Rendering/TerrainFoliage.cs), [meshes](../src/Mantis.Rendering/TerrainGeometry.cs), [Ridgeway](../samples/Ridgeway) | Seeded tiles, streaming, edits, contacts, matched detail levels, blended materials and foliage |
| Water | [Water](../src/Mantis.Core/Water.cs), [waves](../src/Mantis.Core/WaterWaves.cs), [seabed](../src/Mantis.Core/WaterBed.cs), [rivers](../src/Mantis.Core/River.cs), [ripples](../src/Mantis.Core/WaterRipples.cs), [buoyancy](../src/Mantis.Core/Buoyancy.cs), [waterfalls](../src/Mantis.Core/Waterfall.cs), [flooded hulls](../src/Mantis.Core/FloodedHull.cs), [swimming](../src/Mantis.Core/Swimmer.cs), [drawing](../src/Mantis.Rendering/Waters/WaterGeometry.cs), [Tidewater](../samples/Tidewater) | Waves, tides, currents and wakes shared by floating bodies and the drawn surface |
| Multiplayer | [Online play](online.md), [Deployment](../samples/PrivateRelay), [TLS](transport.md), [Commands](../src/Mantis.Game/NetworkCommand.cs), [sessions](../src/Mantis.Game/NetworkSession.cs) | Packet validation, authority, client prediction and reconciliation |

## Reproduce a tick before editing

From the root in a POSIX shell with .NET 11, run this after the [initial build](../AGENTS.md#first-run). All commands in this walkthrough are CPU-only. For PowerShell, set `$cli = "src/Mantis.Cli/bin/Release/net11.0/mantis.dll"` and `$work = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()))).FullName`.

```sh
cli=src/Mantis.Cli/bin/Release/net11.0/mantis.dll
work=$(mktemp -d)
dotnet "$cli" run --project samples/Outpost --verify --expect-complete --save "$work/before.json"
dotnet "$cli" inspect "$work/before.json" door --tick 69
dotnet "$cli" step --from "$work/before.json" --tick 188 --by 37
```

Expect `fields.open=true` and `input.pressed=["interact"]` at tick 69. The step returns `collected` at 189 and `jumped` at 225 with `state.player.grounded=false`. Keep the same project, seed, inputs and tick range after your edit. Rebuild the CLI when changing engine code. If editing the default replay itself, supply the same standalone input array via `--replay FILE` to both runs. The output of `--save` is a full trace.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet "$cli" run --project samples/Outpost --verify --expect-complete --save "$work/after.json"
dotnet "$cli" compare "$work/before.json" "$work/after.json"
```

Compare exits 0 for matching behavior, 1 for a difference, 2 for an invalid invocation or unreadable input. A difference is actionable evidence. Inspect the first changed input, state field or event and write a regression for the intended result. A verified run checks repeatability within one build. A comparison checks behavior across builds. Neither detects a value omitted from `State`.

## SDK releases

Use the [release guide](releases.md) to validate version tags, rehearse the build or publish a GitHub Release. For workflow changes run `dotnet run tests/release.cs` on Linux with Bash. A new matching version tag can publish the SDK automatically.

## Developer beta

[Beta checklist](beta.md) · [Packaged first session](beta-start.md) · [Compatibility](beta-compatibility.md)

Use a full Git history including dev.20, .NET 11 and the [visual test dependencies](testing.md) for the complete trial. Run from the root on Linux with a fresh destination. The rebuild reads committed files from the named revision. Make changes before producing the candidate.

```sh
dotnet run tools/reproduce_sdk.cs -- HEAD artifacts/beta-rebuild --emit-release
dotnet run tools/beta_kit.cs -- artifacts/beta-rebuild artifacts/kits
(cd artifacts/kits && sha256sum -c *.zip.sha256 && unzip -q *.zip)
(cd artifacts/kits/Mantis-*/ && sha256sum -c SHA256SUMS)
dotnet run tests/sdk-smoke.cs -- artifacts/beta-rebuild/release --web --desktop
dotnet run tests/agent-iteration-smoke.cs -- --package artifacts/kits/Mantis-*/packages/*.nupkg --out artifacts/beta-session
dotnet run tests/sdk-upgrade.cs -- artifacts/beta-rebuild/release --previous 0.4.0-dev.20
```

Set CHROMIUM_PATH if Playwright does not manage the browser. Keep the session report, review and independent tester feedback with the candidate record. The agent trial measures setup from the first doctor call through check and the first verified run. Its warm edit measurement covers the repaired run request. Use the separate [iteration benchmark](iteration.md) for comparable timings. Keep publishing and version tags separate from verification.

## Select tests by change

Use the smallest relevant C# test while iterating, for example `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~AssetRigTests`. Then use the Release solution commands in [AGENTS.md](../AGENTS.md). Test scripts use the built Release CLI. Run them from the root as in CI.

| If you change | Additional checks |
| --- | --- |
| CLI, project scaffolding, output formats | `dotnet run tests/project-smoke.cs` and `dotnet run tests/examples-smoke.cs` |
| Older traces and generated projects | `dotnet run tests/compatibility-smoke.cs` and the [source and trace matrix](compatibility.md) |
| Physics, traversal or streaming | [Contact regressions](physics.md#verify-a-change), `dotnet run tests/physics-web-smoke.cs`, `dotnet run tests/rigid-stress-web-smoke.cs` and [district replay](../tests/Mantis.Tests/VoxelEditTests.cs) |
| Behavior trees or perception | [AI guide](ai.md), `BehaviorTests`, `SoundRoomsTests` and the Watchpost block of `dotnet run tests/examples-smoke.cs` |
| Breakable structures | [Structure guide](structures.md), `StructureTests`, `RigidChangeTests`, the Keystone block of `dotnet run tests/examples-smoke.cs` and `dotnet run tests/keystone-smoke.cs` |
| Cutting and breaking solids | [Cutting guide](cutting.md), `BreakablesTests`, `StructureTests` and `dotnet run tests/cutting-smoke.cs` for the same bits in the browser |
| Vehicles | [Vehicle guide](physics.md#drive-a-vehicle), `VehicleTests`, the Overland block of `dotnet run tests/examples-smoke.cs` and `dotnet run tests/overland-smoke.cs` |
| The Bridge Wakes or Spanbreaker | `dotnet run tests/bridge-wakes.cs` and `dotnet run tests/spanbreaker-smoke.cs`. The race compiles the film's source. |
| Hush | `dotnet run tests/hush-smoke.cs`, `dotnet run samples/Hush/Art/looks.cs` and `dotnet run samples/Hush/Art/pilot.cs -- all 16` |
| Navigation meshes or crowds | [Navigation guide](navigation.md), `NavMeshTests`, `NavLinkTests`, the Shortcut block of `dotnet run tests/examples-smoke.cs` and `dotnet run tests/physics-web-smoke.cs` |
| Generated levels | [Level guide](levels.md), `LevelTests` and `dotnet run tests/levels-smoke.cs` for the same levels in the browser, and `dotnet run tests/castellan-smoke.cs`. `SeedsKeepTheirLevels` fails when a seed gives another level, because games save seeds. |
| Street traffic | [Traffic guide](traffic.md), `TrafficTests`, the Crosstown block of `dotnet run tests/examples-smoke.cs` and `dotnet run tests/crosstown-smoke.cs` |
| Heightmap terrain | [Terrain guide](terrain.md), `TerrainTests`, `TerrainGeometryTests`, `NavMeshTests`, `RigidTerrainTests`, `dotnet run tests/terrain-smoke.cs`, `TerrainMaterialTests`, `dotnet run tests/ground-smoke.cs`, `TerrainFoliageTests`, `dotnet run tests/foliage-smoke.cs`, `dotnet run tests/pop-in-smoke.cs` and the Ridgeway block of `dotnet run tests/examples-smoke.cs` |
| Water and buoyancy | [Water guide](water.md), `WaterTests`, `WaterFlowTests`, `WaterGeometryTests`, `RigidStressTests`, `dotnet run tests/water-smoke.cs`, `dotnet run tests/flood-smoke.cs` and the Tidewater block of `dotnet run tests/examples-smoke.cs`. After editing the GLSL in `Waters`, run `dotnet run tools/particle-shaders.cs` and commit the new `.surface.gz` files. A change to `lit.vert` or `lit.frag` also needs it. |
| Network protocol and sessions | `dotnet run tests/relay-smoke.cs`, [mutual TLS](transport.md) with `dotnet run tests/secure-relay-smoke.cs`, [loss and overload test](../tests/Mantis.Tests/NetworkSoakTests.cs) and `dotnet run tests/project-web-smoke.cs` for offline takeover |
| Agent tools, replay, checkpoints | `dotnet run tests/agent-cancel-smoke.cs` on Linux, `dotnet run tests/agent-iteration-smoke.cs`, `dotnet run tests/commands-smoke.cs` and `dotnet run tests/trace-soak.cs`. Run `dotnet run tests/sequence-smoke.cs` for native sequence changes. |
| Browser permission fallbacks | [Embedded player and device checks](playability.md#check-an-embedded-player), `dotnet run tests/project-web-smoke.cs` for audio activation, `dotnet run tests/loops-web-smoke.cs` for looping sounds, `dotnet run tests/cloister-smoke.cs` for streaming, occlusion, room acoustics and underruns and `dotnet run tests/command-web-smoke.cs -- artifacts/outpost-site` for sandboxed pointer and controller input. Re-export Outpost before testing a player change. |
| The Courtyard sample or the systems its route joins | [The Courtyard](../samples/Courtyard/README.md), `dotnet run tests/courtyard-smoke.cs -- --headless` for climbing, cameras and events, and `dotnet run tests/courtyard-smoke.cs` for rain against dry stone on the desktop and in Chromium. |
| The After the Rain sample, wet reflections or shadowed local lights | [After the Rain](../samples/AfterTheRain/README.md), `dotnet run tests/after-rain-smoke.cs -- --headless` for the walk and its weather, and `dotnet run tests/after-rain-smoke.cs` for moving reflections, the offscreen fallback, wet against dry stone, mist and a shadow handover on the desktop and in Chromium. |
| The Ridgeway sample, or seasons on terrain | [Ridgeway](../samples/Ridgeway/README.md) and `dotnet run tests/ridgeway-smoke.cs`, which checks its calendar headless and one picture of each season on the desktop and in Chromium. |
| The Wilderness sample, or streamed terrain with forest | [The Wilderness](../samples/Wilderness/README.md), `dotnet run tests/wilderness-smoke.cs -- --headless` for the walk, the streaming budget and the return of the trailhead, and `dotnet run tests/wilderness-smoke.cs` for a tile that loads in view and two bookmarks on the desktop and in Chromium. |
| The Storm sample, or buoyancy together with breakable structures | [The Storm](../samples/Storm/README.md), `dotnet run -c Release tests/storm-smoke.cs -- --headless` for the trip, the repeated strike and a wreck, and `dotnet run -c Release tests/storm-smoke.cs` for two pictures and the trip in Chromium. After a change to its helm or physics, record `Helm.cs` again. |
| Showcase route regressions | [Route checks](route-checks.md), `dotnet run tests/route-check.cs` and, with Lavapipe or a GPU, `dotnet run tests/route-check-smoke.cs`. Run `dotnet run tests/sequence-smoke.cs` too for sequence changes. |
| Fixed-frame comparisons and SDK reproducibility | [Device captures](hardware-references.md), `dotnet run tests/hardware-reference.cs`, [clean rebuilds](reproducibility.md) and `dotnet run tests/reproducibility.cs`. Keep diagnostic output separate from hardware decisions. |
| SDK bundling or host templates | `dotnet pack src/Mantis.Cli -c Release --no-build -o artifacts/packages` then `dotnet run tests/sdk-smoke.cs -- artifacts/packages --desktop --web`. For a version bump pass the matching `--version` and update the test default. [Package comparison](reproducibility.md) checks clean rebuilds from Git. [Upgrade coverage](upgrades.md) uses `dotnet run tests/sdk-upgrade.cs -- artifacts/packages` with Git history available. |
| Input, audio, saves or HUD | `dotnet run tests/playability-smoke.cs`, `dotnet run tests/command-native-smoke.cs`, `dotnet run tests/profile-smoke.cs`, `dotnet run tests/game-loop-smoke.cs` and the [browser workflow](testing.md#visual-checks-without-hardware-acceleration) |
| Crash reports or errors on the audio thread | [Crash reports](crash-reports.md), `CrashReportTests` and `dotnet run tests/crash-smoke.cs` |
| Full-body IK, foot placement or ladder holds | `BodyIkTests` and `dotnet run tests/scramble-smoke.cs` for slip, ground gaps, contact errors and joint continuity on stairs, a ramp, rubble, a ladder and a two-handed wheel |
| Physics queries, triggers, layers or shapes | [Query guide](physics.md#ask-the-world), `RigidQueryTests`, `RigidShapeTests`, `RigidTriggerTests`, `RigidHeldTests`, `dotnet run tests/rigid-stress-web-smoke.cs` for the same events and answers in the browser and `dotnet run tests/gauntlet-smoke.cs` for the trap corridor |
| Ragdolls, ball joints or joint drives | `RagdollTests`, `RigidBallTests` and `dotnet run tests/tumble-smoke.cs` for stair falls, interrupted recovery and collider authority. Add `-- --web` to compare every tick's physics digest in the browser. |
| Retargeting or root motion | `RetargetTests`, `AnimatorTests` |
| Motion matching | `MotionMatchingTests` and `dotnet run tests/drillyard-smoke.cs` for foot sliding, joint jolts, search cost and memory against blending and trimmed clips |
| Animation state machines, blend spaces or layers | `AnimatorTests`, `dotnet run tests/drillyard-smoke.cs` for foot sliding, transition continuity and seeks into fades, and `dotnet run tests/examples-smoke.cs` |
| Morph targets, expressions or dialogue mouths | `MorphTests`, `FaceTests`, `AssetRigTests`, `dotnet run tests/footlight-smoke.cs` and `dotnet run tests/skinning-smoke.cs` |
| Rendering, rigs or shaders | `dotnet run tests/geometry-smoke.cs`, `dotnet run tests/skinning-smoke.cs`, `GpuSkinningTests`, `dotnet run tests/pelagic-smoke.cs`, `dotnet run tests/native-smoke.cs`. Follow [shader regeneration](../src/Mantis.Native/README.md#shaders) for native shader edits. |
| Browser or review links | `dotnet run tests/web-smoke.cs` and `dotnet run tests/project-web-smoke.cs`. Check a pinned tick and take over an actual exported run. |
| Metallic-roughness materials | [Material API](materials.md), `PbrMaterialTests`, `PbrAtlasTests`, `dotnet run tests/pbr-smoke.cs` and the [Foundry sample](../samples/Foundry). Regenerate compiled shader assets with `sh src/Mantis.Graphics/Shaders/compile.sh`. |
| [Screen functions](screen-shaders.md) | [Template](../src/Mantis.Graphics/Shaders/post.frag), shared with the built-in lens on the desktop and in the browser, [compiler adapter](../src/Mantis.Cli/Projects/ShaderTools.cs), [preparation](../src/Mantis.Cli/Projects/AssetPrep.Surfaces.cs). Run `ScreenShaderTests`, then `dotnet run tests/screen-smoke.cs` with glslang and naga installed. A `post.frag` change requires `compile.sh` and the views, HDR and framegraph checks. |
| [Accumulation layer and resolve functions](accumulation.md) | [Host passes](../src/Mantis.Graphics/AccumulationPass.cs), [splat program](../src/Mantis.Graphics/Shaders/accum.frag), [resolve template](../src/Mantis.Graphics/Shaders/resolve.frag), [effects](../src/Mantis.Rendering/ResolveShader.cs), [compiler adapter](../src/Mantis.Cli/Projects/ShaderTools.cs). Run `AccumulationTests` and `RenderGraphTests`, then `dotnet run tests/accumulation-smoke.cs` with glslang and naga installed. A template change requires `compile.sh` and `dotnet run tests/framegraph-smoke.cs`. |
| [Particle emitters](particles.md) | [Effects](../src/Mantis.Rendering/ParticleEffect.cs), [emitters](../src/Mantis.Rendering/ParticleEmitter.cs), [sets](../src/Mantis.Rendering/ParticleSet.cs), [GPU program](../src/Mantis.Rendering/Particles/motion.glsl) and the batch bounds test in [GpuHost.cs](../src/Mantis.Graphics/GpuHost.cs). Run `ParticleTests`, then `dotnet run tests/particles-smoke.cs` with glslang and naga installed. After editing the GLSL, run `dotnet run tools/particle-shaders.cs` and commit the new `particles.surface.gz`. A change to `lit.vert`, `lit.frag` or `accum.vert` also needs it. |
| [Fire, smoke and explosions](fire-and-smoke.md) | [Library](../src/Mantis.Rendering/EffectLibrary.cs), [lasting effects](../src/Mantis.Rendering/VisualEffect.cs), the [smoke and fire](../src/Mantis.Rendering/Particles/puff.glsl) and [haze](../src/Mantis.Rendering/Particles/haze.glsl) programs and their [noise](../src/Mantis.Rendering/Particles/BillowNoise.cs). Run `VisualEffectTests`, then `dotnet run tests/vfx-smoke.cs`. For [smoke shadows](../src/Mantis.Rendering/SmokeShadows.cs), run `SmokeShadowTests` and `dotnet run tests/air-shadows-smoke.cs`. The layout of the maps must stay the same there and in `lit.frag` and `fog.frag`. After editing the GLSL, run `dotnet run tools/particle-shaders.cs` and commit the new `.surface.gz` files. |
| [Impact effects](impacts.md) | [Recipes](../src/Mantis.Rendering/ImpactEffect.cs), [the event set](../src/Mantis.Rendering/ImpactEffects.cs), the [ribbon](../src/Mantis.Rendering/Impacts/ribbon.glsl) and [distortion](../src/Mantis.Rendering/Impacts/distortion.glsl) programs and the Crossing's [shell](../samples/Crossing/Impact.cs). Run `ImpactTests`, then `dotnet run tests/impacts-smoke.cs`. After editing the GLSL, run `dotnet run tools/particle-shaders.cs` and commit the new `.surface.gz` files. |
| [Surface shaders](surface-shaders.md) | [Template](../src/Mantis.Graphics/Shaders/lit.frag), [vertex templates](../src/Mantis.Graphics/Shaders/lit.vert) and [motion](../src/Mantis.Graphics/Shaders/motion.vert), [compiler adapter](../src/Mantis.Cli/Projects/ShaderTools.cs), [preparation](../src/Mantis.Cli/Projects/AssetPrep.Surfaces.cs), [programs per pass and material state](../src/Mantis.Graphics/SurfacePipelines.cs), [material state](../src/Mantis.Rendering/MaterialState.cs), [textures, globals and instance data](../src/Mantis.Rendering/MaterialInputs.cs) and [their bindings](../src/Mantis.Graphics/SurfaceInputs.cs). Run `SurfaceShaderTests`, then `dotnet run tests/surface-smoke.cs`, `dotnet run tests/vertex-smoke.cs`, `dotnet run tests/unlit-smoke.cs` and `dotnet run tests/inputs-smoke.cs` with glslang and naga installed, and `dotnet run tests/verdigris-smoke.cs` on a [Verdigris](../samples/Verdigris) web export. A template change requires `compile.sh` and fresh `prepare` runs for samples. |
| Prepared textures | [Texture preparation](preparation.md#prepare-large-textures), `TextureCodecTests`, `AssetTextureTests` and `dotnet run tests/textures-smoke.cs` (about 10 minutes, desktop and browser). |
| Independent PBR textures | [Surface maps](surface-maps.md), `SurfaceMapTests` and `dotnet run tests/mapped-smoke.cs`. Rebuild both shader variants with the same script as the packed materials. |
| [Soft transparent edges](render-graph.md#soften-transparent-edges) | `SoftTransparencyTests`, `RenderGraphTests`, `dotnet run tests/soft-smoke.cs` and `tests/glasshouse-smoke.cs` on a fresh Glasshouse web export. Rebuild `lit.vert` and `lit.frag` with `compile.sh`, then run a fresh Verdigris `prepare`. |
| Glass, refraction and transparent order | [Refraction](surface-maps.md#refract-through-glass), `TransmissionTests` and `dotnet run tests/glass-smoke.cs`. Changing `lit.frag` changes the surface template digest. Run `mantis prepare --project samples/Verdigris` afterward. |
| Projected decals | [Decal guide](decals.md), `DecalTests`, `TransmissionTests` for transparent order and `dotnet run tests/decals-smoke.cs`. Add `-- --measure` for projection times. Run [Undercroft](../samples/Undercroft) through `examples-smoke.cs` and `tests/undercroft-smoke.cs` on a web export. |
| [Camera rigs](cameras.md), blends, cuts and collision avoidance | [Director](../src/Mantis.Rendering/CameraDirector.cs), [rigs](../src/Mantis.Rendering/CameraRig.cs) and [probes](../src/Mantis.Rendering/CameraProbes.cs). Run `CameraRigTests`, `TemporalTests` and `CameraViewTests`. |
| [Cinematic timeline](timeline.md) and cutscenes | [Player](../src/Mantis.Rendering/TimelinePlayer.cs), [tracks](../src/Mantis.Rendering/TimelineTrack.cs), [shots](../src/Mantis.Rendering/TimelineShots.cs) and [sounds](../src/Mantis.Game/TimelineSounds.cs). Run `TimelineTests`, `CameraRigTests`, `LoopingAudioTests` and `dotnet run tests/portcullis-smoke.cs`. |
| [2D games](2d.md) | [Simulation](../src/Mantis.Core/Flat), [canvas](../src/Mantis.Rendering/Flat), [its pass](../src/Mantis.Graphics/CanvasPass.cs) and [imports](../src/Mantis.Game/Flat). Use plain arithmetic only in the simulation. Run `World2DTests`, `CharacterMotor2DTests`, `TileMapTests`, `Canvas2DTests` and `FlatImportTests`, then `dotnet run tests/canvas-smoke.cs` and `dotnet run tests/flat-web-smoke.cs`. |
| [Shake, hit stop, slow motion, easing, random numbers and noise](game-feel.md) | [Clock](../src/Mantis.Core/GameClock.cs), [random numbers](../src/Mantis.Core/SeededRandom.cs), [noise](../src/Mantis.Core/SeededNoise.cs) and [shake](../src/Mantis.Rendering/CameraShake.cs). Use plain arithmetic only: `MathF.Sin`, `Pow` and `Lerp` may round differently in a browser. Run `GameFeelTests`, `TimelineTests` and `dotnet run tests/game-feel-web-smoke.cs`. |
| [Split screen](split-screen.md), several local players or sharing between renderers | [Seats](../src/Mantis.Game/PartyGame.cs), [devices](../src/Mantis.Game/PartyControls.cs) and [panes](../src/Mantis.Graphics/Panes.cs). Run `PartyTests`, `dotnet run tests/panes-smoke.cs` for every pane against the same view alone, and `dotnet run tests/party-smoke.cs` for controllers in a real window and browser. `dotnet run tests/kerfuffle-smoke.cs` runs a whole race. |
| [Rewind, instant replays, ghosts and photo mode](rewind.md) | [Orders](../src/Mantis.Game/TimeControl.cs), [session](../src/Mantis.Game/Rewind.cs), [sound](../src/Mantis.Game/RewindAudio.cs), [ghosts](../src/Mantis.Core/Ghost.cs) and [free camera](../src/Mantis.Rendering/FreeCamera.cs). Both hosts call `Blend`, `Finished`, `Played` and `AudioPlayer.Advance(session)`. Run `RewindTests`, `CheckpointTests`, `HotReloadTests` and `dotnet run tests/rewind-web-smoke.cs`. |
| [Dialogue, subtitles and translations](dialogue.md) | [Format](../src/Mantis.Core/Dialogue.cs), [player](../src/Mantis.Core/DialogueRunner.cs), [text tables](../src/Mantis.Core/TextTable.cs), [plural rules](../src/Mantis.Core/PluralRules.cs), [captions](../src/Mantis.Rendering/Captions.cs) and the [dialogue](../src/Mantis.Rendering/DialogueView.cs) and [subtitle](../src/Mantis.Rendering/SubtitleView.cs) views. The simulation holds keys and numbers and never words. Run `DialogueTests`, `FontTests`, `AssetPrepTests` and `dotnet run tests/dialogue-web-smoke.cs`. |
| Camera views, render textures and lenses | [Camera views](camera-views.md), `CameraViewTests`, `RenderGraphTests`, `dotnet run tests/views-smoke.cs` and `tests/framegraph-smoke.cs`. Rebuild `post.vert` and `post.frag` with `src/Mantis.Graphics/Shaders/compile.sh`. |
| [Shapes and curves](shapes.md) | [Solid](../src/Mantis.Rendering/Solid.cs), [Curve](../src/Mantis.Core/Curve.cs), [Outline](../src/Mantis.Core/Outline.cs) and [collider parts](../src/Mantis.Core/ShapeParts.cs). Run `SolidTests` and `CurveTests`, then `dotnet run tests/solids-smoke.cs`. Use `ShapeMath` instead of `Math.Sin` or `Vector3.Dot`, or the browser builds other bytes. |
| [Offline mesh detail](mesh-details.md) | [Recipes](../src/Mantis.Cli/Projects/AssetPrep.Meshes.cs), [reduction](../src/Mantis.Rendering/MeshReducer.cs), [runtime](../src/Mantis.Rendering/MeshDetailSet.cs). Run `dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~Mesh`, then `dotnet run tests/mesh-details-smoke.cs`. Add `--native --web --out artifacts/mesh-review` for silhouette comparisons. |
| [Live page](live.md) | [Builds, server and hosted output](../src/Mantis.Cli/Projects/LivePage.cs), [page script](../src/Mantis.Cli/Live/live.js), [player](../src/Mantis.Web/wwwroot/main.js). Run `LivePageTests`, then `dotnet run tests/live-smoke.cs`. |
| [Hot reload](hot-reload.md) | [Watcher](../src/Mantis.Cli/Projects/AssetWatch.cs), [state transfer](../src/Mantis.Game/HotReload.cs), [desktop host](../templates/hosts/desktop/Reload.cs). Run `HotReloadTests` and `CheckpointTests`, then `dotnet run tests/hot-reload-smoke.cs` with Lavapipe, glslang, naga, Xvfb and xdotool. |
| [Debug captures](render-debug.md) | [Encodings](../src/Mantis.Rendering/RenderDebug.cs), [GPU host](../src/Mantis.Graphics/DebugCapture.cs), and `lit.frag`. Run `RenderDebugTests` and `AgentTests`, then `dotnet run tests/debug-smoke.cs` with Lavapipe and Chromium. A `lit.frag` change requires `compile.sh` and a fresh Verdigris `prepare`. |
| [Debug drawing](debug-drawing.md) | [Shapes](../src/Mantis.Rendering/DebugDraw.cs), [views](../src/Mantis.Rendering/DebugLayers.cs), [field search](../src/Mantis.Game/DebugFinder.cs) and [GPU pass](../src/Mantis.Graphics/DebugShapes.cs). Run `DebugDrawTests` and `AgentTests`, then `dotnet run tests/debug-draw-smoke.cs` with Lavapipe and Chromium. The two `debug.*.wgsl` files are hand-written. |
| Object picking, camera bookmarks and the review inspector | [Picking guide](picking.md), `ScenePickerTests`, `AgentTests` and `dotnet run tests/pick-smoke.cs`. The browser half needs Chromium. |
| Geometry audit and static mesh cleanup | [Audit guide](geometry-audit.md), `GeometryAuditTests`, `GeometryCleanupTests`, `dotnet run tests/audit-agent-smoke.cs` and `dotnet run tests/audit-smoke.cs -- --native --web`. Omit the two flags for CPU-only checks. |
| Model poses and animated instances | [Pose updates](gltf.md#reuse-a-pose-for-animation), `ModelPoseTests`, `DynamicInstancesTests`, `dotnet run tests/pose-smoke.cs`, `dotnet run -c Release --project benchmarks/Mantis.ThresholdBench -- --check`. Retain the legacy geometry eviction test. |
| [Sculta-Pipe authoring](sculta.md) | [Compiler adapter](../src/Mantis.Cli/Projects/Sculta.cs) and [preparation](../src/Mantis.Cli/Projects/AssetPrep.Sculta.cs). Run `bun install --cwd tools/sculta --frozen-lockfile --ignore-scripts`, `dotnet run tools/sample_models.cs -- --check`, `dotnet run tests/sculta-smoke.cs` and the [Astrolabe export and replay](../samples/Astrolabe). |
| [Optional Blender reimport](reimport.md) | `python3 -B tests/reimport-smoke.py` needs only Python. Run `dotnet run tests/blender-reimport-smoke.cs -- --native --web` with Blender 4.3.2 and the visual dependencies. Run `ReimportBindingTests` for scene and rig lookup changes. |
| [Photo scans](scans.md) and credits in exports | [Recipe](../src/Mantis.Cli/Projects/AssetPrep.Scans.cs), [parts](../src/Mantis.Cli/Projects/ScanBuilder.cs), [reduction](../src/Mantis.Cli/Projects/ScanReducer.cs), [file](../src/Mantis.Rendering/ScanGeometry.cs), [runtime](../src/Mantis.Game/Assets.Scans.cs). Run `ScanTests` and `dotnet run tests/scan-smoke.cs`, with `-- --native`, `-- --web` or `-- --export` for one part of it. `-- --measure` and `-- --measure-cliff` print memory and times. |
| [Clusters](clusters.md) of dense scans | [Hierarchy](../src/Mantis.Cli/Projects/ClusterBuilder.cs), [file](../src/Mantis.Rendering/ClusterGeometry.cs), [choice](../src/Mantis.Rendering/ClusterCut.cs), [scene](../src/Mantis.Rendering/ClusterScene.cs), [renderer](../src/Mantis.Graphics/Clusters.cs). Run `ClusterTests` and `dotnet run tests/clusters-smoke.cs`, with `-- --native` or `-- --web` for one part of it. |
| glTF import and scene preparation | [Supported formats and limits](gltf.md), `ModelSceneTests`, `CourtyardTests`, `GltfPackTests`, `GltfImageTests`, `dotnet run tests/scene-assets-smoke.cs -- --pillow`. Run `python3 -B tests/reimport-blender.py` with Blender 4.3.2 and check the [Threshold web export](../samples/Threshold). |
| Target selection, asset cache and publication | [Dependency and recovery guide](preparation.md#select-assets-for-an-export), `AssetTargetTests`, `AssetPrepRecoveryTests`, `dotnet run tests/prepare-recovery-smoke.cs` on Linux and `dotnet run tests/asset-targets-smoke.cs` with the visual test dependencies. |
| Panorama preparation | [Recipe](preparation.md#bake-a-lighting-panorama), `RadianceTests`, `EnvironmentAssetTests`, `AssetPrepTests` and `dotnet run tests/environment-assets-smoke.cs`. Use `--package PATH.nupkg` to test the installed tool independently. |
| Environment lighting | [Baking and shading](environment-lighting.md), `EnvironmentMapTests`, `EnvironmentLightingTests`, `dotnet run tests/environment-smoke.cs` and [Ornithopter](../samples/Ornithopter). |
| Baked indirect light | [Guide](baked-light.md), [tracer](../src/Mantis.Rendering/LightTracer.cs), [baker](../src/Mantis.Rendering/LightBaker.cs) and `lit.frag`. Run `BakedLightTests`, `dotnet run tests/bake-agent-smoke.cs` and `dotnet run tests/baked-light-smoke.cs`. Raise `LightBaker.Algorithm` when traced values change. |
| Live indirect light | [Guide](live-light.md), [scene packing](../src/Mantis.Rendering/LightScene.cs), [schedule](../src/Mantis.Rendering/LiveLight.cs), [host pass](../src/Mantis.Graphics/LiveLightPass.cs) and [compute program](../src/Mantis.Graphics/Shaders/livelight.comp.wgsl), which follows the rules of the baker's tracer. Run `LightSceneTests`, `LiveLightTests`, `dotnet run tests/live-light-smoke.cs`, `dotnet run tests/live-light-change-smoke.cs` and `dotnet run tests/undercroft-light-smoke.cs`, which compares [Undercroft](../samples/Undercroft) with a bake through its breach. |
| Local lights and shadows | [Lighting API](local-lights.md), `LocalLightTests`, `LocalShadowTests`, `dotnet run tests/local-lights-smoke.cs`, `dotnet run tests/many-lights-smoke.cs`, `dotnet run tests/area-lights-smoke.cs`, `dotnet run tests/shadow-pool-smoke.cs`, `dotnet run tests/light-route-smoke.cs` and the [Lamplighter browser check](../tests/lamplighter-smoke.cs). Run [Gaslight](../samples/Gaslight) through `examples-smoke.cs`. |
| Cascaded sun shadows | [Sun shadows](sun-shadows.md), `SunShadowTests`, `ResidentShadowTests`, `RenderGraphTests` and `dotnet run tests/cascades-smoke.cs`. A shader change also needs `compile.sh` and a fresh Verdigris `prepare`. Run [Meridian](../samples/Meridian) through `examples-smoke.cs`. |
| Interface lines, shapes, text and widgets | [Interface guide](ui.md), [Hud](../src/Mantis.Rendering/Hud.cs), [shapes](../src/Mantis.Rendering/HudShapes.cs), `HudTests`, `UiTests`, `dotnet run tests/shapes-smoke.cs` and `dotnet run tests/fonts-smoke.cs`. |
| Rain, snow, wet surfaces and lightning | [Weather guide](weather.md), `WeatherTests`, `dotnet run tests/weather-smoke.cs` and `tests/atmosphere-smoke.cs`. For shelter from the scene, [RainMap](../src/Mantis.Rendering/RainMap.cs), `RainMapTests` and `dotnet run tests/rain-map-smoke.cs`. `RainMap.Cover` and `mapCover` in both shaders must stay the same. Rebuild `fog.frag` and `lit.frag` with `compile.sh`, then run a fresh Verdigris `prepare`. |
| Wind and plant contacts | [Wind guide](wind.md), `WindTests`, `WeatherTests`, `dotnet run tests/wind-smoke.cs`, `tests/vertex-smoke.cs` and `tests/foliage-smoke.cs`. [wind.glsl](../src/Mantis.Graphics/Shaders/wind.glsl) and [WindField](../src/Mantis.Core/WindField.cs) hold the same formulas. After a change, run `prepare` on Ridgeway. |
| Seasons | [Season guide](seasons.md), `SeasonTests`, `ImpostorTests` and `dotnet run tests/season-smoke.cs`. [season.glsl](../src/Mantis.Graphics/Shaders/season.glsl) and [Season](../src/Mantis.Core/Season.cs) hold the same formulas. After a change, run `compile.sh`, because the cards of impostors include it. |
| Impostors and light through thin surfaces | [Impostor guide](impostors.md), [materials](materials.md#let-light-through-leaves-and-cloth), `ImpostorTests`, `PbrMaterialTests`, `dotnet run tests/impostor-smoke.cs` and `dotnet run tests/bake-agent-smoke.cs`. When `Impostor.Bake` draws something else, raise `Impostor.Algorithm` and run `mantis bake` on Ridgeway and the Wilderness. [impostor.vert](../src/Mantis.Graphics/Shaders/impostor.vert), [impostor.glsl](../src/Mantis.Graphics/Shaders/impostor.glsl) and the end of the draw blocks in `lit.frag` and `cover.frag` follow [Impostor.cs](../src/Mantis.Rendering/Impostor.cs). |
| Cloth | [Cloth guide](cloth.md), `ClothTests` and `dotnet run tests/cloth-smoke.cs`. `WindField.Flag` and `windFlag` hold the same formula. Use `RigidMath` in the solver, or the browser simulates other folds. |
| Moving hair and layers of cloth | [Hair guide](hair-fur-skin.md#let-hair-move), [cloth guide](cloth.md#keep-layers-apart), [hair](../src/Mantis.Core/Hair.cs), [layers](../src/Mantis.Core/ClothLayers.cs), [colliders of both](../src/Mantis.Core/ClothContacts.cs), `HairMotionTests`, `ClothTests` and `dotnet run tests/hair-motion-smoke.cs`. The same rule for `RigidMath` applies. |
| Hair, fur and skin | [Guide](hair-fur-skin.md), [strands](../src/Mantis.Rendering/HairStrands.cs), [fur](../src/Mantis.Rendering/FurShells.cs), `HairTests`, `PbrMaterialTests` and `dotnet run tests/hair-skin-smoke.cs`. The smoke test repeats `skinLight` and `strandLight` from `lit.frag`, so change both. [Onsen](../samples/Onsen) shows the result. |
| Day-night sky | [Guide](day-night.md), [air model](../src/Mantis.Rendering/Skies/AirModel.cs), [tables](../src/Mantis.Rendering/Skies/SkyTables.cs) and [shader](../src/Mantis.Rendering/Skies/sky.glsl). Keep `DaySky.Radiance` and `sky.glsl` in step, then run `dotnet run tools/particle-shaders.cs`, `DaySkyTests` and `dotnet run tests/daynight-smoke.cs`. |
| Fog, light shafts and clouds | [Atmosphere guide](atmosphere.md), `AtmosphereTests`, `RenderGraphTests`, `dotnet run tests/atmosphere-smoke.cs`, `dotnet run tests/fog-box-smoke.cs`, `dotnet run tests/air-shadows-smoke.cs` and `tests/framegraph-smoke.cs`. For clouds, [their density and light](../src/Mantis.Graphics/Shaders/clouds.glsl), [their passes](../src/Mantis.Graphics/CloudPass.cs) and `dotnet run tests/clouds-smoke.cs`. `cloudShadow` in `fog.frag` and `lit.frag` must stay the same. Rebuild `fog.vert`, `fog.frag`, `clouds.frag` and `lit.frag` with `compile.sh`, then run a fresh `prepare` for every sample with prepared surfaces, and `dotnet run tools/particle-shaders.cs`. |
| HDR targets and exposure | [Color pipeline](hdr.md), `HdrTests`, `dotnet run tests/hdr-smoke.cs`, `dotnet run tests/bloom-smoke.cs` and the [Clerestory browser test](../tests/clerestory-smoke.cs). Check both active and fallback rendering. |
| Automatic exposure, color grading, depth of field and motion blur | [Post effects](post-effects.md), `PostEffectTests`, `RenderGraphTests`, `dotnet run tests/effects-smoke.cs`, `tests/bloom-smoke.cs`, `tests/hdr-smoke.cs`, `tests/temporal-smoke.cs` and `tests/screen-smoke.cs`. Rebuild `effects.frag`, `post.frag` and `bloom.frag` with `compile.sh`. |
| Dynamic resolution and the frame budget | [Dynamic resolution](dynamic-resolution.md), `DynamicResolutionTests`, `dotnet run tests/resolution-smoke.cs`, `tests/framegraph-smoke.cs` and `tests/temporal-smoke.cs`. |
| Motion vectors and temporal anti-aliasing | [TAA guide](temporal-antialiasing.md), `TemporalTests`, `RenderGraphTests`, `dotnet run tests/temporal-smoke.cs`, `tests/framegraph-smoke.cs` and `tests/bloom-smoke.cs`. Rebuild `motion.vert`, `motion.frag` and `taa.frag` with `compile.sh`. |
| Ambient occlusion, reflection probes and screen-space reflections | [Reflection guide](reflections.md), `ReflectionTests`, `RenderGraphTests`, `dotnet run tests/reflections-smoke.cs`, `tests/framegraph-smoke.cs`, `tests/temporal-smoke.cs` and `tests/bloom-smoke.cs`. Rebuild `ssao.frag` and `lit.frag` with `compile.sh` and prepare Verdigris again. |
| Frame stages and target lifetime | [Pass documentation](render-graph.md), `dotnet run tests/framegraph-smoke.cs` and the [Glasshouse browser check](testing.md#visual-checks-without-hardware-acceleration). Run the CPU tests in `RenderGraphTests` and `TransparentCullingTests` first. |
| Changing images | [Changes and mip regions](../src/Mantis.Rendering/ImageRegion.cs), [host patches](../src/Mantis.Graphics/ImagePatches.cs), `ImageUpdateTests` and `dotnet run tests/images-smoke.cs`. |
| Pipeline cache and first-use stalls | [Pipeline cache](pipeline-cache.md), [desktop cache](../src/Mantis.Gpu/Api.PipelineCache.cs), [browser cache](../src/Mantis.Gpu/Browser/gpu.js), [planning](../src/Mantis.Graphics/Prepare.cs), [program pool](../src/Mantis.Graphics/PipelinePool.cs), `dotnet run tests/shader-stalls.cs` and `dotnet run tests/pipeline-cache-smoke.cs`. A change to the recipe encoding raises `RecipeFormat` in Api.PipelineCache.cs and `CACHE_FORMAT` in gpu.js. |
| Frame pacing | [Frame traces](frame-traces.md), `dotnet run tests/frame-trace-smoke.cs`, and `dotnet run tests/refresh-report.cs` on a web export |
| Render timing and visibility | [Profiler](render-profiling.md), `dotnet run tests/commands-smoke.cs -- --visual`, the Outpost browser workflow and [indoor visibility](visibility.md) |
| Resident scenes, GPU culling and hierarchical detail | [Visibility](visibility.md#resident-scenes), [instance selection](../src/Mantis.Graphics/Shaders/resident.comp.wgsl), [depth reduction](../src/Mantis.Graphics/Shaders/hierarchy.comp.wgsl), `ResidentSceneTests`, `HierarchicalDepthTests` and `LodHierarchyTests`. Run `dotnet run tests/resident-smoke.cs` and `dotnet run tests/hierarchy-smoke.cs` on native and browser WebGPU. |
| Breakable parts of resident scenes | [Guide](visibility.md#breakable-parts), [ResidentGroups](../src/Mantis.Rendering/ResidentGroups.cs), `ResidentGroupsTests` and `dotnet run tests/groups-smoke.cs` on native and browser WebGPU. Add `-- --measure` for frame times. |
| Mesh memory and streamed uploads | [Guide](mesh-memory.md), [CompactGeometry](../src/Mantis.Graphics/CompactGeometry.cs), [UploadAreas](../src/Mantis.Graphics/UploadAreas.cs), `MeshMemoryTests` and `dotnet run tests/mesh-memory-smoke.cs` on native and browser WebGPU. Add `-- --measure` for memory and frame times. |
| Detail that loads as the camera moves | [Guide](detail-streaming.md), [choice and budgets](../src/Mantis.Rendering/DetailStream.cs), [loading in the renderer](../src/Mantis.Graphics/DetailStreaming.cs), [stored meshes and levels](../src/Mantis.Rendering/StoredGeometry.cs), `DetailStreamTests` and `dotnet run tests/detail-streaming-smoke.cs` on native and browser WebGPU. Add `-- --native` for the desktop alone, or `-- --measure` for standbys, memory and frame times. |
| Online play in browsers | [Guide](online.md), `WebRoomTests`, `WebRoomPaceTests` and `dotnet run tests/online-smoke.cs` with Chromium, a virtual display and xdotool. It uses the rules and server of [Boules](../samples/Boules). |
| Transport, TLS identities or admission | Run `dotnet run tests/secure-relay-smoke.cs` for loopback and `dotnet run tests/private-relay-smoke.cs` on Linux with a local Docker engine for [certificate replacement and recovery](../samples/PrivateRelay). |
| Performance | [World traversal](world-budgets.md), [headless edit loop](iteration.md) and [benchmark protocol](testing.md#performance). Record build, runtime, hardware, scene, resolution, sample count and warmup. Separate simulation, serialization and rendering. |
| Roadmap, evidence or handoff | `dotnet run tools/roadmap.cs -- --check` and `dotnet run tests/roadmap-smoke.cs`. Review referenced tests and open the changed links. |

The [headless workflow](../.github/workflows/headless.yml) and [visual workflow](../.github/workflows/visuals.yml) contain the platform matrix, dependencies and command order. Native captures on Linux use Vulkan. A CPU-only renderer needs [Mesa Lavapipe](../tests/native-ci.md). Interactive desktop tests use a virtual X display. Browser tests use Playwright with Chromium and software WebGPU through SwiftShader. The [test support library](../tests/Support) holds the Chromium flags. Pass `capture=1` to an exported page to keep frames readable through `window.mantisRenderer.png()`. Use a dedicated build directory for each export. A static web export needs HTTP with the correct WebAssembly MIME type.

## Preserve the contracts

- Keep gameplay in the fixed tick. The session sets the seed before reset. Tick 0 is initial state. Apply a press edge once even when a host catches up multiple ticks. Read [command semantics](commands.md) before editing either adapter.
- Keep state and event ordering explicit. A profile may affect standalone live play. A trace, pinned link, capture or headless check must stay isolated from local saves. A [checkpoint](checkpoints.md) also needs private state that is absent from debug JSON.
- Keep project code out of the MCP process. The launcher chooses a trusted game directory. The CLI creates an isolated host under its `obj/mantis` directory and runs a child process. Rebuild after changes. A long-running server needs restarting after its own code changes. Never parse human logging as protocol output.
- `Game.csproj` embeds every file under `Assets/`. Put private or intermediate inputs elsewhere. Reuse unmodified arrays between frames. Mark updated vertex data once before submission. Poses must own distinct mutable vertex data.
- Keep compile-time dependencies one-way. Core does not know about hosts. The rendering library describes scenes. Game can reference Core and Rendering. The CLI, which also ships as a tool, must still build without a graphics device.

## Diagnose common failures

| Symptom | Check |
| --- | --- |
| An edit appears ignored | Omit `--no-build` and check `MANTIS_ROOT`, the local props file and which CLI binary is on PATH. The build ID covers Core, Game and the project assembly. CLI and renderer edits can leave it unchanged. |
| A web-only compile or trim failure | Build the actual game with `export web`. The web adapter is outside the solution. Use APIs compatible with trimming. |
| A capture fails on a headless worker | First run the same game with `--verify`. Check the Vulkan manifest and driver separately. The CPU-only run can still validate logic. |
| A replay disagrees at one tick | Inspect that tick and the previous one. Check seed, event order, edge consumption, floating-point input and any state changed during draw. |
| A review URL loads a stale runtime | Check file hashes, MIME types and relative paths. Use [versioned asset staging](projects.md#publish-through-a-shared-cache) on shared caches. |
| A stale generated SDK persists | Run the installed-package smoke test in a clean temporary project. Compare the packaged source paths against [the pack list](../src/Mantis.Cli/Mantis.Cli.csproj). |

## Hand off

Record what changed, the command and result, any unresolved failures, and the next smallest verifiable step. Cite roadmap IDs and their issues and permanent source paths. Keep temporary output and machine-specific directories out of the handoff. A later agent should be able to reproduce the behavior from a clean checkout.

## Track roadmap work

Roadmap items are GitHub issues labelled [`roadmap`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3Aroadmap) and collected in the [Mantis roadmap project](https://github.com/users/TorstenDittmann/projects/2), which shows them by status (todo, in progress, done) and area. Each issue title starts with the item's stable ID, such as `DEV-09` or `LIT-03`, so search by ID. Read the [latest handoffs](progress/README.md), pick an open issue and follow the [maintainer guide](maintainers.md). Parallel work is possible across areas. Issue counts describe checks of different sizes, so they cannot estimate release dates or percent readiness.

Areas 01–06 (`track: release`) define the [release criteria](releases.md#release-criteria). Areas 07–11 (`track: high-end 3d`) follow the [high-end 3D plan](high-end-3d.md).

| Area | Label |
| --- | --- |
| [Agent workflow and replay](#agent-workflow-and-replay) | [`area: agent workflow`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20agent%20workflow%22) |
| [Playable games and input](#playable-games-and-input) | [`area: gameplay`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20gameplay%22) |
| [Worlds and physics](#worlds-and-physics) | [`area: worlds`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20worlds%22) |
| [Assets, animation and rendering](#assets-animation-and-rendering) | [`area: assets`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20assets%22) |
| [Multiplayer](#multiplayer) | [`area: networking`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20networking%22) |
| [Release qualification](releases.md#release-criteria) | [`area: release`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20release%22) |
| [High-end 3D rendering](high-end-3d.md#high-end-3d-rendering) | [`area: rendering`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20rendering%22) |
| [3D asset production and agent tools](high-end-3d.md#3d-asset-production-and-agent-tools) | [`area: production`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20production%22) |
| [Environments and visual effects](high-end-3d.md#environments-and-visual-effects) | [`area: environments`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20environments%22) |
| [Characters, physics and gameplay systems](high-end-3d.md#characters-physics-and-gameplay-systems) | [`area: characters`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20characters%22) |
| [Playable 3D showcases](high-end-3d.md#playable-3d-showcases) | [`area: showcases`](https://github.com/TorstenDittmann/mantis/issues?q=is%3Aissue%20label%3A%22area%3A%20showcases%22) |

GitHub is the source of truth for status, so parallel branches never edit the same checklist lines. The goal and guidance pages change only when an area's plan changes.

1. **Start.** Add the `in progress` label to the issue, or link a pull request to it. Mention the ID in the branch, commits and handoff.
2. **Partial progress.** Comment on the issue with what was demonstrated, the evidence links and what remains open. Keep the issue open.
3. **Done.** Close the issue only after its stated behavior passes, with a comment linking the regression test, reproducible benchmark or reviewable result. A pull request that fully satisfies it can say `Closes #N`. When work covers only part of an item, keep it open.
4. **New work.** Open an issue with the next free ID for the area in the title (`ID · Summary`), and the `roadmap`, area and track labels. Keep existing IDs stable so old handoffs remain useful.
5. **Regression.** Reopen the issue, note the failing command and keep the earlier evidence in the thread. A green build alone cannot qualify untested devices.

Record significant work as a new handoff file in [progress/](progress/README.md). `dotnet run tools/roadmap.cs -- --check` validates links and handoff names and rejects checkboxes in the guides.

## Area guidance

Goals and guidance for the release areas. The [release qualification](releases.md#release-criteria) and [high-end 3D](high-end-3d.md) areas have their own pages.

### Agent workflow and replay

**Goal.** A coding agent can change a game, reproduce a bad tick and produce evidence without a display or editor.

#### Next experiment

[The workflow benchmark](iteration.md) measures first builds and warm edits in Duck Patrol, compares changed and cached asset preparation and inspects a quiet object at tick 215,999. The [budget tests](../tests/iteration-budget.cs) reject mismatched baselines and excessive noise. CI [enforces the budgets](iteration.md#in-ci) on every pull request by measuring the base and candidate CLIs together on one runner and by checking agreed [ceilings](../benchmarks/iteration-budgets.json). Next, record a baseline on dedicated hardware for release records.

### Playable games and input

**Goal.** The same game supports a complete session through native and browser hosts, with accessible controls and recoverable local progress.

#### What to preserve in playable games

Map devices to logical commands at the host boundary. The simulation consumes recorded commands. Keep edge events single-use across catch-up ticks. Use [the desktop input adapter](../src/Mantis.Native/Inputs.cs) and [browser input adapter](../src/Mantis.Web/wwwroot/commands.js) to reproduce a binding conflict.

### Worlds and physics

**Goal.** A game can traverse, change and revisit a large world within known resource limits, with repeatable collision and visibility results.

#### Keep coverage current

Use the [traversal benchmark](world-budgets.md) to compare geometry and staging limits as walls change. Verify uploads return to zero on a steady frame. Keep editable geometry separate from any coarse representation. The loader treats missing chunks as air and retains edits only when [sparse persistence](voxels.md#keep-edits-across-eviction) is enabled.

### Assets, animation and rendering

**Goal.** Prepare the same game content reproducibly, inspect it without a GPU and render it consistently on both hosts.

#### Compare a capture

Collect [desktop reference bundles](hardware-references.md) with a device record, tolerance and review hash. Use [render profiles](render-profiling.md) to pin the preset and report actual samples and shadow resolution. Keep software verification separate from reviewed hardware captures. For ART-08, record adapter, OS, driver, output size, tick, gameplay state, exposure and an explicit tolerance alongside each reference.

#### What to preserve in assets

Keep the prepared format explicit. The runtime currently accepts four influences per vertex and one texture atlas, plus the textures of scenes and rigs. Preserve static imports while extending the format. Use [Pelagic](../samples/Pelagic) to detect stale deformation and [The Crossing](../samples/Crossing) for lit geometry, shadows and static GLB regression coverage.

### Multiplayer

**Goal.** Two clients converge on a headless authority through lag, packet loss and rejoining. Keep single-player projects and browser reviews independent of a running server.

#### Limits and next experiment

[Relay](../samples/Relay) uses a private test protocol on loopback. The test assigns endpoints locally. Its connection IDs distinguish sessions and carry no proof of identity. Keep it on loopback. The optional [mutual TLS transport](transport.md) uses independent short-lived identities and a versioned handshake. [SecureRelay](../tests/secure-relay-smoke.cs) exercises it on loopback. The [private bridge deployment](../samples/PrivateRelay) qualifies known, managed clients on a single Docker host. It verifies rejection, recovery and certificate replacement between separate network namespaces. Internet service, distributed hosts and performance across a WAN remain unqualified. [Online play](online.md) runs browser pages and a desktop player in one session over TLS on one machine.
