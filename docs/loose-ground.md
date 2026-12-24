# Loose sand, snow and mud

[Engine overview](../README.md) · [Terrain](terrain.md) · [Rigid bodies](physics.md) · [Weather](weather.md) · [Tests](../tests/Mantis.Tests/LooseGroundTests.cs) · [Slipface](../samples/Slipface)

`LooseGround` lays loose material over a [terrain](terrain.md) on a grid a few times finer than the terrain's own. Wheels, feet, boulders and ploughs sink in and push it aside. It piles up and slides where it is too steep, and the ruts stay. It lives in `Mantis.Core` and needs no GPU. `LooseGeometry` in `Mantis.Rendering` draws it together with the terrain.

[![A truck in its own ruts, between dunes, on a drying lake and in deep snow](slipface.jpg)](../samples/Slipface)

[Slipface](../samples/Slipface) is a game about it: a truck crosses dunes, a drying lake and a snowy pass, changes the pressure of its tires and digs itself out.

## Lay it over a terrain

```csharp
var terrain = new Terrain(hills.Height);
var ground = new LooseGround(terrain,
[
    new("sand"),
    new("snow") { Repose = .8f, Cohesion = .25f, Firmness = 250_000, Packing = .6f, Grip = .4f, PackedGrip = .6f },
    new("mud") { Repose = .3f, Cohesion = .12f, Flow = .05f, Firmness = 400_000, Packing = .2f, Grip = .5f, Churn = .04f }
],
depth: (x, z) => OnRock(x, z) ? 0 : 1.2f,             // How much of the ground is loose.
material: (x, z) => z < 6 ? 0 : z < 18 ? 1 : 2);      // An index into the list.

world.AddTerrain(ground.Surface, 1);                  // Bodies, casts and characters use the ground as it lies now.
```

The terrain describes the untouched surface, so a game looks the same until something moves. `Depth` is how much of the ground below that surface is loose, and where it is zero the hard ground shows. Both functions must return the same value every time, like the terrain's own height function, and use basic arithmetic if a browser has to agree with a desktop.

| Property | What it does |
| --- | --- |
| `Repose` | The steepest rise per unit at which it rests. Dry sand has about 0.6, wet mud 0.3. |
| `Cohesion` | How high a wall stands on top of that. Sand has none. Mud and pressed snow keep the walls of a rut. |
| `Flow` | How fast it slides, from thick mud to 1 for dry sand. |
| `Firmness` | The pressure it carries for each unit that it is pressed down. |
| `Packing` | The largest share of its height that a load can press together. The rest goes aside. |
| `Grip`, `PackedGrip` | Friction as a share of the body's, on untouched ground and in a rut. |
| `Churn` | How deep a slipping tread digs. |

`detail` sets the samples per cell of the terrain, a power of two up to 32. The default 8 gives 12.5 cm on a terrain with cells of one meter.

## Drive, walk and dig

```csharp
// In OnTick, in this order.
ground.Stream(new(truck.X, truck.Z), radius: 24, maxLoads: 2);
truck.Drive(controls);
world.Step();
ground.Step(world);
```

Every awake body that touches the surface presses into it with the force of its contacts. It sinks until the material carries it, and the work that takes slows it down. Give wheels a `VehicleWheel.Width`. They then stand on the mean of the ground across the tread, sink in by their load, lose grip where the material says so and dig themselves in when they spin. A softer tire is a wider one with less pressure, so it sinks less.

| Call | What it does |
| --- | --- |
| `Press(heel, toe, width, load)` | A footprint. Call it when a foot comes down, with the character's weight in newtons. |
| `Dig(center, radius, depth)` | Takes material away and returns its volume. |
| `Pour(center, radius, volume)` | Puts it somewhere else. It slides from the next tick on. |
| `Plough(left, right, move)` | Pushes a blade. Material moves ahead of it and spills around its ends. Returns the volume that moved. |
| `Presses` | What pressed into the ground in this tick, for sounds and dust. |
| `At(x, z)` | The material, the depth, the rise or rut and the grip at a place. |

Without rigid bodies, call `ground.Step()`. `Settling` tells whether anything can still slide.

Heights are whole numbers of 1/4096 of a unit, and every slide takes from one sample what it gives to another. So the volume stays exactly the same, `Added` only changes with `Dig` and `Pour`, and a replay finds the same ground on every machine. Material that is pressed together counts with the height it had before.

## Draw it

```csharp
var tiles = new TerrainGeometry(terrain, color) { Materials = blend, Shading = surface };
var geometry = new LooseGeometry(ground, tiles);

// In Draw, instead of tiles.AppendVisible.
geometry.AppendVisible(scene, width, height);
```

Tiles of the terrain that nothing touched are drawn as before. The others get finer squares near the camera and coarser ones far away, so tracks stay in sight across a valley. They use the terrain's own material, blend and [surface shader](surface-shaders.md). Effects far from the player should take their height from the terrain below: `ground.Surface` creates the fine ground wherever it is asked.

A third argument sets the vertex color from the terrain's color and what lies there. A surface shader reads it as `i.color`. Without it, pressed ground is darker.

```csharp
var geometry = new LooseGeometry(ground, tiles, (color, spot) => color with { W = Math.Clamp(spot.Pressed * 8, 0, 1) });
```

`Sharpness` sets how much finer than the terrain it is drawn at the same `Scene.LodPixelError`.

## Leave, return and save

`Stream` keeps the surface near a position ready and packs ruts beyond it into a few bytes for each sample that moved. They come back when something gets near. A body far from the player still presses into the ground and gets the same result.

`Capture` returns every rut and pile, near or packed. `Restore` replaces them and rejects a save with other settings. Save the terrain's own [edits](terrain.md#dig-build-and-save) next to it. For a rewind or a rollback, capture the ground together with the rigid world.

Editing the terrain below lifts or lowers what lies on it.

## Snow from the sky, and caves

[Weather](weather.md) lets a thin cover of snow lie on everything the sky reaches, on roofs and rocks too. That cover is a look without a volume. Use `LooseGround` where snow is deep enough to slow a wheel. `Presses` tells other systems where something left a mark.

Loose ground is one layer on a heightmap. It does not lie on the floors of [caves](caves.md), but both work in one world: pour the volume that a dig in a cave returns onto the loose ground outside.

## Limits

- Material moves by at most one sample per tick on a slope, so a large pile takes seconds to settle.
- A sample holds up to 16 units of material. What does not fit stays where it was.
- Material that crosses a border between two materials becomes the one that lies there.
- It is a surface without overhangs. It does not carry water, dry out or freeze by itself.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~LooseGroundTests
dotnet run tests/loose-ground-smoke.cs
```

The unit tests check the volume, the angle of repose, a drive that repeats bit by bit, and ruts that survive leaving and a restore. The second command drives, walks, digs and ploughs on the desktop and in the browser. Both must find the same ground, without cracks from near or far. `dotnet run tests/slipface-smoke.cs` does it for the whole drive of Slipface.
