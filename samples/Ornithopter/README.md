# Ornithopter

[Watch the film](https://bright-storm-726c.yeet.page/) · [First light](https://bright-storm-726c.yeet.page/?tick=0) · [Raised wings](https://bright-storm-726c.yeet.page/?tick=60) · [Rotated light](https://bright-storm-726c.yeet.page/?tick=480&quality=review&profile=1) · [Baking guide](../../docs/environment-lighting.md)

A clockwork dragonfly in a rotating HDR studio. Compare ticks **0 and 480** to see the softboxes move across the chrome eyes and brass ribs. The camera, wings and directional light match between those two frames. At tick 960 the studio returns to its starting angle and the 16-second loop closes. No controls or external assets are needed.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Use the installed `mantis` command or `dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll`.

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

- [Game.cs](Game.cs) solves the wing angles from fixed-length connecting rods. The two 24-tooth [gears](Movement.cs) turn in opposite directions every 120 ticks. The hindwing pins are offset to stagger the strokes.
- [Softboxes.cs](Softboxes.cs) generates seven colored panels in a 256 × 128 linear HDR panorama. The first draw bakes it once with `EnvironmentMap.Bake`. Every subsequent frame rotates the same environment.
- [Wings.cs](Wings.cs) gives polished and frosted enamel different roughness values. A three-wavelength approximation of a thin oxide layer shifts the tint with viewing angle. The reflected panels come from the environment.
