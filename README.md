# Mantis

Mantis is an open-source **C# game engine for 2D and 3D games**. The same game runs on Windows, macOS, Linux and the web. You can run the simulation without a GPU and inspect any tick through the CLI or an MCP client.

[Quickstart](#quickstart) · [Download the beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.7) · [C# API](docs/projects.md#api) · [MCP setup](docs/beta-start.md#connect-an-agent) · [Roadmap](https://github.com/users/TorstenDittmann/projects/2)

![An armored character in a red cape against a foggy, forested ridge](docs/readme/lighting.webp)

*WebGPU on Metal at 1680 × 720, with HDR, three shadow cascades and 4× MSAA.*

[The Bridge Wakes](samples/BridgeWakes) is a 75-second WebGPU short set on a suspension bridge under attack. [Watch it live](https://smart-sun-179d.yeet.page/), [explore the shots](https://smart-sun-179d.yeet.page/?making=1) or [build the premiere page](website/README.md#the-bridge-wakes) to inspect frame times on your device.

## Features

### Gameplay and simulation

- [Game loop](docs/projects.md#api) with a fixed 60 ticks per second, independent of the frame rate, and optional interpolation for smooth motion on faster displays
- [Custom desktop loop](docs/game-loop.md) with raw platform events and a configurable tick rate
- [Physics](docs/physics.md) with swept box collisions, sliding, impacts and moving platforms
- [Game AI](docs/ai.md) with behavior trees, sight and hearing checks, and decision traces that explain each change of action on a replay
- [Seeded heightmap terrain](docs/terrain.md) with streaming, digging, saved edits and detail levels that meet without cracks
- [Breakable structures](docs/structures.md) that carry their own weight, collapse when they lose a support and stay broken when an area streams out and back
- [Navigation meshes and crowds](docs/navigation.md) with shortest paths, local updates when walls break or doors close, and agents that avoid each other
- Character movement over steps and ramps, including momentum when jumping off a platform
- [Editable voxel worlds](docs/voxels.md) with raycasts, collision queries, chunk streaming and persistent edits
- [Multiplayer](docs/network.md) with server authority, input validation, client prediction and reconciliation
- Optional [TCP transport](docs/transport.md) with mutual TLS for native clients and headless servers
- [Player profiles](docs/saves.md) with save migration and recovery from a backup

### Rendering

- Shared [WebGPU renderer](docs/render-graph.md) for desktop and browser, with 2D sprites, 3D meshes and instancing
- [Camera rigs](docs/cameras.md) with follow and aim constraints, wall avoidance, blends and cuts
- [Multiple cameras](docs/camera-views.md), render textures, picture-in-picture views and lens effects
- [Cascaded sun shadows](docs/sun-shadows.md), contact shadows and shadow maps for [point lights and spotlights](docs/local-lights.md)
- [Image-based lighting](docs/environment-lighting.md), [reflection probes](docs/reflections.md), screen-space reflections and ambient occlusion
- [Baked indirect light](docs/baked-light.md) with lightmaps for static surfaces and probes for moving objects
- [Fog](docs/atmosphere.md), clouds, light shafts and [weather](docs/weather.md) including rain, puddles, snow and lightning
- [GPU particles](docs/particles.md), [impact and destruction effects](docs/impacts.md), [projected decals](docs/decals.md) and [accumulation layers](docs/accumulation.md) for water and smoke
- [HDR](docs/hdr.md), tone mapping, bloom, auto exposure, [color grading](docs/post-effects.md), depth of field and motion blur
- MSAA, [temporal anti-aliasing](docs/temporal-antialiasing.md) and [dynamic resolution](docs/dynamic-resolution.md)
- [Level of detail and occlusion culling](docs/visibility.md), static shadow caching and [pipeline caching](docs/pipeline-cache.md)

| World-space normals | Roughness | Final frame |
| :---: | :---: | :---: |
| ![Surface normals on the wings and body](docs/readme/normals.png) | ![Dark areas mark the smoothest surfaces](docs/readme/roughness.png) | ![Light reflects off brass and enamel wings](docs/readme/final.png) |

*The same frame at tick 30. The dark areas in the roughness pass produce the sharpest reflections.*

### Assets, materials and animation

- [Asset import](docs/assets.md#format-limits) for glTF 2.0 (GLB), OBJ, MagicaVoxel (VOX) and PNG sprite atlases
- [Nested prefabs](docs/prefabs.md), named model parts, [Blender reimport](docs/reimport.md) and [procedural modeling with Sculta](docs/sculta.md)
- [Skeletal animation](docs/animation.md) with clip blending, CPU or GPU skinning and [full-body IK](docs/animation.md#full-body-ik) with foot placement
- [Physically based materials](docs/materials.md) with metallic, roughness, normal and emissive maps, [transparency and refraction](docs/surface-maps.md)
- Custom GLSL [vertex and surface shaders](docs/surface-shaders.md), [screen effects](docs/screen-shaders.md) and per-instance material parameters
- [Texture compression](docs/preparation.md), [procedural texture baking](docs/finishes.md), [mesh simplification and ray colliders](docs/mesh-details.md)
- Desktop [hot reload](docs/hot-reload.md) for meshes, textures, materials and shaders without losing the current tick or camera

![Copper vessels with progressively more green patina along the front row](docs/readme/materials.png)

*The five vessels in the front row share one mesh and one draw call. Their patina settings range from 0 to 1.*

### Input, UI and audio

- [Remappable controls](docs/bindings.md) for keyboard, mouse and gamepad, plus controller rumble and browser touch controls
- [Desktop windows](src/Mantis.Platform/README.md) with monitor selection, fullscreen modes, mouse capture, clipboard and text input
- [HUDs and menus](docs/ui.md) with layouts, themes, form controls, dialogs and keyboard or gamepad navigation
- [TTF, OTF, WOFF and WOFF2 fonts](docs/fonts.md) with fallback faces, text wrapping and CJK line breaking
- [Spatial audio](docs/audio.md) with WAV and Ogg Vorbis streaming, distance attenuation, occlusion and Doppler shift
- [Mixer buses](docs/audio.md#buses-and-effects) with reverb, delay, filters, compression and limiting

### Replay, testing and debugging

- [Deterministic replay](docs/replay.md) with seeded runs, [recorded inputs](docs/commands.md), [checkpoints](docs/checkpoints.md) and live takeover
- [Headless tests](docs/testing.md) with state assertions, replay verification and an option to stop on a named event
- [Recording comparisons](docs/replay.md#find-the-first-difference) that report the first changed tick, object, field and values
- [Side-by-side reviews](docs/replay.md#review-a-change) with a shared timeline, event history and playable browser builds
- [Object picking and camera bookmarks](docs/picking.md), [render pass captures and pixel inspection](docs/render-debug.md)
- [CPU geometry audits](docs/geometry-audit.md) and [frame profiling](docs/render-profiling.md) with per-pass GPU timings on supported hardware
- [MCP server](docs/agents.md) for coding agents to build, run, inspect, compare and export projects

### Distribution

- [Self-contained desktop builds](docs/shipping.md) for Windows, macOS and Linux, with cross-platform packaging
- [Static web exports](docs/projects.md#ship-a-build) with WebAssembly, WebGPU and optional ahead-of-time compilation
- [Embedded assets or external packs](docs/assets.md#ship-assets-in-packs) with background loading

## Quickstart

Install the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). [Download the developer beta](https://github.com/TorstenDittmann/mantis/releases/tag/v0.4.0-beta.7), [verify the ZIP](docs/beta-start.md#install-the-local-tool) and run these commands in the extracted folder.

```sh
dotnet tool install Mantis.Cli.Local --tool-path ./tools --source ./packages --version 0.4.0-beta.7
./tools/mantis new MyGame
./tools/mantis run --project MyGame --verify --expect-complete --save run.json
```

The starter replay finishes at tick 210. Edit `MyGame/Game.cs` to change the rules. Run `./tools/mantis play --project MyGame --watch` to open the desktop player with asset hot reload.

```sh
./tools/mantis export desktop --project MyGame --out desktop
./tools/mantis export web --project MyGame --out web
```

## Use the CLI

From the repository root in a POSIX shell, build the CLI and compare two runs with different gate timings.

```sh
dotnet build -c Release
mantis() { dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll "$@"; }
mantis run --save before.json --verify --expect-complete
mantis run --save after.json --delay 30
mantis compare before.json after.json
```

```json
{"equal":false,"difference":{"tick":150,"objectId":"gate","field":"opensAt","expected":165,"actual":180}}
```

The player gets blocked at tick 165. The recording shows the cause at tick 150, when the game scheduled the gate to open 15 ticks late. `compare` returns exit code 1 when it finds a difference.

<details>
<summary>Reproduce the README captures</summary>

Run these commands with the shell function above and a supported graphics device. The images here were captured on Metal. The header was encoded as WebP for the README.

```sh
mantis capture --project samples/FirstLight --quality cinematic --tick 1010 \
  --width 1680 --height 720 --out lighting.png
mantis capture --project samples/Verdigris --quality cinematic --tick 80 \
  --width 1120 --height 540 --out materials.png
for pass in normals roughness; do
  mantis capture --project samples/Ornithopter --quality cinematic --tick 30 \
    --width 780 --height 440 --pass "$pass" --out "$pass.png"
done
mantis capture --project samples/Ornithopter --quality cinematic --tick 30 \
  --width 780 --height 440 --out final.png
```

</details>

[Documentation](docs) · [Beta compatibility](docs/beta-compatibility.md) · [Report a problem](docs/beta-feedback.md) · [Contributing](AGENTS.md) · [Maintainer guide](docs/maintainers.md)

Mantis and its original sample art use the [MIT license](LICENSE). The Crossing also uses [CC0 models](samples/Crossing/ASSETS.md). Preserve the [third-party notices](src/Mantis.Native/README.md#third-party-licenses) and [.NET runtime notices](https://github.com/dotnet/runtime/blob/main/LICENSE.TXT) when redistributing builds.
