# Watchpost

[AI guide](../../docs/ai.md) · [Example checks](../../tests/examples-smoke.cs)

[![A guard hears a can, chases the intruder, loses sight at the east wall and resumes its patrol](../../docs/watchpost.jpg)](../../docs/ai.md)

A guard patrols the south side of a walled yard. You play the intruder. A behavior tree picks the guard's action every tick from what it sees, remembers and hears. The bundled replay takes 820 ticks:

| Tick | Action | Rule | Observation |
| --- | --- | --- | --- |
| 1 | patrol route | otherwise | The intruder is 97° off the guard's heading |
| 30 | walk to noise | heard noise | A can rattles 8.8 m away with no walls between |
| 41 | chase intruder | sees intruder | The intruder is 8.3 m away, 49° off heading |
| 387 | search last sighting | remembers intruder | The east wall blocks the line of sight at the gate |
| 537 | patrol route | otherwise | The last sighting is 151 ticks old, beyond the 150-tick recall |

The guard plans its way around the walls with a [navigation mesh](../../docs/navigation.md) whenever it has no clear line to its goal. It stays inside the yard. The run completes when it reaches a waypoint after giving up the search.

| Action | Controls |
| --- | --- |
| Move the intruder one metre | WASD or arrow keys |
| Rattle the can | Space |

The guard's view cone is drawn on the ground. A green line means it sees the intruder. A red line ends at the wall that hides it. The yellow post marks the last sighting and the blue ring the noise being investigated.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Watchpost --verify --expect-complete --save watchpost.json
mantis inspect --project samples/Watchpost watchpost.json decision --tick 500
mantis inspect --project samples/Watchpost watchpost.json guard --tick 387
mantis capture --project samples/Watchpost --from watchpost.json --tick 400 --out artifacts/watchpost.png
mantis play --project samples/Watchpost
```

`decision` holds the last transition: its tick, the actions before and after, the path through the tree, the rule and every condition checked with its observation. It changes only on a transition, so `inspect` reports the previous one as `lastChange`. `guard` holds the position, heading, running action and sight result on every tick.

All geometry is built from scaled cubes in [Yard.cs](Yard.cs). The tree, perception and path planning are in [Game.cs](Game.cs).
