# Levels from a seed

[Engine overview](../README.md) · [Navigation](navigation.md) · [Terrain](terrain.md) · [Shapes](shapes.md) · [Random numbers](game-feel.md) · [Castellan sample](../samples/Castellan) · [Tests](../tests/Mantis.Tests/LevelTests.cs)

Three generators make levels from a design and a seed:

| Generator | Makes |
| --- | --- |
| [`DungeonDesign`](#rooms-and-corridors) | Rooms, corridors, stairs, doors, locks and keys |
| [`TownDesign`](#streets-and-lots) | Streets, squares and lots with buildings |
| [`PieceDesign`](#tiles-that-fit) | A grid of your own tiles whose sides fit |

[![A castle with red spires, a stepped keep and a village at its gate](castellan.jpg)](../samples/Castellan)

[Castellan](../samples/Castellan) uses all three together: a new castle for every seed, with a village at its gate, two keys in its keep and a crown to take.

The same design and seed give the same level on the desktop and in the browser. Every room, key, exit and lot can be reached. A generator checks that before it returns a level. All of this lives in `Mantis.Core` and needs no GPU.

```csharp
var design = new DungeonDesign(24, 16) { Rooms = 8, Keys = 2 };

// In OnReset:
_dungeon = design.Generate(Seed);
_shell = _dungeon.Shell(new DungeonShape { Cell = 2, WallHeight = 3 });
_mesh = _shell.BuildNavMesh(new NavBody(new(.33f, .9f, .33f), stepHeight: .3f));
_player = new CharacterMotor(_shell.Goals[0].Position, new(.3f, .9f, .3f));
```

Save the seed and not the level. `ToString` draws a map of any level, which helps in logs and tests. This one has a lock 0 on both doors of the exit:

```
      #################
      #. . .0, ,+. . .#
      #     #####     #
      #. OUT#   #. 3 .#
      #0#####   #+#####
      #,#       #,#
#######+#########+#####
#. . . .+, ,+. . . . .#
#       #####         #
#. . K0.#   #. . IN. .#
#########   ###########
```

## Rooms and corridors

```csharp
var keep = new DungeonDesign(width: 28, depth: 20, floors: 2)
{
    Rooms = 12, Keys = 2, Loops = .3f,
    Kinds =
    [
        new("room", 3, 3, 6, 5),                                                             // Smallest and largest size, in cells.
        new("hall", 6, 5, 8, 6) { Role = RoomRole.Entrance, Where = spot => spot.Floor == 0 },
        new("treasury", 3, 3, 4, 4) { Role = RoomRole.Exit },
        new("chapel", 4, 7, 5, 8) { Min = 1, Max = 1 }
    ]
};
```

- `Gap` is the number of cells between rooms. With 0 they share walls and doors.
- `Loops` adds second ways, as a share of the rooms.
- `Keys` locks the exit and hides its key in another room, locks that room too, and so on. The first key lies in the open.
- `Area` gives the dungeon an outline, for example round or with a courtyard.
- `Stairs` and `StairLength` join the floors.

A `Dungeon` has `Places` (rooms, stairs and corridors) and `Doors`, each with the two places it joins and its `Lock`. `dungeon[x, z, floor]` is the number of the place at a cell, and `Joined` says whether a wall stands between two cells.

`Shell` returns merged boxes for the floors and the walls with their doorways, and ramps for the stairs. `shell.Doors[i]` fills the doorway of `dungeon.Doors[i]`. Add it to the navigation mesh while the door is shut:

```csharp
if (dungeon.Doors[i].Lock >= 0) obstacle[i] = mesh.AddObstacle(shell.Doors[i]);
```

## Streets and lots

```csharp
var town = new TownDesign(width: 160, depth: 120)      // World units.
{
    MainStreets = 2, Ring = true, Squares = 1,
    Kinds =
    [
        new("house") { Weight = 5, MaxDepth = 12 },
        new("inn", 8, 8) { Min = 1, Where = lot => lot.Street.Main },
        new("church", 9, 14) { Min = 1, Max = 1 },
        new("garden") { Built = false }
    ]
}.Generate(seed);
```

Streets divide the town into blocks between `MinBlock` and about `MaxBlock` wide, and blocks into lots along the streets. Main streets lead out at the `Gates`. `Ring` adds a street along the edge, for a town with a wall.

Each `TownLot` has its `Area`, the side that is its `Front`, its `Street`, the `Building` on it, a `Door` in the middle of the front and a `Step` on the street before it. `Front`, `Sides` and `Back` of a `LotKind` keep space around the building. With `Sides = 0` houses stand wall to wall. A lot that no kind fits stays empty.

`Streets` have middle lines from crossing to crossing, for a [`RoadMap`](traffic.md). `Shell` returns the ground and a box for each building.

## Tiles that fit

Each side of a `LevelPiece` has a socket, which can be any name. Two pieces can be neighbors when the sockets on their common side are the same.

```csharp
LevelPiece[] set =
[   //           north   east    south   west
    new("grass", "grass", "grass", "grass", "grass") { Weight = 3 },
    new("road",  "road",  "grass", "road",  "grass") { Turns = 2 },
    new("bend",  "road",  "road",  "grass", "grass") { Turns = 4 },
    new("fork",  "road",  "road",  "grass", "road") { Turns = 4, Weight = .5f },
    new("gate",  "road",  "grass", "grass", "grass") { Turns = 4, Min = 1, Max = 1 }
];
var layout = new PieceDesign(20, 14, set) { Edge = "grass", Paths = ["road"] }.Generate(seed);
foreach (var p in layout.Pieces) Place(models[p.Piece.Name], PieceLayout.Center(p, new(4, 3, 4)), p.Yaw);
```

- `Turns` also uses the piece turned by quarter turns. Seen from above, they go clockwise.
- `Paths` names the sockets that one can walk through. All pieces with one then form a single connected network. Without it, roads can end up in separate loops.
- `Edge` is the socket around the grid. `Ground` and `Sky` do the same below and above.
- `Where` allows or forbids a piece in a cell. Use it to fix a gate, or to keep a place free for something else.

A side that is not the same from left to right lists its parts, as you see them when you look out of the piece. The wall of a castle has the field on one side and the yard on the other:

```csharp
new("wall",   "field", "field|yard", "yard",       "yard|field") { Turns = 4 },
new("corner", "field", "field",      "field|yard", "yard|field") { Turns = 4 },
new("notch",  "yard|field", "field|yard", "yard",  "yard")       { Turns = 4 },
```

`"field|yard"` fits `"yard|field"`, because the neighbor sees the same wall from the other side. The walls therefore always close.

With `height` above 1 the grid has layers, and `Up` and `Down` are sockets too. They ignore turns. Give a piece `Solids` and `Ramps` around the middle of its cell, and `layout.Shell(cell)` returns all of them, turned and in place.

## Add your own rules

`Where` on room kinds, lot kinds and pieces decides about one place. `Neighbors` and `Fits` decide about pairs of pieces. `Rules` judge the finished level:

```csharp
Rules =
[
    new("the exit is far away", d => d.Reach().Steps(d.Exit.Id) >= 6),
    new("the chapel has one door", d => d.Rooms.Single(r => r.Kind!.Name == "chapel").Doors.Count() == 1)
]
```

A level that breaks a rule is thrown away and the generator tries again, up to `Attempts` times. Prefer `Where`, `Min` and `Max` when they can say the same, because they need no second attempt. Rules must depend on the level only, or the seed stops deciding.

## When nothing fits

`Generate` throws a `LevelException`, and `TryGenerate` returns false. Both give a `LevelReport` with every rule that failed, how often, and what was wrong:

```
95 attempts.
rooms (93x): No space for another room after 10 of 14 rooms.
the exit is far away (1x): The rule does not hold.
```

```
No level can follow these rules.
counts (1x): Only 0 cells can hold pier, and at least 1 are needed. Nothing fits the socket 'bridge' of pier.
```

`Impossible` means that no seed can help. A successful report also lists the failures, so check `report.Attempts` over some seeds. Many attempts mean that the design is too tight.

## Check that everything can be reached

`Reach` walks through the plan from the entrance and picks up keys. `LevelGraph` does the same for a level that you made by hand:

```csharp
var graph = new LevelGraph();
int yard = graph.AddPlace("yard"), tower = graph.AddPlace("tower", keys: 1), vault = graph.AddPlace("vault");
graph.Link(yard, tower);
graph.Link(yard, vault, key: 1);
LevelReach reach = graph.Explore(yard);      // Complete, Order, Keys, Missing
```

The plan does not know the size of your characters. `shell.Unreachable(mesh)` returns the places that a body cannot walk to on the navigation mesh. Run it over some thousand seeds in a test of your game:

```csharp
Parallel.For(0, 10_000, seed =>
{
    var shell = design.Generate(seed).Shell(shape);
    using var mesh = shell.BuildNavMesh(body);
    Assert.Empty(shell.Unreachable(mesh));
});
```

## Cost

Measured in .NET on one core of a shared cloud Linux x64 machine:

| Level | Generate | Boxes and navigation mesh |
| --- | ---: | ---: |
| Dungeon of 40 × 30 cells, 12 rooms, 2 keys | 2 ms | 3.6 ms |
| Dungeon of 100 × 100 cells on 3 floors, 80 rooms | 150 ms | |
| Town of 200 × 150 units, about 140 lots | 0.2 ms | 2.6 ms |
| 20 × 20 tiles | 1.1 ms | |
| 20 × 20 tiles with `Paths` | 5 ms | |
| 50 × 50 tiles with `Paths` | 240 ms | |

WebAssembly has not been timed. Generate large levels on a loading screen.

## Limits

- Rooms, streets and lots are rectangles along X and Z, like the boxes that a [navigation mesh](navigation.md) is made of.
- Keys are never used up, and doors work in both directions.
- Towns lie on flat ground.
- `Paths` keeps tiles connected. Keys, distances and one-way drops between tiles are up to your `Rules`.
- A later engine version keeps the levels of a seed unless its notes say otherwise. If a level must never change, save its boxes.

## Verify a change

```sh
dotnet test tests/Mantis.Tests -c Release --filter FullyQualifiedName~LevelTests
dotnet run tests/levels-smoke.cs
```

The unit tests generate 10,000 seeds of each of five designs. They search each dungeon cell by cell without the engine's graph, check that towns are covered exactly once and that tiles fit, and build a navigation mesh for every level to walk to every place. The smoke test makes 720 levels in Chromium and compares every box and every surface of the navigation meshes with .NET.
