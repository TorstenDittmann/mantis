# Gloop

[Soft body guide](../../docs/soft-bodies.md) · [Example check](../../tests/Examples/Gloop.cs)

[![A raspberry jelly with two eyes sits in an old copper pipe that is cut open, in front of a tiled kitchen wall](../../docs/gloop.jpg)](../../docs/soft-bodies.md)

Raspberry jelly wants out of the plumbing and onto a plate. It is as wide as the tanks are deep and much wider than the pipes, so it has to squeeze. A run takes one to two minutes.

| Action | Controls |
| --- | --- |
| Move, and steer in a pipe | A, D, W and S, the arrow keys or the left stick |
| Go soft | Hold Space or the left mouse button |
| Leap | Hold on the ground, then let go. The longer you hold, the higher it goes |
| Hold on in a pipe | Let go |
| Start again | R, or the button once dessert is served |

There are 26 sugar pearls on the way: some in the pipes, some that need a leap. A press squashes the jelly flat, which does not hurt, and a wheel carries it up or throws it back. The fastest time is saved.

## How it is built

- **The jelly** is one soft body with 331 points and 1,248 tetrahedra. The button changes its `SoftMaterial` between `Firmness` 10 and 1.1 and takes away its grip. Everything else, how it stretches in a ring, bulges out of a pipe or lies on the wheel, comes from the simulation. See [Jelly.cs](Jelly.cs).
- **The pipes** are one tube along a line with a radius that changes, from tanks of 1.6 to a tap of .3. The simulation gets the inside as a triangle mesh. See [Pipes.cs](Pipes.cs).
- **The marbles and the guests** on the shelf are soft bodies too.
- **Clear jelly.** A `SoftMesh` of 3,300 vertices follows the body, with a [material that bends the light](../../docs/surface-maps.md#refract-through-glass). A second one moves the bubbles inside.
- **The face** slides over the surface: every tick a ray finds the places for the eyes, so they stay in front however the body is bent. See [Motion.cs](Motion.cs).

Everything is made in code: shapes, colors and sounds. Only the font is a file: Space Grotesk, under the [SIL Open Font License](Assets/space-grotesk-LICENSE.txt).

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Gloop --verify --expect-complete --save gloop.json
mantis inspect --project samples/Gloop gloop.json jelly --tick 190
mantis play --project samples/Gloop
```

The bundled run reaches the plate after 1,838 ticks with 22 pearls. The state gives the place, size, softness and volume of the jelly, and a digest over every point of all soft bodies.

The sources also hold [the rules](Game.cs), [the picture](View.cs), [the text](Interface.cs), [the sounds](Sounds.cs) and [the recorded run](Route.cs).
