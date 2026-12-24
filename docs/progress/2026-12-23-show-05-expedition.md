**SHOW-05: The Expedition, a walk, a climb and a close-up that the player can take over.**

[Issue #315](https://github.com/TorstenDittmann/mantis/issues/315) · [Sample](../../samples/Expedition/README.md) · [Assets](../../samples/Expedition/ASSETS.md)

`samples/Expedition` follows one clothed climber up a stony ridge, up a scanned cliff and through a cinematic close-up at sunrise to a flag. It uses `ANIM-05` for contact, `ANIM-06` for the coat, the scarf and the flag, `ANIM-08` for her face and `CAM-02` for the close-up, all in one game without a cut. It needed no change to the engine or its shaders.

After a first review on a Mac, the second version replaced the cliff, the boulders, the mountains, the ground, the knitwear and the hair, and reworked the climb. The first version climbed on a coarse grid beside a scanned mesh, so hands and knees went through the rock. Now the mesh and the rules share the same points.

What the numbers on the recorded route say:

- Planted feet slip at most 1 mm and stay within 4 cm of the ground. Hands and boots on the cliff are on their holds to the millimeter, and no part of her body is more than 2 cm in the rock.
- At most 3.9% of a garment's edges are ever half as long again as cut, all while she climbs.
- The camera moves at most 10 cm and 0.033 rad in a tick. After a takeover at seven moments of the close-up it moves at most 16 cm and 0.074 rad, and she walks 63 cm in the next half second.

Five mistakes worth knowing about:

- `FootPlanter` reports no gap and no drift when a foot never plants. The legs had their contact at the ankle, so no foot ever came within `ContactHeight`. The test now also requires a number of planted contacts.
- With a sun this low, contact shadows draw the facets of the terrain onto the snow. The sample turns `SunShadows.ContactLength` off, and the terrain casts no shadow on itself.
- A `Terrain` edge at a cliff needs a rounded slope that goes under the rock. A step between two cells shows as a wall of stretched ground.
- A normal map cannot hide that ribs are finer than a pixel. The hat keeps the turn of each rib in its vertex alpha, and the surface smooths the ribs out with distance.
- A scanned cliff that is only pushed out along one axis stretches its pictures on the sides of gullies. The texture coordinates now follow the large forms.

Verify:

```sh
dotnet run tests/expedition-smoke.cs -- --headless
dotnet run tests/expedition-smoke.cs
```

Passed on Linux x64 with Lavapipe and Chromium's SwiftShader. The browser has the same state as the desktop at both compared ticks, except that cloth in the wind drifts by a few centimeters because the browser rounds the animation's sines differently. The pictures differ by 1.04/255 on the ridge and 0.74/255 in the close-up on average.

Open: frame times on real hardware with the [route check](../../tools/routes/expedition.json), and a review of the look.
