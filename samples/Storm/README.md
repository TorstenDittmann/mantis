# The Storm

[Water](../../docs/water.md) · [Weather](../../docs/weather.md) · [Breakable structures](../../docs/structures.md) · [Fire, smoke and explosions](../../docs/fire-and-smoke.md) · [Test](../../tests/storm-smoke.cs)

[![A fishing boat passes a burning pier in a storm](../../docs/storm.jpg)](View.cs)

Bring a fishing boat home past a pier. Lightning hits the crane, three oil stores blow up, and the pier falls into the channel bay by bay. Press R to bring back the moment of the bolt. With the same helm, every plank falls the same way again. The bundled replay takes 2,251 ticks:

| Tick | Change | Result |
| --- | --- | --- |
| 0 | The boat heads out in heavy swell | Bow and crests throw spray |
| 420 | The buoyancy panel opens | It shows the hull, the wave it sits on, heel, pitch and draft |
| 742 | Lightning hits the crane, 25 m away | The thunder arrives 4 ticks later |
| 790 | The first store blows up | The crane falls behind the boat, and the bays behind it follow |
| 1067, 1344 | The second and third stores blow up | Drums and deck panels drift among the waves |
| 2100 | The boat passes the harbour lights | The run completes 150 ticks later |

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis play --project samples/Storm
mantis run --project samples/Storm --verify --expect-complete --save storm.json
mantis inspect --project samples/Storm storm.json buoyancy --tick 560
mantis inspect --project samples/Storm storm.json pier --tick 1350
mantis capture --project samples/Storm --tick 1350 --quality cinematic --out pier.png
mantis export web --project samples/Storm --out artifacts/storm
dotnet run -c Release tests/storm-smoke.cs -- --headless
```

`run`, `inspect` and the headless test need no GPU, window or sound device.

| Action | Keyboard and mouse |
| --- | --- |
| Throttle and wheel | WASD |
| Look around | Mouse |
| Open the buoyancy panel | F |
| Repeat the strike | R |

A hull that takes too many knocks, or a boat that stays upside down, repeats the strike too.

## How it works

**Water.** [Buoyancy](../../docs/water.md) lifts the boat, the buoys, the drums and every loose piece of the pier. The picture shows the same waves that the bodies float on. The panel reads its numbers from the simulation.

**Weight.** The boat is 14 m long, with ballast at both ends of its keel. The water that a hull pushes aside slows its heave, roll and pitch, which plain buoyancy leaves out. [Game.cs](Game.cs) adds this resistance, so the boat follows the long swell and cuts through short waves.

**One clock.** [Game.cs](Game.cs) decides when the bolt falls and when each store blows up. It records every splash, spark and blast with a tick and a place. [View.cs](View.cs) draws from these records. A sound waits until it has covered its distance at 343 m/s.

**Repeat.** The first bolt keeps the boat and the water, then builds the pier and the physics world anew. R does the same. The first strike and all its repeats start from one state, so they agree to the last bit.

**Lightning.** The engine lights the clouds for [distant strikes](../../docs/weather.md) but draws no bolts. This sample draws its own, from bars that glow and branch.

**Assets.** Scripts in [Art/](Art) build the boat, the pier and the shore from scanned CC0 models and textures. See [ASSETS.md](ASSETS.md). All sounds are made in code.

**First look.** The game prepares the bolt, the blast and the fires behind the loading bar, so they do not stall play.

## Showcase

This is the scene for [SHOW-06](https://github.com/TorstenDittmann/mantis/issues/316). Its [test](../../tests/storm-smoke.cs) checks buoyancy, that thunder arrives as late as its distance asks, and that a repeated strike moves every body the same way. Times on real hardware and a review are open.

## Known limits

- The simulation takes 3 ms per tick on average on a cloud machine, and up to 48 ms while a blast breaks the pier.
- On an M3 Pro in a 1280 × 720 window, 41 seconds of play averaged 12.2 ms per frame, and 95% of the frames took less than 24.6 ms. Automatic quality lowered the resolution six times in that run and ended at full size.
