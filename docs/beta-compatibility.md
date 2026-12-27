# Developer beta compatibility

The 0.4.0-beta.14 testing scope is a C# game outside the engine checkout, a local stdio MCP server, headless simulation, and browser review. Both hosts now render through WebGPU. The platform notes below were recorded for beta.4 and have not all been rechecked on WebGPU. Use a stable .NET 11 SDK. The CLI is a framework-dependent .NET tool. A runtime by itself cannot build games.

## From beta.6

Update the tool and run `mantis prepare` for projects with custom surfaces before comparing renders. Keep shader sources and prepared assets together. Surface variants can now specialize material branches at preparation time. See the [material guide](materials.md) for details.

## From beta.7

`Game.Draw` now takes a fourth argument and every game draws between ticks. `Interpolates` is gone, and a game cannot opt out. A project that does not compile against the new SDK needs two changes:

1. Replace `Draw(bool is3D, float aspect, float yaw)` with `Draw(bool is3D, float aspect, float yaw, float blend)`, and delete any `Interpolates` override.
2. Use `blend` for whatever moves. See [smooth motion](projects.md#smooth-motion-on-fast-displays). A game that ignores it looks as it did before.

Rules, replays, recordings and captures do not change. The tick rate is still 60 ticks per second.

## From beta.9

Rebuild with the updated SDK. For games with `Art/prepare.json`, run `mantis prepare` with the same target you used previously. Check custom surfaces, foliage and fog in representative scenes before shipping.

## From beta.10

Games compile without changes. Rebuild with the updated SDK and run `mantis prepare` for games with `Art/prepare.json`. Three defaults change how terrain and plants look and what they cost:

- Plants dissolve between detail levels and at the end of their distance. Without temporal anti-aliasing the pattern can show up close. Set `FoliageLayer.Blend` to false to switch at once, as before.
- Terrain moves its vertices between detail levels in small steps.
- The shadows of the ground no longer depend on the camera. Far ground can cast more shadow triangles than before, and `TerrainGeometry.ShadowError` trades detail for speed. See the [terrain guide](terrain.md).

[Detail streaming](detail-streaming.md) and placing plants on worker threads are off until a game asks for them.

## From beta.11

Rebuild with the updated SDK. Games compile without changes. Run `mantis prepare` once for every game with prepared shaders, with the target you used before, or its export stops with a "stale" error. Four defaults change how a game behaves:

- Enter now works as Jump in command games, as Space does, so it confirms menus.
- Dynamic resolution counts late frames that it used to miss, so it can lower the scale sooner.
- Rain reaches open ground that coarse terrain shadows used to keep dry.
- Small meshes share larger GPU buffers. A game that streams small meshes for a long time can hold more memory than they need. `sharedChunkBytes` in the frame profile shows how much.

[Live bounce light](live-light.md), [seasons](seasons.md), the [timeline](timeline.md) and [faces](faces.md) are off until a game uses them.

## From beta.12

Rebuild the game with the new SDK. If it has `Art/prepare.json`, run `mantis prepare` with the same target as before. For example, a web-only game named Tidepool uses `./tools/mantis prepare --project Tidepool --target web`.

- **Custom shaders.** The GPU now uses reversed camera depth. Mantis rejects older prepared surface and resolve shaders. Check that preparation produced `mantis.surface/3` and `mantis.resolve/2` for the shaders you use. Keep your existing projection matrices. The host reverses depth when it sends them to the GPU.
- **Web exports.** Export to a fresh directory. Games on the same site now keep separate pipeline records. The first visit after the update starts with an empty pipeline cache, so measure startup again on a return visit.
- **Recordings.** If you switch to `PartyGame` for local multiplayer, update any tools that read your recordings. The new `mantis.game/3` format stores each player's commands and seat changes. Single-player games keep their existing formats.

## From beta.13

Rebuild the game with the new SDK. Games compile without changes. If it has `Art/prepare.json`, run `mantis prepare` with the same target as before, or its export stops with a "stale" error. The formats of prepared files, recordings and saves are the same.

- **Terrain that streams.** In a scene with a [`DetailStream`](terrain.md#streaming-weight-maps), a new tile shows the first material until its weight map is ready, and edited ground keeps its last map and plants until the new ones are. Set `Wait = true` for a capture or a seek. Without a stream every draw still finishes all it needs.
- **Loading on the desktop.** `mantis play` and exported games open their window at once and compile the shaders of the last start behind the [loading bar](pipeline-cache.md).
- **Custom shaders.** `windGust` is now a [function of the engine](wind.md). Rename a function of your own that has this name.

GPU culling for [secondary cameras](visibility.md#secondary-cameras), [background weight maps](terrain.md#streaming-weight-maps), upscaling that a scene [asks for itself](temporal-antialiasing.md) and `LooksEnough` are off until a game uses them.

## Platform scope

[Supported systems](supported-systems.md) lists versions, controllers and the hardware that games have been seen working on.

| Target | Beta scope | Evidence and remaining limits |
| --- | --- | --- |
| Linux x64 | Primary headless and web export target | The Linux CI workflow builds with .NET SDK 11.0.101 and tests the installed tool on Ubuntu. |
| Windows and macOS | Preview | CI covers building, tests, installed-tool use and packaging. Report the exact OS and architecture with any failure. |
| Web review | Chromium desktop with WebAssembly and WebGPU | Local test browser is Chromium 156 on Linux with SwiftShader. Check HTTP media types and audio activation. Other browsers and mobile devices need separate checks. |
| Native desktop | Preview | WebGPU through wgpu-native: Vulkan on Linux, Vulkan or Direct3D 12 on Windows, Metal on macOS. Windows and input come from Mantis.Platform (X11 on Linux). Physical frame rates, memory budgets, device input and audio remain unqualified. |

Desktop play, native capture and rendering profiles require a suitable graphics device or a working software renderer. Headless checks, replays and export do not require a browser or GPU. A GLB is a supported model input. Only projects rebuilding .sculta text need an external Sculta installation.

## Compatibility during the beta

- **C# and projects.** Keep source, original artwork, recipes and global.json. Rebuild after changing SDKs. Engine APIs and generated host files may change. Treat the SDK as source dependencies and pin the exact tool version. Existing games keep their own code and templates.
- **MCP.** Initialize the session and discover tool schemas at startup. Supported protocol dates are 2024-11-05, 2025-03-26, 2025-06-18 and 2025-11-25. Read isError before using results. Older clients receive JSON text. More recent clients also get structuredContent for successful calls. Tool fields may be added during the beta.
- **Assets.** Run prepare again when a recipe, target or SDK changes. Keep hand-authored files and their licenses. SDK cache keys and generated files may change. Prepared-only games should keep a copy of the matching SDK.
- **Recordings.** This build reads mantis.game/1, mantis.game/2, mantis.game/3 and mantis.segments/1 at 60 ticks per second. Preserve the original game, SDK, inputs and seed for each baseline. Use compare to detect behavior changes between builds. Replay verification within one build cannot guarantee identical pixels or physics across releases.
- **Saves.** Retain an independent backup before opening existing saves. The mantis.save/1 envelope and game-specific schema versions are separate. A game must provide its own migrations. Older versions can reject newer saves. The local backup slot cannot replace an external copy.

## Upgrade from dev.20

Stop running players and MCP servers. Keep the previous package. Back up the project, user data, saves and reference recordings separately. Work on a copy of the game. From the directory containing the previous tool and a copy named Tidepool, put the verified beta package in ./packages and run the following.

```sh
./tools/mantis run --project Tidepool --seed 17 --verify --expect-complete --save previous.json
dotnet tool update Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.14 --allow-downgrade
./tools/mantis --version
./tools/mantis doctor --project Tidepool --json
# Run ./tools/mantis prepare --project Tidepool here if the game has Art/prepare.json.
./tools/mantis check --project Tidepool
./tools/mantis run --project Tidepool --seed 17 --verify --expect-complete --save candidate.json
./tools/mantis compare previous.json candidate.json
```

NuGet sorts beta.14 before dev.20 at the same numeric version. The explicit downgrade flag applies to this pinned transition. A new install in a fresh tools directory also works. Restart MCP after switching versions. Repeating check repairs incomplete generated SDK files after an interrupted build.

## Roll back without overwriting the candidate

Restore the original source backup into a new Tidepool-restored directory, leaving generated bin, obj and Mantis.local.props behind. Put the prior version in ./previous-packages. Use the original SDK selection and original save copies. Keep a separate tools directory.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./previous-tools --source ./previous-packages --version 0.4.0-dev.20
./previous-tools/mantis run --project Tidepool-restored --seed 17 --verify --expect-complete --save restored.json
./tools/mantis compare previous.json restored.json
```

For the starter, expect 211 matching states including tick zero. Inspect any difference before replacing working game files. Repoint your MCP client at the previous executable and restored game.

## Known issues

Web exports must be served over HTTP. An embedded page may deny pointer lock, audio or gamepad access. Try a top-level browser tab and interact to enable audio. Use fresh export directories and versioned deployment paths to prevent stale mixed files. Performance measurements on shared machines vary. Stable hardware and production qualification remain open. See the [feedback guide](beta-feedback.md) for reporting a problem.
