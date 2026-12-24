# Navigation meshes and crowds

[Engine overview](../README.md) · [Shortcut sample](../samples/Shortcut) · [Tests](../tests/Mantis.Tests/NavMeshTests.cs) · [Link tests](../tests/Mantis.Tests/NavLinkTests.cs) · [Behavior trees and perception](ai.md)

`NavMesh` finds shortest walking routes through the same `PhysicsBox` and `WalkRamp` geometry that `CharacterMotor` collides with. `NavCrowd` moves agents along those routes while they avoid each other. Both run inside `OnTick` and are deterministic, so a replay reproduces every route.

![Porters use the south gate. After the wall breaks and the gate closes, they use the breach](shortcut.jpg)

## Build a mesh and find a path

```csharp
var body = new NavBody(halfSize: new(.3f, .9f, .3f), stepHeight: .25f);
var mesh = new NavMesh(body, solids, ramps);

NavPath? path = mesh.FindPath(from, to);
if (path is { Complete: true }) Follow(path.Points);
```

The mesh grows every solid by the body's half size and splits the remaining floor into rectangles. A point on the mesh is therefore a feet position where the whole body fits, including headroom. There is no cell size to tune. Build one mesh for each body size.

Paths are the shortest over the XZ plane and turn only at corners. Steps up to the step height and ramps connect floors at different heights. If the goal cannot be reached, `Complete` is false and the path ends at the closest reachable point. `FindPath` returns null only when the start is more than two units off the mesh.

`Reaches` tells for many goals at once whether a body can walk to them. [Generated levels](levels.md#check-that-everything-can-be-reached) use it. `Walkable` tests a straight line, `Slide` moves a point by one tick along the mesh, `Nearest` moves a point onto it and `Surfaces` lists the rectangles for drawing.

## Change the level

The mesh is split into square tiles, eight units wide by default. A change rebuilds only the tiles it touches, the next time the mesh is used.

```csharp
// A wall broke: pass the changed volume and the solids that are left.
mesh.Update(brokenPanel, remainingSolids, ramps);

// A door closed and opened again.
int door = mesh.AddObstacle(doorBox);
mesh.RemoveObstacle(door);
```

Use `Update` for permanent changes. In a voxel world, collect the solids from the area that `UpdateBounds` returns with `VoxelWorld.Query`. Use obstacles for solids that come and go. `MoveObstacle` suits a cart that parks somewhere else. Something that moves every tick would force new plans every tick, so make it an agent instead.

`Version` changes only when the walkable surfaces do. Plan again when it differs from the version you planned with. The result depends on the current geometry and not on the order of the changes.

## Walk on terrain

```csharp
var mesh = new NavMesh(body, solids, ramps, terrain: terrain);
```

The mesh covers the resident tiles of a [`Terrain`](terrain.md) wherever a character can walk, joined with the floors that solids add. Loading, evicting and editing terrain updates the mesh by itself, so call `Update` only for solids and ramps. Dispose the mesh if the terrain outlives it. `Surfaces` marks pieces of terrain with `Terrain`, because they are not flat.

## Walk on any geometry

A mesh can also read the bodies of a [`RigidWorld`](physics.md#rigid-bodies): tilted boxes, hulls, scanned triangle meshes and terrain. It is made for a [`CharacterCapsule`](physics.md#walk-on-anything) with the same settings.

```csharp
var mesh = new NavMesh(world, CapsuleSettings.Default, area: PhysicsBox.FromBounds(new(-20, -2, -20), new(20, 8, 20)));
var crowd = new NavCrowd(mesh);

// Every tick:
crowd.Place(id, hero.Feet);
crowd.Step();
hero.Move(new(new(crowd[id].Velocity.X, crowd[id].Velocity.Z)));
world.Step();

// A wall fell: pass a box around the change.
mesh.Update(changed);
```

Triangles have no edges to split the floor along, so this mesh looks at the ground every `spacing` units, half a radius unless you set it. It keeps only places where the character fits, has ground that carries it and meets nothing steep within its reach. An opening therefore has to be a little wider than the character. A smaller `spacing` finds narrower ways and takes longer to build.

It sees static bodies unless you pass a `filter`. Obstacles, `RigidObstacles`, paths and crowds work as on other meshes. Links do not: this mesh has no jumps, climbs or drops.

## Move a crowd

```csharp
var crowd = new NavCrowd(mesh);
int guard = crowd.Add(position, speed: 2.4f);

// In a behavior tree action:
Action("chase intruder", g =>
{
    g.Crowd.SetGoal(g.Id, g.Target);
    return g.Crowd[g.Id].Arrived ? BehaviorStatus.Success : BehaviorStatus.Running;
});

// Once per tick, after the trees:
crowd.Step();
```

Agents plan again when a change of the mesh can block or shorten their path. A door that is too far away to matter leaves their paths alone. `PlansPerTick` spreads the planning over several ticks. Avoidance never pushes an agent off the mesh, so agents cannot cross walls. An agent caught inside a new obstacle walks out at its own speed. Give each agent its own goal, because agents that share one keep each other from reaching it.

For a crowd of thousands, set `LookInterval` to 4 or 8. Agents then take turns to look along their path, which costs about a third less. `SetFence` holds an agent behind a line, for example at a kerb, even when others push. [Street traffic](traffic.md) uses it to let people wait and cross.

`crowd.Save()` returns every agent with its goal, path and link. `Restore(bytes)` continues bit for bit, in the same crowd or in a new one with the same settings. The mesh is not in the save, so bring its obstacles and links back first. On another mesh the agents plan again. Damaged data or another body throws `InvalidDataException` and changes nothing.

To move `CharacterMotor`s, use the crowd's velocity and report the result:

```csharp
crowd.Step();
var v = crowd[id].Velocity;
motor.Traverse(new(v.X, v.Z), solids, ramps: ramps, stepHeight: .25f, acceleration: 60);
crowd.Place(id, motor.Feet);
```

Make the mesh body 0.01 wider than the motor, so rounding at a corner does not catch it.

## Jump, climb and drop

Give the mesh the moves of its characters. It then finds the gaps they can jump, the walls they can climb and the ledges they can drop from:

```csharp
var mesh = new NavMesh(body, solids, moves: new NavMoves { JumpDistance = 3, ClimbHeight = 4, DropHeight = 3 });
var crowd = new NavCrowd(mesh);

crowd.Step();
foreach (var guard in guards)
{
    TraversalStep step = crowd.Follow(guard.Id, guard.Motor, solids);
    if (step.Hands.Holding) PoseArms(step.Hands.Left, step.Hands.Right);
}
```

A link exists only if a `CharacterMotor` of the body's size can take it. The mesh tests that with the motor's own [jumps, holds and mantles](physics.md#climb-hang-and-mantle), and `Follow` drives the motor of your character with the same controls. When a ledge breaks or a beam blocks the jump, the link is gone and agents plan again. With links, `Version` increases with every change to the solids.

- **Cost.** A link costs the distance that an agent could walk in the same time, plus `Effort`. A short walk around is preferred to a climb.
- **Agents.** `SetLinks(id, NavLinkKind.Drop)` limits what one agent may use. `NavLinkKind.None` keeps it walking. `FindPath` takes the same argument.
- **Progress.** `crowd[id].Crossing` holds the link and the time spent on it, and is null while the agent walks. `NavPath.Links` lists the links ahead.
- **Without motors.** Leave out `Follow`, and `Step` moves agents along the way that the motor took in the test. If the link breaks under them, they fall to the floor below.
- **Taking turns.** One agent at a time uses a link and those that cross it. Others make room for an agent that is about to take one.
- **By hand.** `AddLink` adds a jump that the mesh does not look for, such as a diagonal one. `IsOpen` tells whether it can be taken now.

To pace a jump with the [root motion](animation.md#root-motion) of a clip, pass the share of the way that the clip has covered. The clip then fits a gap of any width:

```csharp
float? along = null;
if (crowd[id].Crossing is { Link.Kind: NavLinkKind.Jump } jump)
    along = leapClip.Root!.Share((jump.Seconds + 1 / 60f) / jump.Duration);
crowd.Follow(id, motor, solids, along: along);
```

While walking, `SetSpeed` with the clip's speed keeps the feet from sliding.

## Walk around fallen bodies

```csharp
var debris = new RigidObstacles(mesh, world);

world.Step();
debris.Sync();
crowd.Step();
```

A dynamic body of a [`RigidWorld`](physics.md#rigid-bodies) blocks the mesh while it sleeps and leaves it when something wakes it. A tilted body gets several narrow boxes. `Boxes(id)` and `AllBoxes` return them for `CharacterMotor`. Pass a filter to leave out bodies, such as those of a structure.

## Cost

Measured in .NET on a shared cloud Linux x64 machine, for a 200 × 200 unit level with 2,000 random boxes (676 tiles, 10,032 surfaces):

| Operation | Mean |
| --- | --- |
| Build the whole mesh | 71 ms |
| Add and remove a door | 1.1 ms |
| Find a path between random points | 2.5 ms, at most 20 ms |
| Step 100 agents | 0.44 ms |
| Step 500 agents | 1.6 ms |

A mesh [over a world](#walk-on-any-geometry) costs more. For 32 × 32 units of rough triangles with 100 tilted boxes (16 tiles, 4,100 surfaces), a build takes about 0.6 s and an update of one tile about 27 ms.

Long paths across a large level are the expensive part. WebAssembly has not been measured.

Links are tested when a search first reaches them. The same kind of level, with 10,910 surfaces, has 39,749 links. Testing them all takes about a second, and the longest first search took 214 ms. Read `mesh.Links` once while loading to test them ahead. After that, a path between random points takes 4.7 ms instead of 1.3 ms on average, and at most 68 ms. A door that opens and closes costs 9 ms with the next path instead of 2 ms. A mesh without moves costs the same as before.

## Limits

- Solids are axis-aligned boxes and ramps, unless the mesh [reads a world](#walk-on-any-geometry). A rigid body counts only while it rests. `StructureObstacles` does the same for [breakable structures](structures.md#send-agents-around-the-debris).
- Like the motor, an agent can stand with its center up to half its width beyond a ledge. Pass the mesh an extra box as a railing to keep agents back.
- The mesh looks for links straight across the edges of its surfaces, `Spacing` apart. It does not find diagonal jumps, jumps from a hang or climbs along ramps and terrain slopes. Add diagonal jumps by hand.
- Links ignore moving platforms and awake rigid bodies. A character that hits one can fall, and plans again where it lands.
- A character that starts exactly at the outer edge of a ledge can slip off it, because the mesh is a little wider than the motor. Start it a few centimetres inside. In a stress run with 24,123 motor routes over links in random levels, 28 did not arrive. Some of them fell short of the same jump again and again.
- Steps need treads at least 0.05 deep. In a stress run with 6,846 motor walks through random blocks, three got stuck where edges of several blocks lay within a few centimetres of each other.
- Routes do not lead from terrain onto a ramp unless both have the same height there. Shape the ground instead, or use steps.
- Where a solid's top crosses the ground, the crossing is decided once per terrain quad. A quad where the two differ by more than a step blocks both. In a stress run with 5,133 motor walks over terrain and random slabs, three got stuck at such a crossing.
- A ramp that rises along both X and Z blocks a larger area than necessary where it meets a solid.
- Agents avoid neighbors through thin walls too, and a dense crowd meeting head-on in a narrow opening can jam.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter 'FullyQualifiedName~NavMeshTests|FullyQualifiedName~NavLinkTests|FullyQualifiedName~RigidObstacleTests|FullyQualifiedName~CharacterCapsuleTests'
dotnet run tests/physics-web-smoke.cs
dotnet run tests/examples-smoke.cs
```

The tests compare path lengths in 120 random levels with an exhaustive search, compare local updates with fresh builds and walk a `CharacterMotor` along routes over steps and ramps. The link tests break ledges, replay a chase over gaps and send motors over every kind of link in random levels. The browser check replays such a chase in WebAssembly and compares every tick. The Shortcut replay checks that porters change their route after each change to the wall.
