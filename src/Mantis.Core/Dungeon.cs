using System.Text;

namespace Mantis.Core;

/// <summary>Rooms, corridors, stairs, doors and keys on a grid of cells. Made by <see cref="DungeonDesign.Generate"/>.</summary>
public sealed class Dungeon
{
    private readonly int[] _cells;
    private readonly HashSet<(int Cell, LevelSide Side)> _open = [];

    internal Dungeon(DungeonDesign design, int[] cells) => (Design, _cells) = (design, cells);

    public DungeonDesign Design { get; }
    public int Width => Design.Width;
    public int Depth => Design.Depth;
    public int Floors => Design.Floors;
    /// <summary>Rooms first, then stairs, then corridors.</summary>
    public IReadOnlyList<DungeonPlace> Places { get; internal set; } = [];
    public IEnumerable<DungeonPlace> Rooms => Places.Where(p => p.Type == DungeonPlaceType.Room);
    public IReadOnlyList<DungeonDoor> Doors { get; private set; } = [];
    public DungeonPlace Entrance { get; internal set; } = null!;
    public DungeonPlace Exit { get; internal set; } = null!;

    /// <summary>The number of the place that a cell belongs to, or -1 for solid ground and cells outside the grid.</summary>
    public int this[int x, int z, int floor = 0] => (uint)x < (uint)Width && (uint)z < (uint)Depth && (uint)floor < (uint)Floors ? _cells[Index(x, z, floor)] : -1;

    private int Index(int x, int z, int floor) => (floor * Depth + z) * Width + x;

    internal void SetDoors(DungeonDoor[] doors)
    {
        Doors = doors;
        _open.Clear();
        foreach (var door in doors) _open.Add((Index(door.X, door.Z, door.Floor), door.Side));
    }

    /// <summary>Whether nothing but a door separates a cell from its neighbor: both belong to one place, or there is a door between them.</summary>
    public bool Joined(int x, int z, int floor, LevelSide side)
    {
        if (side is LevelSide.North) return Joined(x, z - 1, floor, LevelSide.South);
        if (side is LevelSide.West) return Joined(x - 1, z, floor, LevelSide.East);
        if (side is not (LevelSide.East or LevelSide.South)) throw new ArgumentOutOfRangeException(nameof(side), "Expected a side of the floor plan.");
        int a = this[x, z, floor], b = side == LevelSide.East ? this[x + 1, z, floor] : this[x, z + 1, floor];
        if (a < 0 || b < 0) return false;
        if (a != b) return _open.Contains((Index(x, z, floor), side));
        // The space below the top of the stairs is closed.
        var place = Places[a];
        return place.Type != DungeonPlaceType.Stairs || floor != place.Floor ||
            StairStep(place, x, z) <= Design.StairLength && (side == LevelSide.East ? StairStep(place, x + 1, z) : StairStep(place, x, z + 1)) <= Design.StairLength;
    }

    /// <summary>0 at the foot of the stairs, then the cells that they rise over, and one more at the top.</summary>
    internal static int StairStep(DungeonPlace stairs, int x, int z) => stairs.Rise switch
    {
        LevelSide.East => x - stairs.Spot.X,
        LevelSide.West => stairs.Spot.X + stairs.Spot.Width - 1 - x,
        LevelSide.South => z - stairs.Spot.Z,
        _ => stairs.Spot.Z + stairs.Spot.Depth - 1 - z
    };

    internal static (int X, int Z) StairCell(DungeonPlace stairs, int step) => stairs.Rise switch
    {
        LevelSide.East => (stairs.Spot.X + step, stairs.Spot.Z),
        LevelSide.West => (stairs.Spot.X + stairs.Spot.Width - 1 - step, stairs.Spot.Z),
        LevelSide.South => (stairs.Spot.X, stairs.Spot.Z + step),
        _ => (stairs.Spot.X, stairs.Spot.Z + stairs.Spot.Depth - 1 - step)
    };

    /// <summary>The direction in which stairs rise.</summary>
    public LevelSide Rise(DungeonPlace stairs) =>
        stairs.Type == DungeonPlaceType.Stairs ? stairs.Rise : throw new ArgumentException("Expected stairs.", nameof(stairs));

    /// <summary>The places, doors and keys as a graph. The numbers are those of <see cref="Places"/>.</summary>
    public LevelGraph Graph()
    {
        var graph = new LevelGraph();
        foreach (var place in Places)
        {
            graph.AddPlace(place.ToString());
            if (place.Key >= 0) graph.AddKey(place.Id, place.Key);
        }
        foreach (var door in Doors) graph.Link(door.A, door.B, door.Lock);
        return graph;
    }

    /// <summary>Walk from the entrance, picking up keys. Complete for every generated dungeon.</summary>
    public LevelReach Reach() => Graph().Explore(Entrance.Id);

    /// <summary>A cell of the place where a character can stand: near the middle of a room, or at the foot of the stairs.</summary>
    public (int X, int Z) Middle(DungeonPlace place)
    {
        if (place.Type == DungeonPlaceType.Stairs) return StairCell(place, 0);
        var s = place.Spot;
        var middle = (X: s.X + s.Width / 2, Z: s.Z + s.Depth / 2);
        if (place.Type == DungeonPlaceType.Room) return middle;
        var best = (X: -1, Z: -1, Distance: int.MaxValue);
        for (int z = s.Z; z < s.Z + s.Depth; z++)
            for (int x = s.X; x < s.X + s.Width; x++)
            {
                int distance = Math.Abs(x - middle.X) + Math.Abs(z - middle.Z);
                if (this[x, z, s.Floor] == place.Id && distance < best.Distance) best = (x, z, distance);
            }
        return (best.X, best.Z);
    }

    /// <summary>Floors, walls with doorways, and ramps for the stairs. The goals are the entrance and then all other places.</summary>
    public LevelShell Shell(DungeonShape shape) => DungeonShell.Build(this, shape ?? throw new ArgumentNullException(nameof(shape)));

    /// <summary>
    /// A map for logs and tests, one floor after the other. Rooms are dots with their number, corridors are commas, stairs
    /// are carets, doors are plus signs and locked doors show the number of their key.
    /// </summary>
    public override string ToString()
    {
        var text = new StringBuilder();
        for (int floor = 0; floor < Floors; floor++)
        {
            if (Floors > 1) text.Append($"Floor {floor}\n");
            var lines = new char[Depth * 2 + 1][];
            for (int i = 0; i < lines.Length; i++) lines[i] = [.. Enumerable.Repeat(' ', Width * 2 + 1)];
            for (int z = 0; z < Depth; z++)
                for (int x = 0; x < Width; x++)
                {
                    int id = this[x, z, floor];
                    if (id < 0) continue;
                    lines[z * 2 + 1][x * 2 + 1] = Places[id].Type switch { DungeonPlaceType.Room => '.', DungeonPlaceType.Stairs => '^', _ => ',' };
                    for (int c = 0; c < 9; c++)
                    {
                        if (c == 4) continue;
                        int dx = c % 3 - 1, dz = c / 3 - 1;
                        bool open = dx != 0 && dz != 0
                            ? this[x + dx, z, floor] == id && this[x, z + dz, floor] == id && this[x + dx, z + dz, floor] == id
                            : this[x + dx, z + dz, floor] == id && Joined(x, z, floor, dx > 0 ? LevelSide.East : dx < 0 ? LevelSide.West : dz > 0 ? LevelSide.South : LevelSide.North);
                        if (!open) lines[z * 2 + 1 + dz][x * 2 + 1 + dx] = '#';
                    }
                }
            foreach (var door in Doors)
                if (door.Floor == floor)
                    lines[door.Z * 2 + (door.Side == LevelSide.South ? 2 : 1)][door.X * 2 + (door.Side == LevelSide.East ? 2 : 1)] =
                        door.Lock < 0 ? '+' : (char)('0' + door.Lock % 10);
            foreach (var place in Places)
            {
                if (place.Floor != floor || place.Type != DungeonPlaceType.Room) continue;
                var (x, z) = Middle(place);
                string label = place == Entrance ? "IN" : place == Exit ? "OUT" : place.Key >= 0 ? "K" + place.Key : place.Id.ToString();
                int start = Math.Max(place.Spot.X * 2 + 1, Math.Min(x * 2 + 1, (place.Spot.X + place.Spot.Width) * 2 - label.Length));
                for (int i = 0; i < label.Length && i < place.Spot.Width * 2 - 1; i++) lines[z * 2 + 1][start + i] = label[i];
            }
            foreach (var line in lines) text.Append(new string(line).TrimEnd()).Append('\n');
        }
        return text.ToString();
    }
}
