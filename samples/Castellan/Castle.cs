using System.Numerics;
using Mantis.Core;

namespace MantisProject;

public enum PropKind { Bed, Books, Barrels, Weapons, Chest, Bench }

/// <summary>A piece of furniture against a wall. Yaw 0 has its back to the north.</summary>
public readonly record struct Prop(PropKind Kind, Vector3 Position, float Yaw, bool Solid);

/// <summary>
/// One seed, three generators. Tiles make the curtain wall, a dungeon makes the keep inside it and a town makes the
/// village in front of the gate. They stand on one navigation mesh. North is -Z.
/// </summary>
public sealed class Castle : IDisposable
{
    public const int Columns = 13, Rows = 11, KeepColumns = 4, KeepRows = 3;
    public const float Cell = 6, WallHeight = 4.6f, WallThickness = 1.4f, Tower = 1.9f;
    private const float KeepCell = 2, HalfWidth = Columns * Cell / 2;
    public static readonly NavBody Body = new(new(.33f, .9f, .33f), .3f);
    private static readonly Vector3 Tile = new(Cell, 1, Cell), Corner = new(-HalfWidth, 0, -Rows * Cell);
    public static readonly Vector3 VillageCorner = new(-HalfWidth, 0, 9);
    public static readonly PhysicsBox Ground = PhysicsBox.FromBounds(new(-62, -1, -88), new(62, 0, 62));

    // The field lies outside and the yard inside. A wall has one on each side, so walls always meet and always close.
    private static readonly LevelPiece[] Pieces =
    [
        //           north        east         south         west
        new("field", "field", "field", "field", "field") { Weight = 1.1f },
        new("yard", "yard", "yard", "yard", "yard") { Weight = 2.6f },
        new("wall", "field", "field|yard", "yard", "yard|field") { Turns = 4, Weight = 1.2f, Solids = [Wall(-3, 3)] },
        new("turret", "field", "field|yard", "yard", "yard|field") { Turns = 4, Weight = .5f, Solids = [Wall(-3, 3), Post(Tower)] },
        new("corner", "field", "field", "field|yard", "yard|field") { Turns = 4, Weight = .4f, Solids = [Wall(-3, 0), Side(0, 3), Post(Tower)] },
        new("notch", "yard|field", "field|yard", "yard", "yard") { Turns = 4, Weight = .22f, Solids = [Wall(0, 3), Side(-3, 0), Post(Tower)] },
        new("gate", "field", "field|yard", "yard", "yard|field")
        {
            Turns = 4, Min = 1, Max = 1,
            Solids = [Box(-3, 0, -1.3f, -GateWidth / 2, WallHeight, 1.3f), Box(GateWidth / 2, 0, -1.3f, 3, WallHeight, 1.3f), Box(-GateWidth / 2, GateHeight, -.7f, GateWidth / 2, WallHeight, .7f)]
        },
    ];
    public const float GateWidth = 2.8f, GateHeight = 3;

    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) => PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));
    private static PhysicsBox Wall(float from, float to) => Box(from, 0, -WallThickness / 2, to, WallHeight, WallThickness / 2);
    private static PhysicsBox Side(float from, float to) => Box(-WallThickness / 2, 0, from, WallThickness / 2, WallHeight, to);
    private static PhysicsBox Post(float radius) => Box(-radius, 0, -radius, radius, WallHeight, radius);

    public int Seed { get; }
    public string Name { get; }
    public PieceLayout Walls { get; }
    public Dungeon Keep { get; }
    public DungeonShape KeepShape { get; }
    public LevelShell KeepShell { get; }
    /// <summary>The walls of the keep with the opening for its door.</summary>
    public IReadOnlyList<PhysicsBox> KeepWalls { get; }
    /// <summary>Solid ground below the rooms that hang over the edge of the floor below.</summary>
    public IReadOnlyList<PhysicsBox> Footings { get; }
    public Town Village { get; }
    public NavMesh Mesh { get; }
    public IReadOnlyList<Prop> Props { get; }
    /// <summary>A place for a brazier in each room, corridor and staircase of the keep.</summary>
    public IReadOnlyList<Vector3> Braziers { get; }
    public IReadOnlyList<Vector2> Trees { get; }
    /// <summary>Market stalls around the well.</summary>
    public IReadOnlyList<Vector3> Stalls { get; }
    public Vector3 Gate { get; }
    public Vector3 KeepDoor { get; }
    public Vector3 Start { get; }
    /// <summary>Where each key lies.</summary>
    public IReadOnlyList<Vector3> Keys { get; }
    public Vector3 Crown { get; }
    /// <summary>The obstacle in the mesh for each locked door, or -1.</summary>
    public int[] Locks { get; }
    /// <summary>Places outdoors that people walk to.</summary>
    public IReadOnlyList<Vector3> Errands { get; }

    public Castle(int seed)
    {
        Seed = seed;
        var random = new SeededRandom(seed, 17);
        Name = CastleName(new SeededRandom(seed, 18));
        int floors = 2 + random.Next(2), left = 4 + random.Next(2), top = 2 + random.Next(3);
        Walls = Curtain(left, top).Generate(seed);
        Keep = Halls(floors).Generate(seed);
        Village = Hamlet.Generate(seed);

        KeepShape = new() { Cell = KeepCell, WallHeight = 3, WallThickness = .4f, DoorWidth = 1.3f, DoorHeight = 2.2f, Roof = true, Origin = Corner + new Vector3(left * Cell, .2f, top * Cell) };
        KeepShell = Keep.Shell(KeepShape);
        var hall = Keep.Entrance.Spot;
        KeepDoor = KeepShape.Center(hall.X + hall.Width / 2, Keep.Depth - 1) + new Vector3(0, 0, KeepCell / 2);
        KeepWalls = Open(KeepShell.Walls, KeepDoor);
        Footings = [.. Below()];
        Gate = PieceLayout.Center(Walls.Pieces.Single(p => p.Piece.Name == "gate"), Tile, Corner);
        (Props, Braziers) = Furnish(random);
        Trees = [.. Woods(random)];
        Stalls = [.. Village.Squares.SelectMany(s => new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }.Select(c =>
            OnVillage(s.Center) + new Vector3(c.Item1 * MathF.Min(5, s.Width / 2f - 3), 0, c.Item2 * MathF.Min(4.5f, s.Depth / 2f - 3))))];

        List<PhysicsBox> solids = [Ground, .. Walls.Shell(Tile, Corner).Solids, .. KeepShell.Floors, .. KeepWalls, .. Footings];
        foreach (var lot in Village.Lots)
            if (lot.Building is { } b) solids.Add(PhysicsBox.FromBounds(VillageCorner + new Vector3(b.X, 0, b.Z), VillageCorner + new Vector3(b.X + b.Width, 5, b.Z + b.Depth)));
        foreach (var prop in Props)
            if (prop.Solid) solids.Add(Bounds(prop));
        foreach (var tree in Trees) solids.Add(PhysicsBox.FromBounds(new(tree.X - .3f, 0, tree.Y - .3f), new(tree.X + .3f, 3, tree.Y + .3f)));
        foreach (var square in Village.Squares) solids.Add(PhysicsBox.FromBounds(OnVillage(square.Center) - new Vector3(1, 0, 1), OnVillage(square.Center) + new Vector3(1, 1, 1)));
        foreach (var stall in Stalls) solids.Add(PhysicsBox.FromBounds(stall - new Vector3(1.3f, 0, .7f), stall + new Vector3(1.3f, 1, .7f)));
        Mesh = new(Body, [.. solids], KeepShell.Ramps);
        Locks = [.. Keep.Doors.Select((door, i) => door.Lock >= 0 ? Mesh.AddObstacle(KeepShell.Doors[i]) : -1)];

        Start = OnVillage(Village.Gates.MaxBy(g => g.Y)) + new Vector3(0, 0, -1);
        if (!Mesh.Nearest(Start, 3, out var start)) throw new InvalidOperationException("The road into the village is blocked.");
        Start = start;
        var keys = Keep.Places.Where(p => p.Key >= 0).OrderBy(p => p.Key);
        Keys = [.. keys.Select(Middle)];
        Crown = Middle(Keep.Exit);
        Errands = [.. Village.Lots.Where(l => l.Building != null).Select(l => OnVillage(l.Step)), .. YardCells().Select(p => p with { Y = 0 })];
    }

    public void Dispose() => Mesh.Dispose();

    /// <summary>Everything a player has to walk to that they cannot reach with all doors open. For tests.</summary>
    public IReadOnlyList<Vector3> Unreachable()
    {
        foreach (int id in Locks) if (id >= 0) Mesh.RemoveObstacle(id);
        Vector3[] goals = [.. Errands, .. Keep.Places.Select(Middle), .. Keys, Crown];
        var reached = Mesh.Reaches(Start, goals);
        return [.. goals.Where((_, i) => !reached[i])];
    }

    public Vector3 Middle(DungeonPlace place)
    {
        var (x, z) = Keep.Middle(place);
        return KeepShape.Center(x, z, place.Floor);
    }

    public static Vector3 OnVillage(Vector2 p) => VillageCorner + new Vector3(p.X, 0, p.Y);

    /// <summary>The room or corridor of the keep at a point, or null outside.</summary>
    public DungeonPlace? Inside(Vector3 p)
    {
        var local = (p - KeepShape.Origin) / KeepCell;
        int floor = (int)MathF.Floor((p.Y - KeepShape.Origin.Y + .4f) / KeepShape.FloorHeight);
        int id = Keep[(int)MathF.Floor(local.X), (int)MathF.Floor(local.Z), Math.Max(0, floor)];
        return id < 0 ? null : Keep.Places[id];
    }

    // ---- The three designs.

    private static PieceDesign Curtain(int left, int top)
    {
        bool InKeep(int x, int z) => x >= left && x < left + KeepColumns && z >= top && z < top + KeepRows;
        return new(Columns, Rows, Pieces)
        {
            Edge = "field", Paths = ["yard"],
            // The keep and the row before its door need open ground, and the gate looks south to the village.
            Where = p => x(p) ? p.Piece.Name == "yard" : p.Piece.Name != "gate" || p.Turn == 2,
            Neighbors = (a, _, b) => !(Tall(a) && Tall(b)),
            Rules =
            [
                new("the yard goes around the keep", w => YardAround(w, InKeep)),
                new("nothing stands before the gate", w =>
                {
                    var gate = w.Pieces.Single(p => p.Piece.Name == "gate");
                    return Enumerable.Range(gate.Z + 1, Rows - gate.Z - 1).All(z => w[gate.X, z].Piece.Name == "field");
                }),
                new("the field reaches every wall", FieldOutside),
                new("a castle has room", w => w.Pieces.Count(p => p.Piece.Name == "yard") is >= 24 and <= 62),
            ],
            Attempts = 400
        };
        bool x(PlacedPiece p) => InKeep(p.X, p.Z) || InKeep(p.X, p.Z - 1);
        static bool Tall(PlacedPiece p) => p.Piece.Name is "turret" or "gate";
    }

    private static bool YardAround(PieceLayout walls, Func<int, int, bool> keep)
    {
        var graph = new LevelGraph();
        foreach (var p in walls.Pieces) graph.AddPlace(p.Piece.Name);
        foreach (var p in walls.Pieces)
        {
            if (keep(p.X, p.Z)) continue;
            if (p.X + 1 < Columns && !keep(p.X + 1, p.Z) && p.Socket(LevelSide.East).Contains("yard")) graph.Link(p.Z * Columns + p.X, p.Z * Columns + p.X + 1);
            if (p.Z + 1 < Rows && !keep(p.X, p.Z + 1) && p.Socket(LevelSide.South).Contains("yard")) graph.Link(p.Z * Columns + p.X, (p.Z + 1) * Columns + p.X);
        }
        var gate = walls.Pieces.Single(p => p.Piece.Name == "gate");
        var reach = graph.Explore(gate.Z * Columns + gate.X);
        return walls.Pieces.All(p => p.Piece.Name == "field" || keep(p.X, p.Z) || reach.Reached(p.Z * Columns + p.X));
    }

    private static bool FieldOutside(PieceLayout walls)
    {
        // One more place for the land around the grid.
        var graph = new LevelGraph();
        foreach (var p in walls.Pieces) graph.AddPlace(p.Piece.Name);
        int land = graph.AddPlace("land");
        foreach (var p in walls.Pieces)
        {
            if (p.Piece.Name != "field") continue;
            int id = p.Z * Columns + p.X;
            if (p.X is 0 or Columns - 1 || p.Z is 0 or Rows - 1) graph.Link(id, land);
            if (p.X + 1 < Columns && walls[p.X + 1, p.Z].Piece.Name == "field") graph.Link(id, id + 1);
            if (p.Z + 1 < Rows && walls[p.X, p.Z + 1].Piece.Name == "field") graph.Link(id, id + Columns);
        }
        var reach = graph.Explore(land);
        return walls.Pieces.All(p => p.Piece.Name != "field" || reach.Reached(p.Z * Columns + p.X));
    }

    private static DungeonDesign Halls(int floors) => new(KeepColumns * 3, KeepRows * 3, floors)
    {
        Rooms = 4 + 3 * (floors - 1), Keys = 2, Gap = 0, Loops = .3f, Attempts = 400,
        Kinds =
        [
            new("great hall", 5, 4, 6, 4) { Role = RoomRole.Entrance, Turns = false, Where = s => s.Floor == 0 && s.Z + s.Depth == KeepRows * 3 },
            new("crown chamber", 4, 3, 5, 4) { Role = RoomRole.Exit, Where = s => s.Floor == floors - 1 },
            new("library", 3, 3, 4, 4) { Max = 2 },
            new("bedchamber", 3, 3, 4, 4),
            new("armory", 3, 3, 4, 3) { Max = 2 },
            new("storeroom", 3, 2, 4, 3) { Max = 2 },
            new("chapel", 3, 4, 3, 5) { Max = 1 }
        ],
        Rules = [new("the crown is far away", k => k.Reach().Steps(k.Exit.Id) >= 3)]
    };

    private static readonly TownDesign Hamlet = new((int)(Columns * Cell), 44)
    {
        MainStreets = 2, MainStreetWidth = 5, StreetWidth = 4, Ring = true, Squares = 1, MinBlock = 14, MaxBlock = 26, MinLot = 6, MaxLot = 12,
        Kinds =
        [
            new("house", 5, 4) { Weight = 6, MaxWidth = 9, MaxDepth = 7, Height = 3 },
            new("inn", 7, 5) { Max = 2, MaxWidth = 10, MaxDepth = 8, Height = 5.4f },
            new("church", 6, 8) { Min = 1, Max = 1, MaxWidth = 7, MaxDepth = 10, Height = 5 },
            new("garden", 3, 3) { Built = false, Weight = 1.5f }
        ]
    };

    // ---- What the generators leave to the game.

    // The dungeon has no way out. The great hall lies on the south edge, so its wall can get a door.
    private static List<PhysicsBox> Open(PhysicsBox[] walls, Vector3 door)
    {
        const float half = .9f, high = 2.4f;
        List<PhysicsBox> opened = [];
        foreach (var wall in walls)
        {
            Vector3 a = wall.Min, b = wall.Max;
            bool here = a.X < door.X && b.X > door.X && a.Z < door.Z && b.Z > door.Z && a.Y < door.Y + 1 && b.Y > door.Y + 1;
            if (!here) { opened.Add(wall); continue; }
            opened.Add(PhysicsBox.FromBounds(a, b with { X = door.X - half }));
            opened.Add(PhysicsBox.FromBounds(a with { X = door.X + half }, b));
            opened.Add(PhysicsBox.FromBounds(new(door.X - half, a.Y + high, a.Z), new(door.X + half, b.Y, b.Z)));
        }
        return opened;
    }

    private IEnumerable<PhysicsBox> Below()
    {
        for (int floor = 0; floor + 1 < Keep.Floors; floor++)
            for (int z = 0; z < Keep.Depth; z++)
                for (int x = 0; x < Keep.Width; x++)
                {
                    bool above = false;
                    for (int f = floor + 1; f < Keep.Floors; f++) above |= Keep[x, z, f] >= 0;
                    if (!above || Keep[x, z, floor] >= 0) continue;
                    var middle = KeepShape.Center(x, z, floor);
                    float foot = floor == 0 ? 0 : middle.Y - KeepShape.FloorThickness;
                    yield return PhysicsBox.FromBounds(new(middle.X - 1, foot, middle.Z - 1), new(middle.X + 1, middle.Y + KeepShape.WallHeight, middle.Z + 1));
                }
    }

    private static readonly (LevelSide Side, int X, int Z, float Yaw)[] Around =
        [(LevelSide.North, 0, -1, 0), (LevelSide.East, 1, 0, -MathF.PI / 2), (LevelSide.South, 0, 1, MathF.PI), (LevelSide.West, -1, 0, MathF.PI / 2)];

    private (List<Prop>, List<Vector3>) Furnish(SeededRandom random)
    {
        List<Prop> props = [];
        List<Vector3> braziers = [];
        foreach (var place in Keep.Places)
        {
            bool room = place.Type == DungeonPlaceType.Room, lit = false;
            var middle = Keep.Middle(place);
            for (int z = 0; z < Keep.Depth; z++)
                for (int x = 0; x < Keep.Width; x++)
                {
                    if (Keep[x, z, place.Floor] != place.Id || (x, z) == middle) continue;
                    // A cell with a door stays free, so that nothing stands in the way.
                    bool Door(int dx, int dz, LevelSide side) => Keep.Joined(x, z, place.Floor, side) && Keep[x + dx, z + dz, place.Floor] != place.Id;
                    if (Around.Any(a => Door(a.X, a.Z, a.Side)) || Vector3.Distance(KeepShape.Center(x, z, place.Floor), KeepDoor) < 2) continue;
                    var walls = Around.Where(a => Keep[x + a.X, z + a.Z, place.Floor] != place.Id).ToArray();
                    if (walls.Length == 0) continue;
                    var at = KeepShape.Center(x, z, place.Floor);
                    if (walls.Length > 1 && !lit && place.Type != DungeonPlaceType.Stairs)
                    {
                        lit = true;
                        braziers.Add(at + (new Vector3(walls[0].X, 0, walls[0].Z) + new Vector3(walls[1].X, 0, walls[1].Z)) * .5f);
                        continue;
                    }
                    if (!room || !random.Chance(.62f)) continue;
                    var (_, wx, wz, yaw) = walls[random.Next(walls.Length)];
                    PropKind? kind = place.Kind!.Name switch
                    {
                        "library" => PropKind.Books, "armory" => PropKind.Weapons, "storeroom" => PropKind.Barrels, "chapel" => PropKind.Bench,
                        "crown chamber" => PropKind.Chest, "bedchamber" => props.Count(p => p.Kind == PropKind.Bed) < 6 && random.Chance(.5f) ? PropKind.Bed : PropKind.Chest,
                        _ => random.Chance(.5f) ? PropKind.Bench : PropKind.Barrels
                    };
                    props.Add(new(kind.Value, at + new Vector3(wx, 0, wz) * .5f, yaw, true));
                }
        }
        return (props, braziers);
    }

    private static PhysicsBox Bounds(Prop prop)
    {
        bool turned = MathF.Abs(MathF.Sin(prop.Yaw)) > .5f;
        Vector3 half = turned ? new(.28f, 0, .75f) : new(.75f, 0, .28f);
        return PhysicsBox.FromBounds(prop.Position - half, prop.Position + half + new Vector3(0, 1, 0));
    }

    private IEnumerable<Vector3> YardCells() => Walls.Pieces.Where(p => p.Piece.Name == "yard").Select(p => PieceLayout.Center(p, Tile, Corner))
        .Where(p => p.X < KeepShape.Origin.X - 1 || p.X > KeepShape.Origin.X + 25 || p.Z < KeepShape.Origin.Z - 1 || p.Z > KeepShape.Origin.Z + 19);

    private IEnumerable<Vector2> Woods(SeededRandom random)
    {
        foreach (var p in Walls.Pieces)
        {
            if (p.Piece.Name != "field") continue;
            var at = PieceLayout.Center(p, Tile, Corner);
            if (at.Z > Gate.Z && MathF.Abs(at.X - Gate.X) < 7) continue;
            for (int i = random.Next(3); i > 0; i--) yield return new(at.X + 5 * (random.Value() - .5f), at.Z + 5 * (random.Value() - .5f));
        }
        foreach (var lot in Village.Lots)
        {
            if (lot.Building != null) continue;
            var middle = OnVillage(lot.Area.Center);
            yield return new(middle.X + random.Value() * 2 - 1, middle.Z + random.Value() * 2 - 1);
        }
    }

    public Vector3 PieceAt(PlacedPiece p) => PieceLayout.Center(p, Tile, Corner);

    private static string CastleName(SeededRandom random)
    {
        string[] first = ["Raven", "Black", "Grim", "Winter", "Ash", "Wolf", "Iron", "Thorn", "Falcon", "Stone", "Silver", "Elder", "Storm", "Oak", "Red", "Kings", "Moon", "Bram", "Dun", "Hollow"];
        string[] last = ["hold", "keep", "crag", "mere", "watch", "gate", "fell", "moor", "barrow", "helm", "stead", "ford", "march", "burgh", "rook", "vale"];
        return first[random.Next(first.Length)] + last[random.Next(last.Length)];
    }
}
