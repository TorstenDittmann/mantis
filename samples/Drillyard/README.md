# Drillyard

A jointed mannequin runs a 23-second drill on a tiled yard: idle, walk, strafe, run, jump, crouch walk, reload on the move, backpedal and pivot. It turns through every segment. Foot prints mark recent contacts, so a sliding foot leaves a smear. The rig, the clips and the yard are generated in code and are original to this sample.

[Animation state machines](../../docs/animation.md#state-machines) · [Foot sliding](../../docs/animation.md#inspect-foot-sliding)

## Run the drill

Build the local CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Drillyard --verify --expect-complete --save drill.json
mantis inspect drill.json runner --tick 752
mantis capture --project samples/Drillyard --tick 940 --out reload.png
mantis play --project samples/Drillyard
dotnet run tests/drillyard-smoke.cs
```

The state records the mannequin's position, yaw and local velocity, the current drill segment, the body state and the weight of each state it is fading between, the upper-body state and its weight, the largest joint change since the previous tick, and each foot's position, contact and accumulated slide. The drill plays on a loop with no controls.

| Tick | Moment |
| ---: | --- |
| 120 | Walking forward while turning left |
| 380 | Strafing right while turning right |
| 600 | Jumping out of a run. The jump fades in over 0.15 s |
| 639 | Landing into the stride. An additive layer dips the torso |
| 752 | Fading from the run into a crouch walk at the same phase |
| 940 | Reloading on the move. A masked layer drives the torso and arms |
| 1240 | Pivoting in place |

## How it works

[Mannequin.cs](Mannequin.cs) builds 17 bones and one rigid-skinned mesh with the rifle on the right hand. Each clip is sampled from a pose function at 40 keys per second. Legs and arms are solved with two-bone IK while authoring. Every stride moves its stance foot backward at exactly the clip's speed, and its swing leaves and lands at that speed. The left foot lands at the start of every gait cycle, so blends between gaits stay in step.

[Game.cs](Game.cs) defines three layers. The body layer blends nine walk and run clips in a directional blend space, five crouch clips in another, and plays jump, air and land clips. Both blend spaces match their playback speed to the velocity. The upper layer plays the reload through a mask that fades in along the spine. An additive layer adds the landing dip. The animator advances in the fixed tick, and its snapshot is part of the game's checkpoint, so a seek resumes inside a fade with the same pose.

[Yard.cs](Yard.cs) draws the tiles, the prints and the posed mannequin, lit by one shadowed sun.
