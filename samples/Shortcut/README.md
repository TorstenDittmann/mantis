# Shortcut

[Navigation guide](../../docs/navigation.md) · [Example checks](../../tests/examples-smoke.cs)

[![Porters use the south gate, then the breach](../../docs/shortcut.jpg)](../../docs/navigation.md)

Six porters carry sacks from a stack in the west to a loading dock in the east. You change the wall between them. The bundled replay takes 1,487 ticks:

| Tick | Change | Route |
| --- | --- | --- |
| 0 | The panel is whole and the gate is open | Everyone walks through the south gate |
| 300 | You break the cracked panel | Porters on the way back take the shortcut when it is shorter |
| 660 | You close the gate | Everyone walks through the breach |

The run completes when every porter has delivered a sack after the gate closed. Press Space to break the panel. After that, Space closes and opens the gate.

The pale tiles are the navigation mesh. The colored lines are the routes still ahead.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Shortcut --verify --expect-complete --save shortcut.json
mantis inspect --project samples/Shortcut shortcut.json mesh --tick 700
mantis play --project samples/Shortcut
```

`mesh` holds the number of surfaces, the version and the tiles built so far. Each porter has a position, its running action and the length of its route. The simulation is in [Game.cs](Game.cs) and the drawing in [View.cs](View.cs).
