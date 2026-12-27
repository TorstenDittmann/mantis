using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Water that runs down a riverbed made with <see cref="TerrainPath"/>. The surface follows the banks of the path and
/// the bed's shape gives the width. The current is fastest in the middle and on steep stretches, and flows around
/// rocks.
/// </summary>
public sealed class River
{
    private const int CellSize = 8;
    // A rock bends the current this many radii away.
    private const float RockReach = 5;
    // By TerrainPath.Key.
    private readonly Dictionary<ulong, int[]> _cells = new(PairHash.Shared);
    private readonly Vector3[] _rocks;
    private readonly double _meanSlope;
    // How much of the bed's width the water fills.
    private readonly float _full;

    /// <param name="path">The riverbed. It needs a depth and should never rise from the first point to the last.</param>
    /// <param name="speed">Speed in the middle where the river has its mean slope, in world units per second.</param>
    /// <param name="freeboard">How far the surface lies below the banks.</param>
    /// <param name="rocks">Rocks that stand in the current: X, Z and radius.</param>
    public River(TerrainPath path, float speed, float freeboard = .3f, ReadOnlySpan<Vector3> rocks = default)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (!(path.Depth > 0) || !(path.Narrowest > 0)) throw new ArgumentException("A riverbed needs a depth, and a width everywhere.", nameof(path));
        if (!(speed >= 0) || !float.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (!(freeboard >= 0) || !(freeboard < path.Depth)) throw new ArgumentOutOfRangeException(nameof(freeboard), "Expected less than the depth of the bed.");
        (Path, Speed, Freeboard) = (path, speed, freeboard);
        _full = MathF.Sqrt(1 - freeboard / path.Depth);
        HalfWidth = path.Width / 2 * _full;
        _meanSlope = Math.Max(0, (double)path.Points[0].Y - path.Points[^1].Y) / path.Length;
        _rocks = rocks.ToArray();
        var cells = new Dictionary<(int, int), List<int>>();
        for (int i = 0; i < _rocks.Length; i++)
        {
            var r = _rocks[i];
            if (!Physics3D.Finite(r) || !(r.Z > 0)) throw new ArgumentException("Expected finite rocks with a positive radius.", nameof(rocks));
            float reach = r.Z * RockReach;
            for (int z = Cell(r.Y - reach); z <= Cell(r.Y + reach); z++)
                for (int x = Cell(r.X - reach); x <= Cell(r.X + reach); x++)
                {
                    if (!cells.TryGetValue((x, z), out var list)) cells.Add((x, z), list = []);
                    list.Add(i);
                }
        }
        foreach (var (key, list) in cells) _cells.Add(TerrainPath.Key(key.Item1, key.Item2), [.. list]);
    }

    public TerrainPath Path { get; }
    public float Speed { get; }
    public float Freeboard { get; }
    /// <summary>Distance from the middle to the waterline, where the river is widest.</summary>
    public float HalfWidth { get; }
    /// <summary>The same at a place of <see cref="Path"/>, for a bed that changes its width.</summary>
    public float HalfWidthAt(in TerrainPathPoint place) => place.Width / 2 * _full;
    public IReadOnlyList<Vector3> Rocks => _rocks;
    /// <summary>
    /// How far the drawn surface reaches under the banks on each side. The ground there hides it. Use 0 for water
    /// between walls, as in a mill race.
    /// </summary>
    public float Margin
    {
        get;
        init => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;

    private static int Cell(float value) => (int)MathF.Floor(value / CellSize);

    /// <summary>
    /// The river at a point, or false on dry ground. Rough tells how much the water breaks, from 0 to 1, on steep
    /// stretches and behind rocks.
    /// </summary>
    public bool Sample(float x, float z, out float height, out Vector2 current, out float rough) => Sample(x, z, 0, out height, out current, out rough);

    // The mesh reaches a little under the banks.
    internal bool Sample(float x, float z, float margin, out float height, out Vector2 current, out float rough)
    {
        (height, current, rough) = (0, default, 0);
        if (!Path.Find(x, z, out var at)) return false;
        float half = HalfWidthAt(at);
        if (MathF.Abs(at.Side) > half + margin || Path.BeyondFlatEnd(at.Past, margin)) return false;
        height = at.Height - Freeboard;
        double steep = _meanSlope > 0 ? Math.Sqrt(Math.Max(at.Slope, 0) / _meanSlope) : 1;
        double across = Math.Min(Math.Abs((double)at.Side) / half, 1);
        double speed = Speed * Math.Clamp(steep, .35, 2.2) * (1 - .85 * across * across);
        double vx = at.Direction.X * speed, vz = at.Direction.Y * speed;
        double white = Math.Clamp((at.Slope - .05) / .14, 0, 1);
        if (_cells.TryGetValue(TerrainPath.Key(Cell(x), Cell(z)), out var near))
            foreach (int i in near)
            {
                var rock = _rocks[i];
                double dx = (double)x - rock.X, dz = (double)z - rock.Y, square = dx * dx + dz * dz, r2 = (double)rock.Z * rock.Z;
                if (square < r2)
                {
                    (vx, vz) = (0, 0);
                    continue;
                }
                // Flow around a cylinder, faded out where the rock's cell list ends.
                double share = r2 / square, fade = Math.Clamp(2 - 2 * Math.Sqrt(square) / (rock.Z * RockReach), 0, 1);
                double along = (vx * dx + vz * dz) / square;
                double bx = vx - 2 * along * dx, bz = vz - 2 * along * dz;
                (vx, vz) = (vx + share * fade * bx, vz + share * fade * bz);
                // The water is broken around the rock and in the wake behind it.
                double down = (dx * at.Direction.X + dz * at.Direction.Y) / rock.Z, beside = (dx * -at.Direction.Y + dz * at.Direction.X) / rock.Z;
                double wake = down > 0 ? Math.Max(0, 1 - Math.Abs(beside) / (1 + .15 * down)) * Math.Max(0, 1 - down / RockReach) : 0;
                double rim = Math.Max(0, 1 - (Math.Sqrt(square) / rock.Z - 1) * 1.6);
                white = Math.Max(white, Math.Clamp(Math.Max(wake, rim) * speed / 1.5, 0, 1));
            }
        current = new((float)vx, (float)vz);
        rough = (float)white;
        return true;
    }
}
