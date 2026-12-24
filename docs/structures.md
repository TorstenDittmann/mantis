# Breakable structures

[Engine overview](../README.md) · [Keystone sample](../samples/Keystone) · [Tinderbox sample](../samples/Tinderbox) · [Tests](../tests/Mantis.Tests/StructureTests.cs) · [Rigid bodies](physics.md#rigid-bodies) · [Navigation meshes](navigation.md)

A `Structure` is a building made of convex pieces that hold on to each other. While it stands, a solver works out the load on every bond. Take away a support and its load moves to the others. Whatever is overloaded breaks, falls as rigid bodies and becomes debris that agents walk around. Everything runs inside `OnTick` and is deterministic.

![A stone hall loses a pillar and holds, loses a second one and falls](keystone.jpg)

## Design and break a structure

```csharp
var ground = PhysicsBox.FromBounds(new(-20, -1, -20), new(20, 0, 20));
var design = new StructureDesign().Ground(ground);
design.AddShattered(PhysicsBox.FromBounds(new(-3, 0, -.3f), new(-2.4f, 3, .3f)), 6, seed: 1, StructureMaterial.Masonry);
design.AddShattered(PhysicsBox.FromBounds(new(2.4f, 0, -.3f), new(3, 3, .3f)), 6, seed: 2, StructureMaterial.Masonry);
design.AddBlocks(PhysicsBox.FromBounds(new(-3, 3, -.3f), new(3, 3.4f, .3f)), 8, 1, 1, StructureMaterial.Concrete);

var bridge = new Structure(design, world);   // Check bridge.PeakStress: at 1 or more it cannot carry itself.

// Every tick:
world.Step();
bridge.Step();
foreach (var e in bridge.Events) PlaySoundAndDust(e);

// A charge at the foot of a pillar:
bridge.Damage(new(-2.7f, 1, 0), radius: 1.5f, amount: 3, speed: 5);
```

- **Pieces.** `Add` takes a box or a `ConvexHull`. `AddBlocks` divides a box into a grid. `AddShattered` divides it into seeded Voronoi shards, which stay together until something breaks them. The shape of the debris is decided here.
- **Bonds.** Pieces whose faces touch are bonded over the shared area, and so are pieces that touch the `Ground` boxes. Edges and corners do not bond. Read them from `design.Bonds`.
- **Materials.** With units as meters, densities are in t/m³ and strengths in kPa, so real values work. The presets are plain concrete, masonry, timber and steel. A bond uses the weaker material on each count.
- **Sharing.** Build a design once and use it for every copy and every save of the structure.

`Structure` adds one body per piece to your `RigidWorld`. Standing pieces are static. `Pose(piece)` gives the place to draw it, and `Geometry.Hull` turns `design.Pieces[i].Hull` into a mesh. Drawn that way, shadows and sunlight follow the collapse on their own. Light [baked](baked-light.md) with the building in place does not change.

## What breaks a bond

- **Load.** Each piece is rigid and each bond is an elastic seam that resists stretching, sliding, bending and twisting. After a change, the solver balances gravity over the part that changed. `Stress(piece)` is the share of its strength that the worst bond uses. The seam breaks at one. Pressure adds friction, so a pressed joint slides later.
- **Damage.** `Damage` weakens the bonds around a point and throws loose pieces outward. `Break` cuts one piece free. `Remove` takes it out of the world, for example to clear rubble.
- **Impacts.** A body that hits a standing piece faster than 1 unit/s weakens its bonds by the momentum per area over the material's `Toughness`. Falling pieces damage what they land on in the same way. Resting weight does no damage.
- **Hits that break a piece.** With [`Rubble`](cutting.md#break-the-pieces-of-a-structure), a hard hit also breaks the piece itself into shards.

One round of breaking runs per tick, worst bonds first, so a collapse spreads over several ticks. A group that no longer reaches the ground falls as a welded cluster. Its welds break when it lands hard.

## Send agents around the debris

```csharp
var mesh = new NavMesh(body, levelSolids);   // without the structure
var obstacles = new StructureObstacles(mesh);

// Every tick, after bridge.Step():
obstacles.Sync(bridge);
```

Standing pieces and resting debris are obstacles. Agents plan again when they change, walk over rubble lower than their step height and use gaps that open. `Boxes(piece)` returns the same boxes for `CharacterMotor`. A tilted piece gets several narrow boxes instead of one large one.

A moving piece blocks nothing, so keep agents away until `Moving` is false. Keystone's porters leave the hall when the fuse is lit and wait outside until the last stone rests.

## Stream it out and back

```csharp
byte[] save = bridge.Save();
bridge.Unload();              // Removes its bodies from the world.
obstacles.Sync(null);

bridge = Structure.Load(design, world, save);
obstacles.Sync(bridge);
```

The save holds the health of every bond and the pose of every loose piece. The ruin returns bit for bit, with the same obstacles and routes. Pieces that were still falling go on falling. Keep the save in your game's own save file. A save for another design, or a damaged one, throws `InvalidDataException` and changes nothing.

Do not use `RigidWorld.Restore` to rewind a world that holds a structure, because the structure would not follow.

## Cost

Measured in .NET on a shared cloud Linux x64 vCPU:

| Structure | Pieces / bonds | Build the design | Solve all loads | Step while collapsing, mean / p95 | Rebuild navigation | Save |
| --- | --- | --- | --- | --- | --- | --- |
| Hall with 6 pillars | 96 / 190 | 6 ms | 2.6 ms | 2.2 / 5.0 ms | 22 ms | 6 KB |
| Hall with 10 pillars | 228 / 536 | 12 ms | 3.7 ms | 1.4 / 2.4 ms | 33 ms | 8 KB |
| 6 pillars, finer pieces | 384 / 971 | 14 ms | 9.2 ms | 6.6 / 9.3 ms | 13 ms | 24 KB |
| Solid 5 m cube of shards | 256 / 1,596 | 57 ms | 54 ms | 31 / 40 ms | 1,160 ms | 26 KB |

A solve runs only in ticks that follow a change, and only for the connected part that changed. Standing and resting structures cost almost nothing. Slender buildings solve quickly. A thick mass of small shards does not, and its rubble makes many obstacles, so use large pieces inside thick walls. The navigation column covers every piece at once, which happens when a structure loads or a whole pile comes to rest in the same tick.

## Limits

- The solver carries the structure's own weight. People, vehicles and resting debris add no load.
- Every material is equally stiff. A steel frame does not draw load away from a stone wall.
- Loads are static. Swaying, wind and the momentum of a sagging roof are not included, except for impacts.
- Pieces break into smaller ones only with a [`Rubble`](cutting.md#break-the-pieces-of-a-structure). The shards carry no load.
- Two structures do not bond to each other. Use one design for connected buildings.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~StructureTests|FullyQualifiedName~RigidChangeTests'
dotnet run tests/examples-smoke.cs
dotnet run tests/keystone-smoke.cs
```

The [tests](../tests/Mantis.Tests/StructureTests.cs) compare a column and a cantilever with beam theory, remove needed and spare supports, and stream a ruin out and back three times. They also check that a route clears every box of the debris and compare a collapse with a digest recorded on Linux x64. The [browser check](../tests/keystone-smoke.cs) replays Keystone in WebAssembly, compares every tick and measures the sunlight that reaches the floor once the roof is gone.
