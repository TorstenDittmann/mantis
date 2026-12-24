# Holdfast

[Walk on anything](../../docs/physics.md#walk-on-anything) · [Rigid bodies](../../docs/physics.md#rigid-bodies) · [Example check](../../tests/holdfast-smoke.cs)

[![A climber rides a turning clock wheel high in a broken stone tower](../../docs/holdfast.jpg)](../../docs/physics.md#walk-on-anything)

Climb to the bell of a clock tower while it falls apart. Most of the way moves under you, and each part comes down once you are past it. After a fall you start again from the last safe place.

| Move | Keys | Gamepad |
| --- | --- | --- |
| Run | WASD or arrows | Left stick |
| Look | Mouse | Right stick |
| Jump | Space | South button |
| Take hold of an edge | Jump at the wall, or hold F | North button |
| Hanging: pull up, move along, let go | W or Space, A and D, C | Stick, East button |
| Walk slowly | Hold C | East button |
| Back to the last safe place | R | West button |

## The recorded climb

The bundled replay takes 2,521 ticks.

| Tick | What happens | What it shows |
| --- | --- | --- |
| 100 to 330 | Over loose rubble, up a mound of 4,400 triangles | A rough mesh with seams everywhere |
| 551 | Up onto a ledge | Edges of turned stones |
| 606 to 740 | Across a slab that tips | The climber's weight tilts a body |
| 797 to 868 | Over a floor on four ropes | Standing on a body that swings |
| 1002 to 1112 | Up a stair on one hinge and two springs, past loose bricks | Steps on a moving body, and light bodies pushed aside |
| 1301 to 1690 | Around on the wheel of the clock | Riding a tilted, turning body |
| 1702 to 1843 | Hanging from a wall that leans out | Holding on to a moving edge |
| 2061 | The bell | |
| 2211 to 2521 | The wall and the wheel fall | |

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Holdfast --verify --expect-complete --save holdfast.json
mantis inspect --project samples/Holdfast holdfast.json climber --tick 1500
mantis play --project samples/Holdfast
```

## How it is made

- [Tower.cs](Tower.cs) holds everything that moves, as bodies and joints of one `RigidWorld`. `Step` decides what breaks when.
- [Masonry.cs](Masonry.cs) lays the walls stone by stone and heaps up the mound. The climber walks on the same triangles that are drawn.
- [Game.cs](Game.cs) turns the stick into a `CharacterCapsule` move, remembers a jump for a moment, takes hold of edges in the air and brings a fallen climber back.
- [Figure.cs](Figure.cs) puts the feet on whatever is below them and the hands on the edge.
- [Exact.cs](Exact.cs) has a sine from plain arithmetic, because the last bits of `MathF.Sin` differ between .NET and the browser.
- [Surfaces.cs](Surfaces.cs), [Shape.cs](Shape.cs), [View.cs](View.cs) and [Sounds.cs](Sounds.cs) make every surface, model and sound in code.

The lettering is [Space Grotesk](https://github.com/floriankarsten/space-grotesk) by Florian Karsten, under the [SIL Open Font License 1.1](Assets/fonts/space-grotesk-LICENSE.txt).
