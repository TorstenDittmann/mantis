# Pelagic

[Watch the film](https://quick-cat-48e8.yeet.page/) · [Inspect tick 120](https://quick-cat-48e8.yeet.page/?tick=120) · [Rig and clip API](../../docs/animation.md)

Follow a reef manta through a sunlit coral garden. The camera tracks six wingbeats in one continuous, 24-second loop. There is no player input. All geometry, colors and motion are original to this sample.

## Run and inspect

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

## Change the motion

[Game.cs](Game.cs) derives the path and camera from the absolute simulation tick. The clips `glide` and `stroke` both last four seconds. [Reef.cs](Reef.cs) samples them at the same phase and blends joint rotations before skinning. Vary `Shot.Blend` between 0 and 1 to move from shallow to full strokes. The pose reuses its own vertex buffer and shares the rig's index buffer.

The checked-in [binary glTF](Assets/manta.glb) has a 14-joint skeleton. Weighted fin roots, outer fins and tips carry a wave out from the shoulders. The cephalic lobes and five tail joints move independently. To revise the shape or keyframes, edit [manta.py](manta.py) and run `python3 samples/Pelagic/manta.py` from the repository root. The generator uses the Python standard library. Playing the sample requires only the embedded asset.

[Garden.cs](Garden.cs) instances corals, sponges and stones. [Patterns.cs](Patterns.cs) generates a small atlas and bakes contact shadows under the reef. [Current.cs](Current.cs) adds shoals, drifting plankton and translucent shafts of light. The manta's highlights are evaluated on its deformed surface in world space.
