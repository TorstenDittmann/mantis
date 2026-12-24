# Navigation meshes and crowds

[Engine overview](../README.md) · [Shortcut sample](../samples/Shortcut) · [Tests](../tests/Mantis.Tests/NavMeshTests.cs) · [Behavior trees and perception](ai.md)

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

Agents plan again when the mesh changes. `PlansPerTick` spreads that work over several ticks. Avoidance never pushes an agent off the mesh, so agents cannot cross walls. An agent caught inside a new obstacle walks out at its own speed. Give each agent its own goal, because agents that share one keep each other from reaching it.

For a crowd of thousands, set `LookInterval` to 4 or 8. Agents then take turns to look along their path, which costs about a third less. `SetFence` holds an agent behind a line, for example at a kerb, even when others push. [Street traffic](traffic.md) uses it to let people wait and cross.

To move `CharacterMotor`s, use the crowd's velocity and report the result:

```csharp
crowd.Step();
var v = crowd[id].Velocity;
motor.Traverse(new(v.X, v.Z), solids, ramps: ramps, stepHeight: .25f, acceleration: 60);
crowd.Place(id, motor.Feet);
```

Make the mesh body 0.01 wider than the motor, so rounding at a corner does not catch it.

## Cost

Measured in .NET on a shared cloud Linux x64 machine, for a 200 × 200 unit level with 2,000 random boxes (676 tiles, 10,032 surfaces):

| Operation | Mean |
| --- | --- |
| Build the whole mesh | 71 ms |
| Add and remove a door | 1.1 ms |
| Find a path between random points | 2.5 ms, at most 20 ms |
| Step 100 agents | 0.44 ms |
| Step 500 agents | 1.6 ms |

Long paths across a large level are the expensive part. WebAssembly has not been measured.

## Limits

- Solids are axis-aligned boxes and ramps. `RigidWorld` bodies are not included. Add a box obstacle for one that has come to rest. `StructureObstacles` does that for [breakable structures](structures.md#send-agents-around-the-debris).
- Like the motor, an agent can stand with its center up to half its width beyond a ledge. Pass the mesh an extra box as a railing to keep agents back.
- Agents do not jump, climb or drop farther than the step height.
- Steps need treads at least 0.05 deep. In a stress run with 6,846 motor walks through random blocks, three got stuck where edges of several blocks lay within a few centimetres of each other.
- Routes do not lead from terrain onto a ramp unless both have the same height there. Shape the ground instead, or use steps.
- Where a solid's top crosses the ground, the crossing is decided once per terrain quad. A quad where the two differ by more than a step blocks both. In a stress run with 5,133 motor walks over terrain and random slabs, three got stuck at such a crossing.
- A ramp that rises along both X and Z blocks a larger area than necessary where it meets a solid.
- Agents avoid neighbors through thin walls too, and a dense crowd meeting head-on in a narrow opening can jam.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~NavMeshTests
dotnet run tests/examples-smoke.cs
```

The tests compare path lengths in 120 random levels with an exhaustive search, compare local updates with fresh builds and walk a `CharacterMotor` along routes over steps and ramps. The Shortcut replay checks that porters change their route after each change to the wall.
