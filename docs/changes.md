# Changes

What each release adds and what to do with an existing game. [Upgrade a game](upgrades.md) has the steps that are the same for every release. The website reads its list of releases from this page.

## 0.4.3

2 January 2027

- Clear coats for paint and varnish, lamp patterns from pictures, profiles or IES files, and lens flares for lamps and the sun
- Flow XDoG ink lines and vGPU shading helpers in project shaders, with four samples: Midnight, Lacquer, Etch and Orbit
- `HairRibbons` builds hair from guides you move yourself on the GPU
- Optional specular antialiasing for glossy glints and reactive TAA for bright flashes
- Steadier sun shadows on long camera views, no pose updates for unseen characters, and render and compute GPU timings in the browser
- `audit` finds faces lying in the same plane that flicker

<!-- picture: rain-lamps, Lamps in the rain -->

### Upgrade from 0.4.2

Rebuild the game. All new effects default to off.

- **Custom surface shaders.** The lit shader template changed, so games with surface or unlit functions in `Art/prepare.json` must run `mantis prepare` with the same target as before, or export stops with a "stale" error. Models and textures you prepared stay current, and `coat`, `coatRoughness`, `patternUv` and `patternSize` are free to use as your own names again. Screen, resolve and vertex functions do not have to be prepared again.

## 0.4.2

29 December 2026

- Large particle pools scan fewer slots for bounds and upload only the changed instances
- Render profiles report WebGPU transfer bytes and calls, and benchmark receipts record the engine revision, renderer modules and peak memory
- Skinned meshes streamed before their first pose no longer draw torn shapes with `CompactGeometry`
- First-person arms, gloves and grips rebuilt or refined across climbing, mining, racing and The Storm

<!-- picture: deepglow, Deepglow -->

### Upgrade from 0.4.1

Rebuild the game. Prepared assets stay current.

- **Hardware references.** Recapture saved reference benchmarks that reported `peakWorkingSetBytes: 0`. Comparison also checks the engine source revision and renderer module IDs, even with `--cross-device`. See [hardware references](hardware-references.md).

## 0.4.1

29 December 2026

- Games that own their main loop can record sound in offscreen and headless runs, mixed tick by tick
- Tree leaves stay visible with `FuseMotion` and `GpuDriven`
- Clearer cameras, tool grips and gauges across the showcase games, and Switchback's road surfaces restored

<!-- picture: switchback, Switchback -->

### Upgrade from 0.4.0

Rebuild the game. Prepared assets stay current.

## 0.4.0

28 December 2026

- Install and update with one command, or with mise
- Coding agents that play a game step by step, see a picture of it and look up the engine's classes
- New games that are connected to Claude Code and Codex from the start
- Night Parade, a yokai hunter on a painted island, still in progress
- Terrain and plants that prepare in small steps during play
- Fewer shader builds in the middle of play
- Clouds, rain, snow and smoke in brush strokes, and a Milky Way
- Far trees that keep the color of near ones

<!-- picture: night-parade, Night Parade -->

### Upgrade from a beta

Rebuild the game. If it has `Art/prepare.json`, run `mantis prepare` with the same target as before, or its export stops with a "stale" error. This is needed once for 0.4, not for each 0.4.x release.

- **Terrain that streams.** In a scene with a [`DetailStream`](terrain.md#streaming-weight-maps), a new tile shows the first material until its weight map is ready, and edited ground keeps its last map and plants until the new ones are. Set `Wait = true` for a capture or a seek.
- **Loading on the desktop.** `mantis play` and exported games open their window at once and compile the shaders of the last start behind the [loading bar](pipeline-cache.md).
- **Custom shaders.** `windGust` is now a [function of the engine](wind.md). Rename a function of your own that has this name.

A game from beta.12 or older also meets these changes:

- **Camera depth** is reversed on the GPU, and surface and resolve shaders prepared before are rejected. Keep your projection matrices, because the host reverses depth itself.
- **Web exports** on one site keep separate pipeline records. Export to a fresh directory.
- **Recordings** of a `PartyGame` use the format `mantis.game/3`, with each player's commands and seat changes. Other games keep theirs.

And from beta.11 or older:

- **`Draw` has a fourth argument** since beta.9. Replace `Draw(bool is3D, float aspect, float yaw)` with `Draw(bool is3D, float aspect, float yaw, float blend)`, delete any `Interpolates` override, and use `blend` for whatever moves. See [smooth motion](projects.md#smooth-motion-on-fast-displays).
- **Enter** works as Jump in command games, as Space does, so it confirms menus.
- **Plants and terrain** blend between detail levels. `FoliageLayer.Blend = false` switches plants at once, and `TerrainGeometry.ShadowError` trades the detail of far shadows for speed. See the [terrain guide](terrain.md).
- **Rain** reaches open ground that coarse terrain shadows used to keep dry.

## 0.4.0-beta.13

27 December 2026

- At the Mountains of Madness, a horror game in fourteen chapters, and more than 20 other new games and samples
- Split-screen play for up to four people and online rooms for desktop and browser players
- A 2D kit with tile maps, physics and lamps
- Caves to dig, ground that holds ruts, and levels from a seed
- Rewind, instant replays and photo mode
- Soft bodies that spring back and solids that break into pieces
- Dialogue, subtitles and translations
- Android and iOS apps
- Playtests, guides and playable examples in the installed tool

<!-- picture: madness, At the Mountains of Madness -->

## 0.4.0-beta.12

23 December 2026

- Oathbreaker, a sword fighting game in a vampire's castle
- Live bounce light that follows walls, lamps and moving objects
- A cinematic timeline that players can skip
- Facial animation and dialogue mouths
- Seasons in which leaves turn, fall and sprout again

<!-- picture: radu, Oathbreaker -->

## 0.4.0-beta.11

22 December 2026

- Spanbreaker, a race across the bridge of the film
- Mesh and texture detail that streams within memory budgets
- Levels of detail that blend on terrain and plants
- Cheaper reflections, rain fog and lamp glow

<!-- picture: spanbreaker, Spanbreaker -->

## 0.4.0-beta.10

22 December 2026

- Ready-made fire, smoke, explosions, sparks and dust
- One wind through plants, rain and smoke
- Rain and snow that stop at roofs
- Crash reports, and play that goes on through sound errors
- Frame traces that name the cause of a slow frame

<!-- picture: tinderbox, Fire and smoke -->

## 0.4.0-beta.9

22 December 2026

- Navigation meshes and crowds
- Hinges, springs, ropes and joint limits
- Full-body IK and foot placement
- Breakable structures
- Seeded heightmap terrain
- Baked indirect light

<!-- picture: ruin, Breakable structures -->

## 0.4.0-beta.7

21 December 2026

- Rigid bodies
- Climbing, ledge hangs and mantles
- Animation state machines and blend spaces
- Camera rigs that avoid walls

<!-- picture: c-daylight-460, Climbing -->

## 0.4.0-beta.6

21 December 2026

- The Bridge Wakes, a film drawn in real time
- Scenes that the GPU culls by itself
- Asset checks and hot reload for games with their own main loop

<!-- picture: b-poster, The Bridge Wakes -->

## 0.4.0-beta.5

20 December 2026

- Rain, snow, wet surfaces and lightning
- Temporal anti-aliasing
- Render debug captures and pixel tracing
- Projected decals
- Exposure, grading, depth of field and motion blur

<!-- picture: c-rain-1860, Rain -->

## 0.4.0-beta.4

18 December 2026

- Surface shaders written by the project
- First Light
- Object picking and camera bookmarks
- Up to 1,024 local lights

<!-- picture: sunrise, First Light -->
