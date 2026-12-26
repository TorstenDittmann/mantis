using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>
/// A road, a path or a riverbed: a line of points with the height of the bed at each. The same path shapes the
/// ground, colors it and keeps plants off it. It has world coordinates and knows nothing about tiles, so it crosses
/// them without a seam. All results are the same bits on every runtime.
/// </summary>
public sealed class TerrainPath
{
    // Distance from the start, unit direction and fall per unit at each point.
    private readonly (double Along, double Dx, double Dz, double Slope)[] _frames;
    private readonly record struct Segment(double X, double Y, double Z, double Dx, double Dy, double Dz, double Inverse);

    private readonly Segment[] _segments;
    // By Key. An ahead-of-time web build interprets dictionaries with tuples as keys.
    private readonly Dictionary<ulong, int[]> _cells = new(PairHash.Shared);
    private readonly double _cell;
    // Null when the path is as wide everywhere.
    private readonly float[]? _widths;
    // How far a flat end goes on past the first and the last point. Infinite for a round one.
    private readonly double _before = double.PositiveInfinity, _after = double.PositiveInfinity;

    /// <param name="points">The center line. Y is the height of the bed, or of the banks for a riverbed.</param>
    /// <param name="width">Width of the bed. Keep the radius of bends larger than <see cref="Reach"/>.</param>
    /// <param name="shoulder">Distance over which the bed blends into the ground on each side.</param>
    /// <param name="depth">How far the middle lies below the line. The bed is a parabola, as for a stream. Zero is flat.</param>
    public TerrainPath(ReadOnlySpan<Vector3> points, float width, float shoulder, float depth = 0)
        : this(points, default, width, shoulder, depth, double.PositiveInfinity, double.PositiveInfinity) { }

    /// <summary>A path whose bed changes its width along the way.</summary>
    /// <param name="points">The center line. Y is the height of the bed, or of the banks for a riverbed.</param>
    /// <param name="widths">Width of the bed at each point. It changes evenly from one to the next.</param>
    /// <param name="shoulder">Distance over which the bed blends into the ground on each side.</param>
    /// <param name="depth">How far the middle lies below the line, however wide the bed is there.</param>
    public TerrainPath(ReadOnlySpan<Vector3> points, ReadOnlySpan<float> widths, float shoulder, float depth = 0)
        : this(points, Same(widths, points.Length) ? default : widths, Widest(widths), shoulder, depth, double.PositiveInfinity, double.PositiveInfinity) { }

    private static bool Same(ReadOnlySpan<float> widths, int points)
    {
        if (widths.Length != points || points == 0) throw new ArgumentException("Expected a width for each point.", nameof(widths));
        return !widths.ContainsAnyExcept(widths[0]);
    }

    private static float Widest(ReadOnlySpan<float> widths)
    {
        float widest = 0;
        foreach (float width in widths)
            widest = width >= 0 && float.IsFinite(width) ? MathF.Max(widest, width) : throw new ArgumentOutOfRangeException(nameof(widths));
        return widest;
    }

    private TerrainPath(ReadOnlySpan<Vector3> points, ReadOnlySpan<float> widths, float width, float shoulder, float depth, double start, double end)
    {
        (_before, _after) = (start, end);
        if (!widths.IsEmpty) _widths = widths.ToArray();
        if (points.Length < 2) throw new ArgumentException("Expected at least two points.", nameof(points));
        if (!(width >= 0) || !float.IsFinite(width)) throw new ArgumentOutOfRangeException(nameof(width));
        if (!(shoulder > 0) || !float.IsFinite(shoulder)) throw new ArgumentOutOfRangeException(nameof(shoulder));
        if (!float.IsFinite(depth)) throw new ArgumentOutOfRangeException(nameof(depth));
        (Width, Shoulder, Depth) = (width, shoulder, depth);
        Points = Array.AsReadOnly(points.ToArray());
        _segments = new Segment[points.Length - 1];
        // Cells around as large as the path is wide leave a few segments to test.
        _cell = Math.Max(8, 2.0 * Reach);
        var cells = new Dictionary<ulong, List<int>>(PairHash.Shared);
        for (int i = 0; i < _segments.Length; i++)
        {
            Vector3 a = points[i], b = points[i + 1];
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b])
                if (!float.IsFinite(p.Y) || !(MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z)) <= Terrain.MaxExtent))
                    throw new ArgumentException("Expected points inside the terrain extent.", nameof(points));
            double dx = (double)b.X - a.X, dz = (double)b.Z - a.Z, length = dx * dx + dz * dz;
            if (length == 0) throw new ArgumentException("Two neighboring points share their position.", nameof(points));
            _segments[i] = new(a.X, a.Y, a.Z, dx, (double)b.Y - a.Y, dz, 1 / length);
            // A flat end is a rectangle in the direction of its segment. Its corners can lie farther away than the reach.
            double first = i == 0 && double.IsFinite(start) ? Reach + start : Reach;
            double last = i == _segments.Length - 1 && double.IsFinite(end) ? Reach + end : Reach;
            int x0 = Cell(Math.Min(a.X - first, b.X - last)), x1 = Cell(Math.Max(a.X + first, b.X + last));
            for (int z = Cell(Math.Min(a.Z - first, b.Z - last)); z <= Cell(Math.Max(a.Z + first, b.Z + last)); z++)
            {
                var (left, right) = RowBounds(new(a.X, a.Z), new(b.X, b.Z), Math.Max(first, last), z * _cell, (z + 1) * _cell);
                int low = Math.Max(x0, Cell(left)), high = Math.Min(x1, Cell(right));
                for (int x = low; x <= high; x++)
                {
                    ulong key = Key(x, z);
                    if (!cells.TryGetValue(key, out var list)) cells.Add(key, list = []);
                    list.Add(i);
                }
            }
        }
        foreach (var (key, list) in cells) _cells.Add(key, [.. list]);

        // A point turns halfway between its segments, so direction and slope change smoothly along the path.
        _frames = new (double, double, double, double)[points.Length];
        double along = 0;
        for (int i = 0; i < points.Length; i++)
        {
            ref readonly var before = ref _segments[Math.Max(0, i - 1)];
            ref readonly var after = ref _segments[Math.Min(_segments.Length - 1, i)];
            double a = Math.Sqrt(before.Dx * before.Dx + before.Dz * before.Dz), b = Math.Sqrt(after.Dx * after.Dx + after.Dz * after.Dz);
            double x = before.Dx / a + after.Dx / b, z = before.Dz / a + after.Dz / b, length = Math.Sqrt(x * x + z * z);
            if (length < 1e-9) (x, z, length) = (after.Dx, after.Dz, b);
            _frames[i] = (along, x / length, z / length, -(before.Dy + after.Dy) / (a + b));
            if (i < _segments.Length) along += b;
        }
        Length = (float)along;
    }

    /// <summary>
    /// The same path with ends that are cut straight across instead of round ones. The bed stops at the first and the last
    /// point, and blends into the ground over the shoulder behind them.
    /// </summary>
    public TerrainPath WithFlatEnds() => WithFlatEnds(Shoulder, Shoulder);

    /// <summary>The same with a distance of its own over which each end blends into the ground.</summary>
    /// <param name="start">Before the first point. Zero stops there at once, for example where another road or a bridge goes on.</param>
    /// <param name="end">Past the last point.</param>
    public TerrainPath WithFlatEnds(float start, float end)
    {
        if (!(start >= 0) || !float.IsFinite(start)) throw new ArgumentOutOfRangeException(nameof(start));
        if (!(end >= 0) || !float.IsFinite(end)) throw new ArgumentOutOfRangeException(nameof(end));
        return new([.. Points], _widths, Width, Shoulder, Depth, start, end);
    }

    /// <summary>Length of the center line, seen from above.</summary>
    public float Length { get; }

    /// <summary>The center line at one of its points.</summary>
    public TerrainPathPoint At(int index)
    {
        var (along, dx, dz, slope) = _frames[index];
        return new(0, Points[index].Y, (float)along, new((float)dx, (float)dz), (float)slope) { Width = _widths?[index] ?? Width };
    }

    /// <summary>
    /// Find the closest point of the center line with the direction, the slope and the width there. Returns false where
    /// the path changes nothing.
    /// </summary>
    public bool Find(float x, float z, out TerrainPathPoint point)
    {
        if (!Nearest(x, z, out double distance, out double height, out double width, out double past, out int index, out double t))
        {
            point = default;
            return false;
        }
        var (a, b) = (_frames[index], _frames[index + 1]);
        double dx = a.Dx + t * (b.Dx - a.Dx), dz = a.Dz + t * (b.Dz - a.Dz), length = Math.Sqrt(dx * dx + dz * dz);
        ref readonly var s = ref _segments[index];
        // Positive to the right of the direction, seen from above.
        double side = (z - s.Z) * s.Dx - (x - s.X) * s.Dz;
        point = new((float)(side < 0 ? -distance : distance), (float)height, (float)(a.Along + t * (b.Along - a.Along)),
            new((float)(dx / length), (float)(dz / length)), (float)(a.Slope + t * (b.Slope - a.Slope))) { Width = (float)width, Past = (float)past };
        return true;
    }

    public IReadOnlyList<Vector3> Points { get; }
    /// <summary>Width of the bed, the widest one when it changes. <see cref="TerrainPathPoint.Width"/> has the one at a place.</summary>
    public float Width { get; }
    internal float Narrowest => _widths?.Min() ?? Width;
    public float Shoulder { get; }
    public float Depth { get; }
    /// <summary>
    /// Distance from the center line beyond which the path changes nothing, where it is widest. Past a
    /// <see cref="WithFlatEnds()">flat end</see> the distance to the side counts, and the one past the end by itself.
    /// </summary>
    public float Reach => Width / 2 + Shoulder;

    private int Cell(double value) => (int)Math.Floor(value / _cell);
    internal static ulong Key(int x, int z) => (ulong)(uint)x << 32 | (uint)z;

    // Only the part of the segment within reach of this row can affect it. Project that part
    // onto X and allow the reach on both sides. The caller still tests the exact distance.
    internal static (double Left, double Right) RowBounds(Vector2 a, Vector2 b, double reach, double z0, double z1)
    {
        if (a.Y == b.Y) return (Math.Min(a.X, b.X) - reach, Math.Max(a.X, b.X) + reach);
        double x0 = At(z0 - reach), x1 = At(z1 + reach);
        return (Math.Min(x0, x1) - reach, Math.Max(x0, x1) + reach);

        double At(double z) => a.X + ((double)b.X - a.X) * Math.Clamp((z - a.Y) / ((double)b.Y - a.Y), 0, 1);
    }

    /// <summary>
    /// A path that lies on the ground. Draws a smooth curve through the points, samples the ground along it and
    /// averages the heights over a distance, so the path cuts through bumps and fills dips.
    /// </summary>
    /// <param name="downhill">Never rise from the first point to the last, as water runs.</param>
    public static TerrainPath Follow(Func<float, float, float> height, ReadOnlySpan<Vector2> points, float width, float shoulder,
        float depth = 0, float smoothing = 16, bool downhill = false) => new(Line(height, points, default, null, smoothing, downhill), width, shoulder, depth);

    /// <summary>The same with a width of the bed at each point. It changes smoothly from one to the next.</summary>
    public static TerrainPath Follow(Func<float, float, float> height, ReadOnlySpan<Vector2> points, ReadOnlySpan<float> widths, float shoulder,
        float depth = 0, float smoothing = 16, bool downhill = false)
    {
        if (widths.Length != points.Length) throw new ArgumentException("Expected a width for each point.", nameof(widths));
        var wide = new List<float>();
        var line = Line(height, points, widths, wide, smoothing, downhill);
        return new(line, CollectionsMarshal.AsSpan(wide), shoulder, depth);
    }

    private static Vector3[] Line(Func<float, float, float> height, ReadOnlySpan<Vector2> points, ReadOnlySpan<float> widths, List<float>? wide,
        float smoothing, bool downhill)
    {
        ArgumentNullException.ThrowIfNull(height);
        if (points.Length < 2) throw new ArgumentException("Expected at least two points.", nameof(points));
        if (!(smoothing >= 0) || !float.IsFinite(smoothing)) throw new ArgumentOutOfRangeException(nameof(smoothing));
        const double Spacing = 2;
        var line = new List<Vector3>();
        for (int i = 0; i + 1 < points.Length; i++)
        {
            Vector2 a = points[Math.Max(0, i - 1)], b = points[i], c = points[i + 1], d = points[Math.Min(points.Length - 1, i + 2)];
            double dx = (double)c.X - b.X, dz = (double)c.Y - b.Y, length = Math.Sqrt(dx * dx + dz * dz);
            if (!(length <= Terrain.MaxExtent * 4)) throw new ArgumentException("Expected finite points.", nameof(points));
            int steps = Math.Max(1, (int)Math.Ceiling(length / Spacing));
            for (int k = 0; k < steps; k++)
            {
                double t = (double)k / steps;
                Add(Curve(a.X, b.X, c.X, d.X, t), Curve(a.Y, b.Y, c.Y, d.Y, t));
                wide?.Add((float)(widths[i] + t * t * (3 - 2 * t) * ((double)widths[i + 1] - widths[i])));
            }
        }
        Add(points[^1].X, points[^1].Y);
        wide?.Add(widths[^1]);

        int reach = (int)Math.Round(smoothing / 2 / Spacing);
        var result = line.ToArray();
        for (int i = 0; i < result.Length; i++)
        {
            // A symmetric window keeps both ends on the ground.
            int side = Math.Min(reach, Math.Min(i, result.Length - 1 - i));
            double sum = 0;
            for (int k = i - side; k <= i + side; k++) sum += line[k].Y;
            result[i].Y = (float)(sum / (2 * side + 1));
            if (downhill && i > 0) result[i].Y = Math.Min(result[i].Y, result[i - 1].Y);
        }
        return result;

        void Add(double x, double z) => line.Add(new((float)x, height((float)x, (float)z), (float)z));

        // Catmull-Rom.
        static double Curve(double a, double b, double c, double d, double t) =>
            .5 * (2 * b + t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a))));
    }

    /// <summary>
    /// Find the closest point of the center line. Returns false where the path changes nothing. Height is that of the
    /// line there.
    /// </summary>
    public bool Nearest(float x, float z, out float distance, out float height)
    {
        bool found = Nearest(x, z, out double d, out double h, out _, out _);
        (distance, height) = ((float)d, (float)h);
        return found;
    }

    // Past a flat end the distance is the one to the side. The part past the end is negative before the start.
    private bool Nearest(double x, double z, out double distance, out double height, out double width, out double past) =>
        Nearest(x, z, out distance, out height, out width, out past, out _, out _);

    private bool Nearest(double x, double z, out double distance, out double height, out double width, out double past, out int index, out double at)
    {
        (distance, height, width, past, index, at) = (double.PositiveInfinity, 0, Width, 0, 0, 0);
        if (!_cells.TryGetValue(Key(Cell(x), Cell(z)), out var near)) return false;
        double best = double.PositiveInfinity, reach = (double)Reach * Reach;
        bool found = false;
        foreach (int i in near)
        {
            ref readonly var s = ref _segments[i];
            double px = x - s.X, pz = z - s.Z, free = (px * s.Dx + pz * s.Dz) * s.Inverse, t = Math.Clamp(free, 0, 1);
            // An end counts only for the outer side of the outer segments.
            double limit = free < 0 && i == 0 ? _before : free > 1 && i == _segments.Length - 1 ? _after : double.NaN, over = 0, side = 0;
            if (!double.IsNaN(limit))
            {
                double length = Math.Sqrt(s.Dx * s.Dx + s.Dz * s.Dz);
                over = (free - t) * length;
                if (double.IsFinite(limit))
                {
                    side = Math.Abs(pz * s.Dx - px * s.Dz) / length;
                    // Another part of the path may still cover this place.
                    if (!(Math.Abs(over) < limit) || !(side * side < reach)) continue;
                }
            }
            px -= t * s.Dx;
            pz -= t * s.Dz;
            double square = px * px + pz * pz;
            bool flat = double.IsFinite(limit);
            if (square >= best || !flat && square >= reach) continue;
            (best, height, past, index, at, found) = (square, s.Y + t * s.Dy, over, i, t, true);
            distance = flat ? side : Math.Sqrt(square);
        }
        if (!found) return false;
        if (_widths == null) return true;
        width = _widths[index] + at * ((double)_widths[index + 1] - _widths[index]);
        return distance < width / 2 + Shoulder;
    }

    // Beyond a flat end, where the ground may blend but a river has ended.
    internal bool BeyondFlatEnd(float past, float margin) => MathF.Abs(past) > margin && double.IsFinite(past < 0 ? _before : _after);

    // 1 on the bed, 0 at the reach.
    private double Blend(double distance, double width, double past)
    {
        double side = Fade(Math.Clamp(((_widths == null ? Reach : width / 2 + Shoulder) - distance) / Shoulder, 0, 1));
        double limit = past < 0 ? _before : _after;
        return past == 0 || !double.IsFinite(limit) ? side : side * Fade(1 - Math.Abs(past) / limit);

        static double Fade(double t) => t * t * (3 - 2 * t);
    }

    /// <summary>
    /// The height of the ground after the path cut or filled it. Call it in the terrain's height function to make the
    /// path part of the generated ground, or use <see cref="Terrain.Carve"/> to add it while the game runs.
    /// </summary>
    public float Shape(float x, float z, float height)
    {
        if (!Nearest(x, z, out double distance, out double bed, out double width, out double past)) return height;
        double across = width > 0 ? Math.Min(distance / (width / 2), 1) : 1;
        bed -= Depth * (1 - across * across);
        return (float)(height + Blend(distance, width, past) * (bed - height));
    }

    /// <summary>How much a point belongs to the path: 1 on the bed, falling to 0 at <see cref="Reach"/>.</summary>
    public float Coverage(float x, float z) => Nearest(x, z, out double distance, out _, out double width, out double past) ? (float)Blend(distance, width, past) : 0;

    // Every lattice point that the path may change, once.
    internal IEnumerable<(int X, int Z)> Lattice(double size)
    {
        foreach (ulong key in _cells.Keys)
        {
            var (cx, cz) = ((int)(key >> 32), (int)key);
            for (int z = (int)Math.Floor(cz * _cell / size); z * size < (cz + 1) * _cell; z++)
                for (int x = (int)Math.Floor(cx * _cell / size); x * size < (cx + 1) * _cell; x++)
                    if (Cell(x * size) == cx && Cell(z * size) == cz) yield return (x, z);
        }
    }
}

/// <summary>
/// A place on the center line of a <see cref="TerrainPath"/>. Side is the distance of the queried point, positive to
/// the right of the direction. Slope is the fall per unit of length, positive downhill.
/// </summary>
public readonly record struct TerrainPathPoint(float Side, float Height, float Along, Vector2 Direction, float Slope)
{
    /// <summary>Width of the bed there.</summary>
    public float Width { get; init; }
    /// <summary>
    /// How far the queried point lies past the last point of the line, along its direction there, or as a negative number
    /// before the first one. Zero beside the line. Past a <see cref="TerrainPath.WithFlatEnds()">flat end</see>, Side is the
    /// distance to the line drawn on straight. Past a round end it is the distance to the end point.
    /// </summary>
    public float Past { get; init; }
}

public sealed partial class Terrain
{
    /// <summary>
    /// The tiles that a path crosses, resident or not, each once. A few that it only comes close to are among them. Use
    /// it for example to pin them or to give them finer material weights.
    /// </summary>
    public IReadOnlyCollection<TerrainTile> TilesAlong(TerrainPath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var tiles = new HashSet<TerrainTile>();
        for (int i = 0; i + 1 < path.Points.Count; i++)
        {
            Vector3 a = path.Points[i], b = path.Points[i + 1];
            double dx = (double)b.X - a.X, dz = (double)b.Z - a.Z, length = Math.Sqrt(dx * dx + dz * dz), size = TileSize;
            int steps = (int)Math.Ceiling(length / (size / 4));
            double reach = path.Reach + length / steps / 2;
            for (int k = 0; k < steps; k++)
            {
                double t = (k + .5) / steps, x = a.X + t * dx, z = a.Z + t * dz;
                for (int j = (int)Math.Floor((z - reach) / size); j <= (int)Math.Floor((z + reach) / size); j++)
                    for (int n = (int)Math.Floor((x - reach) / size); n <= (int)Math.Floor((x + reach) / size); n++) tiles.Add(new(n, j));
            }
        }
        return tiles;
    }

    /// <summary>
    /// Cut a road, a path or a riverbed into the ground as one edit. Each changed sample takes an edit slot, so put
    /// long paths into the height function with <see cref="TerrainPath.Shape"/> instead. Returns the number of
    /// changed samples.
    /// </summary>
    public int Carve(TerrainPath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var changes = new List<(int, int, float)>();
        foreach (var (x, z) in path.Lattice(CellSize))
        {
            float px = x * CellSize, pz = z * CellSize;
            if (!path.Nearest(px, pz, out _, out _)) continue;
            changes.Add((x, z, path.Shape(px, pz, Sample(x, z))));
        }
        return Write(changes);
    }
}
