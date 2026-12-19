# Starfall

[![The Crown and its first volley](../../docs/starfall.png)](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/starfall/index.html)

[Play Starfall](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/starfall/index.html?view=2d) · [Watch the replay](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/starfall/index.html?replay=1&view=3d) · [Inspect the boss fight](https://genius-moon-46e5.yeet.page/arcade-6e8e4ba67293/starfall/index.html?tick=1180&view=3d)

Clear two drone formations and destroy the Crown before it strips your last hull point. Your ship fires six times a second. Line up with the next target, dodge the pink diamonds and chase the green repair drops.

From the Mantis repository root, run with the .NET 11 SDK and a GPU with Vulkan, Metal or Direct3D 12.

```sh
dotnet run -c Release --project src/Mantis.Cli -- play --project samples/Starfall --view 2d
```

| Desktop key | Action |
| --- | --- |
| Left / Right or A / D | Dash one lane per press across seven lanes |
| Up / Down or W / S | Shift between three firing positions |
| Down from the lowest position | Dock and suspend the flight |
| Space / Up while docked | Resume / abandon the dock and start a new flight |
| Space | Clear incoming fire and raise a brief shield. Recharges in 3.5 seconds |
| V or Tab | Switch between overhead and perspective cameras |
| Q / E | Orbit the perspective camera |
| P | Watch the winning flight. Press a movement key or Space to take control |
| R / Escape | Restart from the latest dock or a fresh flight / quit |

Each repair drop gives 250 points, one hull point up to five and just over three seconds of twin fire. Destroy drones within 115 ticks of each other to build a multiplier up to ×9. Taking damage breaks the chain. The Crown is worth 5,000 points. Aim for its glowing core and lead its turns.

## Leave and return

In standalone live play, press Down at the bottom of the screen and wait for **Flight saved** before closing the game. Open it again and press Space to resume. All projectiles, positions and timers freeze in dock. Resuming leaves the last dock available until you dock again, abandon it or finish the flight. If saving fails, keep the game open and try docking again.

Your first victory earns **Ace** rank and gold engine trails. A defeat preserves your rank and personal best. The [local profile](../../docs/saves.md) uses the slot `starfall`. Version 2 carries forward the version 1 score and adds wins and an optional dock. [Profile.cs](Profile.cs) stores up to one hour of active controls and the flight seed. It restores the simulation by replaying those controls silently. Checkpoint compatibility depends on unchanged flight rules.

Replay, takeover and headless sessions start with a fresh pilot. They can dock and promote a pilot in memory. **Session only** means closing the game will discard that flight.

## Debug a flight

The default replay wins at tick 1290 with 11,150 points on seed zero. These commands use the headless host and a fresh trace path.

```sh
dotnet run -c Release --project src/Mantis.Cli -- run --project samples/Starfall --seed 0 --verify --expect-complete --save flight.json --json
dotnet run -c Release --project src/Mantis.Cli -- inspect flight.json crown --tick 1180
dotnet run -c Release --project src/Mantis.Cli -- step --from flight.json --tick 1289
```

Inspect `player` for hull, lane and cooldowns, `mission` for score, wave and a hash of projectiles and drops, and `drone-1` through `drone-11` or `crown` for enemy positions and health. Try `--stop overdrive`, `--stop damaged` or `--stop boss-arrived` on a run to find a particular event. Seed changes shift the drones’ firing schedule and the parallax stars.

For a deterministic loss, pass `--replay idle.json --until 2000 --stop defeat` with an empty input array `[]`. For a short interruption, put the following in `dock.json` and run with `--replay dock.json --until 120 --expect mission.flightTick=60 --verify`. Host ticks continue through the pause. Resume consumes one input without spending a pulse.

```json
[
  {"tick": 61, "input": "south"},
  {"tick": 120, "input": "use"}
]
```

Run `dotnet run tests/game-loop-smoke.cs` from the engine root after building the Release CLI. The [MCP test](../../tests/game-loop-smoke.cs) verifies the win at tick 1290 and defeat at 1834. It interrupts the winning route after flight tick 500 and checks every remaining state and event against uninterrupted play. The [profile test](../../tests/game-loop-profile.cs) reopens a dock in a fresh game with in-memory storage and verifies migration, promotion and replay isolation.

To render a frame or build a browser version, use a fresh output path. Serve the exported directory over HTTP and open it in a browser with WebGPU.

```sh
dotnet run -c Release --project src/Mantis.Cli -- capture --project samples/Starfall --from flight.json --tick 441 --view 2d --out fleet.png
dotnet run -c Release --project src/Mantis.Cli -- capture --project samples/Starfall --from flight.json --tick 1180 --view 3d --out crown.png
dotnet run -c Release --project src/Mantis.Cli -- export web --project samples/Starfall --out starfall-web
python3 -m http.server 8080 --bind 127.0.0.1 --directory starfall-web
```

The simulation and replay live in [Game.cs](Game.cs). [Models.cs](Models.cs) rotates the GLBs onto the flight plane and bakes cool shadows into the vertex colors once per ship. [Atlas.cs](Atlas.cs) paints the nebula, planet, glows and bitmap type. [View.cs](View.cs) draws the same flight through both cameras. [Audio.cs](Audio.cs) maps game events to synthesized sounds.

## Fleet art

The [Kestrel](Art/fighter.sculta), [raiders](Art/raider.sculta) and [Crown](Art/crown.sculta) are original Mantis models under the [MIT license](../../LICENSE). The engine loads the compiled [assets](Assets/manifest.json) directly. To edit a ship, follow the [Sculta guide](../../docs/sculta.md) and recompile its source. Keep the fighter's twin nozzles at X = ±15 and Y = −26 so the engine trails meet the hull. Inspect the drone formation at tick 441 and the Crown at tick 1175.
