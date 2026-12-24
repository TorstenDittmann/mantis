# Haymaker

[Game feel guide](../../docs/game-feel.md) · [Example checks](../../tests/examples-smoke.cs)

[![A mannequin cuts a roll of straw by firelight, and the top flies off in slow motion](../../docs/haymaker.jpg)](../../docs/game-feel.md)

One sword cut through a roll of straw, shown plain and then with every effect. The blade meets the straw on the same tick of the swing both times, so the difference is only how the hit feels. The bundled replay takes 620 ticks:

| Tick | What happens |
| --- | --- |
| 40 | The plain swing starts |
| 77 | It cuts. The top falls off at full speed |
| 260 | The effects are switched on for the next swing |
| 310 | The same swing starts again |
| 347 | It cuts, with everything below |

| Effect | Built with |
| --- | --- |
| The swing gathers itself, lashes out and settles | `Easing` |
| The fighter stands still for 7 ticks and the world for 4 | `GameClock.HitStop`, on the fighter's clock and on its parent |
| Straw, fire and sound run at 18% and speed up again | `GameClock.SlowMotion`, `Speed` and `AudioMixer.Speed` |
| The picture shakes and is pushed along the cut | `CameraShake.Add` |
| The rest of the roll wobbles, and the camera leans in | `Spring` |
| Loose stalks scatter and flutter | `SeededRandom` and `SeededNoise` |

The yard's stones, the straw's colours and its cut ends come from `SeededNoise` too.

| Action | Controls |
| --- | --- |
| Strike | Left mouse or Space |
| Switch the effects on or off for the next strike | F or X |

The labels on the left light up while their effect runs.

## Run and inspect

Build the CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Haymaker --verify --expect-complete --save haymaker.json
mantis inspect --project samples/Haymaker haymaker.json time --tick 352
mantis play --project samples/Haymaker
```

`time` holds the world's time in ticks and the rate of each clock.

The rules are in [Game.cs](Game.cs), the poses of the swing in [Swing.cs](Swing.cs) and the drawing in [View.cs](View.cs). The figure is [Drillyard's](../Drillyard) mannequin without its rifle.
