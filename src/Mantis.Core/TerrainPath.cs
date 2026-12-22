using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// A road, a path or a riverbed: a line of points with the height of the bed at each. The same path shapes the
/// ground, colors it and keeps plants off it. It has world coordinates and knows nothing about tiles, so it crosses
/// them without a seam. All results are the same bits on every runtime.
/// </summary>
public sealed class TerrainPath
{
    private readonly record struct Segment(double X, double Y, double Z, double Dx, double Dy, double Dz, double Inverse);

    private readonly Segment[] _segments;
    private readonly Dictionary<(int X, int Z), int[]> _cells = [];
    private readonly double _cell;

    /// <param name="points">The center line. Y is the height of the bed, or of the banks for a riverbed.</param>
    /// <param name="width">Width of the bed. Keep the radius of bends larger than <see cref="Reach"/>.</param>
    /// <param name="shoulder">Distance over which the bed blends into the ground on each side.</param>
    /// <param name="depth">How far the middle lies below the line. The bed is a parabola, as for a stream. Zero is flat.</param>
    public TerrainPath(ReadOnlySpan<Vector3> points, float width, float shoulder, float depth = 0)
    {
        if (points.Length < 2) throw new ArgumentException("Expected at least two points.", nameof(points));
        if (!(width >= 0) || !float.IsFinite(width)) throw new ArgumentOutOfRangeException(nameof(width));
        if (!(shoulder > 0) || !float.IsFinite(shoulder)) throw new ArgumentOutOfRangeException(nameof(shoulder));
        if (!float.IsFinite(depth)) throw new ArgumentOutOfRangeException(nameof(depth));
        (Width, Shoulder, Depth) = (width, shoulder, depth);
        Points = Array.AsReadOnly(points.ToArray());
        _segments = new Segment[points.Length - 1];
        // Cells around as large as the path is wide leave a few segments to test.
        _cell = Math.Max(8, 2.0 * Reach);
        var cells = new Dictionary<(int, int), List<int>>();
        for (int i = 0; i < _segments.Length; i++)
        {
            Vector3 a = points[i], b = points[i + 1];
            foreach (var p in (ReadOnlySpan<Vector3>)[a, b])
                if (!float.IsFinite(p.Y) || !(MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z)) <= Terrain.MaxExtent))
                    throw new ArgumentException("Expected points inside the terrain extent.", nameof(points));
            double dx = (double)b.X - a.X, dz = (double)b.Z - a.Z, length = dx * dx + dz * dz;
            if (length == 0) throw new ArgumentException("Two neighboring points share their position.", nameof(points));
            _segments[i] = new(a.X, a.Y, a.Z, dx, (double)b.Y - a.Y, dz, 1 / length);
            for (int z = Cell(Math.Min(a.Z, b.Z) - (double)Reach); z <= Cell(Math.Max(a.Z, b.Z) + (double)Reach); z++)
                for (int x = Cell(Math.Min(a.X, b.X) - (double)Reach); x <= Cell(Math.Max(a.X, b.X) + (double)Reach); x++)
                {
                    if (!cells.TryGetValue((x, z), out var list)) cells.Add((x, z), list = []);
                    list.Add(i);
                }
        }
        foreach (var (key, list) in cells) _cells.Add(key, [.. list]);
    }

    public IReadOnlyList<Vector3> Points { get; }
    public float Width { get; }
    public float Shoulder { get; }
    public float Depth { get; }
    /// <summary>Distance from the center line beyond which the path changes nothing.</summary>
    public float Reach => Width / 2 + Shoulder;

    private int Cell(double value) => (int)Math.Floor(value / _cell);

    /// <summary>
    /// A path that lies on the ground. Draws a smooth curve through the points, samples the ground along it and
    /// averages the heights over a distance, so the path cuts through bumps and fills dips.
    /// </summary>
    /// <param name="downhill">Never rise from the first point to the last, as water runs.</param>
    public static TerrainPath Follow(Func<float, float, float> height, ReadOnlySpan<Vector2> points, float width, float shoulder,
        float depth = 0, float smoothing = 16, bool downhill = false)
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
            for (int k = 0; k < steps; k++) Add(Curve(a.X, b.X, c.X, d.X, (double)k / steps), Curve(a.Y, b.Y, c.Y, d.Y, (double)k / steps));
        }
        Add(points[^1].X, points[^1].Y);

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
        return new(result, width, shoulder, depth);

        void Add(double x, double z) => line.Add(new((float)x, height((float)x, (float)z), (float)z));

        // Catmull-Rom.
        static double Curve(double a, double b, double c, double d, double t) =>
            .5 * (2 * b + t * (c - a + t * (2 * a - 5 * b + 4 * c - d + t * (3 * (b - c) + d - a))));
    }

    /// <summary>
    /// Find the closest point of the center line. Returns false beyond <see cref="Reach"/>. Height is that of the
    /// line there.
    /// </summary>
    public bool Nearest(float x, float z, out float distance, out float height)
    {
        bool found = Nearest(x, z, out double d, out double h);
        (distance, height) = ((float)d, (float)h);
        return found;
    }

    private bool Nearest(double x, double z, out double distance, out double height)
    {
        (distance, height) = (double.PositiveInfinity, 0);
        if (!_cells.TryGetValue((Cell(x), Cell(z)), out var near)) return false;
        double best = (double)Reach * Reach;
        bool found = false;
        foreach (int i in near)
        {
            ref readonly var s = ref _segments[i];
            double px = x - s.X, pz = z - s.Z, t = Math.Clamp((px * s.Dx + pz * s.Dz) * s.Inverse, 0, 1);
            px -= t * s.Dx;
            pz -= t * s.Dz;
            double square = px * px + pz * pz;
            if (square >= best) continue;
            (best, height, found) = (square, s.Y + t * s.Dy, true);
        }
        if (found) distance = Math.Sqrt(best);
        return found;
    }

    // 1 on the bed, 0 at the reach.
    private double Blend(double distance)
    {
        double t = Math.Clamp((Reach - distance) / Shoulder, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>
    /// The height of the ground after the path cut or filled it. Call it in the terrain's height function to make the
    /// path part of the generated ground, or use <see cref="Terrain.Carve"/> to add it while the game runs.
    /// </summary>
    public float Shape(float x, float z, float height)
    {
        if (!Nearest(x, z, out double distance, out double bed)) return height;
        double across = Width > 0 ? Math.Min(distance / (Width / 2), 1) : 1;
        bed -= Depth * (1 - across * across);
        return (float)(height + Blend(distance) * (bed - height));
    }

    /// <summary>How much a point belongs to the path: 1 on the bed, falling to 0 at <see cref="Reach"/>.</summary>
    public float Coverage(float x, float z) => Nearest(x, z, out double distance, out _) ? (float)Blend(distance) : 0;

    // Every lattice point that the path may change, once.
    internal IEnumerable<(int X, int Z)> Lattice(double size)
    {
        foreach (var (cx, cz) in _cells.Keys)
            for (int z = (int)Math.Floor(cz * _cell / size); z * size < (cz + 1) * _cell; z++)
                for (int x = (int)Math.Floor(cx * _cell / size); x * size < (cx + 1) * _cell; x++)
                    if (Cell(x * size) == cx && Cell(z * size) == cz) yield return (x, z);
    }
}

public sealed partial class Terrain
{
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
