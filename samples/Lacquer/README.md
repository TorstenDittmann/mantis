# Lacquer

[Clear coats](../../docs/materials.md#cover-paint-with-a-clear-coat) · [Lamp patterns](../../docs/local-lights.md#shape-the-light-of-a-lamp) · [Lens flares](../../docs/post-effects.md#lens-flares) · Roadmap item [MAT-05](https://github.com/TorstenDittmann/mantis/issues/560)

![A red sports car in a garage at night with its headlamps on, beside a steel post](../../docs/lacquer.jpg)

A sports car stands in a garage at night. Moonlight falls through the blinds, the lamps under the ceiling stutter on, and then the headlamps. The camera passes behind a steel post that covers one headlamp after the other, walks around the car and stops close to the paint. The film runs 28 seconds and starts over.

Press Space, or the button on a phone, to take the clear lacquer off the paint and put it back. Drag to look around. The film takes the camera back after four seconds.

```sh
dotnet run --project src/Mantis.Cli -- play --project samples/Lacquer
mantis sequence --project samples/Lacquer --tick 420 --until 720 --stride 30 --out artifacts/lacquer
mantis export web --project samples/Lacquer --player --out artifacts/lacquer-web
```

## How it is made

- [paint.glsl](Art/paint.glsl) has metal flakes of .9 mm, each tilted its own way, below a smooth clear coat. The ceiling tubes are sharp lines in the lacquer and broad glows in the flakes. The tool cabinet has a coat on a plain material without a shader.
- [Coupe.cs](Coupe.cs) holds the car as one smooth function, and builds its mesh at the start. Doors, windows and the hood are distances in the vertices that the shader turns into sharp edges. There are no model files.
- [View.cs](View.cs) has the lamps. The wall washers use a measured light distribution from an [IES file](Assets/wall-washer.ies) written for this sample. The hanging lamps throw the shadow of a wire basket, the window throws its blinds, and the headlamps have the cut-off of a low beam. Dust in the air shows the same patterns.
- Only the headlamps flare. The flare fades as the post covers them.
- A [live reflection](../../docs/reflections.md#live-reflections) shows the room in the lacquer, and another mirrors the floor.
- [Garage.cs](Garage.cs) holds the film as a function of the tick, so a seek to any tick shows the picture that playing shows.

The [check](../../tests/Examples/Lacquer.cs) replays the film. [coat-pattern-flare-smoke](../../tests/coat-pattern-flare-smoke.cs) compares the three features with calculated pictures.
