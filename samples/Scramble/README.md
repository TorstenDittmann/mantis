# Scramble

A figure crosses stairs, a ramp and rubble, climbs a ladder, mantles onto a roof and turns a valve wheel with both hands. The wheel then slides out of reach and back. The figure has only two clips, an idle and a walk on flat ground. Full-body IK does the rest. The rig, clips and course are generated in code and are original to this sample.

[Full-body IK](../../docs/animation.md#full-body-ik) · [Foot placement](../../docs/animation.md#foot-placement) · [Climbing](../../docs/physics.md#climb-hang-and-mantle)

## Run the course

Build the local CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Scramble --verify --expect-complete --save scramble.json
mantis inspect scramble.json limbs --tick 480
mantis capture --project samples/Scramble --tick 757 --out ladder.png
mantis play --project samples/Scramble
dotnet run tests/scramble-smoke.cs
```

The state records the climber's position and traversal mode, how far IK moved the hips, the largest joint movement since the previous tick, and for each limb its contact point, goal weight, distance from the goal and whether the goal is reachable. Feet also report planting, the gap to the ground and the drift from the animation. The course has no controls.

| Tick | Moment |
| ---: | --- |
| 200 | Climbing the stairs with a foot on each step |
| 340 | Walking down the ramp with tilted soles |
| 480 | Crossing rubble with the feet at different heights |
| 757 | Climbing the ladder, a hand moving with the opposite foot |
| 930 | Mantling over the edge with both hands on it |
| 1160 | Turning the wheel with both hands |
| 1400 | Leaning after the wheel, which is out of reach |

## How it works

[Climber.cs](Climber.cs) builds the 17 bones, the mesh and both clips. [Course.cs](Course.cs) holds the colliders and draws them. [Game.cs](Game.cs) moves a `CharacterMotor`, plants the feet with a `FootPlanter`, and eases hands and feet onto rungs, the ledge and the wheel with one `LimbReach` per limb. `BodyIk` then solves all four goals in one call.
