# Ornithopter

[![A clockwork dragonfly with enamel wings](../../docs/ornithopter.jpg)](https://bright-storm-a8c9.yeet.page/ornithopter-73ba5aa9/index.html)

[Watch the film](https://bright-storm-a8c9.yeet.page/ornithopter-73ba5aa9/index.html) · [First light](https://bright-storm-a8c9.yeet.page/ornithopter-73ba5aa9/index.html?tick=0) · [Raised wings](https://bright-storm-a8c9.yeet.page/ornithopter-73ba5aa9/index.html?tick=60) · [Rotated light](https://bright-storm-a8c9.yeet.page/ornithopter-73ba5aa9/index.html?tick=480&quality=review&profile=1) · [Baking guide](../../docs/environment-lighting.md)

A clockwork dragonfly in a rotating HDR studio. Compare ticks **0 and 480** to see the softboxes move across the chrome eyes and brass ribs. The camera, wings and directional light match between those two frames. At tick 960 the studio returns to its starting angle and the 16-second loop closes. The game loads the five GLBs in [Assets](Assets) and plays automatically.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Use the installed `mantis` command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Ornithopter --verify --expect-complete --save ornithopter.json
mantis inspect ornithopter.json crank --tick 30
mantis inspect ornithopter.json studio --tick 480
mantis play --project samples/Ornithopter
mantis sequence --project samples/Ornithopter --tick 0 --until 960 --stride 480 --out artifacts/ornithopter-frames
mantis export web --project samples/Ornithopter --out artifacts/ornithopter-web
```

The browser export accepts `?tick=480`. Headless replay tracks the crank, wing angles, camera and studio rotation without creating graphics resources. Angles are in radians.

## How it works

- The [automaton](Art/automaton.sculta) carries six jointed legs, nine tapered tail segments and two chrome eyes. The [openwork dial](Art/dial.sculta) sits behind it.
- [Drive.cs](Drive.cs) solves the wing angles from the fixed length of the [connecting rods](Art/rod.sculta). A pair of [24-tooth gears](Art/wheel.sculta) makes one revolution every 120 ticks. The offset pins on the rear gear stagger the strokes.
- [Wings.cs](Wings.cs) builds the convex enamel panels and aligns each [wing jewel](Art/ocellus.sculta) with the middle rib. A thin-film approximation shifts the tint with viewing angle.
- [Movement.cs](Movement.cs) binds the geometry once. Each frame updates the transforms of two gears, four rods and four wing ornaments in shared instance buffers.
- [Softboxes.cs](Softboxes.cs) builds seven colored panels in a 256 × 128 linear HDR panorama. The game loads the [baked studio](Assets/studio.mibl) and rotates it each frame. After adjusting a panel, run `dotnet run -c Release --file samples/Ornithopter/Softboxes.cs` from the repository root to rebake the reflections.

## Change the models

The original Sculta-Pipe programs and their GLBs are MIT-licensed. For a model edit, [install the pinned compiler](../../docs/sculta.md#install-the-optional-compiler) and run the following from the repository root. Change `part` to the filename stem of any model under [Art](Art). If you change the rod length, match the distance between its bearing centers to `Drive.RodLength` in [Drive.cs](Drive.cs).

```sh
part=wheel
bun "$MANTIS_SCULTA" eval --strict --scene --json --out "samples/Ornithopter/Assets/$part.glb" "samples/Ornithopter/Art/$part.sculta"
mantis audit --project samples/Ornithopter --tick 60
```
