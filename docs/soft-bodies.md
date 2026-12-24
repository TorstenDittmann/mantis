# Soft bodies

[Engine overview](../README.md) · [Gloop sample](../samples/Gloop/README.md) · [Tests](../tests/Mantis.Tests/SoftWorldTests.cs) · [Rigid bodies](physics.md#rigid-bodies) · [Cloth](cloth.md) · [Terrain](terrain.md)

`SoftWorld` holds solid bodies that bend, squash and spring back: jelly, slime, tires, balloons, fruit and creatures. They keep their volume, collide with rigid bodies, terrain, [caves](caves.md) and each other, and move a drawn mesh of any detail. Everything runs on the CPU inside `OnTick` and is deterministic.

![Jelly balls, one of which came through the gap between two posts, a ring that hangs from a hook and a green block of jelly that carries three crates](soft-bodies.jpg)

## Add a body

```csharp
var world = new RigidWorld();
var soft = new SoftWorld(world);
var look = new SoftMesh(creature, spacing: .2f);
int id = soft.Add(look.Design, new(0, 2, 0), material: new() { Firmness = 5 });

// Every tick, in this order:
soft.Accelerate(id, new(stick.X * 12, 0, stick.Y * 12));
soft.Step();
world.Step();

// In Draw:
scene.Batches.Add(look.Draw(soft, id, blend));
```

- **Shape.** A `SoftDesign` fills a shape with points and tetrahedra: `Ball`, `Capsule`, `Box`, or `FromMesh` for any closed mesh. `spacing` is the distance between the points. Choose about a quarter of the thinnest part that must bend. Bodies of the same kind share one design.
- **Material.** `Firmness` says how well the body keeps its shape: slime has about 1, jelly 5, a water balloon 10 and a rubber ball 100. A block one unit tall sinks by about 1 / (2 · Firmness) of its height under its own weight. `Damping` stops the wobble, and `SetMaterial` changes all of it at any time, for example when something melts.
- **Forces.** `Accelerate` pulls the whole body for one tick, `ApplyImpulse` can hit a spot, and `SetVelocity`, `SetPose` and `Carry` set or shift it.
- **Holds.** `Attach` ties a point to a place in the world, which `MoveHold` moves, or to a rigid body, such as a tire to its rim. `CastRay` finds a point to grab.
- **Contacts.** `Contacts` lists what each body touched in the latest tick with the place, the impulse and the speed, for sounds and splashes. Collision layers are those of the rigid world.
- **Rest.** Bodies that stop fall asleep together and cost nothing until something moves, hits them or digs their ground away.

## Draw it

`SoftMesh` ties each vertex of a mesh to the tetrahedron around it. The mesh can have far more detail than the simulation and hard edges. Normals follow the bend. `Copy` gives the same look to another body. The mesh never affects the simulation.

Made from a mesh with a `spacing`, it fills that mesh. Made with a `SoftDesign`, it follows a simpler shape, for example a ball inside a hairy monster, and the mesh need not be closed. Give eyes and teeth a `SoftMesh` of their own with the design of the body.

## Squeeze through a gap

A soft body gets through a gap when the push is larger than its firmness allows. A ball one unit wide with `Firmness = 2` gets through a gap of .55 with an acceleration of 25. Low `Friction` on the walls helps. The [tests](../tests/Mantis.Tests/SoftWorldTests.cs) push one through a square duct of .6 and measure its volume on the way.

## Save

`Save` and `Restore` keep the exact state, like those of the [rigid world](physics.md#rigid-bodies). Save both worlds together. `Restore` needs a `SoftWorld` with the same bodies added in the same order.

## Accuracy

| | Largest error |
| --- | --- |
| Volume of a body that falls, rolls or is squeezed to half its width | 3 % |
| Volume at the bottom of a pile of 64 | 4 % |
| Volume with `Firmness = 10` wedged in a pipe of .6 its width | 12 % |
| Drawn mesh in the ground, at rest | 10 % of the spacing |
| Drawn mesh in the ground, at the moment of a hard landing | 25 % of the spacing |

.NET and WebAssembly give the same bits. More `Substeps` than the default of 8 make firm bodies firmer and keep the volume better, at a cost in proportion.

## Cost

One jelly ball has 169 points and 600 tetrahedra. All bodies are awake, falling and piling up. Measured on a shared cloud Linux x64 vCPU:

| Bodies | .NET, mean | .NET, p95 |
| ---: | ---: | ---: |
| 1 | 0.20 ms | 0.22 ms |
| 8 | 2.0 ms | 2.3 ms |
| 16 | 4.4 ms | 4.9 ms |
| 32 | 7.5 ms | 9.8 ms |
| 64 | 18.4 ms | 31 ms |

In Chromium WebAssembly on the same machine, a tick with 24 of them took 8.4 ms at the median. So about 16 such bodies can move at once in a game that also has to draw, and many more can lie asleep. Cost grows with the number of tetrahedra, which is about eight times as high at half the spacing. Moving a drawn mesh of 1,600 vertices takes another 0.05 ms.

## Limits

- A body does not collide with itself. A long creature can bend through its own tail.
- Sharp edges of a filled mesh come out blunt in the simulation, and parts thinner than the spacing follow what is near them.
- Triggers, water and the ray and shape casts of the rigid world do not see soft bodies. Use `SoftWorld.CastRay`.
- Bodies cannot tear. Remove one and add others.
- A soft body on top of a jointed rigid body feels the hold of the joint one tick late.

## A game made of it

[![A raspberry jelly with two eyes in a copper pipe that is cut open](gloop.jpg)](../samples/Gloop/README.md)

[Gloop](../samples/Gloop/README.md) is a small game about squeezing. A jelly with two eyes goes soft to fit through copper pipes, gets firm to hold on or to leap, and drops out of a tap onto a plate.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~SoftWorldTests|FullyQualifiedName~SoftMeshTests'
dotnet run tests/soft-bodies-smoke.cs
dotnet run -c Release --project benchmarks/Mantis.PhysicsBench -- --check
```

The tests check volume, momentum, rest, stacks, terrain that is dug away, fast hits on thin walls and that a restored save continues with the same bits. The [browser check](../tests/soft-bodies-smoke.cs) repeats 540 ticks in WebAssembly with the same bits, including a restore halfway.
