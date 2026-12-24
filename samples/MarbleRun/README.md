# Marble Run

[Shapes and curves](../../docs/shapes.md) · [Rigid bodies](../../docs/physics.md#rigid-bodies) · [Checks](../../tests/marble-run-smoke.cs)

[![Marbles roll from a blue chute into a green bowl and drop into a glass pipe](../../docs/marble-run.jpg)](../../docs/shapes.md)

Eight marbles race through a coil, down stairs, around a bowl, through a glass pipe and under three arches into a tray. Press Space to open the gate. The marbles settle a little differently before each start, so the order changes with the moment you choose.

This is the reference for shapes and curves. The whole run is built from code with `Solid`, `Curve` and `Outline`. The only asset file is the font for the sign. Each solid gives the mesh that you see and the collider that the marbles touch.

## Run the race

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/MarbleRun --verify --expect-complete --save race.json
mantis inspect --project samples/MarbleRun race.json marbles --tick 1130
mantis play --project samples/MarbleRun
dotnet run tests/marble-run-smoke.cs
```

| Tick | What happens |
| ---: | --- |
| 61 | The gate opens |
| 865 | Red is first at the stairs |
| 1,116 | Red drops out of the bowl |
| 1,673 | Blue is the last to reach the tray |

`marbles` holds each marble's position, the distance it has covered and its place at the finish. `world` is a digest of every rigid body.

## Change the track

[Track.cs](Track.cs) lists the way through the run as six curves and builds the pieces along them. Move a point of a curve and the gutter, its collider, the posts below it and the marbles' progress all follow. Keep three things in mind:

- A gutter that narrows raises its floor. Give the curve enough slope to make up for that.
- Three marbles that meet in a hole hold each other up. Make the hole wide enough for all three, or polish it with a low friction.
- Run the checks after a change. They open the gate at forty different ticks and fail if a marble gets stuck.

[Game.cs](Game.cs) holds the race and [View.cs](View.cs) the studio, the light and the camera.

The sign uses Noto Sans Bold under the [SIL Open Font License](OFL.txt).
