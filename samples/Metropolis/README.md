# The Metropolis

[Crowd in a few draws](../../docs/animation.md#skin-a-crowd-in-one-draw) · [Traffic guide](../../docs/traffic.md) · [Checks](../../tests/metropolis-smoke.cs) · [Assets](ASSETS.md)

[![A crowd crosses a scramble crossing between lit shops at dusk](../../docs/metropolis.jpg)](../../docs/metropolis.jpg)

An evening trip through a city. Walk down a crowded shopping street and over the scramble crossing. Take the scooter at the kerb, ride between the lanes to the waterfront, up the ramp and out onto the bridge. There is a place to stop with a view of the far shore as its lights come on.

If you touch nothing, the trip plays like a film of two minutes and seventeen seconds. Any key takes over, and after 20 seconds without input the rider goes on alone.

| Control | On foot | On the scooter |
| --- | --- | --- |
| W A S D or left stick | Walk | Throttle, brake and steer |
| Mouse or right stick | Look | Look |
| Shift | Run | |
| E, at the scooter | Get on | |
| R | Next density of the town | Next density of the town |

An orange arrow shows where the way goes on while you play.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Metropolis
mantis run --project samples/Metropolis --verify --expect-complete --save metropolis.json
mantis inspect --project samples/Metropolis metropolis.json town --tick 2700
```

## Density

The seed picks how full the town is, and R changes it while you play.

| Seed | Town | People | Vehicles |
| ---: | --- | ---: | ---: |
| 0 | Busy | 1,000 | 140 |
| 1 | Quiet | 150 | 26 |
| 2 | Rush hour | 3,000 | 254 |

Higher seeds repeat the three with other people and cars.

The three towns at the moment the scramble turns green (tick 3,160, 960 × 540, Standard quality). The machine has 4 shared cores and draws in software with Lavapipe, so the times only compare the towns with each other.

| | Quiet | Busy | Rush hour |
| --- | ---: | ---: | ---: |
| Triangles in all passes | 3.2 million | 7.0 million | 9.3 million |
| Of these in the picture itself | 0.2 million | 1.2 million | 1.7 million |
| Draws in all passes | 4,397 | 4,507 | 4,523 |
| Upload per frame | 407 KB | 453 KB | 510 KB |
| Moving everyone, per tick | 0.5 ms | 3.4 ms | 9.0 ms |
| Shadows | 0.4 s | 0.7 s | 0.9 s |
| Frame, median and worst | 1.3 s, 1.3 s | 1.9 s, 2.1 s | 2.5 s, 2.7 s |

Most draws come from the houses, which have many materials. People add triangles and time on the CPU but hardly any draws. Shadows are the largest part of every frame. Repeat a column with `mantis benchmark --project samples/Metropolis --seed 2 --tick 3160 --frames 6 --quality standard --width 960 --height 540`.

## How it works

- [Town.cs](Town.cs) lays out the streets, lanes, signals and crossings, and where people can walk. [Life.cs](Life.cs) moves everyone with `StreetCrowd`, `NavCrowd` and `Traffic` from the [traffic guide](../../docs/traffic.md). [Rider.cs](Rider.cs) is the player, and also the driver of the film.
- [Models.cs](Models.cs) samples every clip of a body once into a picture of joint matrices. The [vertex function](Art/people-move.glsl) reads two rows of it and blends them, so all people of one body and level of detail are one instanced draw. It also dyes the clothes and hides bags and phones by seed.
- Each vehicle type is one draw for its bodies and one for its wheels. The [surface function](Art/cars.glsl) lights brake lamps, turn signals and headlights from the instance.
- [Houses.cs](Houses.cs) builds every house from a style and a seed: tenant houses with sign columns and fire stairs, offices, flats with balconies, glass fronts, stores and old wooden houses, each with shops at street level. The [walls](Art/wall.glsl) are scans with rain streaks, dirt near the ground and faded patches, so no two houses look the same.
- Windows and shops are single panes. The [glass function](Art/glass.glsl) follows the view through the pane into a room and looks up a panorama there, so the rooms have depth but no geometry.
- [View.cs](View.cs) puts streets, houses and furniture on the graphics card once as [resident pages](../../docs/visibility.md#resident-scenes). Houses have a simpler version from 62 meters on. It leaves out people and cars that are neither in the picture nor cast a shadow into it.
- [Crossing.cs](Crossing.cs) builds the suspension bridge and its ramp. [Skyline.cs](Skyline.cs) builds the far shore and paints its lights into the picture that the [water](Art/bay.glsl) reflects.
- [Film.cs](Film.cs) holds the shots, [Sounds.cs](Sounds.cs) loads the recordings of streets, signals, water and the scooter, and [Ground.cs](Ground.cs) builds roads, kerbs and markings.
