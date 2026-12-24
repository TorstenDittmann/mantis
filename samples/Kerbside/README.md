# Kerbside

[Live reflections](../../docs/reflections.md#live-reflections) · Roadmap item [GFX-09](https://github.com/TorstenDittmann/mantis/issues/542)

![A taxi and a guest in the wet street, upside down](../../docs/kerbside.jpg)

A taxi calls at a hotel an hour after the rain. The camera looks down until the taxi has left the picture. It stays in the puddle and in the polished granite of the forecourt, waits there and drives away. A guest walks past it and shows only there. The film runs 28 seconds and starts over.

Press Space, or the button on a phone, to switch the live reflection off and on. Without it, the puddle and the stone show the houses and the sky, but no taxi and no guest. Drag to look around. The film takes the camera back after four seconds.

```sh
dotnet run --project src/Mantis.Cli -- play --project samples/Kerbside
mantis sequence --project samples/Kerbside --tick 480 --until 960 --stride 60 --out artifacts/kerbside
mantis export web --project samples/Kerbside --player --out artifacts/kerbside-web
```

## How it is made

- Two [floor mirrors](View.cs) show the world upside down: `LiveReflection.Floor` for the polished stone, and another for the water in the road, which lies 10 cm lower. Each is one picture of 1024 × 1024 pixels, drawn for the camera of the film in every frame. Reflections are as sharp as the world itself and never old.
- Screen reflections stay on for the cars and windows. Without the mirrors they also fill the puddle, and then lose what leaves the picture.
- [Street.cs](Street.cs) holds every movement as a function of the tick. A seek to any tick shows the picture that playing shows.
- The [ground](Art/ground.glsl) has a hollow along the kerb that holds water. Only that water is a mirror. The asphalt around it is wet but rough. The [stone](Art/stone.glsl) is polished, with a joint between slabs.
- The houses, people and cars come from [The Metropolis](../Metropolis). See the [credits](ASSETS.md).

The [check](../../tests/Examples/Kerbside.cs) replays the film and proves that the taxi and the guest are out of the picture while the camera looks down. [live-reflections-smoke](../../tests/live-reflections-smoke.cs) measures the reflections themselves.
