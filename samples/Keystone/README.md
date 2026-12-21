# Keystone

[Breakable structures](../../docs/structures.md) · [Navigation guide](../../docs/navigation.md) · [Example checks](../../tests/examples-smoke.cs)

[![The hall holds without one pillar and falls without the second](../../docs/keystone.jpg)](../../docs/structures.md)

Six porters carry sacks through a stone hall. You blow up its two middle pillars. The bundled replay takes 2,040 ticks:

| Tick | Change | Result |
| --- | --- | --- |
| 0 | The hall stands. Its worst joint uses 39% of its strength | Everyone walks through the hall |
| 300 | You light the first fuse | The porters leave the hall, and the charge fires at tick 377 |
| 445 | The dust settles | The roof holds, but at 92% of its strength. The porters go through again |
| 900 | You light the second fuse | The roof breaks two ticks after the blast, and 63 more stones come down with it |
| 1309 | The last stone rests | The rubble closes the hall. Everyone takes the southern gate |
| 1500 | You leave | The hall is saved in 5 KB and taken out of memory |
| 1560 | You return | The same ruin stands there, and the porters still go around it |

The run completes when every porter has delivered a sack after the return. Press Space for each step. Afterwards, Space leaves and returns.

The pale tiles are the navigation mesh. The colored lines are the routes still ahead.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Keystone --verify --expect-complete --save keystone.json
mantis inspect --project samples/Keystone keystone.json hall --tick 900
mantis play --project samples/Keystone
```

`hall` counts standing and loose stones and reports the highest load. `stones` is a checksum over every stone and joint. The hall is designed in [Hall.cs](Hall.cs), the simulation is in [Game.cs](Game.cs) and the drawing in [View.cs](View.cs).
