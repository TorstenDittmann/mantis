# Switchback

[Rewind guide](../../docs/rewind.md) · [Vehicles](../../docs/physics.md#drive-a-vehicle) · [Example checks](../../tests/examples-smoke.cs)

[![A stunt car leaps through rings of fire between two rocks](../../docs/switchback.jpg)](../../docs/rewind.md)

A stunt race on a deck high above a desert, with two jumps, a banked spiral and a loop. The deck has gaps and no way around them, so most mistakes end in the sand. Then you go back a few seconds and try again.

| Play with time | Keys | Gamepad | Built with |
| --- | --- | --- | --- |
| Go back up to 8 seconds, as often as you like | Hold C or X | East button | `TimeControl.Rewind` |
| Watch the last 7 seconds again at half speed, from cameras beside the track | V | D-pad up | `TimeControl.Replay` |
| Stop the world and fly a camera around, also in a replay | F | North button | `TimeControl.Hold` and `FreeCamera` |
| Race against the best run | always | | `GhostRecorder` and `GhostTrack` |

The first ghost ships with the game. A faster run of yours replaces it in the next race and is kept in the [profile](../../docs/saves.md). The clock goes back with you, so a rewind costs no time in the race.

| Drive | Keys | Gamepad |
| --- | --- | --- |
| Throttle, brake and steer | WASD or arrows | Left stick |
| Boost. It fills up in the air | Shift or left mouse | Right trigger |
| Handbrake | Space | South button |
| Barrel roll in the air | Space with A or D | South button with the stick |
| New race | Backspace | |

## The recorded drive

The bundled replay takes 2,699 ticks. It does not go back, because a rewind [leaves no trace in a recording](../../docs/rewind.md#recordings).

| Tick | What happens |
| --- | --- |
| 90 | The race starts, and the ghost with it |
| 659 to 753 | Over the first jump |
| 904 | Straight through the first stack of barrels |
| 1405 to 1654 | Around the loop |
| 2218 | A barrel roll through the rings of the last jump |
| 2549 | The finish after 40.98 seconds, 1.03 ahead of the ghost |
| 2609 | Into the wall of foam |

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Switchback --verify --expect-complete --save switchback.json
mantis inspect --project samples/Switchback switchback.json car --tick 1600
mantis play --project samples/Switchback
```

## How it is made

- [Track.cs](Track.cs) lays the course from a list of bends. A bend spreads its angle over its length, more in the middle, so the loop is tighter at the top than at the way in.
- [Game.cs](Game.cs) holds the race, the orders to time in `Direct` and the checkpoint. One checkpoint takes about 30 KB, and eight seconds stay below 2 MB.
- [Shot.cs](Shot.cs) is a camera with its own way up, because it follows the car through the loop.
- [Effects.cs](Effects.cs) starts smoke and sparks in ticks, and its `ParticleSet` remembers nine seconds, so they return with the car.
- [Desert.cs](Desert.cs), [Bodywork.cs](Bodywork.cs) and [Sounds.cs](Sounds.cs) make every model and sound in code.

The lettering is [Chakra Petch](https://github.com/cadsondemak/Chakra-Petch) by Cadson Demak, under the [SIL Open Font License 1.1](Assets/fonts/OFL.txt).
