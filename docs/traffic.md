# Street traffic and crowds

[Engine overview](../README.md) · [Crosstown sample](../samples/Crosstown) · [The Metropolis](../samples/Metropolis) · [Tests](../tests/Mantis.Tests/TrafficTests.cs) · [Navigation meshes and crowds](navigation.md)

`Traffic` drives vehicles along the lanes of a `RoadMap`. They keep their distance, obey signals, take turns at junctions and stop for people. `StreetCrowd` walks a `NavCrowd` through the same streets, so people wait at the kerb and cross when it is safe. All of it runs inside `OnTick` and is deterministic, so a replay reproduces every car and every step.

![A courier in a yellow coat walks over the road while a blue car brakes](crosstown.jpg)

These vehicles follow their lanes exactly and have no physics. For a car that a player drives, use a [rigid-body vehicle](physics.md#drive-a-vehicle) and report it to the traffic as an obstacle.

## Lay out the roads

```csharp
var map = new RoadMap();
int west = map.AddLane([new(-60, 0, 1.6f), new(-6, 0, 1.6f)], speedLimit: 11);
int east = map.AddLane([new(6, 0, 1.6f), new(60, 0, 1.6f)], speedLimit: 11);
int south = map.AddLane([new(-1.6f, 0, 6), new(-1.6f, 0, 60)], speedLimit: 11);

// 16 s green, 3 s amber and the rest red, in a cycle of 42 s.
var light = new RoadSignal(cycle: 2520, start: 0, green: 960, amber: 180);
map.AddTurn(west, east, light, priority: 1);
map.AddTurn(west, south, light);
map.AddCrossing(from: new(20, 0, -3.6f), to: new(20, 0, 3.6f), width: 3.4f);

var traffic = new Traffic(map, seed: 1);
```

A lane is one direction of travel along a line of points, measured in units. Lanes end at the edge of a junction, and turns join them through it. A turn is a smooth curve with a speed that suits it. The map finds out which turns cross or merge. It reports an error if two ordinary lanes do, because nobody would give way there.

At a junction the signal decides first, then the priority and then who came first. Give left turns a lower priority than the traffic that comes toward them. A vehicle enters only when the turn is free and there is room behind it, so a queue never blocks a junction or stands on a crossing.

`AddCrossing` goes from kerb to kerb. With a signal, people walk while it is green. Vehicles that turn across it still give way. Without a signal, vehicles stop for anyone who waits.

Finish the map before you create the traffic, which closes it.

## Drive

```csharp
int car = traffic.TryAdd(west, distance: 20);
int van = traffic.TryAdd(west, distance: 40, new TrafficDriver { Length = 5.6f, Width = 1.95f, Pace = .9f });
traffic.SetDestination(car, south, distance: 30);

// Once per tick:
traffic.Step();
TrafficVehicle now = traffic[car];
```

`TryAdd` returns -1 when another vehicle is in the way. Vehicles without a destination pick their turns by weight and seed. If the way behind their turn stays full, they take another one. `SetDestination` finds the fastest route, and the vehicle stands there when `Arrived` is true. It then blocks the lane for the others, so remove it or send it on.

`TrafficVehicle` has what a view needs: position, direction, speed, braking and `Bend` for the indicators. `Waiting` says what it stands still for: a vehicle, a signal, the junction, people or its destination.

## Add people

Build the mesh from the pavements and the crossings only. Then every route over the road uses a crossing.

```csharp
var crowd = new NavCrowd(new NavMesh(body, [.. pavements, .. crossings, .. houses])) { LookInterval = 4 };
var street = new StreetCrowd(crowd, traffic);
int person = crowd.Add(position, speed: 1.3f);
crowd.SetGoal(person, shop);

// Once per tick, instead of crowd.Step() and traffic.Step():
street.Step();
```

People start to cross only when they can be on the other side in time and every vehicle that comes can still stop. On the crossing they wait for a vehicle that stands in their way, or walk around its front. `CrossingOf`, `Crossing` and `Waiting` report who is on the road.

Tell the traffic about anyone else, such as the player, before the step:

```csharp
traffic.Report(player.Position, player.Velocity, radius: .3f);
```

Vehicles brake for anyone in front of them, on a crossing or not, with at most 8 units/s². Somebody who steps out right in front of a fast car is still hit. The game decides what happens then.

For a crowd without `StreetCrowd`, `CanCross`, `RequestCrossing` and `FreeUntil` answer the same questions, and `NavCrowd.SetFence` holds an agent behind a line even when others push.

## Save and rewind

`street.Save()` returns the people, the vehicles with their plans and turns, the tick and who is on which crossing. `Restore(bytes)` continues bit for bit, in the same street or in a new one with the same map, seed, mesh and settings. Bring back obstacles that you moved on the mesh first. `Traffic` and `NavCrowd` have the same two methods for games that use only one of them. Damaged data or another map throws `InvalidDataException` and changes nothing.

## Cost

Mean time of one `StreetCrowd.Step` in .NET on a shared cloud Linux x64 machine with 4 cores, in cities of square blocks with 40 cars. `LookInterval` was 8.

| People | Blocks | Mean | 95th percentile |
| ---: | --- | ---: | ---: |
| 1,000 | 4 × 4 | 1.6 ms | 4.1 ms |
| 2,000 | 6 × 6 | 3.2 ms | 4.0 ms |
| 3,000 | 6 × 6 | 5.2 ms | 6.6 ms |

People are the expensive part. 420 cars without people took 0.13 ms. The first ticks cost more, because everyone plans a path. `PlansPerTick` spreads that out. With the default `LookInterval` of 1, 3,000 people took 8.1 ms.

In headless Chromium on the same machine, a tick of Crosstown with 84 cars and 190 people took 3.3 ms with an ahead-of-time compiled build, including a snapshot of the state that the check reads. Nothing was timed on a phone or a laptop.

[The Metropolis](../samples/Metropolis#density) has most of its people in one shopping street and around one crossing. `NavCrowd` looks for neighbors in a grid, so such a crowd costs less than half as much as before: 7.0 instead of 16.1 ms per tick for 3,000 people, with the same steps.

## Limits

- Vehicles do not change lanes or overtake between junctions, reverse or park. Choose the lane with the turn.
- They follow the middle of the lane, so a long vehicle cuts tight corners. The tests cover lengths up to 6 units.
- When every lane is full and all vehicles have destinations, a ring of them can wait for each other forever. Vehicles without a destination turn elsewhere instead.
- People do not walk around cars outside crossings, and vehicles do not collide with each other or with rigid bodies.
- In a dense crowd the people behind can push someone off the kerb early. With 3,000 people, 4 of 1,295 crossings began without a green light. The cars braked and nobody was hit.
- A crossing is straight and joins two kerbs. Someone who has started to cross finishes, even at red.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter "FullyQualifiedName~TrafficTests|FullyQualifiedName~NavMeshTests"
dotnet run tests/crosstown-smoke.cs
```

The tests run three cities for two minutes each and check that no vehicles touch, nobody is hit, no one enters at red and everything keeps moving. Another fills every lane bumper to bumper and expects movement after eight minutes. The Crosstown check compares every tick of the replay with Chromium WebAssembly.
