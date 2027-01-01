# The Expedition

[3D plan](../../docs/high-end-3d.md#showcase-checklist) · [Route test](../../tests/expedition-smoke.cs) · [Route check](../../tools/routes/expedition.json) · [Assets](ASSETS.md)

[![The ridge at sunrise, the climb, the close-up on the summit and the raised flag](../../docs/expedition.jpg)](../../docs/expedition.jpg)

[Play it in the browser](https://clever-wind-a632.yeet.page), which needs WebGPU.

A climber walks up a stony ridge before dawn, climbs a cliff while the sun rises and stands above the clouds. There the camera comes close to her face. Move at any moment and she is yours again, without a cut. A flag with the Appwrite logo at the cairn ends the expedition.

One recorded route plays it in 1 minute 56 seconds.

| Ticks | Where | What to look for |
| --- | --- | --- |
| 1–2207 | Ridge | Feet stay where they land on uneven ground and leave prints. The skirt and the scarf follow the wind across the ridge |
| 2208–4155 | Cliff | One limb at a time lets go, reaches for a ledge of the scanned rock and takes her weight. She leans away where the cliff hangs over |
| 4156–4258 | Edge | She pulls herself up onto the snow |
| 4671–5391 | Close-up | One camera move from her back to her eyes and past her to the sun. Squint, breath, wonder, smile |
| 6267–6623 | Flag | Hand over hand on the halyard |
| 6624–6953 | Rest | The flag flies |

The hour follows her progress and not the clock, so the sun rises while she climbs, however long that takes.

## Run it

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`. The seed changes nothing.

```sh
mantis play --project samples/Expedition
mantis run --project samples/Expedition --verify --expect-complete --save climb.json
mantis inspect --project samples/Expedition climb.json contact --tick 6953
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

**Contact.** On the ground, [foot placement](../../docs/animation.md#foot-placement) holds each planted boot where it landed. On the cliff, [Ascent.cs](Ascent.cs) lets one limb go at a time, and the body waits until the new hold bears weight. [Wall.cs](Wall.cs) looks for the deepest ledge within reach. It makes the mesh of the cliff from the same points that the rules search, so a hand that touches the rock in the game touches it on screen. [Body IK](../../docs/animation.md#full-body-ik) brings the limb there. Then [Grip.cs](Grip.cs) shifts the hips over the foot that carries her, swings knees and elbows out of the rock, bends each finger as far as the rock allows and pushes the body back from whatever it still touches. The state keeps the worst of the visit in `contact`: `slip` and `gap` of planted feet, `hold`, the distance between a hand and its hold, and `inside`, how deep a part of the body was in the rock.

**Cloth.** The skirt of the coat, both ends of the scarf and the flag are [simulated](../../docs/cloth.md) in the game, against her legs, her arms, her body and the rock. The shapes they meet have the measured size of her trousers, boots and coat, not that of the bare limbs. `cloth.inside` is how deep the skirt is in her trousers, looked at every 20 ticks. `cloth.stretch` is the largest share of a garment's edges that were ever half as long again as they were cut.

**Face.** [Expressions](../../docs/faces.md) blend with each breath and the wind on her face. Her eyes lead her head toward the next hold, and her lids follow her gaze. At sunrise she blinks against the glare before looking down, then meets the camera with a crooked smile. [Portrait.cs](Portrait.cs) adds freckles, lower lid creases and iris contrast when the textures first load.

**Camera.** The close-up is a [timeline](../../docs/timeline.md) over the running game. [Closeup.cs](Closeup.cs) describes the camera by its angle, distance and height around her head, so it begins wherever the player left it. A takeover gives the stick back in the same tick and swings the camera home on the same ring within 54 ticks. A stick still held from the walk does not count as a takeover.

**Light.** The sun and the sky come from [DaySky](../../docs/day-night.md). The haze takes the color of the sky on the side of the sun and across from it.

**Air.** Loose snow streams over the ground and flakes fly past the camera with the [wind](../../docs/wind.md), which storms over the open ridge, drops in the lee of the cliff and grows again on the way up. She leans against it. Low drifts and whole veils of snow run with it. Boots press prints into the snow and kick some of it up, and the wind fills the prints again. Her breath shows in the cold, faster after hard work.

**Mountains.** [Range.cs](Range.cs) draws the Teton Range from measured elevations, seen from above a sea of clouds.

**Ground.** [Peak.cs](Peak.cs) is a function from a position to a height, drawn as [terrain](../../docs/terrain.md). At the edge it goes under the rock of the cliff.

## Compare images

Temporal anti-aliasing needs a few frames. Capture a short sequence and use its last frame:

```sh
mantis sequence --project samples/Expedition --tick 5163 --until 5171 --quality cinematic \
  --width 1920 --height 1080 --out artifacts/face
```

The [route test](../../tests/expedition-smoke.cs) requires that planted feet slip less than 5 mm, that hands and boots are within 1 cm of their holds, that no part of her body is more than 3 cm in the rock, that the camera never moves more than 14 cm in a tick on the route and never cuts, and that a player who takes over at seven moments of the close-up walks at once. She also has to reach the summit along four lines that nobody recorded. It then compares the ridge and the close-up with Chromium.

## Files

- [Game.cs](Game.cs) holds the rules, the poses, the camera and the state. [Ascent.cs](Ascent.cs) chooses the holds, [Grip.cs](Grip.cs) lays the body on the rock and [Closeup.cs](Closeup.cs) the scene.
- [Climber.cs](Climber.cs) opens the rig and holds its fabrics, faces, animation graph and hair. [Dress.cs](Dress.cs) simulates what hangs from her.
- [Peak.cs](Peak.cs) holds the lie of the land, [Wall.cs](Wall.cs) the cliff and [Range.cs](Range.cs) the mountains.
- [View.cs](View.cs) lights and draws the scene. [Scenes.cs](Scenes.cs) opens the scans.
- [Route.cs](Route.cs) is the recorded input, written as legs. [Sounds.cs](Sounds.cs) holds the recordings of wind, breath, steps, cloth and rope, and the game mixes them by the strength of the wind.
- [Web](Web) holds the page that players get, without the replay and debug controls: `mantis export web --player --project samples/Expedition --out artifacts/expedition`.
- [Art](Art) holds the surface functions and the scripts that rebuild the climber and the scans.

## Showcase

This is the scene for [SHOW-05](https://github.com/TorstenDittmann/mantis/issues/315). Its [test](../../tests/expedition-smoke.cs) measures foot and hand contact, cloth, expressions, camera steps, seven takeovers and four more lines up the cliff.

## Known limits

- It has not been timed on real hardware.
- Hair follows the head and bends in the wind as a whole. Strands do not collide with the scarf.
- Where a thigh lifts high on the cliff, a few edges of the skirt stretch at the hip.
- Fingers and boots may sink up to a centimeter or two into the rock, and sleeves a little more in the middle of a reach.
- Prints do not change the ground. They are drawn on it, and fade when the wind has filled them.
