# Crosstown

[Traffic guide](../../docs/traffic.md) · [Checks](../../tests/crosstown-smoke.cs)

[![A courier in a yellow coat walks over the road while a blue car brakes](../../docs/crosstown.jpg)](../../docs/traffic.md)

You are the courier in the yellow coat. Carry the parcel through a busy town to the house in the east. 84 vehicles drive by themselves and 190 people walk from place to place. They wait at the lights. You may cross anywhere, and the cars brake for you.

The bundled replay takes 2,311 ticks:

| Tick | What happens |
| ---: | --- |
| 392 | The courier crosses the first street at a green light |
| 2,073 | They step onto the second street away from any crossing, and a car brakes for them |
| 2,311 | The parcel is delivered |

Move with WASD, the arrow keys or the left stick.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Crosstown --verify --expect-complete --save crosstown.json
mantis inspect --project samples/Crosstown crosstown.json traffic --tick 2110
mantis play --project samples/Crosstown
```

`traffic` counts the cars, those that stand and those that wait for people. `people` counts who waits, who is on a crossing and how many walks have ended.

[City.cs](City.cs) lays out the lanes, turns, signals, crossings and pavements for any number of blocks. The [unit tests](../../tests/Mantis.Tests/TrafficTests.cs) drive through the same city. [Game.cs](Game.cs) holds the courier and [View.cs](View.cs) the drawing. Everything is made in code, so there are no asset files.
