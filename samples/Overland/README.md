# Overland

[Vehicles](../../docs/physics.md#drive-a-vehicle) · [Terrain](../../docs/terrain.md) · [Drive check](../../tests/overland-smoke.cs)

[![A pickup with six crates crosses a riverbed with its rear wheels in the air](../../docs/overland.jpg)](../../docs/physics.md#drive-a-vehicle)

A pickup hauls six loose crates from a quarry to a yard. Nothing ties the load down. The bundled replay takes 2,311 ticks:

| Tick | Ground | What it shows |
| --- | --- | --- |
| 285 | Mounds on alternating sides | Opposite corners of the truck rise and drop, and a wheel leaves the ground now and then |
| 1047 | A dry riverbed with loose stones | The rear wheels jump off the bank. The wheels push stones aside and climb over others |
| 1406 | A hill | All four wheels pull, and the load slides toward the tailgate |
| 2311 | The yard | The truck brakes, stops in the bay and delivers all six crates |

The run succeeds with at least five crates aboard.

| Control | Key |
| --- | --- |
| Drive, brake and reverse | W and S |
| Steer | A and D |
| Handbrake | Space |
| Put the truck back on the track | R |

The four bars show the suspension: front left, front right, rear left and rear right. A bar grows as the spring gives way and turns orange while the wheel is in the air.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Overland --verify --expect-complete --save overland.json
mantis inspect --project samples/Overland overland.json wheel-0 --tick 401
mantis play --project samples/Overland
```

`wheel-0` to `wheel-3` report travel, load, traction, slip, spin and steering angle. `world` holds a checksum over every body. The track is in [Course.cs](Course.cs), the truck in [Pickup.cs](Pickup.cs), the recorded controls in [Drive.cs](Drive.cs), the simulation in [Game.cs](Game.cs) and the drawing in [View.cs](View.cs).
