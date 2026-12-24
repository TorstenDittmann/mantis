# Castellan

[Levels from a seed](../../docs/levels.md) · [Checks](../../tests/castellan-smoke.cs)

[![A castle with red spires, a stepped keep and a village at its gate](../../docs/castellan.jpg)](../../docs/levels.md)

A new castle for every seed. It rises from the grass, and a knight sets out from the edge of the village. Two keys lie in the keep. They open the way to the crown on its highest floor.

The knight goes on alone until you take over. Move with WASD, the arrow keys or the left stick, and turn the view with the mouse or the right stick. Stand still for seven seconds and the knight walks on. Space or the south button of a controller raises the next castle, and so does the crown.

All three [level generators](../../docs/levels.md) work together:

| Part | Generator | What the game adds |
| --- | --- | --- |
| Curtain wall and towers | `PieceDesign` with 7 tiles | The gate looks south, the yard goes all the way around the keep, and two tall towers never touch |
| Keep, with 2 or 3 floors | `DungeonDesign` | The great hall lies at the south wall, the crown on the top floor and at least three places away |
| Village | `TownDesign` | One church, up to two inns, and gardens |

Everything stands on one [navigation mesh](../../docs/navigation.md), which the knight and 22 villagers share. A locked door is an obstacle until its key is found.

The bundled replay raises three castles, and the knight takes the crown of the third:

| Tick | What happens |
| ---: | --- |
| 0, 320, 610 | Blackstead, Hollowvale and Oakbarrow rise |
| 2,167 | The knight finds the golden key, and the first door opens at 2,288 |
| 2,345 | The blue key |
| 2,634 | The crown |

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Castellan --verify --expect-complete --save castellan.json
mantis run --project samples/Castellan --seed 1066
mantis play --project samples/Castellan
```

[Castle.cs](Castle.cs) holds the three designs and puts their results together. It needs only `Mantis.Core`, and a [unit test](../../tests/Mantis.Tests/LevelTests.cs) builds 1,000 castles and walks to every room, key and doorstep. [Game.cs](Game.cs) is the quest and [View.cs](View.cs) the drawing.

All shapes, sounds and [surfaces](Art/castle.glsl) are made in code. The font is [Space Grotesk](https://github.com/floriankarsten/space-grotesk) under the [SIL Open Font License](Art/space-grotesk-LICENSE.txt).
