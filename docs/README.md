# Mantis documentation

New to Mantis? [Install Mantis](install.md), then read [Build your own game](projects.md). [Supported systems](supported-systems.md) lists the operating systems, browsers, controllers and graphics cards. To let a coding agent work on your game, [set up the MCP server](agents.md).

[Make a good game](making-games.md) is the way from an idea to something worth playing. The [examples](../examples) are small games in one file each, about one subject each. [Recipes](recipes.md) have the few lines for shots, health, items, doors, waves and a new try after death. `mantis docs` lists, searches and prints all of this from the installed tool, without a network.

## Gameplay and simulation

- [Game loop](projects.md#api) with a fixed 60 ticks per second, independent of the frame rate, and optional interpolation for smooth motion on faster displays

- [Custom desktop loop](game-loop.md) with raw platform events and a configurable tick rate

- [Rigid-body physics](physics.md#rigid-bodies) with spheres, capsules, cylinders, convex hulls, compound shapes and fixed triangle meshes, plus [hinges, sliders, welds, motors, springs and ropes](physics.md#joints) that can break. [Queries](physics.md#ask-the-world) and [trigger areas](physics.md#watch-an-area) see every body, and [layers](physics.md#sort-bodies-into-layers) decide what meets. The same inputs give bit-identical results on desktop and in WebAssembly

- [Character movement](physics.md) over steps, ramps and moving platforms, with [climbing, hanging and mantling](physics.md#climb-hang-and-mantle)

- [Game AI](ai.md) with behavior trees, sight, [hearing around corners](ai.md#hear-around-corners), and decision traces that explain each change of action on a replay

- [Seeded heightmap terrain](terrain.md) with streaming, digging, roads, blended materials, scattered foliage, saved edits and detail levels that meet without cracks

- [Loose sand, snow and mud](loose-ground.md) that wheels, feet and ploughs push aside, that piles up and slides, and that keeps its ruts

- [Caves and ground to sculpt](caves.md): smooth tunnels, overhangs and islands that stream, can be dug and filled, and carry rigid bodies and characters

- [Water](water.md): waves, tides, rivers, waterfalls and ripples, with rigid bodies that float, hulls that fill and characters that swim, with the same result with and without graphics

- [Breakable structures](structures.md) that carry their own weight, collapse when they lose a support and stay broken when an area streams out and back

- [Solids that can be cut and broken](cutting.md), again and again, with a blade or by a hard hit, and with a material of their own inside
- [Soft bodies](soft-bodies.md) such as jelly, tires and creatures, which squash, keep their volume and spring back
- [Dungeons, towns and tile layouts from a seed](levels.md), checked so that every room, key and exit can be reached

- [Navigation meshes and crowds](navigation.md) with shortest paths, local updates when walls break or doors close, agents that avoid each other, and [jumps, climbs and drops](navigation.md#jump-climb-and-drop) that disappear with their ledge

- [Street traffic](traffic.md) with lanes, signals, junctions and crossings, and people who wait at the kerb

- [Editable voxel worlds](voxels.md) with raycasts, collision queries, chunk streaming and persistent edits

- [Multiplayer](network.md) with server authority, input validation, client prediction and reconciliation

- [Online play](online.md) for browsers and desktop players in one room, over encrypted WebSockets with an invitation for each player

- Optional [TCP transport](transport.md) with mutual TLS for native clients and headless servers

- [High scores that a server checks](high-scores.md) by playing the inputs of each run again

- [Player profiles](saves.md) with save migration and recovery from a backup

- [Crash reports](crash-reports.md) that name the error, versions and hardware, and play the crash again from its inputs

## Rendering

- [2D games](2d.md) with tile maps, sprite clips, 2D physics, lamps with shadows, a camera for pixel art, and imports from Aseprite, Tiled and LDtk

- Shared [WebGPU renderer](render-graph.md) for desktop and browser, with 2D sprites, 3D meshes and instancing

- [Camera rigs](cameras.md) with follow and aim constraints, wall avoidance, blends and cuts

- [Cinematic timeline](timeline.md) for cutscenes with shots, character clips, sound and effects that can be paused and skipped

- [Shake, hit stop, slow motion](game-feel.md), easing, springs, seeded random numbers and noise

- [Split screen](split-screen.md) for two to four players, each with their own controller, bindings, view and interface

- [Multiple cameras](camera-views.md), render textures, picture-in-picture views and lens effects

- [Cascaded sun shadows](sun-shadows.md), contact shadows and shadow maps for [point lights and spotlights](local-lights.md)

- [Lamp patterns](local-lights.md#shape-the-light-of-a-lamp) from pictures and measured IES files, on surfaces and in fog

- [Image-based lighting](environment-lighting.md), [reflection probes](reflections.md), screen-space reflections and ambient occlusion

- [Live indirect light](live-light.md) from probes that the GPU traces while the game runs

- [Baked indirect light](baked-light.md) with lightmaps for static surfaces and probes for moving objects

- [Day and night](day-night.md): a physical sky, sun, moon, stars and exposure from the hour and the weather

- [Fog](atmosphere.md), clouds, light shafts and [weather](weather.md) including rain, puddles, snow and lightning

- [Sea and rivers](water.md#draw-it) with refraction, foam, caustics and the view under water

- [Wind](wind.md) whose gusts cross grass, trees and smoke in turn, and grass that yields to bodies and blasts

- [Seasons](seasons.md) in which leaves turn, fall and sprout again, on near plants and on distant ones

- [Fire, smoke and explosions](fire-and-smoke.md), [GPU particles](particles.md), [impact and destruction effects](impacts.md), [projected decals](decals.md) and [accumulation layers](accumulation.md) for water and smoke

- [HDR](hdr.md), tone mapping, bloom, auto exposure, [color grading](post-effects.md), depth of field, motion blur and [lens flares](post-effects.md#lens-flares)

- MSAA, [temporal anti-aliasing](temporal-antialiasing.md) and [dynamic resolution](dynamic-resolution.md)

- [HDR screens](hdr.md#show-highlights-on-an-hdr-screen) with highlights brighter than white

- [Edge smoothing](edge-smoothing.md) in one cheap pass, for players without temporal anti-aliasing

- [Impostors](impostors.md) that show distant trees as lit pictures on a few triangles

- [Level of detail and occlusion culling](visibility.md), [breakable parts](visibility.md#breakable-parts), static shadow caching and [pipeline caching](pipeline-cache.md)

- [Compact vertices, meshes without a CPU copy and uploads streamed within a budget](mesh-memory.md)

- [Mesh levels and texture levels that load as the camera moves, within memory budgets](detail-streaming.md)

## Assets, materials and animation

- [Asset import](assets.md#format-limits) for glTF 2.0 (GLB), OBJ, MagicaVoxel (VOX) and PNG sprite atlases

- [Photo scans](scans.md) split into parts with levels that load as needed, and credits that reach the exported game

- [Captured scenes](splats.md) as Gaussian splats, sorted together with models, with hand-placed colliders

- [Clusters](clusters.md) for very dense scans, where every place of the surface picks its own detail (experimental)

- [Nested prefabs](prefabs.md), named model parts, [Blender reimport](reimport.md) and [procedural modeling with Sculta](sculta.md)

- [Skeletal animation](animation.md) on the CPU or GPU, with layered [state machines and blend spaces](animation.md#state-machines)

- [Motion matching](motion-matching.md) for natural starts, stops and turns

- [Faces and morph targets](faces.md) with expressions, [dialogue mouths](faces.md#dialogue) and blinking

- [Full-body IK](animation.md#full-body-ik) with foot placement, [retargeting](animation.md#retarget-clips) between skeletons and [root motion](animation.md#root-motion)

- [Cloth](cloth.md) for flags, coats and nets, with wind, collision, [layers that keep apart](cloth.md#keep-layers-apart) and a cheap form far away

- [Hair, fur and skin](hair-fur-skin.md) with light that shines through from behind, and cheaper forms far away, and [long hair that moves and collides](hair-fur-skin.md#let-hair-move)

- [Physically based materials](materials.md) with metallic, roughness, normal and emissive maps, [clear coats for car paint](materials.md#cover-paint-with-a-clear-coat), [light through leaves and cloth](materials.md#let-light-through-leaves-and-cloth), [transparency and refraction](surface-maps.md)

- Custom GLSL [vertex and surface shaders](surface-shaders.md), [screen effects](screen-shaders.md) and per-instance material parameters

- [Shapes and curves](shapes.md) made in code, from capsules to pipes and solid text, each with a collider that fits

- [Texture compression](preparation.md), [procedural texture baking](finishes.md), [mesh simplification and ray colliders](mesh-details.md)

- Desktop [hot reload](hot-reload.md) for meshes, textures, materials and shaders without losing the current tick or camera

## Input, UI and audio

- [Remappable controls](bindings.md) for keyboard, mouse and gamepad, plus controller rumble and browser touch controls

- [Desktop windows](../src/Mantis.Platform/README.md) with monitor selection, fullscreen modes, mouse capture, clipboard and text input

- [HUDs and menus](ui.md) with layouts, themes, form controls, dialogs and keyboard or gamepad navigation

- [TTF, OTF, WOFF and WOFF2 fonts](fonts.md) with fallback faces, text wrapping and CJK line breaking

- [Dialogue, subtitles and translations](dialogue.md) with choices, conditions, plural forms, and warnings for missing texts

- [Spatial audio](audio.md) with WAV and Ogg Vorbis streaming, distance attenuation, occlusion and Doppler shift

- [Rooms, portals and reverb](audio.md#rooms-portals-and-reverb) that change how sounds carry through a level

- [Mixer buses](audio.md#buses-and-effects) with reverb, delay, filters, compression and limiting

## Replay, testing and debugging

- [Deterministic replay](replay.md) with seeded runs, [recorded inputs](commands.md), [checkpoints](checkpoints.md) and live takeover

- [Rewind, instant replays, ghosts and photo mode](rewind.md) in live play, within a memory budget

- [Headless tests](testing.md) with state assertions, replay verification and an option to stop on a named event

- [Recording comparisons](replay.md#find-the-first-difference) that report the first changed tick, object, field and values

- [A live browser page](live.md) that swaps in code and asset edits while the scene runs, for watching agents work

- [Side-by-side reviews](replay.md#review-a-change) with a shared timeline, event history and playable browser builds

- [Play as an agent](agent-play.md): walk to places and press buttons in a game without a window, see the result, and save the way as its replay
- [Playtests](playtest.md) that play a whole game and report flicker, black pictures, surfaces that overlap or face the wrong way, broken sound, slow spots, a stuck player and holes for cheaters in an online game, with one sheet of pictures over time

- [Object picking and camera bookmarks](picking.md), [render pass captures and pixel inspection](render-debug.md)

- [Debug drawing](debug-drawing.md) of colliders, contacts, joints, routes, sight cones, sounds, lights and your own shapes over any frame

- [Frame traces](frame-traces.md) that explain why a window or page stuttered

- [CPU geometry audits](geometry-audit.md) and [frame profiling](render-profiling.md) with per-pass GPU timings on supported hardware

- [MCP server](agents.md) for coding agents to build, run, inspect, compare and export projects

## Distribution

- [Self-contained desktop builds](shipping.md) for Windows, macOS and Linux, with cross-platform packaging

- [Android and iOS apps](phones.md) with touch controls

- [Static web exports](projects.md#ship-a-build) with WebAssembly, WebGPU and optional ahead-of-time compilation

- [A page for players](player-page.md) that shows only the game, with your own HTML and style if you like

- [Embedded assets or external packs](assets.md#ship-assets-in-packs) with background loading

## Project

- [Changes](changes.md), [upgrades](upgrades.md), [known problems and reports](feedback.md) and [releases](releases.md)
- [Maintainer guide](maintainers.md) and [testing](testing.md)
