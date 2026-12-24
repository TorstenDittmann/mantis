# Caves and ground to sculpt

[Engine overview](../README.md) · [Terrain](terrain.md) · [Voxels](voxels.md) · [Rigid bodies](physics.md#dig-under-rigid-bodies) · [Tests](../tests/Mantis.Tests/SculptedGroundTests.cs) · [Deepglow, a mining game](../samples/Deepglow)

`SculptedGround` is smooth ground with tunnels, overhangs and floating islands. It streams around the player, can be dug, filled and smoothed anywhere, and keeps its changes. A `Sculpture` describes its shape, and the same sculptures make [single objects](#model-an-object) such as rocks and stumps. Both live in `Mantis.Core` and need no GPU. `SculptedGeometry` in `Mantis.Rendering` draws the ground.

Use a [heightmap](terrain.md) for wide open land, because it is cheaper and has plants and roads. Use [voxels](voxels.md) for worlds of visible blocks.

## Describe a shape

```csharp
var tunnel = Sculpture.Path([new(-30, 6, 8), new(0, 0, 0), new(28, -7, -14)], [3, 5, 4], blend: 2);
var hall = Sculpture.Sphere(9).Stretch(new(1.4f, .7f, 1));
var rock = Sculpture.Everything
    .Carve(tunnel.Join(hall, blend: 3))                        // The tunnel flows into the hall.
    .Rough(amount: 1.2f, size: 7, octaves: 4, seed: 554)       // Bumps up to 1.2 units deep.
    .Join(Sculpture.Capsule(new(4, -9, 2), new(4, 9, 2), 1).As(2), blend: 1.5f)
    .Paint(Sculpture.Below(-4), 3);                            // Everything below -4 is material 3.
```

| Part | What it does |
| --- | --- |
| `Sphere`, `Box`, `Cylinder`, `Torus`, `Capsule`, `Path` | Shapes around the origin, or between points. `Box` takes the full size. |
| `Everything`, `Below` | Rock without an end, and ground below a height or a height function such as `TerrainNoise.Height`. |
| `Join`, `Union` | Put shapes together. With a `blend` they flow into each other over that width. |
| `Carve`, `Within` | Cut a shape away, or keep only what lies in both. |
| `Rough`, `Shift`, `Grow` | Add noise, move the surface by a function of your own, or make a shape thicker. |
| `Move`, `Turn`, `Stretch` | Place it. |
| `As`, `Paint` | Give all of it, or the part inside another shape, a material from 0 to 255. |
| `Of` | A distance function of your own. Give it a box and tell how fast the distance can grow, or chunks take longer to generate. |

A sculpture never changes. Each call returns a new one. `Distance` gives the world units to its surface, negative inside. All of it gives the same bits on every runtime, as long as your own functions use basic arithmetic.

## Stream and draw it

```csharp
var ground = new SculptedGround(rock, cellSize: .5f);
var geometry = new SculptedGeometry(ground, m => colors[m]) { Shading = assets.Surface("cave").CreateMaterial() };

// In OnTick. Generates two chunks with a surface per tick, nearest first, and evicts chunks outside the radius.
ground.Stream(player, radius: 40, maxLoads: 2);

// In Draw, after setting the scene's camera and lighting.
geometry.AppendVisible(scene, width, height);
```

A chunk covers 16 cells along each axis. `cellSize` must be a multiple of 1/64. Edges are round by about half a cell, and details below two cells disappear. Chunks that are all rock or all air cost almost nothing, do not count toward `maxLoads` and are found without looking at their samples.

Each chunk has four meshes, with cells up to eight times as wide. It draws the coarsest one whose error stays below `Scene.LodPixelError`. Any two levels can meet: the finer chunk ends in the line of the coarser one, so there are no cracks.

The material becomes the vertex color, mixed where materials meet. In a [surface shader](surface-shaders.md), read it as four shares to blend up to four textures, and project the textures by position. Walls and ceilings have no texture coordinates that fit.

## Dig, fill and save

```csharp
if (ground.Raycast(eye, look, 3, out var hit))
{
    var brush = Sculpture.Sphere(.9f).Rough(.25f, .8f, seed: swing).Move(hit.Position);
    var dig = ground.Dig(brush, blend: .3f, yields: material => material != Bedrock);
    ore += dig.Of(Gold);           // World units cubed of each material.
}
ground.Fill(Sculpture.Capsule(a, b, 1).As(Dirt), blend: 1);
ground.Smooth(Sculpture.Sphere(3).Move(hit.Position));
ground.Paint(Sculpture.Sphere(3).Move(hit.Position).As(Moss));
byte[] save = ground.CaptureEdits();
ground.RestoreEdits(save);
```

Any sculpture with an end is a brush, up to 128 cells wide. Edits work with or without loaded chunks and survive eviction. `editCapacity` limits how many chunks can hold some. A brush that would exceed it throws and changes nothing.

A save holds three bytes per changed sample and 532 per chunk with edits. A save of other ground throws an `InvalidDataException` and changes nothing.

[![A pick in front of glowing mushrooms, green crystals and warm veins in a cave](deepglow.jpg)](../samples/Deepglow)

[Deepglow](../samples/Deepglow) is a mining game built on this. It paints each cut, limits what a pick can break and lets the player put rock down again.

`Distance`, `IsSolid`, `Outward` and `MaterialAt` answer for every place. `Raycast` meets only loaded chunks.

## Walk and collide

```csharp
world.AddGround(ground, friction: .8f);
var walker = new CharacterCapsule(world, start);
```

[Rigid bodies](physics.md#dig-under-rigid-bodies) and [`CharacterCapsule`](physics.md) stand on the triangles of the finest mesh, on floors, walls and ceilings. [Soft bodies](soft-bodies.md) lie on them too. For [paths](navigation.md), build a `NavMesh` over the world and pass `GroundEdit.Bounds` to its `Update` after each dig. The navigation mesh looks for floors under each other, so it covers the storeys of a cave.

## Model an object

```csharp
var stump = Solid.Sculpted(
    Sculpture.Cylinder(.5f, 1.2f, .1f)
        .Join(Sculpture.Capsule(new(0, -.4f, 0), new(1, -.6f, .3f), .18f), blend: .3f)
        .Carve(Sculpture.Sphere(.35f).Move(new(0, .7f, 0)), blend: .1f)
        .Rough(.04f, .3f),
    cells: 64, parts: 12);
```

`cells` counts along the longest side. The result is a [`Solid`](shapes.md), with coarser meshes, tangents, texture coordinates in world units and a collider. The collider starts as one hull and cuts it where it covers the most air, up to `parts` hulls. `ColliderError` tells how far they lie from the shape. For something that never moves, `RigidShape.Triangles` fits exactly.

## Cost

Measured in .NET 11 on one core of a shared cloud vCPU, for a cave of blended tunnels with four octaves of noise and cells of half a unit:

| | Time |
| --- | ---: |
| Generate a chunk with a surface | 4 ms |
| Load a radius of 48 units: 1,292 chunks, 105 with a surface | 380 to 520 ms |
| First meshes for the 36 visible chunks | 15 to 56 ms |
| `AppendVisible` for a still camera | under .3 ms |
| Dig a hole 3 units wide, mesh it again and step 100 boxes | 5 to 8 ms |
| Save or restore 1,169 changed samples | under 1 ms, 20 ms the first time |

Generation is mostly noise, so fewer octaves and a small `maxLoads` help most. With `maxLoads: 1` a tick loads at most one chunk that has a surface.

## Limits

- `PhysicsBody`, `CharacterMotor` and `Physics3D` do not collide with sculpted ground. Use `RigidWorld` and `CharacterCapsule`.
- [Scattered plants](terrain.md#scatter-plants) and terrain paths need a heightmap.
- Loose ground stays where it is. A rock that is cut off all around floats.
- Walls thinner than about two cells can vanish at a distance. The physics keeps them, since it always uses the finest mesh.
- Positions are limited to ±131,072 units. Keep rigid bodies within about 10,000 units of the origin.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~Sculpt|FullyQualifiedName~RigidCaveTests|FullyQualifiedName~SolidTests"
dotnet run tests/caves-smoke.cs
```

The unit tests search the borders of chunks for open edges at every pair of levels and for 40 random mixes, dig across corners of eight chunks, evict and reload them, restore saves, and drop, slide and shoot bodies in caves. The smoke test looks for background pixels inside a closed cave on the desktop and in the browser. One frame has mismatched borders on purpose, to prove that it would see a crack. It also digs, fills and smooths, moves bodies and a character, and compares the bits of all triangles and of the physics between .NET and WebAssembly.
