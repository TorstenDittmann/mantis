# Gauntlet

[Queries, triggers and layers](../../docs/physics.md#ask-the-world) · [Joints](../../docs/physics.md#joints) · [Crossing check](../../tests/gauntlet-smoke.cs)

[![A crate on its way to a plate, a burned explorer, a block that cuts a laser and two swinging blades](../../docs/gauntlet.jpg)](../../docs/physics.md#ask-the-world)

An explorer crosses a corridor of traps. Every trap runs on the physics world:

| Trap | How it works |
| --- | --- |
| Plate and gate | A trigger area knows whether the crate or the explorer stands on the plate. A slider then lifts the gate, and drops it once the plate is free |
| Blinking laser | A thin trigger that is on for 95 ticks and off for 70. A fast body cannot skip it |
| Steady laser | A ray that ends at the first thing in its way. The block slides on rails, and behind it the way is safe |
| Blades | A disc welded to a rod on a hinge. The hinge pushes it a little in the middle of each swing. Blades and gate are on a layer that does not meet the stone |
| Explorer | A capsule that a motor joint carries. Walls stop it, crates resist it, and after a hit the motor lets go and the body falls |

The bundled replay takes 1,313 ticks. It opens the gate at 128, walks into the blinking laser at 420, into a blade at 953 and gets out at 1313.

| Control | Key |
| --- | --- |
| Walk and push | W, A, S and D |
| Start again at the last resting place | R |

Each arch leads to a new resting place. Starting again also puts back the crate or the block if it does not do its job yet.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Gauntlet --verify --expect-complete --save gauntlet.json
mantis inspect --project samples/Gauntlet gauntlet.json lasers --tick 780
mantis play --project samples/Gauntlet
```

`world` holds a checksum over every body. The traps are in [Room.cs](Room.cs), the recorded steps in [Route.cs](Route.cs), the rules in [Game.cs](Game.cs) and the drawing in [View.cs](View.cs).
