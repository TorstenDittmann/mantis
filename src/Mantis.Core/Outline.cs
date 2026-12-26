using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// An immutable flat shape with optional holes, X to the right and Y up. Extrude it, or sweep it along a <see cref="Curve"/>.
/// Curved edges keep their true normals and can be drawn with fewer steps at a distance.
/// </summary>
public sealed class Outline
{
    private readonly OutlineLoop[] _loops;
    // Ready convex parts for shapes that are known to split well. The argument is the level of detail.
    private readonly Func<double, List<Vector2D[]>>? _parts;

    internal ReadOnlySpan<OutlineLoop> Loops => _loops;
    /// <summary>The corners of a box around the shape.</summary>
    public (Vector2 Min, Vector2 Max) Bounds { get; }

    private Outline(OutlineLoop[] loops, Func<double, List<Vector2D[]>>? parts = null)
    {
        (_loops, _parts) = (loops, parts);
        double left = double.PositiveInfinity, low = left, right = double.NegativeInfinity, high = right;
        foreach (var p in loops[0].Flatten(1))
            (left, low, right, high) = (Math.Min(left, p.X), Math.Min(low, p.Y), Math.Max(right, p.X), Math.Max(high, p.Y));
        Bounds = (new((float)left, (float)low), new((float)right, (float)high));
    }

    // Outer edges run counterclockwise and holes clockwise, so the solid part is always on the left.
    internal static Outline From(OutlineLoop outer, params ReadOnlySpan<OutlineLoop> holes)
    {
        var loops = new OutlineLoop[holes.Length + 1];
        loops[0] = outer.Turned(true);
        for (int i = 0; i < holes.Length; i++) loops[i + 1] = holes[i].Turned(false);
        return new(loops);
    }

    /// <summary>
    /// A shape with straight sides, in either order around it. Corners that turn by less than <paramref name="crease"/>
    /// degrees are shaded as one round surface.
    /// </summary>
    public static Outline Polygon(ReadOnlySpan<Vector2> points, float crease = 30)
    {
        if (points.Length < 3) throw new ArgumentException("An outline needs at least three points.", nameof(points));
        return From(OutlineLoop.Lines(points, true, crease));
    }

    /// <summary>A round disc.</summary>
    public static Outline Circle(float radius, int sides = 32)
    {
        ShapeMath.Positive(radius, nameof(radius));
        ShapeMath.Count(sides, 3, nameof(sides));
        return From(new([OutlineEdge.Arc(default, radius, 0, 1, sides)], true, 30));
    }

    /// <summary>
    /// A filled slice of a disc, from +X toward +Y in degrees. Use at least one step per quarter turn.
    /// For a full disc use <see cref="Circle"/> and for a hollow slice use <see cref="Band"/>.
    /// </summary>
    public static Outline Sector(float radius, float from, float degrees, int steps = 16)
    {
        ShapeMath.Positive(radius, nameof(radius));
        if (!float.IsFinite(from)) throw new ArgumentOutOfRangeException(nameof(from));
        if (!(degrees > 0 && degrees < 360)) throw new ArgumentOutOfRangeException(nameof(degrees));
        ShapeMath.Count(steps, (int)Math.Ceiling(degrees / 90.0), nameof(steps));
        var arc = OutlineEdge.Arc(default, radius, from % 360 / 360.0, degrees / 360.0, steps);
        // A semicircle has one straight edge along the diameter.
        OutlineEdge[] edges = degrees == 180
            ? [arc, OutlineEdge.Line(arc.End, arc.Start)]
            : [arc, OutlineEdge.Line(arc.End, default), OutlineEdge.Line(default, arc.Start)];
        return From(new(edges, true, 30));
    }

    /// <summary>A rectangle around the origin, with round corners when <paramref name="corner"/> is above zero.</summary>
    public static Outline Rectangle(float width, float height, float corner = 0, int cornerSteps = 4)
    {
        ShapeMath.Positive(width, nameof(width));
        ShapeMath.Positive(height, nameof(height));
        ShapeMath.Count(cornerSteps, 1, nameof(cornerSteps));
        if (!(corner >= 0) || 2 * corner > Math.Min(width, height)) throw new ArgumentOutOfRangeException(nameof(corner));
        double x = width / 2.0, y = height / 2.0;
        if (corner == 0)
            return Polygon([new((float)-x, (float)-y), new((float)x, (float)-y), new((float)x, (float)y), new((float)-x, (float)y)]);
        double a = x - corner, b = y - corner;
        var edges = new List<OutlineEdge>();
        ReadOnlySpan<Vector2D> centers = [new(a, b), new(-a, b), new(-a, -b), new(a, -b)];
        for (int i = 0; i < 4; i++)
        {
            edges.Add(OutlineEdge.Arc(centers[i], corner, i * .25, .25, cornerSteps));
            var next = OutlineEdge.Arc(centers[(i + 1) % 4], corner, (i + 1) % 4 * .25, .25, cornerSteps);
            if (edges[^1].End != next.Start) edges.Add(OutlineEdge.Line(edges[^1].End, next.Start));
        }
        return From(new([.. edges], true, 30));
    }

    /// <summary>
    /// A bent strip between two radii around the origin, for gutters, arches and half pipes. It starts at an angle in degrees,
    /// measured from +X toward +Y, and covers <paramref name="degrees"/> of the circle.
    /// </summary>
    public static Outline Band(float inner, float outer, float from, float degrees, int steps = 16)
    {
        ShapeMath.Positive(inner, nameof(inner));
        ShapeMath.Positive(outer, nameof(outer));
        ShapeMath.Count(steps, 1, nameof(steps));
        if (outer <= inner) throw new ArgumentOutOfRangeException(nameof(outer), "The outer radius must be larger than the inner one.");
        if (!float.IsFinite(from)) throw new ArgumentOutOfRangeException(nameof(from));
        if (!(degrees > 0) || degrees >= 360) throw new ArgumentOutOfRangeException(nameof(degrees), "Expected more than 0 and less than 360 degrees. Use a circle with a hole for a full ring.");
        double start = from / 360.0, sweep = degrees / 360.0;
        var far = OutlineEdge.Arc(default, outer, start, sweep, steps);
        var near = OutlineEdge.Arc(default, inner, start + sweep, -sweep, steps);
        return new([new([far, OutlineEdge.Line(far.End, near.Start), near, OutlineEdge.Line(near.End, far.Start)], true, 30)],
            detail => Strip(near, far, detail));
    }

    // One quad for each step of two arcs that run against each other.
    private static List<Vector2D[]> Strip(OutlineEdge near, OutlineEdge far, double detail)
    {
        int n = far.StepsAt(detail);
        var parts = new List<Vector2D[]>();
        for (int i = 0; i < n; i++) parts.Add([near.At(n - i, n), far.At(i, n), far.At(i + 1, n), near.At(n - i - 1, n)]);
        return parts;
    }

    /// <summary>A round arch on two legs, standing on Y = 0 with the middle of its opening at X = 0.</summary>
    internal static Outline Arch(float span, float legs, float thickness, int steps)
    {
        double r = span / 2.0, outer = r + thickness;
        var middle = new Vector2D(0, legs);
        var far = OutlineEdge.Arc(middle, outer, 0, .5, steps);
        var near = OutlineEdge.Arc(middle, r, .5, -.5, steps);
        Vector2D a = new(r, 0), b = new(outer, 0), c = new(-outer, 0), d = new(-r, 0);
        OutlineEdge[] edges = legs > 0
            ? [OutlineEdge.Line(a, b), OutlineEdge.Line(b, far.Start), far, OutlineEdge.Line(far.End, c), OutlineEdge.Line(c, d), OutlineEdge.Line(d, near.Start), near, OutlineEdge.Line(near.End, a)]
            : [far, OutlineEdge.Line(far.End, near.Start), near, OutlineEdge.Line(near.End, far.Start)];
        return new([new(edges, true, 30)], detail =>
        {
            var parts = Strip(near, far, detail);
            if (legs > 0)
            {
                parts.Add([a, b, far.Start, near.End]);
                parts.Add([c, d, near.Start, far.End]);
            }
            return parts;
        });
    }

    /// <summary>The same shape with another cut out of it. The hole must lie inside, clear of the edges and of other holes.</summary>
    public Outline WithHole(Outline hole)
    {
        ArgumentNullException.ThrowIfNull(hole);
        if (hole._loops.Length > 1) throw new ArgumentException("A hole cannot have holes of its own.", nameof(hole));
        return new([.. _loops, hole._loops[0].Turned(false)]);
    }

    /// <summary>The same shape somewhere else.</summary>
    public Outline Moved(float x, float y)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y)) throw new ArgumentException("Expected a finite offset.");
        var by = new Vector2D(x, y);
        return new([.. _loops.Select(l => l.Moved(by))],
            _parts is { } parts ? detail => [.. parts(detail).Select(p => p.Select(v => v + by).ToArray())] : null);
    }

    /// <summary>The detail that gives no curved edge more than this many steps for a full circle's worth of bend.</summary>
    internal double DetailFor(int most)
    {
        int steps = _loops.Max(l => l.MostSteps);
        return steps <= most ? 1 : most / (double)steps;
    }

    /// <summary>How far the straight steps stray from the true curves.</summary>
    internal double Stray(double detail) => _loops.Max(l => l.Stray(detail));

    /// <summary>Convex parts that fill the shape, counterclockwise.</summary>
    internal List<Vector2D[]> Convex(double detail)
    {
        if (_parts != null) return _parts(detail);
        var (points, triangles) = Triangulate(detail);
        return [.. Triangulation.Merge(points, triangles, ConvexHull.MaxVertices / 2).Select(Plain).Where(p => p.Length > 2)];
    }

    // Leave out corners that hardly show. A hull cannot tell its faces apart there.
    private static Vector2D[] Plain(Vector2D[] part)
    {
        double size = 0;
        foreach (var p in part) size = Math.Max(size, (p - part[0]).Length);
        var kept = part.ToList();
        for (int i = 0; i < kept.Count && kept.Count > 2;)
        {
            Vector2D a = kept[(i + kept.Count - 1) % kept.Count], b = kept[(i + 1) % kept.Count];
            double length = (b - a).Length;
            if (length > 0 && Vector2D.Area(a, kept[i], b) / length < 1.5e-4 * size) kept.RemoveAt(i);
            else i++;
        }
        return [.. kept];
    }

    internal (Vector2D[] Points, List<(int A, int B, int C)> Triangles) Triangulate(double detail)
    {
        var loops = _loops.Select(l => l.Flatten(detail).Select(p => new Vector2D(p.X, p.Y)).ToArray()).ToArray();
        return ([.. loops.SelectMany(l => l)], Triangulation.Fill(loops));
    }
}

internal readonly record struct Vector2D(double X, double Y)
{
    public Vector2D(Vector2 v) : this(v.X, v.Y) { }
    public double Length => Math.Sqrt(X * X + Y * Y);
    public static Vector2D operator +(Vector2D a, Vector2D b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector2D operator -(Vector2D a, Vector2D b) => new(a.X - b.X, a.Y - b.Y);
    public static Vector2D operator *(Vector2D a, double s) => new(a.X * s, a.Y * s);
    public static double Cross(Vector2D a, Vector2D b) => a.X * b.Y - a.Y * b.X;
    public static double Dot(Vector2D a, Vector2D b) => a.X * b.X + a.Y * b.Y;
    /// <summary>Twice the signed area of a triangle, positive when it runs counterclockwise.</summary>
    public static double Area(Vector2D a, Vector2D b, Vector2D c) => Cross(b - a, c - a);
    public Vector2D Unit() => Length is > 0 and var length ? new(X / length, Y / length) : default;
}

/// <summary>A point of a flattened outline with the outward normals of the edges before and after it.</summary>
internal readonly record struct OutlinePoint(double X, double Y, Vector2D In, Vector2D Out)
{
    public bool Smooth => In == Out;
}

/// <summary>One side of an outline: a line, a circular arc or a Bezier curve.</summary>
internal readonly record struct OutlineEdge
{
    private readonly byte _kind; // 0 line, 1 arc, 2 cubic
    private readonly Vector2D _a, _b, _c, _d;
    private readonly double _radius, _from, _sweep;
    public int Steps { get; }
    public Vector2D Start => At(0, 1);
    public Vector2D End => At(1, 1);

    private OutlineEdge(byte kind, Vector2D a, Vector2D b, Vector2D c, Vector2D d, double radius, double from, double sweep, int steps) =>
        (_kind, _a, _b, _c, _d, _radius, _from, _sweep, Steps) = (kind, a, b, c, d, radius, from, sweep, steps);

    public static OutlineEdge Line(Vector2D a, Vector2D b) => new(0, a, default, default, b, 0, 0, 0, 1);
    public static OutlineEdge Arc(Vector2D center, double radius, double from, double sweep, int steps) => new(1, center, default, default, default, radius, from, sweep, steps);
    public static OutlineEdge Cubic(Vector2D a, Vector2D b, Vector2D c, Vector2D d, int steps) => new(2, a, b, c, d, 0, 0, 0, steps);

    public OutlineEdge Reversed() => _kind == 1 ? Arc(_a, _radius, _from + _sweep, -_sweep, Steps) : new(_kind, _d, _c, _b, _a, 0, 0, 0, Steps);
    public OutlineEdge Moved(Vector2D by) => new(_kind, _a + by, _b + by, _c + by, _d + by, _radius, _from, _sweep, Steps);
    public int StepsAt(double detail) => _kind == 0 ? 1 : ShapeMath.Steps(Steps, detail, _kind == 1 ? Math.Max(1, (int)Math.Ceiling(Math.Abs(_sweep) * 4 - 1e-9)) : 1);
    // For a full circle's worth of bend. A Bezier curve counts as a quarter.
    public double StepsPerTurn => _kind switch { 0 => 0, 1 => Steps / Math.Abs(_sweep), _ => Steps * 4 };

    // Whole fractions of an arc meet the axes exactly.
    public Vector2D At(int step, int of)
    {
        double t = step / (double)of;
        if (_kind == 0) return step == 0 ? _a : step == of ? _d : _a + (_d - _a) * t;
        if (_kind == 1) return _a + new Vector2D(ShapeMath.Cos(_from + _sweep * t), ShapeMath.Sin(_from + _sweep * t)) * _radius;
        double u = 1 - t;
        return step == of ? _d : _a * (u * u * u) + _b * (3 * u * u * t) + _c * (3 * u * t * t) + _d * (t * t * t);
    }

    public Vector2D Normal(int step, int of)
    {
        double t = step / (double)of;
        if (_kind == 1)
        {
            double s = _sweep < 0 ? -1 : 1;
            return new(s * ShapeMath.Cos(_from + _sweep * t), s * ShapeMath.Sin(_from + _sweep * t));
        }
        var way = _d - _a;
        if (_kind == 2)
        {
            double u = 1 - t;
            var slope = (_b - _a) * (u * u) + (_c - _b) * (2 * u * t) + (_d - _c) * (t * t);
            if (slope.Length > 1e-9 * ((_b - _a).Length + (_c - _b).Length + (_d - _c).Length)) way = slope;
            else way = step == 0 ? _c - _a : _d - _b;
        }
        way = way.Unit();
        return new(way.Y, -way.X);
    }

    public double Stray(double detail)
    {
        int n = StepsAt(detail);
        if (_kind == 0) return 0;
        if (_kind == 1) return _radius * ShapeMath.Sagitta(Math.Abs(_sweep) / n);
        // A chord strays by at most an eighth of the second derivative times the step squared.
        double bend = 6 * Math.Max((_a - _b * 2 + _c).Length, (_b - _c * 2 + _d).Length);
        return bend / 8 / n / n;
    }
}

/// <summary>Joined edges, either closed or from one end to the other.</summary>
internal sealed class OutlineLoop
{
    private readonly OutlineEdge[] _edges;
    private readonly bool _closed;
    private readonly float _crease;

    public OutlineLoop(OutlineEdge[] edges, bool closed, float crease)
    {
        if (!(crease >= 0) || crease > 180) throw new ArgumentOutOfRangeException(nameof(crease), "Expected 0 to 180 degrees.");
        (_edges, _closed, _crease) = (edges, closed, crease);
    }

    public static OutlineLoop Lines(ReadOnlySpan<Vector2> points, bool closed, float crease)
    {
        var edges = new List<OutlineEdge>();
        for (int i = 0; i < points.Length - (closed ? 0 : 1); i++)
        {
            Vector2 a = points[i], b = points[(i + 1) % points.Length];
            if (!float.IsFinite(a.X) || !float.IsFinite(a.Y) || !float.IsFinite(b.X) || !float.IsFinite(b.Y))
                throw new ArgumentException("Expected finite points.", nameof(points));
            if (a != b) edges.Add(OutlineEdge.Line(new(a), new(b)));
        }
        if (edges.Count < (closed ? 3 : 1)) throw new ArgumentException("Too few different points.", nameof(points));
        return new([.. edges], closed, crease);
    }

    public bool IsClosed => _closed;
    public int MostSteps => (int)Math.Ceiling(_edges.Max(e => e.StepsPerTurn) - 1e-6);
    public double Stray(double detail) => _edges.Max(e => e.Stray(detail));
    public OutlineLoop Moved(Vector2D by) => new([.. _edges.Select(e => e.Moved(by))], _closed, _crease);
    public OutlineLoop Reversed() => new([.. _edges.Reverse().Select(e => e.Reversed())], _closed, _crease);
    public OutlineEdge First => _edges[0];
    public OutlineEdge Last => _edges[^1];
    public OutlineLoop With(IEnumerable<OutlineEdge> before, IEnumerable<OutlineEdge> after) => new([.. before, .. _edges, .. after], _closed, _crease);

    /// <summary>Twice the signed area, positive when the loop runs counterclockwise.</summary>
    public double Area
    {
        get
        {
            var points = Flatten(1);
            double sum = 0;
            for (int i = 0; i < points.Length; i++)
            {
                var (a, b) = (points[i], points[(i + 1) % points.Length]);
                sum += a.X * b.Y - a.Y * b.X;
            }
            return sum;
        }
    }

    public OutlineLoop Turned(bool counterclockwise)
    {
        double area = Area;
        if (area == 0) throw new ArgumentException("The outline has no area.");
        return area > 0 == counterclockwise ? this : Reversed();
    }

    /// <summary>The corners in order. A closed loop does not repeat the first one.</summary>
    public OutlinePoint[] Flatten(double detail)
    {
        var points = new List<OutlinePoint>();
        double same = ShapeMath.Cos(_crease / 360.0);
        // An open path ends with its last corner, a closed one with the corner before the first.
        void Add(Vector2D at, Vector2D into, Vector2D away)
        {
            double match = Vector2D.Dot(into, away);
            if (match > 1 - 1e-9) into = away;
            else if (match >= same && _crease > 0) into = away = (into + away).Unit();
            points.Add(new(at.X, at.Y, into, away));
        }
        for (int e = 0; e < _edges.Length; e++)
        {
            var edge = _edges[e];
            int n = edge.StepsAt(detail);
            var first = edge.Normal(0, n);
            var before = e > 0 ? _edges[e - 1] : _edges[^1];
            Add(edge.At(0, n), e == 0 && !_closed ? first : before.Normal(1, 1), first);
            for (int i = 1; i < n; i++)
            {
                var normal = edge.Normal(i, n);
                points.Add(new(edge.At(i, n).X, edge.At(i, n).Y, normal, normal));
            }
        }
        if (!_closed) Add(Last.End, Last.Normal(1, 1), Last.Normal(1, 1));
        return [.. points];
    }
}

/// <summary>Fills polygons that have holes, using every corner and no others, so the edges match the walls around them.</summary>
internal static class Triangulation
{
    /// <summary>Triangles by index into the joined loops. The first loop runs counterclockwise, the holes clockwise.</summary>
    public static List<(int A, int B, int C)> Fill(Vector2D[][] loops)
    {
        var points = loops.SelectMany(l => l).ToArray();
        if (points.Length > 8192) throw new ArgumentException("The outline has more than 8192 corners.");
        var ring = Enumerable.Range(0, loops[0].Length).ToList();
        var holes = new List<int[]>();
        int first = loops[0].Length;
        foreach (var hole in loops.Skip(1))
        {
            holes.Add([.. Enumerable.Range(first, hole.Length)]);
            first += hole.Length;
        }
        while (holes.Count > 0) Bridge(points, ring, holes);
        return Clip(points, ring);
    }

    // Join the hole that has the shortest free way to the ring, there and back.
    private static void Bridge(Vector2D[] p, List<int> ring, List<int[]> holes)
    {
        var ways = new List<(double Length, int Hole, int At, int Ring)>();
        for (int h = 0; h < holes.Count; h++)
            for (int i = 0; i < holes[h].Length; i++)
                for (int r = 0; r < ring.Count; r++) ways.Add(((p[holes[h][i]] - p[ring[r]]).Length, h, i, r));
        ways.Sort();
        foreach (var (_, h, i, r) in ways)
        {
            var hole = holes[h];
            Vector2D a = p[ring[r]], b = p[hole[i]];
            if (a == b || !Opens(p, ring, r, b) || !Opens(p, hole, i, a) || Blocked(p, ring, a, b)) continue;
            bool blocked = false;
            foreach (var other in holes) blocked |= Blocked(p, other, a, b);
            if (blocked) continue;
            ring.InsertRange(r + 1, [.. hole[i..], .. hole[..(i + 1)], ring[r]]);
            holes.RemoveAt(h);
            return;
        }
        throw new ArgumentException("A hole touches or crosses the outline, or lies outside it.");
    }

    // Whether the way to a point leaves this corner through the solid part.
    private static bool Opens(Vector2D[] p, IReadOnlyList<int> loop, int i, Vector2D to)
    {
        Vector2D at = p[loop[i]], before = p[loop[(i + loop.Count - 1) % loop.Count]], after = p[loop[(i + 1) % loop.Count]];
        bool left = Vector2D.Area(at, after, to) > 0, right = Vector2D.Area(before, at, to) > 0;
        return Vector2D.Area(before, at, after) > 0 ? left && right : left || right;
    }

    private static bool Blocked(Vector2D[] p, IReadOnlyList<int> loop, Vector2D a, Vector2D b)
    {
        for (int i = 0; i < loop.Count; i++)
        {
            Vector2D c = p[loop[i]], d = p[loop[(i + 1) % loop.Count]];
            if (c != a && c != b && On(a, b, c)) return true;
            if (c == a || c == b || d == a || d == b) continue;
            if (Vector2D.Area(a, b, c) > 0 != Vector2D.Area(a, b, d) > 0 && Vector2D.Area(c, d, a) > 0 != Vector2D.Area(c, d, b) > 0) return true;
        }
        return false;
    }

    private static bool On(Vector2D a, Vector2D b, Vector2D c) =>
        Math.Abs(Vector2D.Area(a, b, c)) <= 1e-12 * Vector2D.Dot(b - a, b - a) && Vector2D.Dot(c - a, b - a) > 0 && Vector2D.Dot(c - b, a - b) > 0;

    private static List<(int A, int B, int C)> Clip(Vector2D[] p, List<int> ring)
    {
        int n = ring.Count;
        int[] at = [.. ring], before = new int[n], after = new int[n];
        for (int i = 0; i < n; i++) (before[i], after[i]) = ((i + n - 1) % n, (i + 1) % n);
        double extent = 0;
        foreach (int i in at) extent = Math.Max(extent, Math.Max(Math.Abs(p[i].X - p[at[0]].X), Math.Abs(p[i].Y - p[at[0]].Y)));
        // Corners that miss a straight line only by rounding must not make a sliver.
        double flat = extent * extent * 1e-7;

        // How square the triangle at a corner is, or a negative number if it cannot be cut off.
        double Score(int i)
        {
            Vector2D a = p[at[before[i]]], b = p[at[i]], c = p[at[after[i]]];
            double area = Vector2D.Area(a, b, c);
            if (area <= flat) return -1;
            for (int j = after[after[i]]; j != before[i]; j = after[j])
            {
                var q = p[at[j]];
                if (q == a || q == b || q == c) continue;
                if (Vector2D.Area(a, b, q) >= -flat && Vector2D.Area(b, c, q) >= -flat && Vector2D.Area(c, a, q) >= -flat) return -1;
            }
            return area / (Vector2D.Dot(b - a, b - a) + Vector2D.Dot(c - b, c - b) + Vector2D.Dot(a - c, a - c));
        }
        var score = new double[n];
        for (int i = 0; i < n; i++) score[i] = Score(i);
        var triangles = new List<(int, int, int)>(n);
        int left = n, start = 0;
        while (left > 3)
        {
            int best = -1;
            int k = start;
            for (int i = 0; i < left; i++, k = after[k])
                if (score[k] > 0 && (best < 0 || score[k] > score[best])) best = k;
            // Cutting one corner off can free others that are not beside it.
            if (best < 0)
            {
                k = start;
                for (int i = 0; i < left; i++, k = after[k])
                {
                    score[k] = Score(k);
                    if (score[k] > 0 && (best < 0 || score[k] > score[best])) best = k;
                }
                if (best < 0)
                {
                    if (flat == 0) throw new ArgumentException("The outline crosses itself.");
                    flat = flat > extent * extent * 1e-13 ? flat * 1e-3 : 0;
                    continue;
                }
            }
            int a = before[best], c = after[best];
            triangles.Add((at[a], at[best], at[c]));
            (after[a], before[c]) = (c, a);
            left--;
            if (start == best) start = c;
            score[a] = Score(a);
            score[c] = Score(c);
        }
        int last = after[start];
        if (Vector2D.Area(p[at[start]], p[at[last]], p[at[after[last]]]) <= 0) throw new ArgumentException("The outline crosses itself.");
        triangles.Add((at[start], at[last], at[after[last]]));

        double filled = triangles.Sum(t => Vector2D.Area(p[t.Item1], p[t.Item2], p[t.Item3])), expected = 0;
        for (int i = 0; i < n; i++) expected += Vector2D.Cross(p[ring[i]] - p[ring[0]], p[ring[(i + 1) % n]] - p[ring[0]]);
        if (Math.Abs(filled - expected) > 1e-6 * expected) throw new ArgumentException("The outline crosses itself.");
        return triangles;
    }

    /// <summary>Join triangles into convex polygons with a limited number of corners.</summary>
    public static List<Vector2D[]> Merge(Vector2D[] p, List<(int A, int B, int C)> triangles, int most)
    {
        var pieces = triangles.Select(t => (List<int>?)[t.A, t.B, t.C]).ToArray();
        var owner = new Dictionary<(int, int), int>();
        for (int i = 0; i < pieces.Length; i++)
            for (int k = 0; k < 3; k++) owner[(pieces[i]![k], pieces[i]![(k + 1) % 3])] = i;
        // Longest shared edges first, which leaves fewer slivers.
        var shared = owner.Keys.Where(e => e.Item1 < e.Item2 && owner.ContainsKey((e.Item2, e.Item1)))
            .OrderByDescending(e => (p[e.Item1] - p[e.Item2]).Length).ThenBy(e => e).ToArray();
        foreach (var (a, b) in shared)
        {
            int one = owner[(a, b)], two = owner[(b, a)];
            if (one == two) continue;
            List<int> left = pieces[one]!, right = pieces[two]!;
            if (left.Count + right.Count - 2 > most) continue;
            // Walk the left piece from b round to a, then the right one from a round to b.
            var joined = new List<int>();
            int i = left.IndexOf(b), j = right.IndexOf(a);
            for (int k = 0; k < left.Count; k++) joined.Add(left[(i + k) % left.Count]);
            for (int k = 1; k < right.Count - 1; k++) joined.Add(right[(j + k) % right.Count]);
            if (joined.Distinct().Count() != joined.Count || !IsConvex(joined.Select(v => p[v]).ToArray())) continue;
            pieces[one] = joined;
            pieces[two] = null;
            for (int k = 0; k < joined.Count; k++) owner[(joined[k], joined[(k + 1) % joined.Count])] = one;
        }
        return [.. pieces.Where(x => x != null).Select(x => x!.Select(v => p[v]).ToArray())];
    }

    public static bool IsConvex(ReadOnlySpan<Vector2D> loop)
    {
        for (int i = 0; i < loop.Length; i++)
        {
            Vector2D a = loop[i], b = loop[(i + 1) % loop.Length], c = loop[(i + 2) % loop.Length];
            if (Vector2D.Area(a, b, c) < -1e-9 * (b - a).Length * (c - b).Length) return false;
        }
        return true;
    }
}
