# Pelagic

[![A manta above the reef](../../docs/pelagic.jpg)](https://wise-sun-d2e7.yeet.page/pelagic-7dcfe1c9e2fa/index.html)

Follow a reef manta through a sunlit coral garden. The camera tracks six wingbeats in one continuous, 24-second loop. There is no player input. All geometry, colors and motion are original to this sample.

[Animation API](../../docs/animation.md) · [Sculta authoring](../../docs/sculta.md) · [Watch the film](https://wise-sun-d2e7.yeet.page/pelagic-7dcfe1c9e2fa/index.html)

## Watch the loop

Build the local CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll`.

```sh
mantis check --project samples/Pelagic
mantis run --project samples/Pelagic --verify --expect-complete --save pelagic.json
mantis inspect pelagic.json manta --tick 120
mantis play --project samples/Pelagic
mantis capture --project samples/Pelagic --tick 0 --out manta.png
mantis export web --project samples/Pelagic --out artifacts/pelagic-web
```

A headless run records the manta's center, yaw, roll, animation phase in seconds, blend weight and camera position. Rendering builds the reef and skins the animal on demand. Add `?tick=120` to a served web export to hold the downstroke. The opening pose repeats at tick 1440. End an image sequence at 1439 to avoid duplicating the loop boundary.

| Tick | Shot |
| ---: | --- |
| 0 | The wings rise above the coral channel |
| 120 | The near fin dips and reveals five gill slits |
| 240 | Sunlight filters through a passing shoal |
| 600 | The camera follows the tail above the sand |
| 1080 | The manta turns across the lens |

## Work on the manta

[Game.cs](Game.cs) derives the path and camera from the absolute simulation tick. The clips `glide` and `stroke` both last four seconds. [Reef.cs](Reef.cs) samples them at the same phase and blends joint rotations before skinning. Vary `Shot.Blend` between 0 and 1 to move from shallow to full strokes. The pose reuses its own vertex buffer and shares the rig's index buffer.

The [rig](Assets/manta.glb) has 14 joints. Weighted fin roots, outer fins and tips carry a wave out from the shoulders. The cephalic lobes and five tail joints move independently. Edit [manta.py](manta.py) to change these surfaces, the markings or the keyframes. Run `python3 samples/Pelagic/manta.py` from the repository root to regenerate this GLB using the Python standard library.

The [eyes, jaw and dorsal fin](Art/crest.sculta) form a second mesh. It follows the `Disc` bone after the clips blend. The origin is the disc center, with the mouth facing negative Y in Sculta and positive Z in Mantis.

## Work on the reef

[Garden.cs](Garden.cs) places [staghorn coral](Art/staghorn.sculta), [fluted vases](Art/vase.sculta) and [pearl clams](Art/clam.sculta) among textured plate corals. Each species shares one mesh with light baked into its vertices. [Limestone stacks](Art/outcrop.sculta) line the outer reef. [Patterns.cs](Patterns.cs) generates the surface atlas and bakes contact shadows into the seabed. [Current.cs](Current.cs) adds shoals of [bannerfish](Art/bannerfish.sculta), drifting plankton and shafts of light.

The Sculta sources in [Art](Art) each produce a GLB of the same name in [Assets](Assets). The sample embeds all of the prepared models, so playing it requires neither Sculta nor Python.
