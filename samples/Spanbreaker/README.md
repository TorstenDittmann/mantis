# Spanbreaker

![Lap three. The mantis stands over the broken span and a red bike rides at it in first place.](../../docs/spanbreaker.jpg)

Three laps of the bridge from [The Bridge Wakes](../BridgeWakes), against five riders and through traffic. The machine under the bridge climbs up on the first lap. On the second it hunts you and tears the span apart. The race ends with a leap over the gap.

| Keyboard | Gamepad | Action |
| --- | --- | --- |
| A / D | Left stick | Steer, and choose the level on the title screen |
| W / S | Right and left trigger | Throttle and brake |
| Space or Shift | South | Boost. South or Space also starts the race. |
| C | East | Look back |
| V | D-pad up | Chase, far or helmet camera |
| R | West | Restart |
| Tab | Start | Pause |

Boost needs charge. Pass a vehicle within a metre, sit in the slipstream of a car or another rider, jump the gap or pick up the blue cells. Near misses in a row are worth more. Brushing the side of a car costs speed, and riding into the back of one throws you off. Slow bikes do not make it over the gap.

**Rookie** has thinner traffic and slower rivals. **Outrunner** has the densest traffic and rivals who ride as fast as your bike does without boost.

From the repository root, check the recorded race on a CPU, then play in a native window.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Spanbreaker --verify --expect-complete --save race.json
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Spanbreaker
```

To play in a browser, build the release page and serve the folder. It shows the game alone, without the engine's replay and debug controls, and downloads about 20 MB before the race can start. Sharper textures follow in the background.

```sh
dotnet run samples/Spanbreaker/Web/release.cs -- artifacts/spanbreaker
```

[release.cs](Web/release.cs) exports [the page for players](../../docs/player-page.md) without the largest level of nine textures. It needs the `wasm-tools` workload. Serve `.wasm` as `application/wasm` and compressed, or the first download is several times larger. `mantis export web` builds the engine's own page with [the same separate assets](../../docs/assets.md#web-exports) at full size.

The race has lightning flashes and one bright flash at the finish.

## Inspect the run

The recorded race is ridden by [Pilot.cs](Pilot.cs) through the same commands as a player. It wins on Courier. Useful events in the trace are `go`, `near`, `boost`, `grapple`, `roar`, `break`, `launch`, `land`, `lap` and `finish`. A trace keeps the position, speed and lean of every rider at 60 ticks per second.

The [race test](../../tests/spanbreaker-smoke.cs) compares the run in WebAssembly with the desktop, rides into traffic, rolls off the broken span, pauses and restarts. It also checks that `Looks` in View.cs [prepares every shader](../../docs/pipeline-cache.md#prepare-what-a-game-will-need) of the race while the game loads.

## How it works

- [Race.cs](Race.cs) has the rules: collisions, near misses, slipstream, places and laps. It knows nothing of the picture or the sound.
- [Rider.cs](Rider.cs) moves one bike. The player and the rivals use the same code.
- [Course.cs](Course.cs) maps the distance ridden to the bridge and to a clock. That clock is the time in the film. The mantis, the falling wreckage and the breaking deck play the film's own choreography at the speed at which you ride towards them.
- [Cars.cs](Cars.cs) lays out the traffic from a seed. Every row leaves a lane that can be reached from the last free one. A car's place depends only on the race time, so nothing has to be simulated.
- [Pilot.cs](Pilot.cs) picks lines for the rivals and records the run.
- [Set.cs](Set.cs) and [Fleet.cs](Fleet.cs) extend the film's own `Stage` and `Traffic` classes with race cameras, rival bikes, charge cells and lighting. [Game.csproj](Game.csproj) compiles the film's source and embeds its assets, so no art is copied.
- [View.cs](View.cs) blends between ticks. After the leap it hands over to the last 18 seconds of the film.
- [RaceHud.cs](RaceHud.cs) draws the interface. The map at the top is the bridge itself.
- [Sound.cs](Sound.cs) runs the engine through six gears and mixes two music loops that start together. The second one, with the melody, rises as the race tightens.

The simulation uses only addition, multiplication, division and square roots. Other functions can differ in the last bit between runtimes.

## Art

[CREDITS.md](CREDITS.md) lists the sources. `dotnet run samples/Spanbreaker/Art/Score.cs` prints the music and cues again. It needs `ffmpeg`.
