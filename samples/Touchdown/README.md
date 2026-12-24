# Touchdown

[Surface shaders](../../docs/surface-shaders.md) · [Reflections](../../docs/reflections.md) · [Spatial audio](../../docs/audio.md) · [Asset sources](ASSETS.md) · [Checks](../../tests/examples-smoke.cs)

[![A tornado behind a freight train while a grain elevator topples](../../docs/touchdown.jpg)](Crossing.cs)

A tornado crosses a prairie town in five shots and 30 seconds. One wind field drives everything: the funnel, the dust, the rain, the trees, the cables and every loose board. Nothing is keyframed except the camera, the lightning and the moment when a transformer blows.

| Seconds | Shot | What the wind does |
| --- | --- | --- |
| 0–6 | [Main street](MainStreet.cs) | Neon signs and headlights in the rain, a transformer fails and the town goes dark |
| 6–12 | [Suburb](Suburb.cs) | Rows of wooden houses open up: roofs peel off, walls fold out, loose ones slide off their foundations |
| 12–17 | [Pickup](Pickup.cs) | Brick shop fronts fall in slabs, and a truck is lifted, turned over and carried up around the funnel |
| 17–23 | [Water tower](Tower.cs) | The legs buckle, the tank bursts and 620 cubic metres of water roll over the lawn |
| 23–29 | [Railway](Crossing.cs) | A grain elevator loses its tin skin and topples in one piece, box cars leave the rails |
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

[Pieces.cs](Pieces.cs) holds up to 37,000 pieces in a shot. Each piece hangs on a support and has a strength in pascals. Every tick the wind gives it a pressure, a building that has opened up is also blown out from inside, and a piece that lets go takes away the hold of the pieces that hang on it. Loose pieces feel lift, drag and torque on each face, hit the ground at their corners, break what they hit and pile up as rubble. Cars, box cars and the tank are rigid bodies that carry pieces.

What a building is made of decides how it fails. [Bracing.cs](Bracing.cs) groups the pieces into framed sections: stretches of roof, wall panels, brick blocks, metal sheets, towers and whole houses. [Frames.cs](Frames.cs) compares the wind load on each section with its strength and with what still braces it.

| Structure | How it fails |
| --- | --- |
| Wooden house | The roof hinges up at the windward eave and flies off in stretches. Walls without a roof fold outward as panels, then split into studs and boards |
| Badly anchored house | Slides off its foundation in one piece, then opens |
| Brick shop | The parapet goes first, the roof deck lifts, and the walls topple as heavy slabs that shatter where they land |
| Corrugated metal | Sheets curl up from one edge, flap and tear off |
| Water tower | The legs buckle, the steel tank drops, splits and floods the ground |
| Grain elevator | Loses its skin, then leans over at the base and breaks when it hits the ground |

[Works.cs](Works.cs) builds houses and shops from plates that are cracked in advance. [Kit.cs](Kit.cs) cuts each plate into ragged shards that fit together, so a wall shows no seam until it breaks. [Look.cs](Look.cs) and [solid.glsl](Art/solid.glsl) lay scanned materials over whole walls and add streaks, bare edges and rain.

[Rooms.cs](Rooms.cs) puts inner walls, floors and furniture into the houses and goods into the shops. Each thing is a loose piece that stands on the floor under it. The rooms shelter it until the walls or the roof have gone. Window glass is clear, so the rooms and their lamps show from the street. A shop front is a section of its own that carries the wall above, so it goes down with the building.

[Flood.cs](Flood.cs) is the water of the tower. It solves the shallow-water equations on a grid of 40-centimetre cells, three times per tick: the heap collapses, a wave runs ahead of it, grass brakes it and kerbs and houses steer it. The water pushes the parked cars. Sheets of water that the burst and the front of the wave throw up fly on their own and fall back in. [flood.glsl](Art/flood.glsl) draws the surface with mud and foam that travel with the current.

[Backdrop.cs](Backdrop.cs) builds the rest of the town out to the horizon: homes, brick blocks, churches, silos, tree lines and farmland. Before the shot runs, [Set.cs](Set.cs) samples the wind at every plot. A building that the wind can damage while the camera looks is made of the same pieces and sections as those in front, only larger ones. The others are a few fixed plates, and where the storm has already passed only floors and heaps of boards are left. Trees with too weak a hold tip over their roots.

[Rope.cs](Rope.cs) simulates the cables, [Puffs.cs](Puffs.cs) the dust, spray, sparks, leaves and rain, and [Sky.cs](Sky.cs) the light.

[Sound.cs](Sound.cs) mixes the film. Broad layers of roar, deep rumble, gale, rain and debris follow the distance to the funnel, and single sounds come from where a section breaks. Written fader lines pull everything down just before a cut or a big hit, so that the hit stands out. The sounds are layered from public-domain recordings by [Art/sounds.cs](Art/sounds.cs), which also builds the orchestral score to the length of the shots.

After editing the shaders in [Art](Art), run `mantis prepare --project samples/Touchdown`.

The storm parameters of a shot were chosen for the picture. The core is 40 to 88 metres wide with winds of 92 to 118 metres per second, which is the top of the EF5 range. The truck's lift is higher than a real truck's, so that it stays in front of the lens.
