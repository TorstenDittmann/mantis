# First Light

[![The knight on the overlook above the falls at sunrise](../../docs/first-light.jpg)](Film.cs)

First Light is a real-time Mantis scene. An armoured wanderer walks out of a misty forest, stops at the edge of a gorge and watches the sun come up over a waterfall. The camera settles on the sunrise after about 33 seconds. Water, mist, hair, cloth and foliage keep moving while the camera holds.

It is an ordinary Mantis project. The same code runs on the standard desktop host through WebGPU, with Vulkan on Windows and Linux and Metal on macOS, and in the WebGPU browser export. Gameplay, the camera, walking, the cape and the hair run in the simulation at a fixed 60 ticks per second. The renderer draws every display refresh and interpolates between ticks.

## Run

Build the CLI once with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/FirstLight
mantis run --project samples/FirstLight --verify
mantis capture --project samples/FirstLight --tick 1860 --quality cinematic --out sunrise.png
mantis export desktop --project samples/FirstLight --out artifacts/first-light
mantis export web --project samples/FirstLight --out artifacts/first-light-web
```

The film plays on its own. Drag with the mouse or a finger to orbit the camera, scroll or pinch to zoom, and double-click or press C to return to the film's camera. In a served web export, add `?tick=806` to hold the knight, `?tick=1380` for the falls or `?tick=1860` for the sunrise. The replay ends at tick 2160, but the scene keeps running at the overlook. With the wasm-tools workload installed, `mantis export web` compiles the cape and hair solvers ahead of time, which makes seeking and slower machines much faster. Without it the export falls back to the interpreter.

## CPU checks

The [Checks](Checks/) project runs the original simulation tests without a graphics device. From samples/FirstLight run

```sh
dotnet run --project Checks -c Release -- water
dotnet run --project Checks -c Release -- verify
dotnet run --project Checks -c Release -- contacts
dotnet run --project Checks -c Release -- budget
dotnet run --project Checks -c Release -- detail
dotnet run --project Checks -c Release -- motion
dotnet run --project Checks -c Release -- hair
```

- `water` checks finite trajectories, upstream travel times, splash return heights, impact power and the combined wave field.
- `verify` includes the water check and runs the full timeline twice, inserting extra fractional draws into one run to test that sampling leaves the simulation unchanged. It compares camera matrices, armour transforms and cloth and hair samples once per second. It checks the depth clearance of every cape triangle on every tick and continues for five seconds past the endpoint to verify that the camera holds while the cloth and hair move.
- `contacts` tests separation between the convex hulls of selected armour parts throughout the sequence. Contacts.cs lists the pieces and bonded assemblies. It also checks that planted boots meet the trail and the scabbard stays above it. Add `fast` to sample every 15th tick.
- `motion` reports knee flexion, hair tip and hem travel relative to the chest.
- `hair` compares the [ribbons](../../docs/hair-fur-skin.md#draw-your-own-guides) around the 112 guides with the film's first formula, which wrote every vertex on the CPU, and times both.
- `detail` checks mesh outlines, shared color and shadow triangles, stable levels and casters across camera changes, and the meshes submitted before a cut. It also checks pollen after an orbit and verifies that the flock leaves the final shot.

## Sound

[Soundscape.cs](Soundscape.cs) plays generated wind, boots and falling water from the film's camera. The gorge is a room in an [audio environment](../../docs/audio.md#rooms-portals-and-reverb). Its rim is a portal that opens as the camera nears the edge, so the forest hides the falls until the knight reaches the overlook. In a browser, click once to allow sound.

## Water and spray

Water.cs seeds streams along the river edge and traces their ballistic arcs against the rock heights in Basin.cs. A ledge redirects part of the stream downslope and throws smaller droplets into the air. The pool mesh stores a blend of the nearby strike directions, distances and strengths, and [water.glsl](Art/water.glsl) turns them into moving normals and foam.

The water runs at 43.5% of the main clock. A full uninterrupted 35 m drop takes about 6.1 seconds on screen. Each rebound stores where its source crossed the lip and how long it took to reach the rock, so a surge at the lip drives a later burst of white water at impact. Art/parcels.glsl, a vertex function, evaluates every parcel on the GPU at the current water clock and splats it into the engine's [accumulation layer](../../docs/accumulation.md) as a soft disc facing the camera, adding its charge, its distance, its aeration and its brightness. The baked parcels upload once, so the falls cost the CPU nothing per frame. Art/falls.glsl, a resolve function, rebuilds one body of water from that layer as the original film did: density sets the opacity, its slope gives a normal, flowing noise breaks the sheet up, and clear teal water turns to foam where it is aerated. Five fog volumes in the scene's atmosphere hold the spray where the falls strike the ledge and the pool.

The collision paths and mean impact field are computed once. This approximates steady discharge over fixed rocks. It does not solve pressure or conserve the volume in the pool.

## How it is drawn

- [Look.cs](Look.cs) gives each kind of mesh a [surface function](../../docs/surface-shaders.md) from [Art/](Art/): ground, bark, foliage, litter, rock, water, steel and brass, wool, mail and leather, hair, flowers and fungus, conifers and the sky. Ground, bark, rock, cliff, steel, wool and leather start from scanned [Poly Haven](https://polyhaven.com) texture sets, which [Art/maps.cs](Art/maps.cs) downloads, checks against [Art/maps.json](Art/maps.json) and packs into Art/maps.glb for `mantis prepare` to compress. Each set is projected the way the original viewer placed it: in plate space on the armour, around the trunk on the bark, and onto the plane each face looks along on rocks and cliffs. The functions add moss, wetness, rust and wear on top. It also sets the cascaded sun shadows, a cool sky fill and a strong blue-to-amber key in the ratio the original film used, screen-space ambient occlusion, [fog and light shafts](../../docs/atmosphere.md), HDR bloom and a [screen grade](Art/grade.glsl) that warms with the sunrise.
- [Cull.cs](Cull.cs) groups the forest and the gorge's trees and stones into ground cells and cuts the forest floor and the largest cliffs into tiles. Color and depth use the visible ones. Small plants cast no shadows. `budget` prints the triangles each kind submits. Temporal anti-aliasing stays off, since its motion pass would draw the forest a third time. Multisampling smooths the edges.
- [Levels.cs](Levels.cs) reduces every repeated mesh and terrain tile when the film loads and records how far each level may lie from the source. The camera takes the coarsest level whose estimated error stays under three quarters of a pixel at the near edge of the cell, for its field of view, output height and largest instance. A corner keeps a source vertex, so creases and material inputs carry over, and a tile keeps its border, so neighbours meet at any pair of levels. In the 1.5 seconds before a camera cut, the film submits the next shot's meshes a few at a time where the camera cannot see them, so the cut does not upload them all in one frame.
- [Casters.cs](Casters.cs) gives each sun cascade the coarsest level that stays within 4 mm, 12 mm or 55 mm of the source, about a texel of its map or less. The armour has [shadow levels](../../docs/sun-shadows.md#cheaper-casters-in-far-cascades) too. Casters never depend on the camera, so a held map keeps its cached depth. The two near cascades take them by ground cell and the last one, which covers most of the scene, takes them in one batch for each mesh to save draws. Set `film.FullDetail = true` before drawing, or `FIRST_LIGHT_FULL_DETAIL=1` for a capture or benchmark, to draw the source meshes in every pass and build the hair on the CPU. The `tally` check prints what each kind submits per pass and cascade on the benchmark route after the renderer's culling. Add `meshes` to split it by mesh.
- [Wind.cs](Wind.cs) moves the falling leaves, the pollen and the rooks on the CPU at presentation time. Only visible pollen travels to the renderer in blocks of 256. Pollen glints soften near the lens as the aperture opens. Rooks bank into turns and stop updating once the flock leaves the frame. The grass and flowers sway in [Art/wind.glsl](Art/wind.glsl) and the water parcels fly in [Art/parcels.glsl](Art/parcels.glsl), both vertex functions on the GPU.
- Film.cs controls the Mantis game, camera paths, light, fixed clock and replay. Forest.cs places the forest, Gorge.cs builds the escarpment, cascade and pool, and Knight.cs rigs the knight, cape and hair. Wear.cs dents the plates once on load, and Collision.cs keeps the cape clear of the armour.
- [Art/forge.cs](Art/forge.cs) writes the Sculta lofts, tubes and other solids. The 589 character and equipment parts have 353,020 triangles. The 18 environment meshes have 29,222 triangles before instancing. `mantis prepare` copies the two GLBs and compiles the surface and screen functions into Assets/Prepared.

Compared with the earlier Apple-only viewer, which had its own Metal renderer and scanned texture maps, the materials sample one texture set per surface where the old shader blended several, 3D value noise stands in for the baked wind and impact volumes that shaped the water, the mist uses fog volumes and the pool's wave height is carried in its normals. Its chapter keys are not part of the standard player.

## Edit the scene

Edit the GLSL in Art/ and run `mantis prepare --project samples/FirstLight` with glslang and SPIRV-Cross installed, then `mantis play --watch` to see the change. Prepared outputs are committed, so builds without the shader compilers keep working.

To regenerate the Sculta models, run the generator with the .NET SDK and Bun. It uses sculta-3d 0.4.7 by default. Set SCULTA to use a local CLI. Then prepare again.

```sh
dotnet run --file Art/forge.cs
mantis prepare --project samples/FirstLight
```
