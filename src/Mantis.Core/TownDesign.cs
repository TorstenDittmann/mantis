using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Mantis.Core;

/// <summary>A rectangle in whole world units. X and Z are its smallest corner.</summary>
public readonly record struct TownRect(int X, int Z, int Width, int Depth)
{
    public Vector2 Center => new(X + Width / 2f, Z + Depth / 2f);
    public int Area => Width * Depth;

    /// <summary>The rectangle without a strip on each side.</summary>
    public TownRect Inset(int north, int east, int south, int west) => new(X + west, Z + north, Width - west - east, Depth - north - south);
}

/// <summary>What stands on a lot, such as a house, a church or nothing but a garden. Sizes are in whole world units.</summary>
/// <param name="MinWidth">The narrowest building along the street.</param>
/// <param name="MinDepth">The shallowest building.</param>
public sealed record LotKind(string Name, int MinWidth = 4, int MinDepth = 4)
{
    public int MaxWidth { get; init; } = int.MaxValue;
    public int MaxDepth { get; init; } = int.MaxValue;
    /// <summary>Space between the street and the building.</summary>
    public int Front { get; init; }
    /// <summary>Space on both sides. With 0, neighbors build wall to wall.</summary>
    public int Sides { get; init; } = 1;
    /// <summary>The least space behind the building.</summary>
    public int Back { get; init; } = 2;
    /// <summary>Whether there is a building at all.</summary>
    public bool Built { get; init; } = true;
    /// <summary>Height of the building in <see cref="Town.Shell"/>.</summary>
    public float Height { get; init; } = 6;
    /// <summary>How likely this kind is next to the others that fit a lot.</summary>
    public float Weight { get; init; } = 1;
    /// <summary>Every town has at least this many.</summary>
    public int Min { get; init; }
    public int Max { get; init; } = int.MaxValue;
    /// <summary>Which lots this kind may take, for example only those at a corner or on a main street. Must always answer alike.</summary>
    public Func<TownLot, bool>? Where { get; init; }

    /// <summary>The building on a lot, or null if it does not fit.</summary>
    internal TownRect? Place(TownRect lot, LevelSide front)
    {
        bool alongX = front is LevelSide.North or LevelSide.South;
        int width = (alongX ? lot.Width : lot.Depth) - 2 * Sides, depth = (alongX ? lot.Depth : lot.Width) - Front - Back;
        if (width < MinWidth || depth < MinDepth) return null;
        int side = Sides + Math.Max(0, width - MaxWidth) / 2;
        (width, depth) = (Math.Min(width, MaxWidth), Math.Min(depth, MaxDepth));
        return front switch
        {
            LevelSide.North => new(lot.X + side, lot.Z + Front, width, depth),
            LevelSide.South => new(lot.X + side, lot.Z + lot.Depth - Front - depth, width, depth),
            LevelSide.West => new(lot.X + Front, lot.Z + side, depth, width),
            _ => new(lot.X + lot.Width - Front - depth, lot.Z + side, depth, width)
        };
    }
}

/// <summary>
/// Rules for a town: streets divide it into blocks, and blocks into lots that each lie on a street.
/// <see cref="Generate"/> turns them and a seed into a <see cref="Town"/>. All lengths are whole world units.
/// </summary>
/// <param name="width">Along X.</param>
/// <param name="depth">Along Z.</param>
public sealed class TownDesign(int width, int depth)
{
    private const int Stream = 0x4C20_0000;

    public int Width { get; } = width is >= 8 and <= 4096 ? width : throw new ArgumentOutOfRangeException(nameof(width), "Expected 8 to 4096.");
    public int Depth { get; } = depth is >= 8 and <= 4096 ? depth : throw new ArgumentOutOfRangeException(nameof(depth), "Expected 8 to 4096.");

    /// <summary>How many streets are main streets. The first one leads through the whole town and out at both ends.</summary>
    public int MainStreets { get; init; } = 2;
    public int MainStreetWidth { get; init; } = 8;
    public int StreetWidth { get; init; } = 5;
    /// <summary>A street along the edge, for example inside a town wall.</summary>
    public bool Ring { get; init; }
    /// <summary>No block is narrower than this.</summary>
    public int MinBlock { get; init; } = 20;
    /// <summary>Blocks wider than this are divided by another street.</summary>
    public int MaxBlock { get; init; } = 44;
    /// <summary>Blocks that stay open as market squares. The first is the one closest to the middle.</summary>
    public int Squares { get; init; } = 1;
    /// <summary>The widths of lots along their street. The largest must be at least twice the smallest.</summary>
    public int MinLot { get; init; } = 7;
    public int MaxLot { get; init; } = 14;
    /// <summary>What stands on the lots. A lot that no kind fits stays empty.</summary>
    public IReadOnlyList<LotKind> Kinds { get; init; } = [new("house") { MaxDepth = 12 }];
    /// <summary>What the game demands of the finished town.</summary>
    public IReadOnlyList<LevelRule<Town>> Rules { get; init; } = [];
    /// <summary>How often to try before giving up.</summary>
    public int Attempts { get; init; } = 100;

    /// <summary>The same design and seed always give the same town.</summary>
    /// <exception cref="LevelException">No attempt followed the rules. The report says why.</exception>
    public Town Generate(int seed) => TryGenerate(seed, out var town, out var report) ? town : throw new LevelException(report);

    public bool TryGenerate(int seed, [NotNullWhen(true)] out Town? town, out LevelReport report)
    {
        Check();
        return LevelLog.Try(seed, Stream, Attempts, Rules, (random, log) => new TownBuilder(this, random, log).Build(), out town, out report);
    }

    private void Check()
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException(message);
        }
        Require(MainStreets >= 1 && MainStreetWidth >= 1 && StreetWidth >= 1, "MainStreets and the widths of streets must be at least 1.");
        Require(MinBlock >= 1 && MaxBlock >= MinBlock, "MinBlock must be at least 1 and MaxBlock not below it.");
        Require(MinLot >= 1 && MaxLot >= 2 * MinLot, "MinLot must be at least 1 and MaxLot at least twice that.");
        Require(Squares >= 0, "Squares must not be negative.");
        Require(Attempts >= 1, "Attempts must be at least 1.");
        foreach (var kind in Kinds)
        {
            Require(kind.MinWidth >= 1 && kind.MinDepth >= 1 && kind.MaxWidth >= kind.MinWidth && kind.MaxDepth >= kind.MinDepth,
                $"The lot kind {kind.Name} needs sizes of at least 1, with the largest not below the smallest.");
            Require(kind.Front >= 0 && kind.Sides >= 0 && kind.Back >= 0, $"The lot kind {kind.Name} needs distances of 0 or more.");
            Require(kind.Weight >= 0 && float.IsFinite(kind.Weight), $"The lot kind {kind.Name} needs a finite weight of 0 or more.");
            Require(kind.Height > 0 && float.IsFinite(kind.Height), $"The lot kind {kind.Name} needs a finite height above 0.");
            Require(kind.Min >= 0 && kind.Max >= kind.Min, $"The lot kind {kind.Name} needs a Max of at least Min.");
        }
    }
}

/// <summary>One straight street.</summary>
/// <param name="Id">The index in <see cref="Town.Streets"/>.</param>
/// <param name="Area">The paved ground. It ends where it meets a wider or earlier street.</param>
/// <param name="AlongX">It runs along X, or else along Z.</param>
public sealed record TownStreet(int Id, TownRect Area, bool AlongX, bool Main)
{
    public int Width => AlongX ? Area.Depth : Area.Width;
    /// <summary>The ends of its middle line, at the crossings with the streets that it ends at.</summary>
    public Vector2 From { get; internal set; }
    public Vector2 To { get; internal set; }
}

/// <summary>Where the middle lines of two streets meet.</summary>
public readonly record struct TownJunction(Vector2 Position, int StreetA, int StreetB);

/// <summary>A piece of land with one side on a street.</summary>
/// <param name="Id">The index in <see cref="Town.Lots"/>.</param>
/// <param name="Front">The side that faces the street.</param>
/// <param name="Corner">A second side lies on another street.</param>
public sealed record TownLot(int Id, TownRect Area, LevelSide Front, TownStreet Street, bool Corner)
{
    /// <summary>What stands here. Null when no kind fits.</summary>
    public LotKind? Kind { get; internal set; }
    /// <summary>The ground of the building.</summary>
    public TownRect? Building { get; internal set; }

    /// <summary>The middle of the front of the building, or of the lot if there is none. A good place for a door.</summary>
    public Vector2 Door => Edge(Building ?? Area, 0);
    /// <summary>A place on the street in front of the door.</summary>
    public Vector2 Step
    {
        get
        {
            var door = Door;
            var line = Edge(Area, Street.Width / 2f);
            return Front is LevelSide.North or LevelSide.South ? new(door.X, line.Y) : new(line.X, door.Y);
        }
    }

    private Vector2 Edge(TownRect r, float outside) => Front switch
    {
        LevelSide.North => new(r.X + r.Width / 2f, r.Z - outside),
        LevelSide.South => new(r.X + r.Width / 2f, r.Z + r.Depth + outside),
        LevelSide.West => new(r.X - outside, r.Z + r.Depth / 2f),
        _ => new(r.X + r.Width + outside, r.Z + r.Depth / 2f)
    };
}
