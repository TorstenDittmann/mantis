# Tumbledown

[![The Viaduct with half its stones on the ground, the chapel still standing and seven gold medals won](../../docs/tumbledown.jpg)](https://cool-fish-049a.yeet.page/index.html)

[Play in a browser](https://cool-fish-049a.yeet.page/index.html) · [Watch the gold run](https://cool-fish-049a.yeet.page/index.html?replay=1)

Eight small demolition puzzles and one cannon. Bring down everything that flies a red banner, and keep everything that flies a blue one standing.

| Level | Shots | Gold | The puzzle |
| --- | --- | --- | --- |
| The Stacks | 4 iron | 2 | Two towers. A high hit topples, a low hit only shoves. |
| Dominoes | 2 iron | 1 | The banner is behind a wall that no shot moves. |
| Good Neighbour | 3 iron | 1 | A top-heavy tower with two cottages in its shadow. |
| Hang Time | 2 iron | 1 | An iron ball is tied back beside its target. |
| Powder Trail | 1 iron | 1 | Scattered kegs, and one of them starts the chain. |
| Drawbridge | 2 iron, 1 powder | 2 | The gate is shut, and it hangs from two ropes. |
| The Scales | 2 iron | 1 | A weight, a beam and a boulder. |
| The Viaduct | 2 iron, 1 powder | 2 | Drop 70% of it without hitting the chapel. |

| Controls | Action |
| --- | --- |
| Mouse | Aim |
| Left mouse or Space | Hold for power, release to fire. A quick tap cancels. After a win, go on to the next level. |
| A / D | Slide the gun along its rail |
| F | Switch between iron balls and powder shells |
| R | Start the level again at once |
| Q / E | Move between open levels |
| Right mouse | Zoom in and aim more finely |
| Backspace | Start the game again |

Dots show the path of your last shot, so the next one can be a correction. One shot more than gold earns silver and any other win earns bronze. The first three levels are open from the start, and each win opens the next. The best medals are kept in a [profile](../../docs/saves.md).

From the repository root, check the built-in run on a CPU, then play in a native window.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Tumbledown --verify --expect-complete --save tumbledown.json
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Tumbledown
```

## Inspect the run

The run earns gold in all eight levels with 11 shots, at 60 ticks per second.

| Tick | Expected observation |
| --- | --- |
| 1 | The camera shows both towers. `banners.red` is 2. |
| 554 | The second banner of The Stacks falls and time slows for a moment. |
| 1004 | One shot sets off the dominoes. The banner falls at tick 1337. |
| 2299 | The ball cuts the rope in Hang Time and the weight swings. |
| 2900 | The first of seven kegs explodes in Powder Trail. The last follows at 2958. |
| 3461 | A shell parts the ropes of the drawbridge. The next ball flies through the open gate. |
| 4442 | The weight drops on the beam in The Scales and the boulder goes over the wall. |
| 5252 | The kegs behind the middle pier explode. |
| 5871 | The Viaduct is won and every entry in `medals` is 3. |
| 6021 | `mantis run --expect-complete` succeeds. |

`world.digest` covers the pose and velocity of every body. `mantis compare` therefore finds the first tick at which any stone differs, without storing every pose.

## Try another command

Save this array as `level.json`. It moves on to the second level.

```json
[
  {"tick":10,"input":{"lean":1}}
]
```

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Tumbledown --replay level.json --until 10 --verify --expect 'level.number=2'
```

The [examples test](../../tests/examples-smoke.cs) builds the replays for running out of shots, a fallen blue banner, a retry and the level choice.

## How it works

- [Levels.cs](Levels.cs) lists the eight levels and [Level.cs](Level.cs) has the pieces they are built from. A piece is one [rigid body](../../docs/physics.md#rigid-bodies) with a look and perhaps a banner. Hinges carry the drawbridge and the beam, and ropes carry the weights.
- [Game.cs](Game.cs) holds the gun and the rules. Each level is stepped until it settles and then put to sleep. `RigidWorld.Save` keeps that state, so a retry restores it exactly.
- [Blast.cs](Blast.cs) pushes on whatever an explosion reaches, and picks the loudest contacts of a tick for sound and dust.
- [Exact.cs](Exact.cs) turns angles into directions with plain arithmetic. `MathF.Sin` may differ in the last bit between runtimes, and a collapse would amplify that until a browser no longer matched a desktop recording.
- [Route.cs](Route.cs) is the built-in run and [View.cs](View.cs) the camera.
- [Stage.cs](Stage.cs), [Landscape.cs](Landscape.cs) and [Effects.cs](Effects.cs) draw the scene. Smoke, sparks and scorch marks are rebuilt from recorded blows and never feed back into the rules.
- [Sounds.cs](Sounds.cs) synthesizes every sound at startup. The recorded force of a blow sets its volume and pitch.

To add a level, write a method in `Levels.cs` that names it, sets the shots and places the pieces.

## Art

The [Sculta sources](Art) and their compiled GLBs are original Mantis artwork under the [MIT license](../../LICENSE). `dotnet run tools/sample_models.cs -- --project Tumbledown --write` rebuilds them after an edit. The interface uses [Space Grotesk](Assets/space-grotesk-LICENSE.txt) under the SIL Open Font License.
