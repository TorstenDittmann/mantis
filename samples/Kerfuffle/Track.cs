using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>A place on the track: its middle, the way ahead and away from the ground.</summary>
internal readonly record struct Slice(Vector3 Position, Vector3 Ahead, Vector3 Up)
{
    public Vector3 Left => Track.Cross(Up, Ahead);
    public Quaternion Rotation => Track.Facing(Left, Up, Ahead);
    public Vector3 At(float left, float above = 0) => Position + Left * left + Up * above;
}

/// <summary>
/// A lap around two garden beds that crosses itself on a bridge. It is laid with plain arithmetic. A sine or float.Lerp may
/// differ in its last bit between machines, and then the same race would end differently in a browser.
/// </summary>
internal static class Track
{
    /// <summary>Distance between two slices, half of the track's width, and how far the garden hose at its edge stands up.</summary>
    public const float Step = .5f, Edge = 5.6f, Hose = .55f;

    // X is on the left at the line, Y is the height above the ground.
    private static readonly Vector3[] Points =
    [
        new(0, .4f, 8), new(-.4f, .4f, 21), new(-.5f, .4f, 34), new(.9f, .4f, 47), new(3.4f, .4f, 59.7f), new(8.7f, .4f, 71.6f), new(17.9f, .4f, 80.8f), new(29, .5f, 87.5f),
        new(41.6f, .7f, 90), new(54.1f, 1, 86.5f), new(64.8f, 1.4f, 79.2f), new(69.9f, 1.9f, 67.4f), new(72.8f, 2.5f, 54.8f), new(79.9f, 2.9f, 44), new(88.4f, 3.2f, 34.2f), new(92.5f, 3.6f, 21.9f),
        new(92.6f, 4.1f, 9), new(87.2f, 4.6f, -2.6f), new(76.6f, 5.3f, -10), new(64.3f, 5.9f, -14.4f), new(51.4f, 6.3f, -14.3f), new(38.4f, 6.5f, -13), new(25.5f, 6.7f, -13.9f), new(12.6f, 6.9f, -16),
        new(-.2f, 6.9f, -18), new(-13.1f, 6.7f, -19.9f), new(-26, 6.3f, -21.5f), new(-39, 5.7f, -21.8f), new(-51.8f, 4.8f, -19.3f), new(-64.6f, 3.7f, -17.9f), new(-77.2f, 2.8f, -20.7f), new(-88.9f, 1.9f, -26.5f),
        new(-97.4f, 1.2f, -36.2f), new(-101.9f, .8f, -48.3f), new(-102.9f, .5f, -61.3f), new(-100.2f, .4f, -73.9f), new(-92.8f, .4f, -84.5f), new(-81.5f, .4f, -90.7f), new(-68.8f, .4f, -88.9f), new(-59.7f, .4f, -80.1f),
        new(-52.5f, .4f, -69.3f), new(-40.7f, .4f, -65.2f), new(-30.4f, .4f, -72.4f), new(-28.5f, .4f, -85.1f), new(-27.1f, .4f, -98), new(-19.3f, .4f, -107.9f), new(-6.8f, .4f, -107), new(-.4f, .4f, -96.1f),
        new(.3f, .4f, -83.2f), new(0, .4f, -70.1f), new(0, .4f, -57.1f), new(0, .4f, -44.1f), new(0, .4f, -31.1f), new(0, .4f, -18), new(0, .4f, -5)
    ];

    public static Slice[] Slices { get; }
    /// <summary>Once around, in units along the middle.</summary>
    public static float Lap { get; }

    /// <summary>Peas grow in rows across the track, and fallen petals push a kart on.</summary>
    public static readonly float[] PodRows, Petals;
    public static readonly float[] PodLanes = [3.6f, 1.2f, -1.2f, -3.6f];
    public const float PetalLength = 6, PetalHalf = 1.5f;
    public static readonly float[] PetalLanes = [-2.6f, 0, 2.4f];

    static Track()
    {
        var curve = Curve.Through(Points, closed: true).WithUp(Vector3.UnitY);
        int count = (int)(curve.Length / Step);
        float step = curve.Length / count;
        var slices = new Slice[count];
        Vector3 Ahead(int i) => curve.At((i % count + count) % count * step).Tangent;
        for (int i = 0; i < count; i++)
        {
            // The track leans into its bends.
            var bend = (Ahead(i + 12) - Ahead(i - 12)) / 12;
            var up = Unit(Vector3.UnitY + bend with { Y = 0 } * 1.5f);
            var ahead = Ahead(i);
            // Its lower side stays above the soil.
            var middle = curve.At(i * step).Position;
            middle.Y = Math.Max(middle.Y, .16f + Edge * Size(up with { Y = 0 }));
            slices[i] = new(middle, ahead, Unit(up - ahead * Dot(up, ahead)));
        }
        Slices = slices;
        Lap = count * Step;
        PodRows = [Lap * .13f, Lap * .46f, Lap * .81f];
        Petals = [Lap * .055f, Lap * .37f, Lap * .67f];
    }

    public static float Dot(Vector3 a, Vector3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
    public static float Size(Vector3 v) => MathF.Sqrt(Dot(v, v));
    public static Vector3 Unit(Vector3 v) => v / MathF.Sqrt(Math.Max(Dot(v, v), 1e-12f));

    public static Vector3 Rotate(Quaternion q, Vector3 v)
    {
        var u = new Vector3(q.X, q.Y, q.Z);
        var t = Cross(u, v) * 2;
        return v + t * q.W + Cross(u, t);
    }

    /// <summary>The turn that takes X, Y and Z to three perpendicular directions.</summary>
    public static Quaternion Facing(Vector3 x, Vector3 y, Vector3 z)
    {
        float trace = x.X + y.Y + z.Z;
        Quaternion q;
        if (trace > 0) q = new(y.Z - z.Y, z.X - x.Z, x.Y - y.X, 1 + trace);
        else if (x.X > y.Y && x.X > z.Z) q = new(1 + x.X - y.Y - z.Z, x.Y + y.X, z.X + x.Z, y.Z - z.Y);
        else if (y.Y > z.Z) q = new(x.Y + y.X, 1 - x.X + y.Y - z.Z, y.Z + z.Y, z.X - x.Z);
        else q = new(z.X + x.Z, y.Z + z.Y, 1 - x.X - y.Y + z.Z, x.Y - y.X);
        float length = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        return new(q.X / length, q.Y / length, q.Z / length, q.W / length);
    }

    public static Slice Of(int index) => Slices[(index % Slices.Length + Slices.Length) % Slices.Length];

    /// <summary>The track after a distance, which may be several laps or just before the line.</summary>
    public static Slice At(float way)
    {
        float whole = MathF.Floor(way / Step);
        var slice = Of((int)whole);
        return slice with { Position = slice.Position + slice.Ahead * (way - whole * Step) };
    }

    /// <summary>The nearest place, looking only a little way back and ahead, so nobody can cut a corner or change to the bridge.</summary>
    public static float Nearest(Vector3 point, float around)
    {
        int middle = (int)MathF.Floor(around / Step), best = middle;
        float least = float.PositiveInfinity;
        for (int i = middle - 12; i <= middle + 14; i++)
        {
            var d = point - Of(i).Position;
            if (Dot(d, d) is var distance && distance < least) (least, best) = (distance, i);
        }
        var slice = Of(best);
        return best * Step + Math.Clamp(Dot(point - slice.Position, slice.Ahead), -Step, Step);
    }

    /// <summary>The path that wheels roll on, and the hoses beside it, which are smoother so that wheels do not climb them.</summary>
    public static (TriangleMesh Path, TriangleMesh Hoses) Surfaces()
    {
        Strips path = new(), hoses = new();
        for (int i = 0; i < Slices.Length; i++)
        {
            Slice a = Of(i), b = Of(i + 1);
            path.Add(a.At(Edge), a.At(-Edge), b.At(Edge), b.At(-Edge));
            // They reach higher than they look, so that a bump throws nobody into the lettuce.
            hoses.Add(a.At(Edge + .1f, Hose * 2.4f), a.At(Edge), b.At(Edge + .1f, Hose * 2.4f), b.At(Edge));
            hoses.Add(a.At(-Edge), a.At(-Edge - .1f, Hose * 2.4f), b.At(-Edge), b.At(-Edge - .1f, Hose * 2.4f));
        }
        return (path.Mesh, hoses.Mesh);
    }

    private sealed class Strips
    {
        private readonly List<Vector3> _points = [];
        private readonly List<int> _corners = [];

        public void Add(Vector3 nearLeft, Vector3 nearRight, Vector3 farLeft, Vector3 farRight)
        {
            int first = _points.Count;
            _points.AddRange([nearLeft, nearRight, farLeft, farRight]);
            _corners.AddRange([first, first + 1, first + 2, first + 1, first + 3, first + 2]);
        }

        public TriangleMesh Mesh => new([.. _points], [.. _corners]);
    }
}
