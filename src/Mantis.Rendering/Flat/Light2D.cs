using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>A lamp in a <see cref="Canvas2D"/>. Colors are display colors, and 1 shows art as it was drawn.</summary>
public record struct Light2D(Vector2 Position, float Radius, Vector3 Color)
{
    public float Energy { get; set; } = 1;
    /// <summary>How the light fades to its radius. 1 is even, higher values keep it near the lamp.</summary>
    public float Falloff { get; set; } = 1;
    /// <summary>Whether solid tiles and outlines stop it. See <see cref="Canvas2D.CastShadows(TileCollider, Vector2)"/>.</summary>
    public bool Shadows { get; set; } = true;
    /// <summary>The size of the lamp in pixels. Edges of shadows are softer the larger it is. 0 is sharp.</summary>
    public float Size { get; set; } = 3;
    /// <summary>How many pixels the light reaches into a solid, so walls and floors show their front.</summary>
    public float Reach { get; set; } = 10;
    /// <summary>The way a spot points. Zero shines all around.</summary>
    public Vector2 Direction { get; set; }
    /// <summary>The full angle of a spot in degrees.</summary>
    public float Cone { get; set; } = 60;
    /// <summary>The number of brightness steps, dithered between them, for a hand-drawn look. 0 is smooth.</summary>
    public int Steps { get; set; }
}

// For each lamp the distance to the nearest edge in every direction. Directions count around a diamond instead of a
// circle, which needs no trigonometry in the shader.
internal sealed class ShadowMap2D
{
    public const int Columns = 1024, Rows = 128;
    // Four columns per texel.
    public const int Width = Columns / 4;
    private static readonly Vector2[] Ways = [.. Enumerable.Range(0, Columns).Select(i => WayOf((i + .5f) * 4 / Columns))];
    private readonly float[] _near = new float[Columns];
    private readonly Half[] _texels = new Half[Columns * Rows];

    public ReadOnlySpan<Half> Texels => _texels.AsSpan(0, Count * Columns);
    public int Count { get; private set; }

    public void Clear() => Count = 0;

    // 0 is right, 1 down, 2 left, 3 up, with Y down.
    private static float Turn(Vector2 v)
    {
        float sum = MathF.Abs(v.X) + MathF.Abs(v.Y);
        if (sum == 0) return 0;
        float x = v.X / sum;
        float turn = v.Y >= 0 ? 1 - x : 3 + x;
        return turn >= 4 ? 0 : turn;
    }

    private static Vector2 WayOf(float turn)
    {
        Vector2 v = turn < 2 ? new(1 - turn, 1 - MathF.Abs(1 - turn)) : new(turn - 3, MathF.Abs(turn - 3) - 1);
        return Vector2.Normalize(v);
    }

    /// <summary>Start a lamp and get its row, or -1 when the map is full.</summary>
    public int Begin()
    {
        if (Count == Rows) return -1;
        Array.Fill(_near, 1);
        return Count;
    }

    public void Add(Vector2 a, Vector2 b, float radius)
    {
        // a and b come from the lamp. Only edges that face it count.
        float facing = a.Y * b.X - a.X * b.Y;
        if (facing <= 1e-4f)
        {
            if (facing >= -1e-4f) return;
            (a, b) = (b, a);
        }
        var e = b - a;
        // The nearest point of the edge.
        float t = Math.Clamp(-Vector2.Dot(a, e) / Vector2.Dot(e, e), 0, 1);
        if ((a + e * t).LengthSquared() >= radius * radius) return;
        // Now a comes after b on the way around.
        float from = Turn(b) * Columns / 4 - .5f, to = Turn(a) * Columns / 4 - .5f;
        if (to < from) to += Columns;
        float numerator = a.X * e.Y - a.Y * e.X;
        for (int i = (int)MathF.Ceiling(from); i <= to; i++)
        {
            int column = i % Columns;
            if (column < 0) column += Columns;
            var way = Ways[column];
            float distance = numerator / (way.X * e.Y - way.Y * e.X) / radius;
            if (distance > 0 && distance < _near[column]) _near[column] = distance;
        }
    }

    public void End()
    {
        for (int i = 0; i < Columns; i++) _texels[Count * Columns + i] = (Half)_near[i];
        Count++;
    }
}
