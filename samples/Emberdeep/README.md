# Emberdeep

[2D games](../../docs/2d.md) · [Assets](../../docs/assets.md) · [Audio](../../docs/audio.md) · [Example checks](../../tests/examples-smoke.cs)

[![A keeper with a torch beside a burning brazier, and shades that wait in the dark](../../docs/emberdeep.png)](../../docs/2d.md)

A mine has gone dark. Carry a torch down through it, light six braziers and leave by the door. The flame lasts 26 seconds, and its light shrinks with it. The gloom keeps away from light, so it creeps closer as the torch burns down.

| Key | Action |
| --- | --- |
| A and D, or the arrow keys | Walk |
| Space | Jump. Hold it to jump higher. |
| S | Drop through a plank |
| F | Flare: scares the gloom away for a price in flame |

A brazier fills the torch again, and a fall brings you back to the last one. Twenty cinders give a little flame each. The gate stays open while something lies on its plate.

The bundled run takes 3,512 ticks:

| Tick | Change |
| --- | --- |
| 104 | The first brazier burns |
| 2281 | The crate presses the plate and the gate rises |
| 2441 | A flare scares the gloom |
| 3214 | The sixth brazier opens the door |
| 3363 | The keeper leaves with 11 cinders |

## How it is made

- [Mine.cs](Mine.cs) holds the rules: a `World2D` with the crate, the gate and two lifts, a `CharacterMotor2D` and a `SpritePlayer`. It uses no trigonometry, so the browser plays the same run bit for bit.
- [View.cs](View.cs) draws it with a `Canvas2D`. The torch, the braziers and the open door cast shadows from the tiles, the gate and the crate.
- [Sound.cs](Sound.cs) builds every sound in code, from the crackle of the fire to the plucked strings.
- [The level](Art/maps/mine.tmx) opens in Tiled. Its tile set has a terrain set, so you can paint rock and the edges follow. Things are points whose class names what they are, such as `brazier`, `cinder` or `lift`.
- The figures are Aseprite files with tags as clips, a pivot and a `step` event in the run.

[tools/emberdeep_art.cs](../../tools/emberdeep_art.cs) draws the tile set and the figures. It overwrites them, so do not run it after you paint your own. After a change to a file in `Art`, prepare it:

```sh
mantis prepare --project samples/Emberdeep
```

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Emberdeep
mantis run --project samples/Emberdeep --verify --expect-complete --save emberdeep.json
mantis inspect --project samples/Emberdeep emberdeep.json mine --tick 2400
mantis capture --project samples/Emberdeep --tick 2446 --out flare.png
mantis capture --project samples/Emberdeep --tick 2255 --draw colliders --out solid.png
```

The art and sounds are original and use the [MIT license](../../LICENSE).
