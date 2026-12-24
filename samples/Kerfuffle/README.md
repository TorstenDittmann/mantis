# Kerfuffle

[Split screen guide](../../docs/split-screen.md) · [Vehicles](../../docs/physics.md#drive-a-vehicle) · [Checks](../../tests/kerfuffle-smoke.cs)

[![Four karts race through a vegetable garden, each seen in its own quarter of the screen](../../docs/kerfuffle.jpg)](../../docs/split-screen.md)

A kart race for one to four players at the same screen. A ladybird, a blue tit, a tree frog and a bumblebee drive three laps around the tomatoes and under their own bridge.

The game drives every kart that nobody sits in. A friend can join in the middle of a lap, takes over a kart where it is, and can leave again without stopping anyone.

| Drive | Left half of the keyboard | Right half | Controller |
| --- | --- | --- | --- |
| Join | Space | Enter | South button |
| Throttle, brake and steer | WASD | Arrow keys | Left stick |
| Slide around a bend. Let go of a long slide for a push | Space | Enter | South button |
| Roll a pea along the track | Left Shift, G or the mouse | Right Shift or L | Right trigger |
| Leave, held for a moment | Tab | [ | Back |

The first device that somebody uses belongs to the first player. Ride through a row of pods for three peas, and over the fallen petals for a push. A kart that is hit spins around once and is safe for a moment. Whoever is behind drives a little faster.

If a controller loses its connection, its kart rolls on without power and the others race on. Any button of a free controller brings the player back.

## The recorded race

One recording holds four people for 6,241 ticks. It ends in the same state on the desktop and in the browser.

| Tick | What happens |
| --- | --- |
| 1 | Two players sit down |
| 70 | A third one joins during the countdown |
| 240 | The race starts, with the bumblebee driven by the game |
| 900 | A fourth player takes over the bumblebee |
| 2000 to 2130 | The second player's controller is unplugged |
| 5674 to 5941 | All four come home, the ladybird first after 1:30.56 |

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Kerfuffle --verify --expect-complete --save kerfuffle.json
mantis inspect --project samples/Kerfuffle kerfuffle.json karts --tick 2100
mantis play --project samples/Kerfuffle
```

After a change of the track, the karts or the physics, record the race again with `dotnet run tools/kerfuffle_race.cs`.

## How it is made

- [Game.cs](Game.cs) is a `PartyGame`. `OnCommands` gets a command for each seat, and an empty seat gets one from [Pilot.cs](Pilot.cs) instead. That is all it takes to join and leave during play.
- [View.cs](View.cs) fills one scene for each player and adds the same batches to all of them, so the garden is uploaded once. With three or four players the shadow maps are smaller.
- [Dashboard.cs](Dashboard.cs) draws an interface into every view and one more over all of them, with the map where the views meet.
- [Track.cs](Track.cs) lays the lap along a closed `Curve`, and the track leans into its bends. A kart looks for its place only near its last one, so nobody can cut a corner or change to the bridge.
- [Drive.cs](Drive.cs) reads the recorded controls from [race.txt](Assets/race.txt).
- [Sounds.cs](Sounds.cs) pans each engine to the side of its view, because four players share one pair of speakers.
- [Garden.cs](Garden.cs), [Racers.cs](Racers.cs) and [Sounds.cs](Sounds.cs) make every model and sound in code. [earth.glsl](Art/earth.glsl) draws gravel, soil and lawn without a picture.

The lettering is [Lilita One](https://github.com/google/fonts/tree/main/ofl/lilitaone) by Juan Montoreano, under the [SIL Open Font License 1.1](Art/LilitaOne-OFL.txt).
