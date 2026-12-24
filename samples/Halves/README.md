# Halves

[Cutting guide](../../docs/cutting.md) · [Example checks](../../tests/examples-smoke.cs)

[![One swing has halved two melons, an orange and an apple above a garden with statues and a stone gate](../../docs/halves.jpg)](../../docs/cutting.md)

One sword against fruit, statues and a stone gate. Everything wants to be cut exactly in half. The game adds up the volume on both sides of the blade, so a perfect half is a real one. A run takes about a minute.

| Action | Controls |
| --- | --- |
| Aim | Mouse, right stick or WASD |
| Cut | Hold the left mouse button or Space and draw the blade across |
| Start again | R, or cut once the run is over |

1. **Fruit.** 22 fruits fly up, alone and in rows. One that lands whole is lost.
2. **Statues.** A guard, a jar, a cat and a figure with a globe. Their middle is harder to see. You have 25 seconds.
3. **The gate.** Four pillars carry beams and a gable. After the pillars are cut, bring the rest down. You have 20 seconds.

A perfect half is worth 100 points, and it counts from 48.5 to 51.5. Less even cuts are worth less. Each further target in the same swing adds 25 more points than the one before. Only the first cut of a target counts, but every piece can be cut again. The best score is saved.

## How it is built

- **Cutting.** All solids are in one `Breakables` with a limit of 230 pieces. A `Blade` follows the pointer: its edge lies along the line of sight, so it cuts what you see it cross. See [Game.cs](Game.cs).
- **Figures.** A statue is one static solid of 8 to 17 convex parts with an anchor at its foot. What the blade separates from the foot falls and breaks where it lands. See [Shapes.cs](Shapes.cs).
- **The gate.** Beams and gable are loose blocks that rest on the pillars, so a slanted cut makes them slide and fall.
- **Inside.** `CutSurface.Color` colors flesh, pith and rind by their distance from the middle, `Rings` keeps the rind sharp and `Maps` adds seeds and juice. Marble shows clean stone with blue veins under its weathered skin. See [Looks.cs](Looks.cs).
- **Feel.** Each cut holds the world for two to four ticks, and a perfect one slows it down. See [game feel](../../docs/game-feel.md).

Everything is made in code: shapes, images and sounds. Only the font is a file: Space Grotesk, under the [SIL Open Font License](Assets/space-grotesk-LICENSE.txt).

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Halves --verify --expect-complete --save halves.json
mantis inspect --project samples/Halves halves.json result --tick 144
mantis play --project samples/Halves
```

The bundled run cuts everything in 3,752 ticks, 13 of 30 perfectly. `flying` in the state lists where each whole target is on the screen, in the units of the aim. The digest covers every piece, so a comparison finds the first tick at which any cut differs.

The sources also hold [the places and throws](Yard.cs), [the round meshes](Shells.cs), [the camera and poses](Motion.cs), [the picture](View.cs), [the text](Interface.cs), [the sounds](Sounds.cs) and [the recorded run](Route.cs).
