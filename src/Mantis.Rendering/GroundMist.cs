using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Where mist lies: the height of its surface on a square grid and how much of it there is. Mist fills the land below
/// its surface like slow water, so it pools in hollows and leaves ridges free. Make one map for a level and keep it.
/// <see cref="MistLayer"/> says how the mist looks at one moment.
/// </summary>
public sealed class GroundMist
{
    /// <summary>Most points along one side of the grid.</summary>
    public const int MaxSide = 1024;

    /// <summary>Points along one side, an even number.</summary>
    public int Side { get; }
    /// <summary>World units between two points.</summary>
    public float Spacing { get; }
    /// <summary>Position of the first point on X and Z.</summary>
    public Vector2 Corner { get; }
    /// <summary>Height of the surface in X and the amount in [0, 1] in Y, row by row along X.</summary>
    public ReadOnlySpan<Vector2> Points => _points;
    private readonly Vector2[] _points;

    /// <summary>Ask a function for the height of the surface and the amount of mist at every point of the grid.</summary>
    public GroundMist(Vector2 corner, float spacing, int side, Func<Vector2, (float Surface, float Amount)> at)
    {
        ArgumentNullException.ThrowIfNull(at);
        if (!float.IsFinite(corner.X) || !float.IsFinite(corner.Y)) throw new ArgumentOutOfRangeException(nameof(corner), "Expected a finite corner.");
        if (!(spacing is > 0 and <= 10000)) throw new ArgumentOutOfRangeException(nameof(spacing), "Expected a spacing in (0, 10000].");
        if (side is < 2 or > MaxSide || side % 2 != 0) throw new ArgumentOutOfRangeException(nameof(side), $"Expected an even number of points in [2, {MaxSide}].");
        (Corner, Spacing, Side) = (corner, spacing, side);
        _points = new Vector2[side * side];
        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                var (surface, amount) = at(corner + new Vector2(x, z) * spacing);
                if (!float.IsFinite(surface) || !float.IsFinite(amount)) throw new ArgumentException("Expected a finite mist surface and amount.", nameof(at));
                _points[z * side + x] = new(surface, Math.Clamp(amount, 0, 1));
            }
    }

    /// <summary>
    /// Mist over land. Its surface follows the land averaged over <paramref name="reach"/> units, so hollows narrower
    /// than that fill and ridges stay free. It stands <paramref name="depth"/> units above that average.
    /// </summary>
    public static GroundMist Over(Func<float, float, float> height, Vector2 corner, float spacing, int side, float reach, float depth)
    {
        ArgumentNullException.ThrowIfNull(height);
        if (!(reach is >= 0 and <= 100000)) throw new ArgumentOutOfRangeException(nameof(reach), "Expected a reach in [0, 100000].");
        if (!float.IsFinite(depth)) throw new ArgumentOutOfRangeException(nameof(depth), "Expected a finite depth.");
        var land = new GroundMist(corner, spacing, side, p => (height(p.X, p.Y), 1));
        // Two passes of a running mean along each axis come close to a round bell.
        int r = (int)MathF.Min(MathF.Round(reach / spacing / 2), side - 1);
        var points = land._points;
        if (r > 0)
        {
            // Over always sets the amount to one. Use that channel for the horizontal means
            // until both passes finish, and keep one running sum per column for the vertical ones.
            Span<double> sums = stackalloc double[side];
            Mean(points, side, r, sums);
            Mean(points, side, r, sums);
        }
        for (int i = 0; i < points.Length; i++) points[i] = new(points[i].X + depth, 1);
        return land;
    }

    private static void Mean(Vector2[] points, int side, int r, Span<double> sums)
    {
        double width = 2 * r + 1;
        for (int start = 0; start < points.Length; start += side)
        {
            var row = points.AsSpan(start, side);
            double sum = 0;
            for (int x = -r; x <= r; x++) sum += row[Math.Max(x, 0)].X;
            for (int x = 0; x < row.Length; x++)
            {
                row[x].Y = (float)(sum / width);
                sum += row[Math.Min(x + r + 1, side - 1)].X - row[Math.Max(x - r, 0)].X;
            }
        }
        sums.Clear();
        for (int y = -r; y <= r; y++)
        {
            int start = Math.Max(y, 0) * side;
            for (int x = 0; x < side; x++) sums[x] += points[start + x].Y;
        }
        for (int y = 0; y < side; y++)
        {
            int add = Math.Min(y + r + 1, side - 1) * side, remove = Math.Max(y - r, 0) * side;
            for (int x = 0; x < side; x++)
            {
                points[y * side + x].X = (float)(sums[x] / width);
                sums[x] += points[add + x].Y - points[remove + x].Y;
            }
        }
    }

    /// <summary>Height of the surface and amount at a point, as the shaders read them. Outside the grid there is no mist.</summary>
    public (float Surface, float Amount) At(float x, float z)
    {
        var at = (new Vector2(x, z) - Corner) / Spacing;
        if (!(at.X >= 0 && at.Y >= 0 && at.X < Side - 1 && at.Y < Side - 1)) return (0, 0);
        int i = (int)at.X, k = (int)at.Y;
        Vector2 a = _points[k * Side + i], b = _points[k * Side + i + 1], c = _points[(k + 1) * Side + i], d = _points[(k + 1) * Side + i + 1];
        var p = Vector2.Lerp(Vector2.Lerp(a, b, at.X - i), Vector2.Lerp(c, d, at.X - i), at.Y - k);
        return (p.X, p.Y);
    }
}

/// <summary>A body that parts the mist: a line on X and Z from where it is to where it has been, and how far around it the mist gives way.</summary>
public readonly record struct MistWake(Vector2 Now, Vector2 Before, float Radius)
{
    /// <summary>Share of the mist that is gone in the middle, in [0, 1].</summary>
    public float Strength { get; init; } = .85f;
}

/// <summary>
/// Mist on the ground for <see cref="Atmosphere.Mist"/>. Sunlight and moonlight fall through it in shafts, and lamps
/// glow in it. Everything follows from these settings, so a seek shows the same mist.
/// </summary>
public sealed record MistLayer(GroundMist Ground)
{
    /// <summary>Bodies that can part the mist in one frame.</summary>
    public const int MaxWakes = 6;

    /// <summary>Extinction per unit deep inside the mist.</summary>
    public float Density { get; init; } = .12f;
    /// <summary>Units added to the height of the surface everywhere, so mist can rise and sink.</summary>
    public float Rise { get; init; }
    /// <summary>Distance below the surface over which the density grows to its full value.</summary>
    public float Softness { get; init; } = 2.5f;
    /// <summary>How uneven it is, from 0 for an even sheet to 1 for banks and wisps with clear air between them.</summary>
    public float Billows { get; init; } = .7f;
    /// <summary>Width of the largest billows.</summary>
    public float FeatureSize { get; init; } = 14;
    /// <summary>How far the billows have moved on X and Z. Add up the wind, so that a change of wind does not move them at once.</summary>
    public Vector2 Travel { get; init; }
    /// <summary>Time that makes the billows change their shape, in feature sizes that pass through them from below.</summary>
    public float Churn { get; init; }
    /// <summary>Up to <see cref="MaxWakes"/> bodies that part it.</summary>
    public MistWake[] Wakes { get; init; } = [];

    /// <summary>Extinction at a point without billows and wakes.</summary>
    public float DensityAt(Vector3 point)
    {
        var (surface, amount) = Ground.At(point.X, point.Z);
        return Density * amount * WeatherShelter.SmoothStep(0, MathF.Max(Softness, 1e-3f), surface + Rise - point.Y);
    }

    internal void Validate()
    {
        ArgumentNullException.ThrowIfNull(Ground);
        ArgumentNullException.ThrowIfNull(Wakes);
        if (!(Density is >= 0 and <= 10)) throw new ArgumentOutOfRangeException(nameof(Density), "Expected a mist density in [0, 10] per unit.");
        if (!float.IsFinite(Rise)) throw new ArgumentOutOfRangeException(nameof(Rise), "Expected a finite rise.");
        if (!(Softness is >= 0 and <= 10000)) throw new ArgumentOutOfRangeException(nameof(Softness), "Expected a softness in [0, 10000].");
        if (!(Billows is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(Billows), "Expected billows in [0, 1].");
        if (!(FeatureSize is > 0 and <= 100000)) throw new ArgumentOutOfRangeException(nameof(FeatureSize), "Expected a positive feature size.");
        if (!float.IsFinite(Travel.X) || !float.IsFinite(Travel.Y) || !float.IsFinite(Churn)) throw new ArgumentOutOfRangeException(nameof(Travel), "Expected a finite travel and churn.");
        if (Wakes.Length > MaxWakes) throw new ArgumentException($"A mist layer accepts at most {MaxWakes} wakes.", nameof(Wakes));
        foreach (var w in Wakes)
            if (!float.IsFinite(w.Now.X + w.Now.Y + w.Before.X + w.Before.Y) || !(w.Radius is > 0 and <= 10000) || !(w.Strength is >= 0 and <= 1))
                throw new ArgumentException("Expected a finite wake with a positive radius and a strength in [0, 1].", nameof(Wakes));
    }
}
