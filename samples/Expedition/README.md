# The Expedition

[3D plan](../../docs/high-end-3d.md#showcase-checklist) · [Route test](../../tests/expedition-smoke.cs) · [Route check](../../tools/routes/expedition.json) · [Assets](ASSETS.md)

[![The ridge at sunrise, the climb, the close-up on the summit and the raised flag](../../docs/expedition.jpg)](../../docs/expedition.jpg)

A climber walks up a stony ridge before dawn, climbs a cliff while the sun rises and stands above the clouds. There the camera comes close to her face. Move at any moment and she is yours again, without a cut. A flag at the cairn ends the expedition.

One recorded route plays it in 1 minute 41 seconds.

| Ticks | Where | What to look for |
| --- | --- | --- |
| 1–2198 | Ridge | Feet stay where they land on uneven ground. The skirt and the scarf follow the wind across the ridge |
| 2199–3207 | Cliff | Every hand and boot reaches for a ledge of the scanned rock. She leans away where the cliff hangs over |
| 3208–3310 | Edge | She pulls herself up onto the snow |
| 3824–4544 | Close-up | One camera move from her back to her eyes and past her to the sun. Squint, breath, wonder, smile |
| 5387–5743 | Flag | Hand over hand on the halyard |
| 5744–6073 | Rest | The flag flies |

The hour follows her progress and not the clock, so the sun rises while she climbs, however long that takes.

## Run it

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`. The seed changes nothing.

```sh
mantis play --project samples/Expedition
mantis run --project samples/Expedition --verify --expect-complete --save climb.json
mantis inspect --project samples/Expedition climb.json contact --tick 6073
mantis export web --project samples/Expedition --out artifacts/expedition
dotnet run tests/expedition-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device.

| Action | Keyboard and mouse |
| --- | --- |
| Walk, climb, raise the flag | WASD |
| Run | Shift |
| Look | Mouse |
| Climb the cliff | Walk against it |
| Take over from the close-up | Any direction or Space |
| Follow camera or the nearest fixed camera | Tab |

The fixed cameras are the bookmarks for comparing pictures: `start`, `ridge`, `foot`, `wall`, `edge` and `cairn`. The state names the current one in `camera.name`.

## How it works

**Contact.** On the ground, [foot placement](../../docs/animation.md#foot-placement) holds each planted boot where it landed. On the cliff, [Ascent.cs](Ascent.cs) moves a hand and the opposite foot at a time. [Wall.cs](Wall.cs) looks for the deepest ledge within reach on a grid that was measured from the same scan the renderer draws, and [body IK](../../docs/animation.md#full-body-ik) brings the limb there. The state keeps the worst of the visit in `contact`: `slip` and `gap` of planted feet, and `hold`, the distance between a hand and its hold.

**Cloth.** The skirt of the coat, both ends of the scarf and the flag are [simulated](../../docs/cloth.md) in the game, against her legs, her body and the rock. `cloth.stretch` is the largest share of a garment's edges that were ever half as long again as they were cut.

**Face.** [Expressions](../../docs/faces.md) mix the 52 shapes of the head. Eyes jump ahead of the head and blink. On the wall she looks at the next hold.

**Camera.** The close-up is a [timeline](../../docs/timeline.md) over the running game. [Closeup.cs](Closeup.cs) describes the camera by its angle, distance and height around her head, so it begins wherever the player left it. A takeover gives the stick back in the same tick and swings the camera home on the same ring within 54 ticks. A stick still held from the walk does not count as a takeover.

**Light.** The sun and the sky come from [DaySky](../../docs/day-night.md). The haze takes the color of the sky on the side of the sun and across from it.

**Ground.** [Peak.cs](Peak.cs) is a function from a position to a height, drawn as [terrain](../../docs/terrain.md). Snow rounds off over the edge until it goes under the rock of the scan.

## Compare images

Temporal anti-aliasing needs a few frames. Capture a short sequence and use its last frame:

```sh
mantis sequence --project samples/Expedition --tick 4172 --until 4180 --quality cinematic \
  --width 1920 --height 1080 --out artifacts/face
```

The [route test](../../tests/expedition-smoke.cs) requires that planted feet slip less than 5 mm, that hands and boots are within 1 cm of their holds, that the camera never moves more than 14 cm in a tick on the route and never cuts, and that a player who takes over at seven moments of the close-up walks at once. It then compares the ridge and the close-up with Chromium.

## Files

- [Game.cs](Game.cs) holds the rules, the poses, the camera and the state. [Ascent.cs](Ascent.cs) is the climb and [Closeup.cs](Closeup.cs) the scene.
- [Climber.cs](Climber.cs) opens the rig and holds its fabrics, faces, animation graph and hair. [Dress.cs](Dress.cs) simulates what hangs from her.
- [Peak.cs](Peak.cs) holds the lie of the land, [Wall.cs](Wall.cs) the measured cliff.
- [View.cs](View.cs) lights and draws the scene. [Scenes.cs](Scenes.cs) opens the scans.
- [Route.cs](Route.cs) is the recorded input, written as legs. [Sounds.cs](Sounds.cs) synthesizes wind, breath, steps and the flag.
- [Art](Art) holds the surface functions and the scripts that rebuild the climber and the scans.

## Known limits

- It has not been timed on real hardware.
- Hair follows the head and bends in the wind as a whole. Strands do not collide with the scarf.
- Where a thigh lifts high on the cliff, a few edges of the skirt stretch at the hip.
- The mountains around the summit are one mesh without detail for a visitor.
