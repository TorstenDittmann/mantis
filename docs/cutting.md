# Cut and break solids

[Engine overview](../README.md) · [Tests](../tests/Mantis.Tests/BreakablesTests.cs) · [Rigid bodies](physics.md#rigid-bodies) · [Breakable structures](structures.md) · [Materials](materials.md) · [Halves sample](../samples/Halves)

`Breakables` holds solids that can be cut along a plane, broken into shards and then cut and broken again. The pieces are rigid bodies with a filled inside that has its own material. Everything runs inside `OnTick` and is deterministic.

![A blade cuts the top off a pillar, a figure and a melon. Later the melon is sliced again, a slab has broken on the floor and a ball has knocked a stone out of a wall](cutting.jpg)

## Cut, break, repeat

```csharp
var solids = new Breakables(world, limit: 200);
int melon = solids.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.45f)], new(0, .45f, 0));
int pillar = solids.Add(RigidMotion.Static, [RigidShape.Cylinder(1.4f, .3f, density: 2)], new(3, 1.4f, 0),
    settings: new() { Toughness = 6, Anchors = [new(0, -1.4f, 0)] });

var halves = solids.Cut(melon, point: new(0, .5f, 0), normal: new(.2f, 1, 0), push: 1);
var shards = solids.Break(halves[0], 6, seed: 1);

// Every tick:
world.Step();
solids.Step();
foreach (var e in solids.Events) PlaySoundAndJuice(e);
```

- **Solids.** A solid is one body made of convex shapes: boxes, cylinders, `ConvexHull.Ellipsoid` or any other hull. Balls and capsules stay round until they are cut, and then continue as hulls of the same volume. A statue is a solid with several shapes. After a cut, the shapes that still touch stay together and the others fall apart.
- **Pieces.** `Cut` and `Break` replace a piece with new ones and return their ids. `solids[id]` gives the body, the shapes, the volume, the `Parent` it was cut from and the `Source`, the solid it once belonged to. Pieces keep the motion of the whole.
- **Static solids.** `Anchors` are the points that hold a static solid, such as the foot of a pillar. The piece with an anchor stays, and the rest falls.
- **Blows.** With a `Toughness`, a piece breaks by itself when a hit is hard enough. It is the momentum per area, as in the [materials of structures](structures.md#design-and-break-a-structure), so concrete is 25 and masonry 8. Shards get smaller toward the hit. They can break again, but small pieces survive a longer fall than large ones.
- **Limits.** There are never more pieces than `limit`. No cut leaves a side smaller than `Smallest`, one liter by default with units as meters. A cut that would break one of these rules changes nothing and returns no pieces. `Break` makes fewer shards near the limit. `Remove` clears a piece away.

`Fracture.Cut` and `Fracture.Shatter` do the same to a `ConvexHull` without any body.

## Swing a blade

```csharp
var blade = new Blade(solids);

// Every tick of the swing, before world.Step():
blade.Sweep(hilt, tip);

// After the swing:
blade.Lift();
```

The blade cuts whatever its edge sweeps over between two ticks, along the plane in which it moves. One swing cuts a piece once and leaves the halves alone. `Push` is the speed at which they part.

## Draw the inside

```csharp
var meshes = new BreakableMeshes();
meshes.Set(melon, inside: new CutSurface(flesh) { TextureSize = .5f }, whole: melonMesh);
meshes.Set(pillar, inside: new CutSurface(rubble), outside: marble);

// In Draw:
meshes.Draw(scene, solids);
```

- **Smooth solids.** Give the mesh of each shape in `whole`. It is cut along the same planes as the hull and keeps its normals, texture coordinates and material. Without a mesh, the flat faces of the hull are drawn in the `outside` material.
- **Texture of the inside.** Coordinates are world units in the frame of the whole solid, divided by `TextureSize`. Both sides of a cut show the same picture, and it continues from one piece to the next. `Maps` holds the images, `Color` tints the inside by the place in the solid, and `Shading` takes a [surface shader](surface-shaders.md). A higher `Rings` samples `Color` more often between the middle and the rim, for something as thin as a rind.
- **Smooth motion.** `Draw` takes an optional pose for each piece, for games that [draw between ticks](projects.md#smooth-motion-on-fast-displays).

[![Halves of melon, orange and apple with seeds, segments and rind](halves.jpg)](../samples/Halves)

[Halves](../samples/Halves) is a small game about cutting. One blade halves fruit in the air, statues and the pillars of a gate.

`CutGeometry` makes the same meshes for a single hull. Meshes never affect the simulation.

## Break the pieces of a structure

```csharp
var rubble = new Breakables(world, limit: 150) { Defaults = new() { Shards = 6, Smallest = .005f } };
var wall = new Structure(design, world) { Rubble = rubble };

// Every tick:
world.Step();
wall.Step();
rubble.Step();
```

Without `Rubble`, the pieces of a [structure](structures.md) stay whole. With it, a hit at the toughness of the material breaks the piece itself, whether it stands or falls. Its state becomes `Shattered`, and its shards belong to the `Breakables`. `RubbleOf(piece)` returns their `Source`, so they can have the look of the stone they came from.

`BreakableObstacles` keeps static and resting pieces on a [navigation mesh](navigation.md), as `StructureObstacles` does for the structure.

## Save

`Save` returns every piece with its shape and motion, and `Breakables.Load(world, save)` puts them into another world, bit for bit and with the same ids. A structure and its rubble have one save each. Set the looks of `BreakableMeshes` again by the same ids.

## Cost

Measured in .NET on a shared cloud Linux x64 vCPU:

| Work | Time |
| --- | --- |
| Cut a box / a ball | 0.06 / 0.27 ms |
| Break a box / a ball into 12 shards | 0.7 / 2.2 ms |
| Cut a mesh of 4,096 triangles once / into a shard with 5 cuts | 1.2 / 1.9 ms |
| Break 16 boxes into 192 shards in one tick | 29 ms |
| World step with those 192 shards, mean / p95 over 5 seconds | 3.7 / 10.4 ms |

## Limits

- Every shape of a solid is convex. Where shapes overlap, their volumes and weights count twice.
- A mesh in `whole` must be closed, and each cut through it must be visible from its middle. Balls, bottles and pears work, a ring does not.
- A cut removes the joints of the piece.
- The pieces of a shattered stone carry nothing. The load on the rest of the structure moves as if the stone were gone.
- Do not use `RigidWorld.Restore` to rewind a world that holds breakables, because the pieces would not follow.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~BreakablesTests|FullyQualifiedName~StructureTests'
dotnet run tests/cutting-smoke.cs
```

The [tests](../tests/Mantis.Tests/BreakablesTests.cs) add up the volumes of thousands of random cuts and shards, compare the texture on both sides of a cut and compare the volume inside cut meshes with that of the original. The [browser check](../tests/cutting-smoke.cs) repeats 420 ticks of cutting and breaking in WebAssembly with the same bits.
