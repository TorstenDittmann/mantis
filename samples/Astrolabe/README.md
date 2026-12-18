# Astrolabe

[![An armillary clock under the stars](../../docs/astrolabe.jpg)](https://quick-wave-4d16.yeet.page/astrolabe-019bbfbaebaa/index.html)

[Watch the film](https://quick-wave-4d16.yeet.page/astrolabe-019bbfbaebaa/index.html) · [Opening view](https://quick-wave-4d16.yeet.page/astrolabe-019bbfbaebaa/index.html?tick=0&quality=review) · [Solar close-up](https://quick-wave-4d16.yeet.page/astrolabe-019bbfbaebaa/index.html?tick=480&quality=review) · [Sculta workflow](../../docs/sculta.md)

A brass instrument turns against a star field for 16 seconds. The camera approaches the sun, follows the orbit and returns to its starting view. The film plays automatically.

## Change the instrument

The [Sculta-Pipe program](Art/astrolabe.sculta) describes the whole instrument. Follow the paired bronze scrolls from the plinth up to the hand wheels. At tick 480 the camera looks up at the sun’s copper ribs and enamel inlays. Each planet, the sun and the graduated ecliptic turn together on the `Carrier` pivot. The [recipe](Art/prepare.json) loads it as the named scene `clock`. The generated GLB and preparation receipt stay out of source control. Use the first four commands after checkout.

```sh
npm ci --prefix tools/sculta --ignore-scripts --no-audit --no-fund
export MANTIS_SCULTA="$PWD/tools/sculta/node_modules/sculta-3d/bin/sculta.mjs"
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll prepare --project samples/Astrolabe
```

From the repository root, use the packaged `mantis` command or substitute `dotnet src/Mantis.Cli/bin/Release/net10.0/mantis.dll`. Start with a material change in `teal(shape)`, run `prepare` again and inspect the same replay tick. Preserve the `Carrier` group name and pivot. [Game.cs](Game.cs) drives its angle from the tick. [Stage.cs](Stage.cs) applies the rotation, light field, shadows and moving camera.

```sh
mantis check --project samples/Astrolabe
mantis run --project samples/Astrolabe --verify --expect-complete --save astrolabe.json
mantis inspect astrolabe.json carrier --tick 480
mantis audit --project samples/Astrolabe --tick 480 --width 1280 --height 720
mantis export web --project samples/Astrolabe --out artifacts/astrolabe
python3 -B tests/astrolabe-smoke.py artifacts/astrolabe
```

The first four checks need no display. Expect 104 scene nodes, eight materials and a 180° carrier rotation at tick 480. The imported asset has 238,344 unique triangles. The color pass submits about 266,000 triangles at tick 0, including the surrounding stage. The [WebGL check](../../tests/astrolabe-smoke.py) needs the [visual test dependencies](../../docs/testing.md). It compares five poses and the closing frame against the start.

The model and game code are original MIT-licensed Mantis sample assets. [Sculta](https://github.com/wrong-nebula/sculta) is an optional external GPL-3.0-or-later compiler used to generate the GLB. The browser plays the prepared scene without the compiler.
