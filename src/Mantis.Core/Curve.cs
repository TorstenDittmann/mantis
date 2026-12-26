using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// A place on a curve. Tangent points along it, Up and Side across it. Side is on the right of someone who
/// looks along the curve with Up above them.
/// </summary>
public readonly record struct CurvePoint(Vector3 Position, Vector3 Tangent, Vector3 Up, Vector3 Side);

/// <summary>
/// An immutable smooth path in space, measured by distance. Use it for tracks, camera moves, patrols, pipes and rails.
/// The same input gives the same bits on every runtime.
/// </summary>
public sealed class Curve
{
    private const int Slices = 32;

    // Cubic Bezier pieces.
    private readonly record struct Piece(Double3 A, Double3 B, Double3 C, Double3 D)
    {
        public Double3 At(double t)
        {
            double u = 1 - t;
            return A * (u * u * u) + B * (3 * u * u * t) + C * (3 * u * t * t) + D * (t * t * t);
        }

        public Double3 Slope(double t)
        {
            double u = 1 - t;
            return (B - A) * (3 * u * u) + (C - B) * (6 * u * t) + (D - C) * (3 * t * t);
        }

        // Simpson's rule over a short stretch.
        public double Distance(double from, double to) =>
            (Slope(from).Length + 4 * Slope((from + to) / 2).Length + Slope(to).Length) * (to - from) / 6;
    }

    internal readonly record struct Frame(Double3 Position, Double3 Tangent, Double3 Up, Double3 Side);

    private readonly Piece[] _pieces;
    // One entry per slice of a piece, and one more at the end.
    private readonly double[] _distance, _bend;
    private readonly Double3[] _ups;
    private readonly Double3? _up;
    private readonly double _untwist;
    private readonly double _length;

    /// <summary>The distance from the start to the end, or once around a closed curve.</summary>
    public float Length => (float)_length;
    internal double Total => _length;
    /// <summary>False for a straight line that keeps its frame.</summary>
    internal bool Bends => _bend[^1] > 1e-6;
    /// <summary>Whether the end meets the start. Distances then wrap around.</summary>
    public bool Closed { get; }

    private Curve(Piece[] pieces, bool closed, Double3? up)
    {
        _pieces = pieces;
        Closed = closed;
        _up = up;
        int count = pieces.Length * Slices;
        _distance = new double[count + 1];
        _bend = new double[count + 1];
        _ups = new Double3[count + 1];
        var tangents = new Double3[count + 1];
        for (int i = 0; i <= count; i++)
        {
            var (piece, t) = Entry(i);
            tangents[i] = Direction(piece, t);
            if (tangents[i] == default) throw new ArgumentException("The curve stops in one place. Remove repeated points.");
            if (i > 0) _distance[i] = _distance[i - 1] + (i % Slices == 0 ? pieces[i / Slices - 1].Distance(1 - 1.0 / Slices, 1) : piece.Distance(t - 1.0 / Slices, t));
        }
        _length = _distance[count];
        if (!double.IsFinite(_length) || !(_length > 0)) throw new ArgumentException("Expected a curve with a finite length.");

        if (up is { } fixedUp)
            for (int i = 0; i <= count; i++) _ups[i] = Upright(tangents[i], fixedUp);
        else
        {
            var n = tangents[0];
            _ups[0] = Upright(n, Math.Abs(n.Y) < .9 * n.Length ? new(0, 1, 0) : new(0, 0, -1));
            for (int i = 1; i <= count; i++) _ups[i] = Carry(i, tangents);
            if (closed)
            {
                // Spread what is left over after one lap, so the ends meet.
                Double3 last = _ups[count], first = _ups[0];
                var side = Double3.Cross(tangents[0], first);
                _untwist = -RigidMath.Atan2((float)Double3.Dot(last, side), (float)Double3.Dot(last, first)) / (2 * Math.PI);
            }
        }
        for (int i = 1; i <= count; i++)
            _bend[i] = _bend[i - 1] + ShapeMath.Between(tangents[i - 1], tangents[i]) + (up == null ? Math.Abs(_untwist) / count : ShapeMath.Between(_ups[i - 1], _ups[i]));
    }

    private (Piece Piece, double T) Entry(int i) => i == _pieces.Length * Slices ? (_pieces[^1], 1) : (_pieces[i / Slices], i % Slices / (double)Slices);

    // The end of a piece may have a control point on top of it, where the slope is zero but the direction is not.
    private static Double3 Direction(in Piece piece, double t)
    {
        var slope = piece.Slope(t);
        double size = (piece.B - piece.A).Length + (piece.C - piece.B).Length + (piece.D - piece.C).Length;
        if (slope.Length <= size * 1e-9) slope = t < .5 ? piece.At(t + 1e-3) - piece.At(t) : piece.At(t) - piece.At(t - 1e-3);
        return slope.Unit();
    }

    private static Double3 Upright(Double3 tangent, Double3 up)
    {
        var rest = up - tangent * Double3.Dot(up, tangent);
        if (rest.Length < 1e-4) throw new ArgumentException("The curve runs along its up direction. Choose another one, or leave it out.");
        return rest.Unit();
    }

    // Two reflections carry a frame along the curve without turning it about the curve.
    private Double3 Carry(int i, Double3[] tangents)
    {
        var (from, s) = Entry(i - 1);
        var (to, t) = Entry(i);
        var v = to.At(t) - from.At(s);
        double c = Double3.Dot(v, v);
        if (!(c > 0)) return _ups[i - 1];
        var up = _ups[i - 1] - v * (2 / c * Double3.Dot(v, _ups[i - 1]));
        var tangent = tangents[i - 1] - v * (2 / c * Double3.Dot(v, tangents[i - 1]));
        v = tangents[i] - tangent;
        c = Double3.Dot(v, v);
        if (c > 0) up -= v * (2 / c * Double3.Dot(v, up));
        return Upright(tangents[i], up);
    }

    private static Double3 Read(Vector3 point, string name) =>
        Physics3D.Finite(point) ? new(point) : throw new ArgumentException("Expected finite points.", name);

    /// <summary>A straight line.</summary>
    public static Curve Line(Vector3 from, Vector3 to)
    {
        Double3 a = Read(from, nameof(from)), d = Read(to, nameof(to));
        return new([new(a, a + (d - a) * (1 / 3.0), a + (d - a) * (2 / 3.0), d)], false, null);
    }

    /// <summary>
    /// A smooth curve through every point, without loops or overshoot between uneven points. A closed curve needs at least
    /// three points. Do not repeat the first one.
    /// </summary>
    public static Curve Through(ReadOnlySpan<Vector3> points, bool closed = false)
    {
        int n = points.Length;
        if (n < (closed ? 3 : 2)) throw new ArgumentException(closed ? "A closed curve needs at least three points." : "A curve needs at least two points.", nameof(points));
        var p = new Double3[n];
        for (int i = 0; i < n; i++) p[i] = Read(points[i], nameof(points));
        var pieces = new Piece[closed ? n : n - 1];
        for (int i = 0; i < pieces.Length; i++)
        {
            Double3 b = p[i], c = p[(i + 1) % n];
            // Beyond an open end, mirror the next point.
            var a = i > 0 ? p[i - 1] : closed ? p[n - 1] : n == 2 ? b * 2 - c : b * 2 - c + (b - c - (c - p[2])) * .5;
            var d = i + 2 < n ? p[i + 2] : closed ? p[(i + 2) % n] : n == 2 ? c * 2 - b : c * 2 - b + (c - b - (b - p[n - 3])) * .5;
            // Centripetal Catmull-Rom: knots grow with the square root of the distance.
            double ab = Math.Sqrt((b - a).Length), bc = Math.Sqrt((c - b).Length), cd = Math.Sqrt((d - c).Length);
            if (!(bc > 0)) throw new ArgumentException($"Points {i} and {(i + 1) % n} are the same.", nameof(points));
            var into = ab > 0 ? (b - a) * (1 / ab) - (c - a) * (1 / (ab + bc)) + (c - b) * (1 / bc) : (c - b) * (1 / bc);
            var away = cd > 0 ? (c - b) * (1 / bc) - (d - b) * (1 / (bc + cd)) + (d - c) * (1 / cd) : (c - b) * (1 / bc);
            pieces[i] = new(b, b + into * (bc / 3), c - away * (bc / 3), c);
        }
        return new(pieces, closed, null);
    }

    /// <summary>Joined cubic Bezier pieces: a start, then two control points and an end for each piece.</summary>
    public static Curve Bezier(params ReadOnlySpan<Vector3> points)
    {
        if (points.Length < 4 || points.Length % 3 != 1) throw new ArgumentException("Expected 4, 7, 10 or more points in steps of three.", nameof(points));
        var pieces = new Piece[points.Length / 3];
        for (int i = 0; i < pieces.Length; i++)
            pieces[i] = new(Read(points[3 * i], nameof(points)), Read(points[3 * i + 1], nameof(points)),
                Read(points[3 * i + 2], nameof(points)), Read(points[3 * i + 3], nameof(points)));
        for (int i = 1; i < pieces.Length; i++) Smooth(pieces[i - 1], pieces[i], $"piece {i - 1} and piece {i}");
        return new(pieces, false, null);
    }

    /// <summary>A closed circle in the XZ plane around a center. It starts at +Z and passes +X next.</summary>
    public static Curve Circle(float radius, Vector3 center = default) => new(Wind(radius, 0, 1, center), true, null);

    /// <summary>
    /// A coil around the Y axis. It starts at +Z beside the center and passes +X next, or -X for negative turns. The height
    /// is the total climb and may be negative or zero.
    /// </summary>
    public static Curve Helix(float radius, float height, float turns, Vector3 center = default) => new(Wind(radius, height, turns, center), false, null);

    private static Piece[] Wind(float radius, float height, float turns, Vector3 center)
    {
        ShapeMath.Positive(radius, nameof(radius));
        if (!float.IsFinite(height)) throw new ArgumentOutOfRangeException(nameof(height));
        if (!float.IsFinite(turns) || turns == 0 || Math.Abs(turns) > 256) throw new ArgumentOutOfRangeException(nameof(turns));
        var middle = Read(center, nameof(center));
        var pieces = new Piece[Math.Max(1, (int)Math.Ceiling(Math.Abs(turns) * 8.0))];
        double part = (double)turns / pieces.Length, rise = (double)height / pieces.Length;
        // The control points of an arc lie at 4/3 tan(angle / 4) along its tangents.
        double reach = 4 / 3.0 * ShapeMath.Sin(part / 4) / ShapeMath.Cos(part / 4) * radius;
        for (int i = 0; i < pieces.Length; i++)
        {
            Double3 On(int k)
            {
                double at = turns == 1 && height == 0 ? k % pieces.Length * part : k * part;
                return new(radius * ShapeMath.Sin(at), rise * k, radius * ShapeMath.Cos(at));
            }
            Double3 a = On(i), d = On(i + 1), climb = new(0, rise / 3, 0);
            var along = new Double3(a.Z, 0, -a.X) * (reach / radius);
            var back = new Double3(d.Z, 0, -d.X) * (reach / radius);
            pieces[i] = new(middle + a, middle + a + along + climb, middle + d - back - climb, middle + d);
        }
        return pieces;
    }

    /// <summary>
    /// The same curve with Up as near as possible to a direction everywhere, as for a road. Without this, Up follows the
    /// curve and never turns about it, as for a pipe.
    /// </summary>
    public Curve WithUp(Vector3 up)
    {
        var direction = Read(up, nameof(up)).Unit();
        if (direction == default) throw new ArgumentException("Expected a direction.", nameof(up));
        return new(_pieces, Closed, direction);
    }

    /// <summary>This curve followed by another that starts where this one ends and in the same direction. Keeps this curve's Up rule.</summary>
    public Curve Then(Curve next)
    {
        ArgumentNullException.ThrowIfNull(next);
        if (Closed || next.Closed) throw new ArgumentException("A closed curve has no end to join.", nameof(next));
        if ((next._pieces[0].A - _pieces[^1].D).Length > 1e-4 * (1 + Math.Max(_length, next._length)))
            throw new ArgumentException("The next curve must start where this one ends.", nameof(next));
        Smooth(_pieces[^1], next._pieces[0], "the two curves");
        // Close a gap from rounding.
        var pieces = next._pieces.ToArray();
        pieces[0] = pieces[0] with { A = _pieces[^1].D };
        return new([.. _pieces, .. pieces], false, _up);
    }

    private static void Smooth(in Piece before, in Piece after, string where)
    {
        if (Double3.Dot(Direction(before, 1), Direction(after, 0)) < .999) throw new ArgumentException($"There is a corner between {where}.");
    }

    /// <summary>The place at a distance from the start. Distances past an open end stay at the end.</summary>
    public CurvePoint At(float distance)
    {
        if (!float.IsFinite(distance)) throw new ArgumentOutOfRangeException(nameof(distance));
        var (p, t, u, s) = Sample(distance);
        return new(p.Single, t.Single, u.Single, s.Single);
    }

    private double Wrap(double distance) => Closed ? distance - _length * Math.Floor(distance / _length) : Math.Clamp(distance, 0, _length);

    internal Frame Sample(double distance)
    {
        distance = Wrap(distance);
        int low = Find(_distance, distance);
        var (piece, from) = Entry(low);
        double span = _distance[low + 1] - _distance[low], part = span > 0 ? (distance - _distance[low]) / span : 0, t = from + part / Slices;
        double speed = piece.Slope(t).Length;
        if (speed > 0) t = Math.Clamp(t + (distance - _distance[low] - piece.Distance(from, t)) / speed, from, from + 1.0 / Slices);
        var tangent = Direction(piece, t);
        var up = Upright(tangent, _up ?? _ups[low] * (1 - part) + _ups[low + 1] * part);
        var side = Double3.Cross(tangent, up);
        if (_untwist != 0)
        {
            double turn = _untwist * distance / _length;
            up = (up * ShapeMath.Cos(turn) + side * ShapeMath.Sin(turn)).Unit();
            side = Double3.Cross(tangent, up);
        }
        return new(piece.At(t), tangent, up, side);
    }

    private static int Find(double[] table, double value)
    {
        int low = 0, high = table.Length - 1;
        while (high - low > 1)
        {
            int middle = (low + high) / 2;
            if (table[middle] <= value) low = middle;
            else high = middle;
        }
        return low;
    }

    /// <summary>The distance along the curve of its nearest place to a point. Of two equally near places it returns the first.</summary>
    public float Nearest(Vector3 point)
    {
        var p = Read(point, nameof(point));
        // Any knot gives an upper bound. Start with the nearest one so a query near the end of
        // a long track can skip distant pieces even while visiting them in order for ties.
        double bound = double.PositiveInfinity;
        if (_pieces.Length > 1)
        {
            bound = (p - _pieces[^1].D).Length;
            foreach (ref readonly var piece in _pieces.AsSpan())
                bound = Math.Min(bound, (p - piece.A).Length);
        }
        double best = double.PositiveInfinity, at = 0;
        for (int k = 0; k < _pieces.Length; k++)
        {
            ref readonly var piece = ref _pieces[k];
            var a = piece.A;
            if (_pieces.Length > 1)
            {
                // Every chord of a Bezier lies inside any sphere containing its four controls.
                // Leave a little room for rounding at large world coordinates.
                double radius = Math.Max((piece.B - a).Length, Math.Max((piece.C - a).Length, (piece.D - a).Length));
                if ((p - a).Length > Math.Min(bound, best) + radius + (a.Length + radius) * 1e-12) continue;
            }
            for (int j = 0; j < Slices; j++)
            {
                var b = piece.At((j + 1.0) / Slices);
                var chord = b - a;
                double size = Double3.Dot(chord, chord), t = size > 0 ? Math.Clamp(Double3.Dot(p - a, chord) / size, 0, 1) : 0;
                double gap = (a + chord * t - p).Length;
                if (gap < best)
                {
                    int i = k * Slices + j;
                    (best, at) = (gap, _distance[i] + t * (_distance[i + 1] - _distance[i]));
                }
                a = b;
            }
        }
        // Walk to where the way to the point is square to the curve.
        for (int i = 0; i < 4; i++)
        {
            var here = Sample(at);
            double next = Wrap(at + Double3.Dot(p - here.Position, here.Tangent));
            if ((Sample(next).Position - p).Length >= (here.Position - p).Length) break;
            at = next;
        }
        return (float)at;
    }

    /// <summary>
    /// Distances for a sweep, closer together where the curve bends. <paramref name="extra"/> counts pieces needed along the
    /// whole length for something else, such as a width that changes. <paramref name="least"/> stays at every level of detail.
    /// </summary>
    internal double[] Steps(double perTurn, double extra, double least, double detail)
    {
        double total = _bend[^1] * perTurn + extra;
        int count = Math.Max(Closed ? 3 : 1, (int)Math.Ceiling(Math.Max(total * detail, Math.Min(total, least + 8 * _bend[^1])) - 1e-6));
        if (count > 100_000) throw new ArgumentException("The curve bends too often for one sweep. Split it.");
        var steps = new double[count + 1];
        steps[count] = _length;
        int low = 0;
        double Measure(int i) => total > 1e-9 ? (_bend[i] * perTurn + extra * _distance[i] / _length) / total : _distance[i] / _length;
        for (int k = 1; k < count; k++)
        {
            double want = k / (double)count;
            while (low + 2 < _distance.Length && Measure(low + 1) <= want) low++;
            double a = Measure(low), b = Measure(low + 1);
            steps[k] = _distance[low] + (b > a ? Math.Clamp((want - a) / (b - a), 0, 1) : 0) * (_distance[low + 1] - _distance[low]);
        }
        return steps;
    }
}
