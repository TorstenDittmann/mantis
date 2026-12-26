# Behavior trees, perception and decision traces

[Engine overview](../README.md) · [Watchpost sample](../samples/Watchpost) · [Tests](../tests/Mantis.Tests/BehaviorTests.cs) · [Hearing tests](../tests/Mantis.Tests/SoundRoomsTests.cs)

`Mantis.Core` gives game AI three deterministic pieces: a behavior tree that picks an action every tick, sight and hearing checks against the same `PhysicsBox` geometry used for collisions or the rooms of the level, and a decision trace that records the rule and observations behind each change of action. All three run inside `OnTick` and only read their arguments, so a [replay reproduces every decision](projects.md#keep-ticks-the-same-on-every-machine) and `mantis inspect` can explain one without rerunning the game.

![A guard hears a can, chases the intruder, loses sight at the east wall and resumes its patrol](watchpost.jpg)

## Build a tree

For a pure expensive test, `Behavior<T>.CachedCondition(name, facts, test)` reuses its answer until one of its fact bits changes. Pass the union of all changed bits to `tree.Tick(agent, tick, changedFacts)`, including changes while the branch was skipped. Keep time-dependent tests on `Condition`. The two-argument tick invalidates all cached tests. See [sight budgets, delayed hearing and slot claims](engine-systems.md#simulation) for related ways to schedule agent work.

Conditions are the rules a trace reports. Actions are the leaves that move the agent and return `Running`, `Success` or `Failure`. A selector tries its children in order until one succeeds or runs. A sequence stops at the first child that fails or runs.

```csharp
using static Mantis.Core.Behavior<Guard>;

var tree = new BehaviorTree<Guard>(Selector("guard",
    Sequence("pursue",
        Condition("sees intruder", g => g.Sight.Seen, g => g.DescribeSight()),
        Action("chase intruder", g => g.Chase())),
    Sequence("search",
        Condition("remembers intruder", g => g.Memory.Recalls(g.Tick, 150), g => g.DescribeMemory()),
        Action("search last sighting", g => g.Search())),
    Action("patrol route", g => g.Patrol())));

// In OnTick, after perception:
tree.Tick(guard, Tick);
if (tree.Changed) Emit(new("decision", tree.Active));
```

The tree is evaluated from the root on every tick and keeps no per-node progress. Store progress, such as a waypoint index, on the agent so a checkpoint or replay restores it. Node names must be unique within a tree, and a node can belong to only one tree. `Save` and `Restore` copy the tree's active action and last transition for [checkpoints](checkpoints.md). `Reset` returns it to tick zero.

## Sense the world

`Perception.Look` checks range, then the view cone, then the line of sight. The result says which check failed. For `Occluded` it gives the index of the first blocking box and the point where the line meets it. A box that contains the eye or the target never blocks the view, so an agent can stand in a doorway.

```csharp
var cone = new SightCone(range: 9, halfAngle: 50 * MathF.PI / 180);
var sight = Perception.Look(eye, forward, cone, target, walls);
memory.Observe(sight, target, Tick); // TargetMemory keeps the last sighting.

var heard = Perception.Listen(ear, new Noise(position, radius: 16, Tick), walls, muffling: .5f);
```

`Listen` counts the boxes between the noise and the listener. Each one multiplies the noise radius by `muffling`. Loudness falls from 1 at the source to 0 at the muffled radius. `TargetMemory` is a value type that remembers where and when a target was last seen. `Recalls(tick, ticks)` is a convenient rule for "still searching".

### Choose a visible target

Use [`Perception.Focus`](../src/Mantis.Core/Perception.cs) to select a pickup or enemy from a span of points. Give each point a unique, stable game ID. The smallest angle from the view center wins. Equal angles favor the nearest point, then the lowest ID. The result is `null` if nothing is visible.

```csharp
FocusTarget[] items = [new(12, keyPosition), new(7, radioPosition)];
var pick = Perception.Focus(eye, forward, cone, items, walls);

// For moving doors in a rigid world, let layer 2 block sight.
var blockers = new RigidFilter { Layers = RigidFilter.Only(2) };
var livePick = Perception.Focus(eye, forward, cone, items, world, blockers);
```

Reuse the array and update positions before each query. The box overload ignores boxes containing either endpoint, like `Look`. The rigid overload uses [`TestRay`](physics.md#ask-the-world). Keep the viewer and target bodies off the blocking layers. Use `Look` for a diagnostic sighting of one point.

## Hear around corners

Describe the rooms of a level and the doors, windows and arches between them. Sound then takes the loudest way to the listener, through any number of openings:

```csharp
var rooms = new SoundRooms();
int hall = rooms.AddRoom(new(-6, 0, -4), new(-.1f, 3, 4));
int store = rooms.AddRoom(new(.1f, 0, -4), new(6, 3, 4));
int door = rooms.AddPortal(new(0, 1, 0), hall, store, open: 0);

rooms.SetOpen(door, swing); // 0 shut, 1 wide open
var heard = Perception.Listen(ear, noise, rooms);
if (heard.Heard) guard.Investigate(heard.Apparent);
```

`Distance` is the length of the way around the corners. `Apparent` is the last opening on it, so a guard walks to the door and not straight to a source it cannot place. A closed door leaves 0.4 of the noise's radius, a wall 0.25 and an open portal 0.95. Set `DoorMuffling`, `WallMuffling` and `PortalMuffling` to change that. Everything outside the rooms is `SoundRooms.Outdoors`. Give a wide opening a half size, so that sound passes at the closest point instead of the center.

A game with an [`AudioEnvironment`](audio.md#rooms-portals-and-reverb) already has the rooms. Pass its `Sound`, and guards hear through the same doors as the player.

## Read decisions on a replay

`tree.Transition` holds the last change of action:

| Field | Meaning |
| --- | --- |
| `Tick`, `From`, `To` | When the running action changed, and between which actions |
| `Path` | The branch from the root to the new action, such as `guard/search/search last sighting` |
| `Rule` | The last condition that passed on that branch, or `otherwise` when only earlier branches failing led there |
| `Checks` | Every condition evaluated that tick, in order, with whether it passed and what it observed |

The observation callbacks run only on a transition, so a steady tick allocates nothing. Put the transition in the game state as its own object. It then changes only on a transition, and `inspect` reports the previous one as `lastChange`. The output below is abridged:

```sh
mantis run --project samples/Watchpost --verify --expect-complete --save watchpost.json
mantis inspect --project samples/Watchpost watchpost.json decision --tick 500
```

```json
{"objectId":"decision","tick":500,
 "fields":{"tick":387,"from":"chase intruder","to":"search last sighting","rule":"remembers intruder",
   "observations":["sees intruder: no (line to (10.0, -3.0) blocked by the east wall at (8.2, -2.5))",
                   "remembers intruder: yes (last seen at (10.0, -3.0) 1 tick ago, recall 150)"]},
 "lastChange":{"tick":387,"previous":{"from":"walk to noise","to":"chase intruder","rule":"sees intruder"}}}
```

`compare` finds the first tick at which two runs decided differently, and `step` walks through the ticks around it. Through MCP, use the same `inspect` call with `{"runId":"A","objectId":"decision","tick":500}`.

## Limits

`Look` uses straight lines against axis-aligned boxes. So does hearing, unless it gets rooms. Rooms are axis-aligned boxes too, and furniture inside a room does not muffle sound. A noise and a listener in the same room hear each other in a straight line. To send agents around obstacles, use a [navigation mesh and crowd](navigation.md).
