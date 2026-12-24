using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Mantis.Core;
using MantisProject;
using Xunit;

namespace Mantis.Tests;

public class LevelTests
{
    private const int Seeds = 10_000;
    private static readonly NavBody Body = new(new(.33f, .9f, .33f), .3f);

    private static readonly DungeonDesign Keep = new(18, 13, floors: 2)
    {
        Rooms = 8, Keys = 2, Loops = .3f,
        Kinds =
        [
            new("room", 2, 2, 5, 4),
            new("hall", 5, 3, 6, 4) { Role = RoomRole.Entrance, Where = r => r.Floor == 0 },
            new("treasury", 2, 2, 3, 3) { Role = RoomRole.Exit, Where = r => r.Floor == 1 },
            new("store", 1, 2, 2, 2) { Min = 1, Max = 2 }
        ]
    };

    private static readonly DungeonDesign Cellar = new(16, 12) { Rooms = 9, Gap = 0, Keys = 2, Area = (x, z, _) => x + z > 3 };

    private static readonly TownDesign Village = new(76, 52)
    {
        MinBlock = 14, MaxBlock = 30,
        Kinds = [new("house") { Weight = 4, MaxDepth = 10 }, new("inn", 6, 6) { Min = 1, Max = 1, Where = l => l.Street.Main }, new("garden") { Built = false }]
    };

    private static readonly TownDesign Walled = new(64, 60) { Ring = true, MinBlock = 14, MaxBlock = 26, StreetWidth = 4, Kinds = [new("house", 3, 3) { Front = 1, Sides = 0 }] };

    // A road in a wall: 4 units wide, with the walls on both sides of it.
    private static PhysicsBox Post(float x, float z) => PhysicsBox.FromBounds(new(x - 1, 0, z - 1), new(x + 1, 3, z + 1));
    private static readonly PhysicsBox Floor = PhysicsBox.FromBounds(new(-3, -1, -3), new(3, 0, 3));
    private static readonly PhysicsBox North = PhysicsBox.FromBounds(new(-1, 0, -3), new(1, 3, -1)), East = PhysicsBox.FromBounds(new(1, 0, -1), new(3, 3, 1)),
        South = PhysicsBox.FromBounds(new(-1, 0, 1), new(1, 3, 3)), West = PhysicsBox.FromBounds(new(-3, 0, -1), new(-1, 3, 1));
    private static readonly PhysicsBox[] Corners = [Floor, Post(-2, -2), Post(2, -2), Post(-2, 2), Post(2, 2)];
    private static readonly PieceDesign Maze = new(9, 7,
    [
        new("Rock", "wall", "wall", "wall", "wall") { Weight = 3, Solids = [PhysicsBox.FromBounds(new(-3, 0, -3), new(3, 3, 3))] },
        new("Straight", "road", "wall", "road", "wall") { Turns = 2, Weight = 2, Solids = [.. Corners, East, West] },
        new("Bend", "road", "road", "wall", "wall") { Turns = 4, Weight = 2, Solids = [.. Corners, South, West] },
        new("Fork", "road", "road", "wall", "road") { Turns = 4, Solids = [.. Corners, South] },
        new("Gate", "road", "wall", "wall", "wall") { Turns = 4, Min = 2, Max = 2, Solids = [.. Corners, East, South, West] }
    ]) { Edge = "wall", Paths = ["road"], Rules = [new("long enough", l => l.OnPath.Count() >= 12)] };

    private static void ForSeeds(int count, Action<int> check) => Parallel.For(0, count, check);

    // ---- Ten thousand seeds: everything can be reached, on the plan and on foot.

    [Fact]
    public void EveryKeepCanBeFinished() => ForSeeds(Seeds, seed => CheckDungeon(Keep, seed));

    [Fact]
    public void EveryCellarCanBeFinished() => ForSeeds(Seeds, seed => CheckDungeon(Cellar, seed));

    private static void CheckDungeon(DungeonDesign design, int seed)
    {
        var d = design.Generate(seed);
        var rooms = d.Rooms.ToArray();
        Assert.Equal(design.Rooms, rooms.Length);
        foreach (var kind in design.Kinds)
            Assert.InRange(rooms.Count(r => r.Kind == kind), kind.Role == RoomRole.None ? kind.Min : 1, kind.Role == RoomRole.None ? kind.Max : 1);
        foreach (var room in rooms)
        {
            var (s, k) = (room.Spot, room.Kind!);
            Assert.True(Within(s.Width, s.Depth) || Within(s.Depth, s.Width));
            Assert.True(k.Where?.Invoke(s) != false);
            bool Within(int w, int l) => w >= k.MinWidth && w <= k.MaxWidth && l >= k.MinDepth && l <= k.MaxDepth;
            for (int z = s.Z; z < s.Z + s.Depth; z++)
                for (int x = s.X; x < s.X + s.Width; x++)
                {
                    Assert.Equal(room.Id, d[x, z, s.Floor]);
                    Assert.True(design.Area?.Invoke(x, z, s.Floor) != false);
                }
        }
        // Walk cell by cell without the engine's graph, with the keys found so far.
        var keys = new HashSet<int>();
        HashSet<(int X, int Z, int Floor)> reached;
        for (int before = -1; before < keys.Count;)
        {
            before = keys.Count;
            reached = Flood(d, keys);
            foreach (var place in d.Places)
                if (place.Key >= 0 && reached.Contains((d.Middle(place).X, d.Middle(place).Z, place.Floor))) keys.Add(place.Key);
        }
        Assert.Equal(design.Keys, keys.Count);
        reached = Flood(d, keys);
        Assert.All(d.Places, p => Assert.Contains((d.Middle(p).X, d.Middle(p).Z, p.Floor), reached));
        // Every lock matters: without its key the exit stays shut.
        for (int key = 0; key < design.Keys; key++)
            Assert.DoesNotContain((d.Middle(d.Exit).X, d.Middle(d.Exit).Z, d.Exit.Floor), Flood(d, [.. keys.Where(k => k != design.Keys - 1)]));

        var shell = d.Shell(new());
        using var mesh = shell.BuildNavMesh(Body);
        Assert.True(shell.Unreachable(mesh).Count == 0, $"Seed {seed}\n{d}\n{string.Join("; ", shell.Unreachable(mesh))}");
    }

    private static HashSet<(int X, int Z, int Floor)> Flood(Dungeon d, HashSet<int> keys)
    {
        var start = d.Middle(d.Entrance);
        var reached = new HashSet<(int X, int Z, int Floor)> { (start.X, start.Z, d.Entrance.Floor) };
        var locks = d.Doors.Where(o => o.Lock >= 0 && !keys.Contains(o.Lock)).Select(o => (o.X, o.Z, o.Floor, o.Side)).ToHashSet();
        var queue = new Queue<(int X, int Z, int Floor)>(reached);
        while (queue.TryDequeue(out var at))
        {
            var (x, z, f) = at;
            Go(x, z - 1, LevelSide.North, (x, z - 1, f, LevelSide.South));
            Go(x + 1, z, LevelSide.East, (x, z, f, LevelSide.East));
            Go(x, z + 1, LevelSide.South, (x, z, f, LevelSide.South));
            Go(x - 1, z, LevelSide.West, (x - 1, z, f, LevelSide.East));
            // The stairs share their cells between two floors.
            if (d.Places[d[x, z, f]].Type == DungeonPlaceType.Stairs)
                foreach (int other in (int[])[f - 1, f + 1])
                    if (d[x, z, other] == d[x, z, f] && d.Joined(x, z, Math.Min(f, other), Along(d, x, z, f)) && reached.Add((x, z, other))) queue.Enqueue((x, z, other));

            void Go(int nx, int nz, LevelSide side, (int, int, int, LevelSide) door)
            {
                if (d.Joined(x, z, f, side) && !locks.Contains(door) && reached.Add((nx, nz, f))) queue.Enqueue((nx, nz, f));
            }
        }
        return reached;
    }

    // Any cell but the last one of the lower floor is joined to the one before it on the stairs.
    private static LevelSide Along(Dungeon d, int x, int z, int f)
    {
        var stairs = d.Places[d[x, z, f]];
        var rise = d.Rise(stairs);
        return d.Middle(stairs) == (x, z) ? rise : (LevelSide)(((int)rise + 2) % 4);
    }

    [Fact]
    public void EveryDoorOfAVillageCanBeReached() => ForSeeds(Seeds, seed => CheckTown(Village, seed));

    [Fact]
    public void EveryDoorOfAWalledTownCanBeReached() => ForSeeds(Seeds, seed => CheckTown(Walled, seed));

    private static void CheckTown(TownDesign design, int seed)
    {
        var town = design.Generate(seed);
        // Streets, squares and lots cover the town exactly once.
        TownRect[] parts = [.. town.Streets.Select(s => s.Area), .. town.Squares, .. town.Lots.Select(l => l.Area)];
        Assert.Equal(design.Width * design.Depth, parts.Sum(p => p.Area));
        for (int i = 0; i < parts.Length; i++)
        {
            Assert.True(parts[i] is { X: >= 0, Z: >= 0, Width: > 0, Depth: > 0 } p && p.X + p.Width <= design.Width && p.Z + p.Depth <= design.Depth);
            for (int j = 0; j < i; j++) Assert.False(Overlap(parts[i], parts[j]));
        }
        Assert.Equal(design.Squares, town.Squares.Count);
        Assert.InRange(town.Gates.Count, 2, 2 * design.MainStreets);
        foreach (var kind in design.Kinds) Assert.InRange(town.Lots.Count(l => l.Kind == kind), kind.Min, kind.Max);
        foreach (var lot in town.Lots)
        {
            var (a, s) = (lot.Area, lot.Street.Area);
            Assert.InRange(lot.Front is LevelSide.North or LevelSide.South ? a.Width : a.Depth, design.MinLot, design.MaxLot);
            Assert.True(s.X <= lot.Step.X && lot.Step.X <= s.X + s.Width && s.Z <= lot.Step.Y && lot.Step.Y <= s.Z + s.Depth);
            Assert.True(lot.Kind?.Where?.Invoke(lot) != false);
            if (lot.Building is { } b)
                Assert.True(b.X >= a.X && b.Z >= a.Z && b.X + b.Width <= a.X + a.Width && b.Z + b.Depth <= a.Z + a.Depth);
        }
        Assert.True(town.Reach().Complete);
        var shell = town.Shell();
        using var mesh = shell.BuildNavMesh(Body);
        Assert.True(shell.Unreachable(mesh).Count == 0, $"Seed {seed}\n{town}");
    }

    private static bool Overlap(TownRect a, TownRect b) =>
        a.X < b.X + b.Width && b.X < a.X + a.Width && a.Z < b.Z + b.Depth && b.Z < a.Z + a.Depth;

    [Fact]
    public void EveryMazeOfTilesFitsAndIsConnected() => ForSeeds(Seeds, seed =>
    {
        var layout = Maze.Generate(seed);
        foreach (var p in layout.Pieces)
        {
            Assert.Equal(p, layout[p.X, p.Z]);
            Assert.Equal(p.X + 1 < Maze.Width ? layout[p.X + 1, p.Z].Socket(LevelSide.West) : "wall", p.Socket(LevelSide.East));
            Assert.Equal(p.Z + 1 < Maze.Depth ? layout[p.X, p.Z + 1].Socket(LevelSide.North) : "wall", p.Socket(LevelSide.South));
            if (p.X == 0) Assert.Equal("wall", p.Socket(LevelSide.West));
            if (p.Z == 0) Assert.Equal("wall", p.Socket(LevelSide.North));
        }
        Assert.Equal(2, layout.Pieces.Count(p => p.Piece.Name == "Gate"));
        var gate = layout.OnPath.First();
        var reach = layout.Graph().Explore(gate.Z * Maze.Width + gate.X);
        Assert.All(layout.OnPath, p => Assert.True(reach.Reached(p.Z * Maze.Width + p.X)));
        var shell = layout.Shell(new(6, 3, 6));
        Assert.True(shell.Goals.Length >= 12);
        using var mesh = shell.BuildNavMesh(Body);
        Assert.True(shell.Unreachable(mesh).Count == 0, $"Seed {seed}\n{layout}");
    });

    // ---- The same everywhere

    /// <summary>
    /// Games keep seeds and not levels, so a seed must give the same level on every system and in later versions of the
    /// engine. If you change a generator on purpose, say so in the handoff and update these.
    /// </summary>
    [Fact]
    public void SeedsKeepTheirLevels()
    {
        static string Digest(IEnumerable<object> levels) =>
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', levels))))[..16];
        var seeds = Enumerable.Range(-20, 40).ToArray();
        Assert.Equal("ba53063ed2958cc3", Digest(seeds.Select(s => Keep.Generate(s))));
        Assert.Equal("3f3b38feeda2a316", Digest(seeds.Select(s => Village.Generate(s))));
        Assert.Equal("4086c8a919089d10", Digest(seeds.Select(s => Maze.Generate(s))));
        Assert.Equal(40, seeds.Select(s => Keep.Generate(s).ToString()).Distinct().Count());
    }

    // ---- Doors, keys and stairs on foot

    [Fact]
    public void ShutDoorsHoldUntilTheirKeyIsFound()
    {
        ForSeeds(200, seed =>
        {
            var d = Keep.Generate(seed);
            var shell = d.Shell(new());
            using var mesh = shell.BuildNavMesh(Body);
            var shut = new Dictionary<int, List<int>>();
            for (int i = 0; i < d.Doors.Count; i++)
                if (d.Doors[i].Lock is >= 0 and var key)
                {
                    if (!shut.ContainsKey(key)) shut[key] = [];
                    shut[key].Add(mesh.AddObstacle(shell.Doors[i]));
                }
            for (int key = 0; key < Keep.Keys; key++)
            {
                var shutOut = shell.Unreachable(mesh).Select(g => g.Name).ToHashSet();
                Assert.Contains(d.Exit.ToString(), shutOut);
                Assert.DoesNotContain(d.Places.Single(p => p.Key == key).ToString(), shutOut);
                foreach (int door in shut[key]) mesh.RemoveObstacle(door);
            }
            Assert.Empty(shell.Unreachable(mesh));
        });
    }

    // Heights such as 3.2 differ in the last bit when they are summed in another order. Stairs must still meet their floors.
    [Fact]
    public void StairsWorkAtAnyHeight()
    {
        var design = new DungeonDesign(12, 9, 2) { Rooms = 7, Gap = 0 };
        Parallel.For(0, 300, seed =>
        {
            var d = design.Generate(seed);
            foreach (var origin in new Vector3[] { new(-15, .2f, -54), new(.5f, .2f, 0), new(101.3f, -7.7f, 3.1f) })
            {
                var shell = d.Shell(new() { Origin = origin });
                using var mesh = shell.BuildNavMesh(Body);
                Assert.True(shell.Unreachable(mesh).Count == 0, $"Seed {seed} at {origin}\n{d}");
            }
        });
    }

    [Fact]
    public void ACharacterWalksThroughTheWholeKeep()
    {
        foreach (int seed in (int[])[1, 2, 3])
        {
            var d = Keep.Generate(seed);
            var shell = d.Shell(new() { Origin = new(-7.5f, 2, 3.25f) });
            using var mesh = shell.BuildNavMesh(new(new(.33f, .9f, .33f), .3f));
            var motor = new CharacterMotor(shell.Goals[0].Position + new Vector3(0, .9f, 0), new(.3f, .9f, .3f));
            foreach (var goal in shell.Goals[1..])
            {
                var path = mesh.FindPath(motor.Feet, goal.Position)!;
                Assert.True(path.Complete);
                foreach (var point in path.Points.Skip(1))
                    for (int tick = 0; ; tick++)
                    {
                        var way = new Vector2(point.X - motor.Feet.X, point.Z - motor.Feet.Z);
                        if (way.Length() < .02f) break;
                        Assert.True(tick < 2000, $"Stuck at {motor.Feet} on the way to {goal} with seed {seed}.\n{d}");
                        motor.Traverse(way / MathF.Max(way.Length(), 1 / 15f) * 4, shell.Solids, ramps: shell.Ramps, stepHeight: .3f, acceleration: 1000);
                    }
                Assert.Equal(goal.Position.Y, motor.Feet.Y, 1);
            }
        }
    }

    [Fact]
    public void WallsDoNotOverlapAndTheRoofClosesEveryRoom()
    {
        var d = Keep.Generate(7);
        var shell = d.Shell(new() { Roof = true });
        for (int i = 0; i < shell.Walls.Length; i++)
            for (int j = 0; j < i; j++)
            {
                var gap = Vector3.Abs(shell.Walls[i].Center - shell.Walls[j].Center) - shell.Walls[i].HalfSize - shell.Walls[j].HalfSize;
                Assert.True(MathF.Max(gap.X, MathF.Max(gap.Y, gap.Z)) > -1e-3f, $"{shell.Walls[i]} and {shell.Walls[j]}");
            }
        foreach (var goal in shell.Goals)
        {
            if (goal.Name.StartsWith("stairs", StringComparison.Ordinal)) continue;
            Assert.Contains(shell.Floors, f => f.Min.X <= goal.Position.X && f.Max.X >= goal.Position.X && f.Min.Z <= goal.Position.Z && f.Max.Z >= goal.Position.Z &&
                f.Min.Y > goal.Position.Y + 1 && f.Min.Y < goal.Position.Y + 4);
        }
        Assert.Equal(d.Doors.Count, shell.Doors.Length);
        Assert.Throws<ArgumentException>(() => d.Shell(new() { WallHeight = 9 }));
        Assert.Throws<ArgumentException>(() => d.Shell(new() { DoorWidth = 1.9f }));
    }

    // ---- Rules

    [Fact]
    public void AGamesOwnRulesHold()
    {
        var design = new DungeonDesign(24, 18)
        {
            Kinds = [new("room", 3, 3, 5, 5), new("chapel", 3, 5, 3, 5) { Min = 1, Max = 1, Turns = false, Where = r => r.X == 0 }],
            Rules = [new("the exit is far away", d => d.Reach().Steps(d.Exit.Id) >= 6), new("the chapel has one door", d => d.Rooms.Single(r => r.Kind!.Name == "chapel").Doors.Count() == 1)]
        };
        bool again = false;
        for (int seed = 0; seed < 100; seed++)
        {
            Assert.True(design.TryGenerate(seed, out var d, out var report), report.ToString());
            Assert.True(d.Reach().Steps(d.Exit.Id) >= 6);
            var chapel = d.Rooms.Single(r => r.Kind!.Name == "chapel");
            Assert.Single(chapel.Doors);
            Assert.Equal((0, 3, 5), (chapel.Spot.X, chapel.Spot.Width, chapel.Spot.Depth));
            Assert.Equal(report.Attempts > 1, report.Failures.Count > 0);
            again |= report.Attempts > 1;
        }
        Assert.True(again);
    }

    [Fact]
    public void ImpossibleRulesReportWhatFailed()
    {
        var full = Assert.Throws<LevelException>(() => new DungeonDesign(12, 12) { Rooms = 20, Attempts = 30 }.Generate(1)).Report;
        Assert.Equal((30, false, "rooms"), (full.Attempts, full.Impossible, full.Failures[0].Rule));
        Assert.Contains("of 20 rooms", full.Failures[0].Detail);
        Assert.Contains("palace", Failure(new DungeonDesign(12, 12) { Kinds = [new("room", 2, 2, 3, 3), new("palace", 13, 2, 13, 2) { Min = 1 }] }).Detail);
        Assert.Equal("keys", Failure(new DungeonDesign(12, 12) { Rooms = 3, Keys = 5 }).Rule);
        Assert.Equal("two exits", Failure(new DungeonDesign(16, 16) { Rooms = 4, Rules = [new("two exits", _ => false)] }).Rule);
        // Rooms on two islands.
        Assert.Equal("corridors", Failure(new DungeonDesign(20, 8) { Rooms = 8, Kinds = [new("room", 2, 2, 3, 3)], Area = (x, _, _) => x is < 9 or > 10 }).Rule);

        Assert.False(new TownDesign(40, 40).TryGenerate(1, out _, out var small));
        Assert.True(small.Impossible);
        Assert.Equal("streets", small.Failures[0].Rule);
        Assert.False(new TownDesign(100, 60) { Kinds = [new("palace", 40, 40) { Min = 1 }] }.TryGenerate(1, out _, out var palace));
        Assert.Contains("palace", palace.Failures[0].Detail);
        Assert.False(new TownDesign(60, 60) { Squares = 50 }.TryGenerate(1, out _, out var open));
        Assert.Equal("squares", open.Failures[0].Rule);

        static LevelFailure Failure(DungeonDesign design)
        {
            Assert.False(design.TryGenerate(3, out var none, out var report));
            Assert.Null(none);
            Assert.Equal(design.Attempts, report.Attempts);
            return report.Failures[0];
        }
    }

    [Fact]
    public void ImpossibleTilesReportWhatFailed()
    {
        // Only A fits east of B and only B east of A, but none fits south of either.
        var report = Fail(new(4, 4, [new("A", "n", "x", "s", "y"), new("B", "n", "y", "s", "x")]));
        Assert.True(report.Impossible);
        Assert.Equal((1, "pieces"), (report.Attempts, report.Failures[0].Rule));
        Assert.Contains("Nothing fits the socket 'n' of A", report.Failures[0].Detail);
        Assert.Contains("Edge", Fail(new(4, 4, [new("A", "a", "a", "a", "a")]) { Edge = "b" }).Failures[0].Detail);
        // Three towers in two places.
        var towers = Fail(new(4, 1, [new("Tower", "", "t", "", "t") { Min = 3 }, new("Wall", "", "t", "", "t")]) { Where = p => p.Piece.Name == "Wall" || p.X is 1 or 2 });
        Assert.Equal((true, "counts"), (towers.Impossible, towers.Failures[0].Rule));
        Assert.Contains("Only 2 cells can hold Tower", towers.Failures[0].Detail);
        // Roads that must start on both sides of a wall.
        var apart = Fail(new(5, 1, [new("Road", "", "r", "", "r"), new("End", "", "r", "", "w") { Turns = 1 }, new("Stop", "", "w", "", "r"), new("Rock", "", "w", "", "w")])
            { Paths = ["r"], Where = p => p.X switch { 0 => p.Piece.Name == "End", 2 => p.Piece.Name == "Rock", 4 => p.Piece.Name == "Stop", _ => true } });
        Assert.Equal((true, "paths"), (apart.Impossible, apart.Failures[0].Rule));

        static LevelReport Fail(PieceDesign design)
        {
            Assert.False(design.TryGenerate(1, out _, out var report));
            return report;
        }
    }

    [Fact]
    public void ANeverEndingSearchGivesUp()
    {
        // The parity of a chessboard: no field with an odd number of cells can be filled with dominoes, but only a full search would prove it.
        var domino = new PieceDesign(7, 7, [new("Half", "d", "", "", "") { Turns = 4 }]) { Edge = "", Attempts = 3, StepsBack = 200 };
        Assert.False(domino.TryGenerate(1, out _, out var report));
        Assert.Equal((3, false), (report.Attempts, report.Impossible));
        Assert.True(new PieceDesign(6, 6, domino.Pieces) { Edge = "" }.TryGenerate(1, out _, out _));
    }

    // ---- Tiles

    [Fact]
    public void SidesWithPartsFitTheirMirrorImage()
    {
        LevelPiece[] set =
        [
            new("Field", "out", "out", "out", "out"), new("Yard", "in", "in", "in", "in"),
            new("Wall", "out", "out|in", "in", "in|out") { Turns = 4 },
            new("Corner", "out", "out", "out|in", "in|out") { Turns = 4 }, new("Notch", "in|out", "out|in", "in", "in") { Turns = 4 },
            new("Gate", "out", "out|in", "in", "in|out") { Turns = 4, Min = 1, Max = 1 }
        ];
        var design = new PieceDesign(10, 9, set) { Edge = "out", Paths = ["in", "in|out", "out|in"] };
        for (int seed = 0; seed < 200; seed++)
        {
            var castle = design.Generate(seed);
            // One closed wall: walking outside never leads into the yard.
            foreach (var p in castle.Pieces)
                if (p.X + 1 < 10 && p.Piece.Name == "Field") Assert.NotEqual("Yard", castle[p.X + 1, p.Z].Piece.Name);
            var gate = castle.Pieces.Single(p => p.Piece.Name == "Gate");
            Assert.Equal("out", gate.Socket((LevelSide)gate.Turn));
            var reach = castle.Graph().Explore(gate.Z * 10 + gate.X);
            Assert.All(castle.OnPath, p => Assert.True(reach.Reached(p.Z * 10 + p.X)));
        }
    }

    [Fact]
    public void LayersStackAndRampsTurn()
    {
        // Stairs lead from a yard to a deck on the second layer.
        var ramp = new WalkRamp(new(-1, -2), new(1, 2), 3, new(0, -.75f));   // Falls from 3 in the north to 0.
        var ground = PhysicsBox.FromBounds(new(-2, -.2f, -2), new(2, 0, 2));
        LevelPiece[] set =
        [
            new("Yard", "y", "y", "y", "y") { Up = "air", Down = "earth", Solids = [ground] },
            new("Stairs", "w", "w", "y", "w") { Up = "climb", Down = "earth", Turns = 4, Min = 1, Max = 1, Ramps = [ramp] },
            new("Block", "w", "w", "w", "w") { Up = "roof", Down = "earth", Solids = [PhysicsBox.FromBounds(new(-2, 0, -2), new(2, 3, 2))] },
            new("Air", "a", "a", "a", "a") { Down = "air", Up = "sky" },
            new("Shaft", "d", "a", "a", "a") { Down = "climb", Up = "sky", Turns = 4 },
            new("Deck", "a", "a", "a", "a") { Down = "roof", Up = "sky", Weight = .1f },
            new("Landing", "a", "a", "d", "a") { Down = "roof", Up = "sky", Turns = 4 }
        ];
        var design = new PieceDesign(6, 6, set, height: 2)
        {
            Ground = "earth", Sky = "sky", Fits = (a, b) => a == b || (a, b) is ("y", "w") or ("w", "y"),
            Where = p => p.Piece.Name != "Stairs" || p is { X: > 0 and < 5, Z: > 0 and < 5 },
            // The opening of the shaft lies above the high end of the stairs.
            Rules = [new("the stairs meet the landing", l => l.Pieces.Single(p => p.Piece.Name == "Stairs").Turn == l.Pieces.Single(p => p.Piece.Name == "Shaft").Turn)]
        };
        for (int seed = 0; seed < 20; seed++)
        {
            Assert.True(design.TryGenerate(seed, out var layout, out var report), report.ToString());
            var shell = layout.Shell(new(4, 3, 4), new(10, 0, -5));
            using var mesh = shell.BuildNavMesh(new(new(.3f, .9f, .3f), .3f));
            var stairs = layout.Pieces.Single(p => p.Piece.Name == "Stairs");
            Vector3 At(float z, float y) => PieceLayout.Center(stairs, new(4, 3, 4), new(10, 0, -5)) + stairs.Rotate(new(0, y, z));
            Assert.Equal(.8f, shell.Ramps.Single().Normal.Y, 4);
            var way = mesh.FindPath(At(1.6f, .3f), At(-2.5f, 3));
            Assert.True(way is { Complete: true }, $"Seed {seed}\n{layout}");
            Assert.Equal(3, way!.Points[^1].Y, 2);
        }
    }

    [Fact]
    public void WeightsAndNeighborsCount()
    {
        LevelPiece[] set = [new("Common", "", "", "", "") { Weight = 9 }, new("Rare", "", "", "", "")];
        int rare = new PieceDesign(40, 40, set).Generate(1).Pieces.Count(p => p.Piece.Name == "Rare");
        Assert.InRange(rare, 120, 200);
        var lonely = new PieceDesign(20, 20, set) { Neighbors = (a, _, b) => a.Piece.Name != "Rare" || b.Piece.Name != "Rare" }.Generate(1);
        foreach (var p in lonely.Pieces)
            if (p.Piece.Name == "Rare" && p.X + 1 < 20) Assert.Equal("Common", lonely[p.X + 1, p.Z].Piece.Name);
        Assert.Contains(lonely.Pieces, p => p.Piece.Name == "Rare");
        Assert.Throws<ArgumentException>(() => new PieceDesign(2, 2, [new("A", "a", "b", "b", "a")]) { Fits = (a, b) => string.CompareOrdinal(a, b) < 0 }.Generate(1));
    }

    // ---- The graph alone

    [Fact]
    public void AGraphFindsKeysAndNamesWhatStaysShut()
    {
        var graph = new LevelGraph();
        int yard = graph.AddPlace("yard"), hall = graph.AddPlace("hall"), tower = graph.AddPlace("tower", 1), vault = graph.AddPlace("vault"), moon = graph.AddPlace("moon");
        graph.Link(yard, hall);
        graph.Link(hall, tower);
        graph.Link(yard, vault, key: 1);
        var reach = graph.Explore(yard);
        Assert.Equal([yard, hall, tower, vault], reach.Order);
        Assert.Equal([1], reach.Keys);
        Assert.Equal(1, reach.Steps(vault));
        Assert.Equal(["moon"], reach.Missing);
        Assert.False(reach.Complete || reach.Reached(moon));
        graph.Link(tower, moon, key: 7);
        Assert.Equal(["moon, behind lock 7"], graph.Explore(yard).Missing);
        graph.AddKey(moon, 7);
        Assert.False(graph.Explore(yard).Complete);
        graph.AddKey(vault, 7);
        Assert.True(graph.Explore(yard).Complete);
        Assert.Throws<ArgumentOutOfRangeException>(() => graph.Link(0, 9));
    }

    [Fact]
    public void MistakesInADesignAreNamed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DungeonDesign(2, 9));
        Assert.Contains("hall", Assert.Throws<ArgumentException>(() => new DungeonDesign(9, 9) { Kinds = [new("hall", 5, 5, 4, 5)] }.Generate(1)).Message);
        Assert.Contains("more rooms", Assert.Throws<ArgumentException>(() => new DungeonDesign(9, 9) { Rooms = 1, Kinds = [new("a", 1, 1, 1, 1) { Min = 2 }] }.Generate(1)).Message);
        Assert.Contains("fewer rooms", Assert.Throws<ArgumentException>(() => new DungeonDesign(9, 9) { Rooms = 3, Kinds = [new("a", 1, 1, 1, 1) { Max = 2 }] }.Generate(1)).Message);
        Assert.Contains("MaxLot", Assert.Throws<ArgumentException>(() => new TownDesign(90, 90) { MinLot = 9, MaxLot = 12 }.Generate(1)).Message);
        Assert.Contains("turns", Assert.Throws<ArgumentException>(() => new PieceDesign(2, 2, [new("A", "", "", "", "") { Turns = 3 }]).Generate(1)).Message);
    }

    // Walls of tiles, a keep and a village on one navigation mesh, as a game would combine them.
    [Fact]
    public void EveryCastleCanBeTaken() => Parallel.For(0, 1000, seed =>
    {
        using var castle = new Castle(seed);
        Assert.Equal(2, castle.Keys.Count);
        // Behind the locks, the crown is out of reach. With all doors open, nothing is.
        Assert.False(castle.Mesh.Reaches(castle.Start, castle.Crown)[0], $"Seed {seed}");
        Assert.True(castle.Mesh.Reaches(castle.Start, castle.Keys[0])[0], $"Seed {seed}");
        Assert.True(castle.Unreachable().Count == 0, $"Seed {seed}\n{castle.Walls}\n{castle.Keep}\n{castle.Village}");
    });
}
