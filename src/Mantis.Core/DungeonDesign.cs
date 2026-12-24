using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Mantis.Core;

public enum RoomRole : byte { None, Entrance, Exit }

/// <summary>A rectangle of cells on one floor of a dungeon. X and Z are its smallest cell.</summary>
public readonly record struct RoomSpot(int X, int Z, int Width, int Depth, int Floor);

/// <summary>A kind of room, with its size in cells.</summary>
public sealed record RoomKind(string Name, int MinWidth, int MinDepth, int MaxWidth, int MaxDepth)
{
    /// <summary>How likely this kind is next to the others, once every kind has its <see cref="Min"/>.</summary>
    public float Weight { get; init; } = 1;
    /// <summary>Every dungeon has at least this many.</summary>
    public int Min { get; init; }
    public int Max { get; init; } = int.MaxValue;
    /// <summary>The player starts in the entrance and leaves through the exit. Such a kind stands exactly once in a dungeon.</summary>
    public RoomRole Role { get; init; }
    /// <summary>Whether the width and depth may be swapped.</summary>
    public bool Turns { get; init; } = true;
    /// <summary>Where such a room may stand, for example only upstairs or at the edge. Must always answer alike.</summary>
    public Func<RoomSpot, bool>? Where { get; init; }

    internal int Least => Role == RoomRole.None ? Min : 1;
    internal int Most => Role == RoomRole.None ? Max : 1;
}

/// <summary>
/// Rules for rooms joined by corridors, on one or more floors with stairs between them. <see cref="Generate"/> turns
/// them and a seed into a <see cref="Dungeon"/>. Everything counts in cells.
/// </summary>
/// <param name="width">Cells along X, on every floor.</param>
/// <param name="depth">Cells along Z.</param>
public sealed class DungeonDesign(int width, int depth, int floors = 1)
{
    private const int Stream = 0x4C10_0000;

    public int Width { get; } = width is >= 3 and <= 512 ? width : throw new ArgumentOutOfRangeException(nameof(width), "Expected 3 to 512 cells.");
    public int Depth { get; } = depth is >= 3 and <= 512 ? depth : throw new ArgumentOutOfRangeException(nameof(depth), "Expected 3 to 512 cells.");
    public int Floors { get; } = floors is >= 1 and <= 32 ? floors : throw new ArgumentOutOfRangeException(nameof(floors), "Expected 1 to 32 floors.");

    /// <summary>How many rooms there are on all floors together, not counting stairs.</summary>
    public int Rooms { get; init; } = 10;
    public IReadOnlyList<RoomKind> Kinds { get; init; } = [new("room", 3, 3, 7, 6)];
    /// <summary>Cells that stay free between two rooms. With 0 they may share a wall, and a door in it.</summary>
    public int Gap { get; init; } = 1;
    /// <summary>
    /// Corridors beyond those that are needed to join all rooms, as a share of the rooms. They give the player a second way.
    /// Fewer are built where there is no space.
    /// </summary>
    public float Loops { get; init; } = .2f;
    /// <summary>Locked doors that follow each other. The last lock is on the exit, and each key lies behind the lock before it.</summary>
    public int Keys { get; init; }
    /// <summary>Stairs between each floor and the next.</summary>
    public int Stairs { get; init; } = 1;
    /// <summary>Cells that a flight of stairs rises over. It takes one more at the foot and one at the top.</summary>
    public int StairLength { get; init; } = 2;
    /// <summary>Which cells may be used (x, z, floor), to give the dungeon an outline. Null allows all.</summary>
    public Func<int, int, int, bool>? Area { get; init; }
    /// <summary>What the game demands of the finished dungeon.</summary>
    public IReadOnlyList<LevelRule<Dungeon>> Rules { get; init; } = [];
    /// <summary>How often to try before giving up.</summary>
    public int Attempts { get; init; } = 100;

    /// <summary>The same design and seed always give the same dungeon.</summary>
    /// <exception cref="LevelException">No attempt followed the rules. The report says why.</exception>
    public Dungeon Generate(int seed) => TryGenerate(seed, out var dungeon, out var report) ? dungeon : throw new LevelException(report);

    public bool TryGenerate(int seed, [NotNullWhen(true)] out Dungeon? dungeon, out LevelReport report)
    {
        Check();
        return LevelLog.Try(seed, Stream, Attempts, Rules, (random, log) => new DungeonBuilder(this, random, log).Build(), out dungeon, out report);
    }

    private void Check()
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException(message);
        }
        Require(Rooms >= 1, "Rooms must be at least 1.");
        Require(Gap >= 0, "Gap must not be negative.");
        Require(Loops >= 0 && float.IsFinite(Loops), "Loops must be a finite number of 0 or more.");
        Require(Keys is >= 0 and < 64, "Keys must be from 0 to 63.");
        Require(Stairs >= 1 && StairLength >= 1, "Stairs and StairLength must be at least 1.");
        Require(Attempts >= 1, "Attempts must be at least 1.");
        Require(Kinds.Count > 0, "Kinds must not be empty.");
        foreach (var kind in Kinds)
        {
            Require(kind.MinWidth >= 1 && kind.MinDepth >= 1 && kind.MaxWidth >= kind.MinWidth && kind.MaxDepth >= kind.MinDepth,
                $"The room kind {kind.Name} needs sizes of at least 1, with the largest not below the smallest.");
            Require(kind.Weight >= 0 && float.IsFinite(kind.Weight), $"The room kind {kind.Name} needs a finite weight of 0 or more.");
            Require(kind.Min >= 0 && kind.Max >= kind.Min, $"The room kind {kind.Name} needs a Max of at least Min.");
        }
        foreach (var role in (ReadOnlySpan<RoomRole>)[RoomRole.Entrance, RoomRole.Exit])
            Require(Kinds.Count(k => k.Role == role) <= 1, $"Only one room kind can have the role {role}.");
        Require(Kinds.Sum(k => (long)k.Least) <= Rooms, "The kinds need more rooms than Rooms allows.");
        Require(Kinds.Any(k => k.Most == int.MaxValue && k.Weight > 0) || Kinds.Sum(k => k.Weight > 0 ? (long)k.Most : k.Least) >= Rooms,
            "The kinds allow fewer rooms than Rooms asks for.");
    }
}

public enum DungeonPlaceType : byte { Room, Corridor, Stairs }

/// <summary>A room, a flight of stairs, or corridors that are joined on the same floor.</summary>
public sealed class DungeonPlace
{
    private readonly Dungeon _dungeon;
    internal readonly LevelSide Rise;

    internal DungeonPlace(Dungeon dungeon, int id, DungeonPlaceType type, RoomKind? kind, RoomSpot spot, int cells, LevelSide rise) =>
        (_dungeon, Id, Type, Kind, Spot, Cells, Rise) = (dungeon, id, type, kind, spot, cells, rise);

    /// <summary>The index in <see cref="Dungeon.Places"/>.</summary>
    public int Id { get; }
    public DungeonPlaceType Type { get; }
    /// <summary>The kind of a room. Null for stairs and corridors.</summary>
    public RoomKind? Kind { get; }
    /// <summary>The cells of a room. For a corridor, the rectangle around all of its cells. Stairs lie on this floor and the one above.</summary>
    public RoomSpot Spot { get; }
    public int Floor => Spot.Floor;
    public int Cells { get; }
    /// <summary>The key that lies here, or -1.</summary>
    public int Key { get; internal set; } = -1;
    public IEnumerable<DungeonDoor> Doors => _dungeon.Doors.Where(d => d.A == Id || d.B == Id);

    public override string ToString() => $"{Kind?.Name ?? (Type == DungeonPlaceType.Stairs ? "stairs" : "corridor")} at {Spot.X}, {Spot.Z}" + (Floor > 0 ? $" on floor {Floor}" : "");
}

/// <summary>An opening between two places.</summary>
/// <param name="Side">East or South: the side of the cell X, Z that the door is on.</param>
/// <param name="A">The place of the cell X, Z.</param>
/// <param name="B">The place on the other side.</param>
/// <param name="Lock">The key that opens it, or -1.</param>
public readonly record struct DungeonDoor(int X, int Z, int Floor, LevelSide Side, int A, int B, int Lock);

/// <summary>How a <see cref="Dungeon"/> becomes boxes, in world units.</summary>
public sealed record DungeonShape
{
    public float Cell { get; init; } = 2;
    public float WallHeight { get; init; } = 3;
    public float WallThickness { get; init; } = .3f;
    /// <summary>Floors lie below the cells. The next floor is <see cref="WallHeight"/> and this higher.</summary>
    public float FloorThickness { get; init; } = .3f;
    public float DoorWidth { get; init; } = 1.2f;
    public float DoorHeight { get; init; } = 2.2f;
    /// <summary>Close the top of every room. Without it a camera can look in from above.</summary>
    public bool Roof { get; init; }
    /// <summary>The world position of the corner of cell 0, 0 on the ground floor.</summary>
    public Vector3 Origin { get; init; }

    public float FloorHeight => WallHeight + FloorThickness;
    /// <summary>The middle of a cell, at the height of its floor.</summary>
    public Vector3 Center(int x, int z, int floor = 0) => Origin + new Vector3((x + .5f) * Cell, floor * FloorHeight, (z + .5f) * Cell);
}
