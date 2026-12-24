**SHOW-05: The Expedition, a walk, a climb and a close-up that the player can take over.**

[Issue #315](https://github.com/TorstenDittmann/mantis/issues/315) · [Sample](../../samples/Expedition/README.md) · [Assets](../../samples/Expedition/ASSETS.md)

`samples/Expedition` follows one clothed climber up a stony ridge, up a scanned cliff and through a cinematic close-up at sunrise to a flag. It uses `ANIM-05` for contact, `ANIM-06` for the coat, the scarf and the flag, `ANIM-08` for her face and `CAM-02` for the close-up, all in one game without a cut. It needed no change to the engine or its shaders.

After a first review on a Mac, the second version replaced the cliff, the boulders, the mountains, the ground, the knitwear and the hair, and reworked the climb. The first version climbed on a coarse grid beside a scanned mesh, so hands and knees went through the rock. Now the mesh and the rules share the same points.

A second review found the coat in her legs, a run that looked like slow motion, and snow that fell only when the camera faced the start of the ridge. The colliders of the cloth now have the measured size of the trousers and the coat, `Art/motion.py` solves a run of its own with a cycle of 0.72 seconds, and the flakes tell the renderer where they are.

What the numbers on the recorded route say:

- Planted feet slip at most 1 mm and stay within 6 cm of the ground, where a step onto a stone pulls the back foot up. Elsewhere it is 2 cm. Hands and boots on the cliff are on their holds to the millimeter, and no part of her body is more than 1 cm in the rock.
- On foot the skirt goes at most 3 mm into her trousers. On the cliff it is up to 4.3 cm deep in the crease of a knee that she pulls up to her chest.
- At most 5% of a garment's edges are ever half as long again as cut, all while she climbs.
- The camera moves at most 11 cm and 0.035 rad in a tick. After a takeover at seven moments of the close-up it moves at most 16 cm and 0.075 rad, and she walks 63 cm in the next half second.

Ten mistakes worth knowing about:

- `FootPlanter` reports no gap and no drift when a foot never plants. The legs had their contact at the ankle, so no foot ever came within `ContactHeight`. The test now also requires a number of planted contacts.
- With a sun this low, contact shadows draw the facets of the terrain onto the snow. The sample turns `SunShadows.ContactLength` off, and the terrain casts no shadow on itself.
- A `Terrain` edge at a cliff needs a rounded slope that goes under the rock. A step between two cells shows as a wall of stretched ground.
- A normal map cannot hide that ribs are finer than a pixel. The hat keeps the turn of each rib in its vertex alpha, and the surface smooths the ribs out with distance.
- A scanned cliff that is only pushed out along one axis stretches its pictures on the sides of gullies. The texture coordinates now follow the large forms.
- Cloth colliders that follow the bones with the size of a bare limb leave the trousers outside. The thigh of the trousers is up to 12 cm from the bone, not 8.
- A vertex function that moves a mesh around the camera needs `Batch.Bounds`. Without it the renderer tests the box of the mesh at rest, and the batch disappears whenever that box is out of view.
- `Cloth` takes its colliders for new ones when their number changes. The wall that came and went between climbing and walking tore the skirt for a tick. It now stays in the list and waits far away.
- A ledge that lies far behind the rim below it holds a hand but not the forearm, which goes through the rim. The search for holds now counts that rim.
- The wind at the start had half its strength, and the amount of snow in the air was tied to it, so only one flake in six was drawn. The storm is now strongest on the open ridge. A flake is drawn as the short streak that the eye would see, and never thinner than a pixel.
- Computed noise does not sound like weather. All sounds are CC0 recordings now. See [the list](../../samples/Expedition/ASSETS.md#sound).
- A sound louder than 1 stops the game, and headless runs do not ask for loops. A `sequence` with `--audio` over the whole route does, so run it after changing a volume.
- Her lean against the wind has to end before she takes hold of the wall. It changes where her hands start, and with that every later hold.
- A clip of a 6 m/s run played at 3 m/s has the pose of a sprint in slow motion. Mixing it with the walk does not help.

Verify:

```sh
dotnet run tests/expedition-smoke.cs -- --headless
dotnet run tests/expedition-smoke.cs
```

Passed on Linux x64 with Lavapipe and Chromium's SwiftShader. The browser has the same state as the desktop at both compared ticks, except that cloth in the wind drifts by a few centimeters because the browser rounds the animation's sines differently. The pictures differ by 1.78/255 on the ridge and 1.07/255 in the close-up on average.

A visit of the second version on a Mac with an M3 Pro ran at 60 frames per second in a window of 2560 by 1440 pixels, with 16.1 ms of GPU time and a render scale between 0.5 and 0.85.

Open: more headroom on the GPU at that size, the [route check](../../tools/routes/expedition.json) on real hardware, and a review of the look.
