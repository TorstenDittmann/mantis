# Tumbledown

[![Two arches falling after the kegs go off](../../docs/tumbledown.jpg)](https://brilliant-moon-60ec.yeet.page/index.html)

[Play in a browser](https://brilliant-moon-60ec.yeet.page/index.html) · [Watch the gold run](https://brilliant-moon-60ec.yeet.page/index.html?replay=1) · [Inspect the collapse](https://brilliant-moon-60ec.yeet.page/index.html?tick=480)

A condemned viaduct crosses a gorge. Bring it down with a cannon and five shots, and leave the chapel behind it standing.

No stone is fixed to another. Each arch stands because its wedges press on each other, and each pier stands because the arches on both sides push it equally. Knock out one arch and its neighbor starts to push the pier over.

| Controls | Action |
| --- | --- |
| Mouse | Aim |
| Left mouse or Space | Hold for power, release to fire. A quick tap cancels. |
| R or F | Switch between iron balls and powder shells |
| A / D | Slide the gun along its rail |
| Right mouse | Zoom in and aim more finely |
| Backspace | Start again |

You win when at least 70% of the arch stones, deck and parapets lie below the arch springing. One or two shots earn gold, three earn silver and more earn bronze. You lose when the bell tower falls, or when you are out of shots and too much still stands. The three kegs beside the middle pier are worth a look.

From the repository root, check the built-in run on a CPU, then play in a native window.

```sh
dotnet build src/Mantis.Cli -c Release
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Tumbledown --verify --expect-complete --save keystone.json
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll play --project samples/Tumbledown
```

## Inspect the run

The run fires twice and advances at 60 ticks per second.

| Tick | Expected observation |
| --- | --- |
| 1 | The opening camera crosses the gorge. `viaduct.down` is 0 and stays there until the arches fall. |
| 325 | The gun fires an iron ball at the kegs. `ammunition.fired` is 1. |
| 362 | The first keg explodes. The others follow at ticks 371 and 376. |
| 420 | The middle pier is gone and two arches hang in the air. |
| 520 | `viaduct.percent` is 46. |
| 789 | A powder shell explodes against the last pier. |
| 1107 | The rubble has been still for 45 ticks, 73% is down, and `result.medal` is `gold`. |
| 1307 | `mantis run --expect-complete` succeeds. |

`world.digest` covers the pose and velocity of every body. `mantis compare` therefore finds the first tick at which any stone differs, without storing about 150 poses a tick.

## Try another command

Save this array as `load.json`. It turns the gun a quarter radian to the right and loads a powder shell.

```json
[
  {"tick":1,"input":{"lookX":0.25,"absoluteLook":true,"pressed":["reload"]}}
]
```

```sh
dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll run --project samples/Tumbledown --replay load.json --until 1 --verify --expect 'cannon.ammo="powder"'
```

The [examples test](../../tests/examples-smoke.cs) builds the replays for both ways of losing.

## How it works

- [Viaduct.cs](Viaduct.cs) builds the [rigid world](../../docs/physics.md#rigid-bodies): 36 convex wedges, three piers, the deck, the chapel tower and the ground.
- [Blast.cs](Blast.cs) finds impacts. `RigidWorld` reports no contacts, so a body was struck when its velocity changed by more than gravity explains in one tick. At most three stones a tick become events.
- [Exact.cs](Exact.cs) turns aim angles into directions with plain arithmetic. `MathF.Sin` may differ in the last bit between runtimes, and a collapse would amplify that until a browser no longer matched a desktop recording.
- [Game.cs](Game.cs) holds the rules, [Route.cs](Route.cs) the built-in run and [View.cs](View.cs) the camera.
- [Stage.cs](Stage.cs), [Landscape.cs](Landscape.cs) and [Effects.cs](Effects.cs) draw the scene. Smoke, sparks and scorch marks are rebuilt from recorded blows and never feed back into the rules.
- [Sounds.cs](Sounds.cs) synthesizes every sound at startup. The recorded force of a blow sets its volume and pitch.

`RigidWorld` cannot rewind, so a backward seek simulates the run again from the start.

## Art

The [Sculta sources](Art) and their compiled GLBs are original Mantis artwork under the [MIT license](../../LICENSE). `dotnet run tools/sample_models.cs -- --project Tumbledown --write` rebuilds them after an edit. The interface uses [Space Grotesk](Assets/space-grotesk-LICENSE.txt) under the SIL Open Font License.
