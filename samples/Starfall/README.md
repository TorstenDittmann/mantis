# Starfall

Clear two drone formations and destroy the Crown before it strips your last hull point. Your ship fires six times a second. Line up with the next target, dodge the pink diamonds and chase the green repair drops.

From the Mantis repository root, run with the .NET 10 SDK and a working SDL GPU driver.

```sh
dotnet run -c Release --project src/Mantis.Cli -- play --project samples/Starfall --view 2d
```

| Desktop key | Action |
| --- | --- |
| Left / Right or A / D | Dash one lane per press across seven lanes |
| Up / Down or W / S | Shift between three firing positions |
| Space | Clear incoming fire and raise a brief shield. Recharges in 3.5 seconds |
| V or Tab | Switch between overhead and perspective cameras |
| Q / E | Orbit the perspective camera |
| P | Watch the winning flight. Press a movement key or Space to take control |
| R / Escape | Restart / quit |

Each repair drop gives 250 points, one hull point up to five and just over three seconds of twin fire. Destroy drones within 115 ticks of each other to build a multiplier up to ×9. Taking damage breaks the chain. The Crown is worth 5,000 points. Aim for its glowing core and lead its turns.

## Debug a flight

The default replay wins at tick 1290 with 11,150 points on seed zero. These commands use the headless host and a fresh trace path.

```sh
dotnet run -c Release --project src/Mantis.Cli -- run --project samples/Starfall --seed 0 --verify --expect-complete --save flight.json --json
dotnet run -c Release --project src/Mantis.Cli -- inspect flight.json crown --tick 1180
dotnet run -c Release --project src/Mantis.Cli -- step --from flight.json --tick 1289
```

Inspect `player` for hull, lane and cooldowns, `mission` for score, wave and a hash of projectiles and drops, and `drone-1` through `drone-11` or `crown` for enemy positions and health. Try `--stop overdrive`, `--stop damaged` or `--stop boss-arrived` on a run to find a particular event. Seed changes shift the drones’ firing schedule and the parallax stars.

To render a frame or build a browser version, use a fresh output path. Serve the exported directory over HTTP and open it in a browser with WebGL 2.

```sh
dotnet run -c Release --project src/Mantis.Cli -- capture --project samples/Starfall --from flight.json --tick 441 --view 2d --out fleet.png
dotnet run -c Release --project src/Mantis.Cli -- capture --project samples/Starfall --from flight.json --tick 1180 --view 3d --out crown.png
dotnet run -c Release --project src/Mantis.Cli -- export web --project samples/Starfall --out starfall-web
python3 -m http.server 8080 --bind 127.0.0.1 --directory starfall-web
```

The simulation and replay live in [Game.cs](Game.cs). [Models.cs](Models.cs) builds mirrored ship meshes. [Atlas.cs](Atlas.cs) paints the nebula, planet, glows and bitmap type. [View.cs](View.cs) draws the same flight through both cameras. [Audio.cs](Audio.cs) maps game events to synthesized sounds.
