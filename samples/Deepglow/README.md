# Deepglow

[Caves](../../docs/caves.md) · [Rigid bodies](../../docs/physics.md#dig-under-rigid-bodies) · [Water](../../docs/water.md) · [Example checks](../../tests/examples-smoke.cs) · Roadmap item [WORLD-10](https://github.com/TorstenDittmann/mantis/issues/554)

[![A pick in front of glowing mushrooms, green crystals and warm veins in a cave](../../docs/deepglow.jpg)](../../docs/caves.md)

A mining game in a glowing cave. A lift takes you down to halls around an underground lake. Three hearts of the mountain hide there: one behind a wall, one on top of a pillar, one inside a shell that no pick can break. Bring all three back to the lift and ride up into the light. All of the rock can be dug, and what you dig can be put down again.

| Action | Controls |
| --- | --- |
| Walk, run, jump | WASD, Shift, Space |
| Dig | Hold the left mouse button |
| Put rock down | Hold the right mouse button. Aim at your feet to climb out of a pit. |
| Throw dynamite | Q |
| Take a heart, pull the lever, fill up on dynamite | E or F |

The warm veins in the rock lead to the hearts. Crystals ring when they break, and their light flies to you. A box beside the lift holds more dynamite. The fastest climb is saved.

## How it is built

- **The cave.** One [`Sculpture`](../../docs/caves.md#describe-a-shape) joins the halls, tunnels, dripstone, a pillar and a hollow shell. `Paint` puts the veins into it. It becomes a `SculptedGround` with cells of 37.5 cm. Its 1,000 chunks with a wall load one or two per tick while the lift goes down. See [Cave.cs](Cave.cs).
- **Digging.** Each blow carves a rough ball and paints the cut, so fresh rock is pale and veins and shell go on inside. `yields` keeps the pick out of the shell, but not the dynamite. The bed under the lake and the lowest hall yields to nothing. See `Strike` in [Game.cs](Game.cs).
- **Hearts and rubble.** Chips, shards, dynamite, crates and barrels are rigid bodies that lie on the dug ground. A heart falls when its ground is gone. Crates float in the lake.
- **Light.** There is no sun. The player's lamp, lanterns, crystals, mushrooms and hearts are local lights in fog. The lamp narrows its power in front of a wall, and bright things dim a little up close, as eyes would do it.
- **Stone.** The [surface function](Art/cave.glsl) lays two scans on the walls from three sides and adds wet spots, dots of lichen, veins that glow and pale cuts. It reads the material of the ground from the vertex color.
- **Sound.** 28 recordings, eight rooms with [their own acoustics](../../docs/audio.md) and the openings between them. The bells of the crystals are tuned to the music. See [Sounds.cs](Sounds.cs) and [ASSETS.md](ASSETS.md).

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Deepglow
mantis run --project samples/Deepglow --verify --expect-complete --save deepglow.json
mantis inspect --project samples/Deepglow deepglow.json result --tick 9629
```

[Pilot.cs](Pilot.cs) plays the whole game with the same buttons as a person, in 12,271 ticks. It digs along the veins, brings the pillar down, blows up the shell and rides up. The state holds a digest of all bodies.

From this folder, the tools in [Art](Art) show and time the game:

```sh
dotnet run -c Release --file Art/look.cs -- OUT @2190 @9500    # pictures of the recorded run
dotnet run -c Release --file Art/look.cs -- OUT 0,2,-30,20,5  # or from any place
dotnet run -c Release --file Art/pilot.cs                     # the course of the run
dotnet run -c Release --file Art/rules.cs                     # time per tick while the cave loads
```

`dotnet run tests/deepglow-smoke.cs` plays the run in WebAssembly too and compares every tenth of a second. `mantis prepare --project samples/Deepglow` writes `Assets/` again after a change in `Art/`.
