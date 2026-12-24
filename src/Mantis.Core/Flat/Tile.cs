using System.Numerics;

namespace Mantis.Core;

/// <summary>How a tile is mirrored. The diagonal swaps its axes first, then X and Y mirror it, as in Tiled.</summary>
[Flags]
public enum TileFlip : byte
{
    None = 0,
    /// <summary>Left and right swap.</summary>
    X = 1,
    /// <summary>Top and bottom swap.</summary>
    Y = 2,
    /// <summary>Mirror along the diagonal from the top left. With X this is a quarter turn clockwise.</summary>
    Diagonal = 4
}

/// <summary>One cell of a <see cref="TileLayer"/>: a tile of the map's sets and how it is mirrored. The default is an empty cell.</summary>
public readonly record struct Tile
{
    internal const int MaxId = (1 << 28) - 2;
    // One more than the id, so nothing is zero.
    private readonly int _next;

    /// <param name="id">Index over all the map's tile sets, or -1 for an empty cell.</param>
    /// <param name="flip">How the tile is mirrored.</param>
    public Tile(int id, TileFlip flip = TileFlip.None)
    {
        if (id > MaxId) throw new ArgumentOutOfRangeException(nameof(id));
        (_next, Flip) = id < 0 ? (0, TileFlip.None) : (id + 1, flip);
    }

    /// <summary>Index over all the map's tile sets, or -1 for an empty cell.</summary>
    public int Id => _next - 1;
    public TileFlip Flip { get; init; }

    /// <summary>A cell without a tile.</summary>
    public static Tile Empty => default;

    public bool IsEmpty => Id < 0;

    // Zero is empty, so a new layer needs no filling.
    internal int Packed => Id < 0 ? 0 : Id + 1 | (int)Flip << 28;
    internal static Tile Unpack(int cell) => cell == 0 ? Empty : new((cell & 0x0FFFFFFF) - 1, (TileFlip)(cell >> 28 & 7));
}

/// <summary>
/// What of a tile is solid: nothing, all of it, a ledge that only stops what falls on it, or convex pieces such as
/// slopes. Points go from (0, 0) at the tile's top left to (1, 1) at its bottom right.
/// </summary>
public sealed class TileShape
{
    private readonly TileShape?[] _flipped = new TileShape?[8];

    private TileShape(bool oneWay, params Vector2[][] parts) => (OneWay, Parts) = (oneWay, parts);

    /// <summary>The whole tile.</summary>
    public static TileShape Solid { get; } = Box(0, 0, 1, 1);
    /// <summary>A ledge along the tile's top edge. Things land on it and pass through from below and from the side.</summary>
    public static TileShape Ledge { get; } = LedgeAt(0);
    /// <summary>A slope from the bottom left corner to the top right one.</summary>
    public static TileShape RampUp { get; } = Ramp(0, 1);
    /// <summary>A slope from the top left corner to the bottom right one.</summary>
    public static TileShape RampDown { get; } = Ramp(1, 0);

    /// <summary>Whether this only stops what falls on it.</summary>
    public bool OneWay { get; }
    /// <summary>Convex pieces, or one line for a ledge.</summary>
    internal Vector2[][] Parts { get; }

    /// <summary>A ledge at a height below the tile's top, from 0 to 1.</summary>
    public static TileShape LedgeAt(float down)
    {
        if (!(down >= 0 && down <= 1)) throw new ArgumentOutOfRangeException(nameof(down));
        return new(true, [[new(0, down), new(1, down)]]);
    }

    /// <summary>Ground whose surface runs from a height at the left edge to one at the right, both from 0 at the bottom to 1 at the top.</summary>
    public static TileShape Ramp(float left, float right)
    {
        if (!(left >= 0 && left <= 1)) throw new ArgumentOutOfRangeException(nameof(left));
        if (!(right >= 0 && right <= 1)) throw new ArgumentOutOfRangeException(nameof(right));
        if (left == 0 && right == 0) throw new ArgumentException("A ramp needs a height on one side.");
        var points = new List<Vector2> { new(0, 1 - left), new(1, 1 - right) };
        if (right > 0) points.Add(new(1, 1));
        if (left > 0) points.Add(new(0, 1));
        return new(false, [[.. points]]);
    }

    /// <summary>A solid rectangle inside the tile.</summary>
    public static TileShape Box(float x, float y, float width, float height)
    {
        if (!(x >= 0 && y >= 0 && width > 0 && height > 0 && x + width <= 1 && y + height <= 1))
            throw new ArgumentOutOfRangeException(nameof(width), "The box must lie in the tile.");
        return new(false, [[new(x, y), new(x + width, y), new(x + width, y + height), new(x, y + height)]]);
    }

    /// <summary>Convex pieces with 3 to 8 points each, in either direction. Together they may be concave.</summary>
    public static TileShape Convex(params Vector2[][] parts)
    {
        ArgumentNullException.ThrowIfNull(parts);
        if (parts.Length is < 1 or > 16) throw new ArgumentException("Expected 1 to 16 pieces.", nameof(parts));
        foreach (var part in parts)
            foreach (var p in part)
                if (!(p.X >= 0 && p.Y >= 0 && p.X <= 1 && p.Y <= 1)) throw new ArgumentException("A piece must lie in the tile.", nameof(parts));
        return new(false, [.. parts.Select(p => Convex2D.Ordered(p, "a tile shape"))]);
    }

    /// <summary>The shape of a mirrored tile. A ledge stays on top, because it only stops what falls.</summary>
    public TileShape Flipped(TileFlip flip)
    {
        if (flip == TileFlip.None) return this;
        ref var made = ref _flipped[(int)flip & 7];
        if (made != null) return made;
        if (OneWay && (flip & TileFlip.Diagonal) != 0) return made = this;
        return made = new(OneWay, [.. Parts.Select(part =>
        {
            var points = part.Select(p =>
            {
                if ((flip & TileFlip.Diagonal) != 0) p = new(p.Y, p.X);
                if ((flip & TileFlip.X) != 0) p.X = 1 - p.X;
                if ((flip & TileFlip.Y) != 0) p.Y = 1 - p.Y;
                return p;
            }).ToArray();
            if (!OneWay) return Convex2D.Ordered(points, "a tile shape");
            return points[0].X < points[1].X ? points : [points[1], points[0]];
        })]);
    }
}

// Convex outlines with the solid on the right of each edge as seen on a screen with Y down, so an edge's outward
// normal is (dy, -dx).
internal static class Convex2D
{
    public const int MaxPoints = 8;

    /// <summary>Check a convex outline and put it in clockwise screen order.</summary>
    public static Vector2[] Ordered(ReadOnlySpan<Vector2> points, string what)
    {
        if (points.Length is < 3 or > MaxPoints) throw new ArgumentException($"Expected 3 to {MaxPoints} points for {what}.");
        float area = 0;
        for (int i = 0; i < points.Length; i++)
        {
            if (!Math2D.Finite(points[i])) throw new ArgumentException($"Expected finite points for {what}.");
            area += Math2D.Cross(points[i] - points[0], points[(i + 1) % points.Length] - points[0]);
        }
        var result = points.ToArray();
        if (area < 0) Array.Reverse(result);
        for (int i = 0; i < result.Length; i++)
        {
            Vector2 a = result[i], b = result[(i + 1) % result.Length], c = result[(i + 2) % result.Length];
            float turn = Math2D.Cross(b - a, c - b);
            if (!(turn > 1e-6f * (Math2D.Length(b - a) * Math2D.Length(c - b))))
                throw new ArgumentException($"The points of {what} must form a convex outline without repeated or collinear points.");
        }
        return result;
    }

    public static Vector2[] Normals(Vector2[] points)
    {
        var normals = new Vector2[points.Length];
        for (int i = 0; i < points.Length; i++) normals[i] = Normal(points[i], points[(i + 1) % points.Length]);
        return normals;
    }

    public static Vector2 Normal(Vector2 a, Vector2 b)
    {
        var d = b - a;
        float length = Math2D.Length(d);
        return new(d.Y / length, -d.X / length);
    }
}
