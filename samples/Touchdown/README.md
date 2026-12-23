# Touchdown

[Surface shaders](../../docs/surface-shaders.md) · [Reflections](../../docs/reflections.md) · [Spatial audio](../../docs/audio.md) · [Asset sources](ASSETS.md)

[![A tornado at the end of a wet main street at dusk](../../docs/touchdown.jpg)](MainStreet.cs)

A tornado crosses a prairie town in five shots and 30 seconds. One wind field drives everything: the funnel, the dust, the rain, the trees, the cables and every loose board. Nothing is keyframed except the camera, the lightning and the moment when a transformer blows.

| Seconds | Shot | What the wind does |
| --- | --- | --- |
| 0–6 | [Main street](MainStreet.cs) | Neon in the puddles, a transformer fails and the town goes dark |
| 6–12 | [Suburb](Suburb.cs) | Rows of wooden houses open up, roof first |
| 12–17 | [Pickup](Pickup.cs) | Shop fronts come apart, and a truck lifts, turns over and lands on its roof |
| 17–23 | [Water tower](Tower.cs) | The legs fold, the tank falls and bursts |
| 23–29 | [Railway](Crossing.cs) | A grain elevator breaks up and box cars leave the rails |
| 29–30 | Black | The wind dies down |

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Touchdown --verify --expect-complete
mantis play --project samples/Touchdown --quality cinematic
mantis sequence --project samples/Touchdown --tick 0 --until 1799 --quality cinematic --width 1920 --height 1080 --out frames --audio touchdown.wav
ffmpeg -framerate 60 -i frames/%06d.png -i touchdown.wav -c:v libx264 -crf 16 -pix_fmt yuv420p -c:a aac touchdown.mp4
```

Reflections and temporal anti-aliasing need earlier frames, so use `sequence` with a few ticks before the one you want instead of `capture`.

Two environment variables help while you work on a shot:

| Variable | Effect |
| --- | --- |
| `TOUCHDOWN_SHOT=0` to `4` | Runs one shot from its own first tick |
| `TOUCHDOWN_EYE=x,y,z,ax,ay,az,fov` | Holds the camera at a place, aimed at a point, with a field of view in degrees. It changes only the picture |

## How it works

[Storm.cs](Storm.cs) is the wind: solid turning in a core, slower outside, air drawn in along the ground, an updraft in the core wall and three smaller vortices inside it, with gusts on top. [air.glsl](Art/air.glsl) uses the same axis and profile to draw the funnel and the dust, so the cloud you see is where the wind is.

[Pieces.cs](Pieces.cs) holds up to 27,000 pieces in a shot. Each piece hangs on a support and has a strength in pascals. Every tick the wind gives it a pressure, a building that has opened up is also blown out from inside, and a piece that lets go takes away the hold of the pieces that hang on it. Loose pieces feel lift, drag and torque on each face, hit the ground at their corners, break what they hit and pile up as rubble. Cars, box cars and the tank are rigid bodies that carry pieces.

[Works.cs](Works.cs) builds houses and shops from plates that are cracked in advance. [Kit.cs](Kit.cs) cuts each plate into ragged shards that fit together, so a wall shows no seam until it breaks. [Look.cs](Look.cs) and [solid.glsl](Art/solid.glsl) lay scanned materials over whole walls and add streaks, bare edges and rain.

[Backdrop.cs](Backdrop.cs) builds the rest of the town out to the horizon: homes, brick blocks, churches, silos and tree lines that stand still. A house there is a few plates instead of hundreds of loose pieces, and where the storm has already passed only floors and heaps of boards are left.

[Rope.cs](Rope.cs) simulates the cables, [Puffs.cs](Puffs.cs) the dust, spray, sparks, leaves and rain, and [Sky.cs](Sky.cs) the light. [Synth.cs](Synth.cs) makes all 17 sounds in code, and [Sound.cs](Sound.cs) places them where things break.

After editing the shaders in [Art](Art), run `mantis prepare --project samples/Touchdown`.

The storm parameters of a shot were chosen for the picture. The core is 30 to 74 metres wide with winds of 92 to 112 metres per second, which is the top of the EF5 range. The truck's lift is higher than a real truck's, so that it stays in front of the lens.
