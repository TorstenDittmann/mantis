# Tinderbox

[Fire, smoke and explosions](../../docs/fire-and-smoke.md) · [Breakable structures](../../docs/structures.md) · [Example checks](../../tests/examples-smoke.cs)

[![A stone store explodes at sunset](../../docs/tinderbox.jpg)](../../docs/fire-and-smoke.md)

A trail of powder runs from a campfire to a stone store. Press Space to light it. The bundled replay takes 963 ticks:

| Tick | Change | Result |
| --- | --- | --- |
| 0 | A campfire burns and a kiln smokes | Heat haze bends the kiln behind the fire |
| 150 | You light the trail | Sparks run along the powder |
| 363 | The flame reaches the store | It explodes, and 53 of its 56 pieces break loose |
| 387 | The wreck catches fire | Dust rises where the pieces land |
| 963 | The wreck has settled and burns on | The run completes |

The simulation in [Game.cs](Game.cs) records when each spark, blast and landing happens. [View.cs](View.cs) draws them with `EffectLibrary` alone, and the store in [Store.cs](Store.cs) is a breakable structure.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Tinderbox --verify --expect-complete --save tinderbox.json
mantis inspect --project samples/Tinderbox tinderbox.json store --tick 600
mantis capture --project samples/Tinderbox --tick 395 --quality cinematic --out blast.png
mantis play --project samples/Tinderbox
```
