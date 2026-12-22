# Tumble

A figure climbs stairs and is knocked down three times by thrown balls: backward down the stairs, sideways on the landing and once more while it gets up. Each time it goes limp, comes to rest, finds a free place to stand, gets up from its back or front and walks on. The rig, clips and course are generated in code and are original to this sample.

[Ragdolls](../../docs/animation.md#ragdolls) · [Joints and drives](../../docs/physics.md#joints)

## Run the course

Build the local CLI with `dotnet build src/Mantis.Cli -c Release`. Here `mantis` means the installed command or `dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll`.

```sh
mantis run --project samples/Tumble --verify --expect-complete --save tumble.json
mantis inspect tumble.json figure --tick 300
mantis capture --project samples/Tumble --tick 268 --out fall.png
mantis play --project samples/Tumble
dotnet run tests/tumble-smoke.cs
```

The state records the figure's mode, clip, number of falls, hips and largest joint movement since the previous tick, whether the collider or the ragdoll's bodies are in the world, the balls, and a digest of every rigid body. The course has no controls.

## How it works

[Figure.cs](Figure.cs) builds the 17 bones, the mesh, the 14 ragdoll parts and the clips, including one for getting up from the back and one from the front. [Course.cs](Course.cs) holds the colliders and draws them. [Game.cs](Game.cs) moves a `CharacterMotor` with a kinematic box in the `RigidWorld`. When a ball hits that box hard enough, the box leaves the world, the ragdoll's bodies enter it and take the impulse that the ball lost.
