# The Wilderness

[3D plan](../../docs/high-end-3d.md#showcase-checklist) · [Route test](../../tests/wilderness-smoke.cs) · [Route check](../../tools/routes/wilderness.json) · [Assets](ASSETS.md)

[![The ferns in the morning sun, the clearing, the climb and the view from the ridge](../../docs/wilderness.jpg)](../../docs/wilderness.jpg)

A walk on a gusty morning. The trail leads through dense fir forest into a clearing with tall grass, climbs a wooded slope and ends at a cairn on a mountain ridge. Then it goes back the same way. Ground, trees and stones load around the traveller, and the trailhead is unloaded long before the ridge.

One recorded route plays the 845 m in 5 minutes 35 seconds.

| Ticks | Where | What to look for |
| --- | --- | --- |
| 1–584 | Trailhead | A fixed camera between the trunks |
| 585–3697 | Forest | Trees dissolve from one detail level into the next while the camera moves. From 1937 a low camera stands in the ferns, against the sun |
| 3698–5900 | Clearing | Gusts cross the tall grass, and it gives way under the feet. The first camera stands 95 cm above the trail |
| 5901–8334 | Climb | The path is cut into the slope. No step may show between two tiles of ground |
| 8335–11156 | Ridge | The last trees, the grass of the crest and the mountains beyond the loaded ground. The trailhead is unloaded at 9356 |
| 11157 | Cairn | The turning point |
| 11490–12349 | Ridge | The fixed camera behind the cairn |
| 12350–19254 | Way back | The same ground from the other side, mostly at a run. The trailhead is back at 14886, 260 m before the traveller |
| 19255–20075 | Home | The trailhead from its second camera |

## Run it

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`. The seed changes nothing.

```sh
mantis play --project samples/Wilderness
mantis run --project samples/Wilderness --verify --expect-complete --save walk.json
mantis inspect --project samples/Wilderness walk.json terrain --tick 9400
mantis export web --project samples/Wilderness --out artifacts/wilderness
dotnet run tests/wilderness-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device.

| Action | Keyboard and mouse |
| --- | --- |
| Walk, run | WASD, Shift |
| Look | Mouse |
| Follow camera or the nearest fixed camera | Tab |

The fixed cameras are the bookmarks for comparing pictures: `trailhead`, `ferns`, `clearing`, `last-trees`, `ridge` and `home`. The state names the current one in `camera.name`.

## How it works

**Ground.** [Valley.cs](Valley.cs) is a function from a position to a height, so nothing about the valley is stored. [Terrain](../../docs/terrain.md) keeps the tiles within 224 m of the traveller and loads at most one per tick. The state counts them: `terrain.tiles`, `peak`, `loaded`, `evicted` and `behind`, the most tiles that ever waited. Needles, moss, rock and the trail are photographs that blend by the height of their detail.

**Plants.** Every fir, fern, tuft and stone comes from a seed and the ground below it, so a tile that returns has the same trees. The game reads the same places for collisions. Worker threads place the plants of a new tile before it comes into reach. A fir is a scan with 6,000 to 11,000 triangles next to the camera, two simpler meshes behind it and an [impostor](../../docs/impostors.md) in the distance. After changing a fir or `Plants.Impostors`, run `mantis bake --project samples/Wilderness`. `Valley.TreeSpacing` is the one number to raise when the forest costs too much.

**Wind.** One [wind field](../../docs/weather.md) moves trunks, branches, needles, ferns and grass, so a gust crosses the clearing visibly. Shadows of the nearest trees sway too. Those farther away stand still, so their shadow maps are drawn only when the camera has moved far enough.

**Far country.** One mesh of 16,000 cells holds everything beyond the loaded ground. It sinks below the real ground near the camera and carries the height of the crowns in the forest.

**Light.** The sun stands where it would on an August morning at 47° north, through [DaySky](../../docs/day-night.md), with four shadow cascades to 130 m and mist that thins out towards the ridge. Under the trees the exposure is almost a stop higher.

## Compare images

Temporal anti-aliasing needs a few frames. Capture a short sequence and use its last frame:

```sh
mantis sequence --project samples/Wilderness --tick 2292 --until 2300 --quality standard \
  --width 1920 --height 1080 --out artifacts/ferns
```

The [route test](../../tests/wilderness-smoke.cs) requires that the traveller never leaves the ground, never touches a tree and stays within 60 cm of the trail, that at most one tile loads per tick and at most 200 are resident, and that ground and trees of the trailhead return bit for bit. On the desktop it checks that a tile which loads in view does not make the picture jump. It then compares two bookmarks with Chromium.

## Files

- [Valley.cs](Valley.cs) holds the lie of the land, the trail and where everything grows. [Plants.cs](Plants.cs) holds what grows there, its detail levels and its wind.
- [View.cs](View.cs) lights and draws the scene. [Scenes.cs](Scenes.cs) opens the scans.
- [Route.cs](Route.cs) is the recorded input, written as legs. [Game.cs](Game.cs) holds the rules, cameras and state.
- [Traveller.cs](Traveller.cs) dresses the skinned figure. [Sounds.cs](Sounds.cs) synthesizes the wind and the footsteps.
- [Art](Art) holds the surface functions and the scripts that rebuild the scans.

## Showcase

This is the scene for [SHOW-03](https://github.com/TorstenDittmann/mantis/issues/313). Its [test](../../tests/wilderness-smoke.cs) checks the streaming budget, that the trailhead returns unchanged and that a loading tile does not show. Times on real hardware and a review are open.

## Known limits

- It does not reach 60 FPS on an Apple M3 Pro. In a 1920 × 1080 window at Standard it runs at 21 to 24 FPS among trees, ferns and tall grass, 36 on the climb and 45 on the ridge. [The timings](../../docs/progress/2026-12-22-wilderness-timings.md) say what costs the most. A software renderer counts 1.1 to 1.4 million triangles in most frames and 2.2 to 2.3 million when a far shadow map is redrawn.
- Bark looks soft when the camera stands right beside a trunk.
- The far country is only color, so forest beyond 224 m has no single trees.
