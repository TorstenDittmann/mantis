# The Courtyard

[Play it in the browser](https://calm-bird-f9c8.yeet.page/) · [3D plan](../../docs/high-end-3d.md#the-courtyard) · [Route test](../../tests/courtyard-smoke.cs) · [Route check](../../tools/routes/courtyard.json)

[![The square in daylight, the terrace at sunset, the arch in rain and the hall at sunset](../../docs/courtyard.jpg)](../../docs/courtyard.jpg)

A small European square to walk, climb and look around in. The way to the lantern in the hall is locked, and the key hangs on a terrace above the square. Climb the trellis, take the key, come down the stair, draw the bolt on the gate, walk through the shaded arch, unlock the door and light the lantern.

One recorded route plays the whole visit in 45 seconds. It runs in daylight, at sunset and in rain with the same input, so any tick can be compared across them. The scene joins the engine's weather, shadows, lamps, reflections, room acoustics, climbing, camera rigs and skeletal animation, and adds no engine code of its own.

| Ticks | Where | What to look for |
| --- | --- | --- |
| 1–70 | Square | The fixed view from the far edge |
| 71–396 | Follow | Across the square to the trellis |
| 397–555 | Trellis | Each hand stays on its batten while the body rises. At the top the traveller pulls up onto the terrace |
| 751 | Terrace | The key, then along the balustrade and down the stair |
| 1403 | Gate | The bolt and the swinging gate |
| 1775–2066 | Square and arch | Wet setts at a grazing angle, lamps in the paving, dry flagstones under cover |
| 2067–2323 | Door | Contact shadows, the brass handle and glass, and the hall through the open door |
| 2324–2731 | Hall | Window light and firelight, then the lantern |

## Run it

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`. The seed picks the light and weather.

| Seed | Condition |
| --- | --- |
| 0 | Daylight |
| 1 | Sunset |
| 2 | Rain, 150 seconds after it started, so the paving is soaked |
| 3 | The rain's light on dry stone, the reference for the wet surfaces |

```sh
mantis play --project samples/Courtyard --seed 2
mantis run --project samples/Courtyard --seed 2 --verify --expect-complete --save rain.json
mantis inspect --project samples/Courtyard rain.json hands --tick 450
mantis export web --project samples/Courtyard --out artifacts/courtyard
dotnet run tests/courtyard-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device. Add `?seed=1` to the exported page for sunset.

| Action | Keyboard and mouse |
| --- | --- |
| Walk, run | WASD, Shift |
| Look | Mouse |
| Climb | Walk into the trellis. C lets go |
| Take, open, light | F |
| Next light or weather | R |
| Follow camera or the fixed cameras | Tab |

The fixed cameras hand over as the traveller walks: the far edge of the square, under the arch, beside the door and the hall.

## Compare images

Screen reflections and temporal anti-aliasing read the previous frames. A single `capture` has none, so its wet paving misses the lamps. Capture a short sequence and use its last frame. Eight frames of history are enough:

```sh
mantis sequence --project samples/Courtyard --seed 2 --tick 1852 --until 1860 --quality standard \
  --width 1920 --height 1080 --out artifacts/courtyard-rain
mantis sequence --project samples/Courtyard --seed 3 --tick 1852 --until 1860 --quality standard \
  --width 1920 --height 1080 --out artifacts/courtyard-dry
```

The [route file](../../tools/routes/courtyard.json) pins 1920 × 1080 at the standard preset, the rain seed and five segments with their tolerance. Use it with the [route tool](../../docs/route-checks.md) to compare two revisions on one device.

[The route test](../../tests/courtyard-smoke.cs) replays all four seeds and requires identical events, positions and hands on every tick. It then renders the arch and the door on the desktop and in Chromium at 640 × 360 and the review preset. The open paving must differ clearly between rain and dry stone, the flagstones under the arch less than a quarter as much, and the two hosts by less than 3/255 on average.

## Light

The renderer's sun is white and has a fixed strength. [Mood.cs](Mood.cs) therefore gets the color and brightness of the sunlight from the white balance and the exposure. Every other light, the sky, the lamps and the fog are written down as they should look in the image and divided by the same factor. The low orange sun at sunset is this white balance, not a colored sun.

Light inside comes from environment maps baked at startup for the square, the passage and the hall, plus the lamps and the fire. There is no baked or bounced light between surfaces, so a wall does not pick up color from the paving in front of it. [Baked light](../../docs/baked-light.md) can add it later. The lamps outside cast no shadows, because their twelve shadow views cost about 6 ms per frame on an Apple M3 Pro.

Rain draws its streaks as thin transparent quads instead of the engine's own, which are wide close to the camera. They wrap around the camera and stop at the arch and the hall. The gray sky has no haze, because the ray march for it hardly shows across the square.

## Files

- [Level.cs](Level.cs) holds the measurements in meters, the colliders and the sheltered boxes. [Architecture.cs](Architecture.cs) builds the masonry, timber, ironwork, ivy and the country beyond with [Mason.cs](Mason.cs). [Props.cs](Props.cs) places the scanned plants and furniture.
- [View.cs](View.cs) draws the scene and [Traveller.cs](Traveller.cs) dresses the skinned figure and holds its animation graph. [Scenes.cs](Scenes.cs) loads the large scenes when they are first drawn, so a headless run never decodes a texture.
- [Sounds.cs](Sounds.cs) synthesizes the fountain, rain, fire, footsteps and mechanisms.
- [Route.cs](Route.cs) is the recorded input, written as legs. [Game.cs](Game.cs) holds the rules, cameras and state.

**Reference images.** [docs/courtyard](../../docs/courtyard) holds one 1280 × 720 image per seed at ticks 460, 1860, 2003, 2240 and 2600, and a clip per condition of the climb, the arch and the door. Lavapipe rendered them from commit fb2860e with the standard preset, and Torsten Dittmann approved them on 2026-12-22. Each image needs eight ticks of history, so render it with `mantis sequence --project samples/Courtyard --seed 2 --tick 1995 --until 2003 --width 1280 --height 720 --out DIR` and compare the last frame. A second run on the same machine gave identical pixels. Between desktop and browser the route test allows an average difference of 3/255.

**Provenance.** The code, the layout of the square, the sounds and the two models from [Threshold](../Threshold/README.md), `courtyard.glb` and `lantern.glb`, are made for Mantis and ship under the repository's [MIT license](../../LICENSE). `Art/lantern.sculta` rebuilds the lantern, and the doorway comes from [create_door.py](../Threshold/Art/create_door.py). The traveller, plants, furniture and photographed surfaces are CC0. [ASSETS.md](ASSETS.md) names every source and the commands that rebuild the files. The iron and linen finishes are generated from [Art/finishes.json](Art/finishes.json) with pinned seeds. The interface uses Noto Sans under the [SIL Open Font License](Assets/ui-OFL.txt).

## Known limits

- Feet are not fitted to the stair treads, so a foot can cut slightly into a step on the way down.
- The first frame after a camera cut has no history. In rain its reflections appear one frame later.
- Frame time misses the target of p95 at or below 16.67 ms at 1920 × 1080, standard preset, on an Apple M3 Pro. Commit 1c9b761 measured a p95 of 21.5 ms in daylight, 29.5 ms at sunset and 33.4 ms in rain over the full route. Later commits removed the lamps' shadows and the haze in rain. They were not measured. Torsten Dittmann accepted the frame rate after playing commit 7e93ae1 on that Mac.
- In rain, small bright specks flicker on the wet setts close to the camera.
- The first frame takes about 2.5 seconds on that Mac, because it decodes the textures and bakes the environment maps.
