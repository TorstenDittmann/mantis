# Water

[Rigid bodies](physics.md#rigid-bodies) · [Terrain](terrain.md) · [Day and night](day-night.md) · [Tidewater](../samples/Tidewater) · [Water test](../tests/water-smoke.cs)

One `Water` describes a sea with waves and a tide, rivers with a current, and ripples around the player. Gameplay reads it, `Buoyancy` makes rigid bodies float on it, and `WaterGeometry` draws it above and below the surface. All three use the same waves, so a boat sits on the wave that the player sees. The simulation runs without graphics and gives the same bits on every machine.

[![A river, a beach, a splash, the waterline, the view under a boat and its wake](tidewater.jpg)](../samples/Tidewater)

## Add a sea

```csharp
var bed = new WaterBed(corner: new(-128, -128), size: 256, terrain.Height, resolution: 257);
var waves = new WaterWaves(direction: new(-.3f, -1), wavelength: 17, height: .55f);
var water = new Water(level: 0, waves, bed) { Ripples = new(cells: 160, cellSize: .25f) };
```

`WaterWaves` adds up eight waves, from the wavelength you give down to a twelfth of it. `height` is the height of the longest wave from trough to crest. `spread` turns the shorter waves away from the main direction, and `choppiness` sharpens the crests, which then turn white.

`WaterBed` is a map of the ground. Waves become lower over shallow ground, and the drawn shore gets its foam from it. Without a bed the sea is deep everywhere. Leave out the waves for a lake.

Set `water.Level` before a step to move the tide.

## Add a river

A river runs in a [riverbed cut into the terrain](terrain.md#cut-roads-and-riverbeds):

```csharp
var path = TerrainPath.Follow(hills.Height, points, width: 9, shoulder: 7, depth: 1.5f, downhill: true);
var river = new River(path, speed: 2.6f, freeboard: .35f, rocks: [new(-34, -47, 1.1f)]);   // X, Z and radius.
var water = new Water(level: 0, waves, bed, river);
```

The surface lies `freeboard` below the banks. The current is fastest in the middle, speeds up where the path is steep, and flows around the rocks. Steep stretches and the wakes of rocks are rough and draw white. Where the river reaches the sea, the higher surface counts, and the current fades out toward the end of the path. Let the path end below low tide.

The drawn surface reaches one unit under the bank on each side, where the ground hides it. On an uneven bank that can be too little, and the edge of the water shows as a straight line. Raise `Margin` until the ground covers it, or set it to 0 between walls. It changes only the picture: `HalfWidth` stays the waterline for gameplay.

```csharp
var river = new River(path, speed: 2.6f) { Margin = 2.5f };
```

A path can [change its width](terrain.md#cut-roads-and-riverbeds) from a brook to a wide river, and the water follows. `HalfWidth` is then the widest place, and `HalfWidthAt` answers for a point that `Path.Find` returned. The speed in the middle still follows only the slope.

## Read it in gameplay

```csharp
if (water.Sample(x, z, out var here) && here.Depth > 1.2f) Swim(here.Height, here.Velocity);
```

A `WaterSample` has the surface height and normal, the current, the motion of the waves, the depth and how rough the river is. `Sample` returns false on dry ground.

## Float things

```csharp
var floats = new Buoyancy(world, water);

// Once per tick, in this order:
water.Level = tide;
water.Ripples!.Focus = new(player.X, player.Z);
water.Step();
floats.Step();
world.ApplyForce(boat, bow * thrust, propeller);   // A motor, sail or oar.
world.Step();
```

Every dynamic body floats, sinks or drifts by its density. Water has a density of 1, so a crate of .4 floats with four tenths of its volume under water. The buoyancy comes from the exact volume of each shape under the local wave, which rights a boat with ballast in its keel. Drag acts on each face, so a long hull glides forward and resists being pushed sideways.

`Submerged(id)` returns the share of a body under water. `Splashes` lists the bodies that hit the surface in this tick, with place, speed and size, for sounds and [particles](particles.md). `Ignore(id)` keeps a body dry.

`RigidWorld.ApplyForce` and `ApplyTorque` last for one tick. Apply them again on each tick, and choose the size by the body's mass: a cubic unit of water weighs 1.

## Ripples

`WaterRipples` simulates a square around its `Focus`. Bodies push the water away when they enter, leave a wake when they move, and bob on each other's ripples. `Splash(center, radius, depth)` adds one by hand. Ripples follow a river's current, reflect from the shore and fade over `Fade` seconds. They cost nothing while the water is calm.

The square moves with its focus in whole cells, and ripples that leave it are gone. Because bodies feel the ripples, choose the focus from game state, never from the camera.

## Draw it

```csharp
_drawn ??= new WaterGeometry(water);

// After the camera, the lighting and the opaque world:
_drawn.Append(scene, blend);
scene.SortTransparent(eye);
```

The water needs `Scene.Lighting`. It refracts the opaque world behind it, absorbs light with depth, reflects the [environment](environment-lighting.md) or [the screen](reflections.md), and throws caustics on the ground. Shores, rocks, crests, rapids and wakes foam. When the camera goes under, the waterline crosses the screen where the wave is. Below, the view shows blue distance, shafts of light, and a surface that mirrors the ground outside the round window overhead.

| Setting | Default | Effect |
| --- | ---: | --- |
| `Sea`, `Rivers` | `WaterLook.Sea`, `WaterLook.River` | Look of each kind of water |
| `Distance` | 2000 | The sea ends here. Keep it beyond the haze or the far plane. |

A `WaterLook` has the `Absorption` of red, green and blue per unit, the `Scatter` color of deep water, `Turbidity` for mud, and the strength of `Foam` and `Caustics`. For muddy water, raise the turbidity to .5 and choose a brown scatter color.

`Append` reads the water and never changes it. Draw at any rate, or not at all, and the game runs the same.

## Save and rewind

`water.Save()` holds the tick, the tide and the ripples. Restore it together with the [rigid world](physics.md#save-and-rewind), into water built from the same arguments. `Digest()` hashes it for replay checks.

## Cost

Measured in .NET on a shared cloud Linux x64 vCPU:

| Work | Time |
| --- | ---: |
| `water.Step()` with 128 × 128 active ripples | 0.65 ms per tick |
| `water.Step()` with 160 × 160 active ripples | 1.0 ms per tick |
| `floats.Step()` with 40 floating boxes | 0.5 to 0.6 ms per tick |
| `Append` with 128 × 128 ripples and 98,000 triangles | 0.54 ms per frame |

The sea draws tiles of 32 × 32 quads that double in size with distance. The cost on a physical GPU has not been measured.

## Limits

- The surface is a height field. Waves do not curl over, and water does not fall, pour or fill a hull. A boat with a hole keeps floating.
- Waves pass through objects and do not bend around islands. Ripples do reflect from the shore.
- Only opaque things show through the water. Glass and smoke behind the surface disappear, and transparent things under water draw in front of the surface or not at all.
- [Snow cover](weather.md) lies on the water like on the ground. Keep it at zero where a sea is in view.
- Water casts no shadows and does not draw into the camera depth, so fog and depth of field use the ground below it.
- One sea has one level. For a lake in the hills, use a second `Water` with its own bed and `WaterGeometry`.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~Water|FullyQualifiedName~RigidStress'
dotnet run tests/water-smoke.cs
dotnet run tools/particle-shaders.cs -- --check
```

The [water test](../tests/water-smoke.cs) draws a beach at low and high tide, a river, one that widens from 3 to 12 units, the waterline and the view under water on the desktop and in the browser. It follows a floating crate, a moving boat and a splash without graphics, at 30, 60 and 144 frames per second and in WebAssembly, and requires identical digests. The GLSL is in [src/Mantis.Rendering/Waters](../src/Mantis.Rendering/Waters). `waves.glsl` has to match [WaterWaves.cs](../src/Mantis.Core/WaterWaves.cs).
