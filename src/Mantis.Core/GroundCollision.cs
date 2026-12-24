using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// A copy of the height lattice around one shape. The outer ring only tells what lies beside the triangles.
internal sealed class GroundPatch
{
    private float[] _heights = [];
    private int _x0, _z0, _w, _d; // Samples.
    private float _cell;

    /// <summary>The quads under the box, or an empty range.</summary>
    public int X0, Z0, X1, Z1;
    /// <summary>Highest sample of those quads.</summary>
    public float Highest;
    public float Cell => _cell;

    /// <summary>Read the ground under a box grown by a margin. False where the terrain has none.</summary>
    public bool Read(Terrain terrain, Vector3 min, Vector3 max, float margin)
    {
        _cell = terrain.CellSize;
        int limit = terrain.Limit;
        X0 = Quad(min.X - margin, limit);
        Z0 = Quad(min.Z - margin, limit);
        X1 = Quad(max.X + margin, limit) + 1;
        Z1 = Quad(max.Z + margin, limit) + 1;
        (X0, Z0, X1, Z1) = (Math.Max(X0, -limit), Math.Max(Z0, -limit), Math.Min(X1, limit), Math.Min(Z1, limit));
        Highest = float.NegativeInfinity;
        if (X0 >= X1 || Z0 >= Z1) return false;
        (_x0, _z0) = (Math.Max(X0 - 1, -limit), Math.Max(Z0 - 1, -limit));
        (_w, _d) = (Math.Min(X1 + 1, limit) - _x0 + 1, Math.Min(Z1 + 1, limit) - _z0 + 1);
        if (_heights.Length < _w * _d) _heights = new float[Math.Max(_w * _d, _heights.Length * 2)];
        terrain.Read(_x0, _z0, _w, _heights.AsSpan(0, _w * _d));
        for (int z = Z0; z <= Z1; z++)
            for (int x = X0; x <= X1; x++) Highest = MathF.Max(Highest, Height(x, z));
        return true;
    }

    /// <summary>
    /// Continue the ground under a tread to both sides, so the wheel stands on what is below the tread and not on the walls of its rut.
    /// </summary>
    public void Flatten(Vector3 hub, Vector3 axle, float half)
    {
        float level = MathF.Sqrt(axle.X * axle.X + axle.Z * axle.Z);
        if (level < .5f) return;
        (float ax, float az) = (axle.X / level, axle.Z / level);
        // Stay between samples that the tread presses down.
        half = MathF.Max(0, half - _cell);
        var from = _heights.AsSpan(0, _w * _d);
        if (_flat.Length < from.Length) _flat = new float[_heights.Length];
        Highest = float.NegativeInfinity;
        for (int z = 0; z < _d; z++)
            for (int x = 0; x < _w; x++)
            {
                float side = ((_x0 + x) * _cell - hub.X) * ax + ((_z0 + z) * _cell - hub.Z) * az;
                float over = side > half ? side - half : side < -half ? side + half : 0;
                float u = x - over * ax / _cell, v = z - over * az / _cell;
                // The tire bends around what is shorter than its contact patch.
                float height = .5f * At(from, u, v) + .25f * (At(from, u + az, v - ax) + At(from, u - az, v + ax));
                _flat[z * _w + x] = height;
                if (_x0 + x >= X0 && _x0 + x <= X1 && _z0 + z >= Z0 && _z0 + z <= Z1) Highest = MathF.Max(Highest, height);
            }
        (_heights, _flat) = (_flat, _heights);
    }

    // The height between four samples.
    private float At(ReadOnlySpan<float> from, float u, float v)
    {
        (u, v) = (Math.Clamp(u, 0, _w - 1.001f), Math.Clamp(v, 0, _d - 1.001f));
        int i = (int)u, j = (int)v, k = j * _w + i;
        (u, v) = (u - i, v - j);
        return (from[k] * (1 - u) + from[k + 1] * u) * (1 - v) + (from[k + _w] * (1 - u) + from[k + _w + 1] * u) * v;
    }

    private float[] _flat = [];

    // One quad beyond the limit stands for everything outside it, so far positions cannot overflow.
    private int Quad(float at, int limit) => (int)Math.Floor(Math.Clamp((double)at / _cell, -limit - 1d, limit + 1d));

    public float Height(int x, int z) => _heights[(z - _z0) * _w + x - _x0];

    public Vector3 Vertex((int X, int Z) at) => new(at.X * _cell, Height(at.X, at.Z), at.Z * _cell);

    // The six vertices that share an edge with one. Quads are split from their low to their high corner.
    private static readonly (int X, int Z)[] Neighbors = [(1, 0), (1, 1), (0, 1), (-1, 0), (-1, -1), (0, -1)];
    private static ReadOnlySpan<(int X, int Z)> Around => Neighbors;

    /// <summary>
    /// Whether no triangle around a vertex rises farther along a direction. Only then can a shape touch the vertex
    /// along it. This and the check for edges reject the seams between triangles, which would trip a sliding shape.
    /// </summary>
    public bool Protrudes((int X, int Z) at, Vector3 normal)
    {
        foreach (var (dx, dz) in Around)
            if (Rises(at, (at.X + dx, at.Z + dz), normal)) return false;
        return true;
    }

    /// <summary>
    /// Which edges of a triangle stick out, one bit each. Nothing can lie across a flat or a hollow one.
    /// </summary>
    public int Crests(in GroundTriangle t)
    {
        int crests = 0;
        for (int i = 0; i < 3; i++)
        {
            // The vertex across the edge completes a parallelogram with the third corner.
            var (a, b, c) = (t.Corner(i), t.Corner((i + 1) % 3), t.Corner((i + 2) % 3));
            if (!Rises(a, (a.X + b.X - c.X, a.Z + b.Z - c.Z), t.Normal, -1e-4f)) crests |= 1 << i;
        }
        return crests;
    }

    /// <summary>Whether neither triangle beside an edge rises farther along a direction.</summary>
    public bool Protrudes((int X, int Z) from, (int X, int Z) to, Vector3 normal)
    {
        // The two vertices next to both ends lie across from the edge.
        foreach (var (dx, dz) in Around)
            if (Around.Contains((from.X + dx - to.X, from.Z + dz - to.Z)) && Rises(from, (from.X + dx, from.Z + dz), normal)) return false;
        return true;
    }

    private bool Rises((int X, int Z) from, (int X, int Z) to, Vector3 normal, float tolerance = 1e-4f)
    {
        if (to.X < _x0 || to.Z < _z0 || to.X >= _x0 + _w || to.Z >= _z0 + _d) return false;
        var rise = new Vector3((to.X - from.X) * _cell, Height(to.X, to.Z) - Height(from.X, from.Z), (to.Z - from.Z) * _cell);
        return Dot(normal, rise) > tolerance * _cell;
    }

    /// <summary>The height under a point inside the patch.</summary>
    public float HeightUnder(Vector3 p)
    {
        double u = (double)p.X / _cell, v = (double)p.Z / _cell;
        int x = Math.Clamp((int)Math.Floor(u), X0, X1 - 1), z = Math.Clamp((int)Math.Floor(v), Z0, Z1 - 1);
        return new TerrainFace(Height(x, z), Height(x + 1, z), Height(x, z + 1), Height(x + 1, z + 1), u - x >= v - z, x, z, _cell).Height(u, v);
    }
}

// One terrain triangle, counter-clockwise seen from above.
internal ref struct GroundTriangle
{
    public (int X, int Z) CornerA, CornerB, CornerC;
    public Vector3 A, B, C, Normal;

    public GroundTriangle(GroundPatch patch, int x, int z, bool lower)
    {
        CornerA = (x, z);
        (CornerB, CornerC) = lower ? ((x + 1, z + 1), (x + 1, z)) : ((x, z + 1), (x + 1, z + 1));
        (A, B, C) = (patch.Vertex(CornerA), patch.Vertex(CornerB), patch.Vertex(CornerC));
        Normal = RigidMath.Normalize(Cross(B - A, C - A));
    }

    public readonly Vector3 this[int i] => i == 0 ? A : i == 1 ? B : C;
    public readonly (int X, int Z) Corner(int i) => i == 0 ? CornerA : i == 1 ? CornerB : CornerC;
}

/// <summary>Contacts of one shape with the ground, gathered into one manifold for each direction.</summary>
internal sealed class GroundContacts
{
    // Four points that span the largest area, and up to four between them where the ground bulges.
    private const int MaxPoints = 8;
    private const int Room = 24;
    private Vector3[] _normals = new Vector3[8];
    private int[] _counts = new int[8];
    private ManifoldPoint[] _points = new ManifoldPoint[8 * Room];

    public int Count { get; private set; }

    public void Clear() => Count = 0;

    public void Add(Vector3 normal, in ManifoldPoint point)
    {
        int c = 0;
        while (c < Count && Dot(_normals[c], normal) < .999f) c++;
        if (c == Count)
        {
            if (Count == _normals.Length)
            {
                Array.Resize(ref _normals, Count * 2);
                Array.Resize(ref _counts, Count * 2);
                Array.Resize(ref _points, Count * 2 * Room);
            }
            _normals[c] = normal;
            _counts[c] = 0;
            Count++;
        }
        var points = _points.AsSpan(c * Room, Room);
        // Triangles share their corners and edges.
        foreach (ref var p in points[.._counts[c]])
        {
            var d = p.Position - point.Position;
            if (Dot(d, d) >= 1e-6f) continue;
            if (point.Separation < p.Separation) p = point;
            return;
        }
        if (_counts[c] == Room) _counts[c] = Reduce(points, Room, normal);
        points[_counts[c]++] = point;
    }

    /// <summary>The points of one manifold, reduced to the ones that matter.</summary>
    public ReadOnlySpan<ManifoldPoint> Manifold(int index, out Vector3 normal)
    {
        normal = _normals[index];
        var points = _points.AsSpan(index * Room, Room);
        return points[..Reduce(points, _counts[index], normal)];
    }

    private static int Reduce(Span<ManifoldPoint> points, int count, Vector3 normal)
    {
        if (count <= 4) return count;
        Vector3 middle = default;
        for (int i = 0; i < count; i++) middle += points[i].Position;
        middle = Scale(middle, 1f / count);
        // The outermost points first. Taking the deepest first would flip between equal ones on flat ground.
        Pull(points, 0, Farthest(points, 0, count, middle));
        Pull(points, 1, Farthest(points, 1, count, points[0].Position));
        for (int side = 2; side < 4; side++)
        {
            int best = side;
            float most = float.NegativeInfinity;
            for (int i = side; i < count; i++)
            {
                float area = Dot(Cross(points[1].Position - points[0].Position, points[i].Position - points[0].Position), normal);
                if (side == 3) area = -area;
                if (area > most) (most, best) = (area, i);
            }
            Pull(points, side, best);
        }
        // A body can rest on a stone between its corners. On flat ground nothing lies deeper than they do.
        float level = (points[0].Separation + points[1].Separation + points[2].Separation + points[3].Separation) / 4 - 1e-4f;
        int kept = 4;
        for (; kept < Math.Min(count, MaxPoints); kept++)
        {
            int deepest = kept;
            for (int i = kept + 1; i < count; i++)
                if (points[i].Separation < points[deepest].Separation) deepest = i;
            if (points[deepest].Separation >= level) break;
            Pull(points, kept, deepest);
        }
        return kept;
    }

    private static int Farthest(ReadOnlySpan<ManifoldPoint> points, int from, int count, Vector3 origin)
    {
        int best = from;
        float most = -1;
        for (int i = from; i < count; i++)
        {
            var d = points[i].Position - origin;
            if (Dot(d, d) > most) (most, best) = (Dot(d, d), i);
        }
        return best;
    }

    private static void Pull(Span<ManifoldPoint> points, int to, int from) => (points[to], points[from]) = (points[from], points[to]);
}

// Spheres and hulls against heightmap terrain. The ground is solid all the way down, so a shape below it is
// pushed up. Every normal points out of the ground.
internal static class GroundCollision
{
    // Prefer the triangle's plane, which gives a stable multi-point manifold.
    private const float Tolerance = .5f * RigidWorld.LinearSlop;

    /// <summary>Find the contacts within a margin. The patch must cover the shape's box grown by it.</summary>
    public static void Collide(RigidPart part, GroundPatch patch, float margin, GroundContacts contacts)
    {
        bool under = part.Shape.Kind == RigidShapeKind.Sphere && part.Center.Y < patch.HeightUnder(part.Center);
        bool capsule = part.Shape.Kind == RigidShapeKind.Capsule;
        bool underA = capsule && part.Points[0].Y < patch.HeightUnder(part.Points[0]), underB = capsule && part.Points[1].Y < patch.HeightUnder(part.Points[1]);
        Span<EdgeArc> arcs = stackalloc EdgeArc[part.Shape.Hull?.Edges.Length ?? 0];
        Prepare(part, arcs);
        for (int z = patch.Z0; z < patch.Z1; z++)
            for (int x = patch.X0; x < patch.X1; x++)
                for (int side = 0; side < 2; side++)
                {
                    var triangle = new GroundTriangle(patch, x, z, side == 0);
                    if (part.Min.Y - margin > MathF.Max(triangle.A.Y, MathF.Max(triangle.B.Y, triangle.C.Y))) continue;
                    if (capsule)
                    {
                        Sphere(part.Points[0], part.Shape.Radius, patch, triangle, underA, margin, contacts, 0);
                        Sphere(part.Points[1], part.Shape.Radius, patch, triangle, underB, margin, contacts, 1);
                        Middle(part, patch, triangle, margin, contacts);
                    }
                    else if (part.Shape.Hull is null) Sphere(part.Center, part.Shape.Radius, patch, triangle, under, margin, contacts, 0);
                    else Hull(part, arcs, patch, triangle, margin, contacts, (uint)((x * 73856093 ^ z * 19349663) * 2 + side));
                }
    }

    /// <summary>
    /// A lower bound on the distance to the ground, negative when they overlap. It never exceeds the reach, and
    /// the patch must cover the shape's box grown by that.
    /// </summary>
    public static float Separation(RigidPart part, GroundPatch patch, float reach)
    {
        if (part.Shape.Kind == RigidShapeKind.Capsule) return Capsule(part, patch, reach);
        bool round = part.Shape.Hull is null;
        if (round && part.Center.Y < patch.HeightUnder(part.Center))
        {
            // The plane of the triangle above can lie nearer than the surface itself, never farther.
            float depth = float.NegativeInfinity;
            for (int z = patch.Z0; z < patch.Z1; z++)
                for (int x = patch.X0; x < patch.X1; x++)
                    for (int side = 0; side < 2; side++)
                        if (new GroundTriangle(patch, x, z, side == 0) is var t && Covers(t, part.Center))
                            depth = MathF.Max(depth, Dot(t.Normal, part.Center - t.A));
            return MathF.Min(depth, 0) - part.Shape.Radius;
        }
        float least = reach;
        Span<EdgeArc> arcs = stackalloc EdgeArc[part.Shape.Hull?.Edges.Length ?? 0];
        Prepare(part, arcs);
        for (int z = patch.Z0; z < patch.Z1; z++)
            for (int x = patch.X0; x < patch.X1; x++)
                for (int side = 0; side < 2; side++)
                {
                    var triangle = new GroundTriangle(patch, x, z, side == 0);
                    if (part.Min.Y - MathF.Max(triangle.A.Y, MathF.Max(triangle.B.Y, triangle.C.Y)) >= least) continue;
                    least = MathF.Min(least, round ? Length(part.Center - Closest(triangle, part.Center, out _)) - part.Shape.Radius
                        : Separate(part, arcs, triangle, 7, least).Most);
                }
        return least;
    }

    private static float Capsule(RigidPart part, GroundPatch patch, float reach)
    {
        Vector3 a = part.Points[0], b = part.Points[1];
        float low = MathF.Min(a.Y - patch.HeightUnder(a), b.Y - patch.HeightUnder(b)), least = reach + part.Shape.Radius;
        Span<Vector3> corners = stackalloc Vector3[3];
        for (int z = patch.Z0; z < patch.Z1; z++)
            for (int x = patch.X0; x < patch.X1; x++)
                for (int side = 0; side < 2; side++)
                {
                    var t = new GroundTriangle(patch, x, z, side == 0);
                    if (part.Min.Y + part.Shape.Radius - MathF.Max(t.A.Y, MathF.Max(t.B.Y, t.C.Y)) >= least) continue;
                    (corners[0], corners[1], corners[2]) = (t.A, t.B, t.C);
                    least = MathF.Min(least, RigidDistance.Between(corners, part.Points).Distance);
                }
        // An end below the ground lies no deeper than straight up, and a sunken core counts as at least touching.
        return (low < 0 ? MathF.Min(0, .5f * low) : least) - part.Shape.Radius;
    }

    private static bool Covers(in GroundTriangle t, Vector3 p)
    {
        for (int i = 0; i < 3; i++)
            if (Dot(Side(t[i], t[(i + 1) % 3]), p - t[i]) > 0) return false;
        return true;
    }

    // The horizontal direction out of the triangle across one of its edges.
    private static Vector3 Side(Vector3 from, Vector3 to) => new(from.Z - to.Z, 0, to.X - from.X);

    // The straight part of a capsule can lie across a crest between its ends.
    private static void Middle(RigidPart part, GroundPatch patch, in GroundTriangle t, float margin, GroundContacts contacts)
    {
        var points = part.Points;
        int crests = patch.Crests(t);
        for (int e = 0; e < 3; e++)
        {
            if ((crests & 1 << e) == 0) continue;
            int next = (e + 1) % 3;
            var (on, core) = RigidCollision.SegmentClosest(t[e], t[next], points[0], points[1]);
            if (core == points[0] || core == points[1]) continue;
            var d = core - on;
            float distance = Length(d);
            if (distance - part.Shape.Radius > margin || distance < 1e-6f) continue;
            var normal = Scale(d, 1 / distance);
            if (core.Y < patch.HeightUnder(core)) (normal, distance) = (-normal, -distance);
            if (on == t[e] ? patch.Protrudes(t.Corner(e), normal) : on == t[next] ? patch.Protrudes(t.Corner(next), normal) : patch.Protrudes(t.Corner(e), t.Corner(next), normal))
                contacts.Add(normal, Middle(on, normal, distance - part.Shape.Radius, 2));
        }
    }

    private static void Sphere(Vector3 c, float radius, GroundPatch patch, in GroundTriangle t, bool under, float margin, GroundContacts contacts, uint id)
    {
        if (under)
        {
            if (!Covers(t, c)) return;
            float depth = Dot(t.Normal, c - t.A);
            contacts.Add(t.Normal, Middle(c - Scale(t.Normal, depth), t.Normal, depth - radius, id));
            return;
        }
        var surface = Closest(t, c, out int corners);
        var d = c - surface;
        float distance = Length(d);
        if (distance - radius > margin) return;
        var normal = t.Normal;
        if (corners != 7 && distance > 1e-6f)
        {
            normal = Scale(d, 1 / distance);
            // Another triangle is nearer than one that is touched on an inner seam.
            if (!(corners switch
            {
                1 => patch.Protrudes(t.CornerA, normal),
                2 => patch.Protrudes(t.CornerB, normal),
                4 => patch.Protrudes(t.CornerC, normal),
                3 => patch.Protrudes(t.CornerA, t.CornerB, normal),
                5 => patch.Protrudes(t.CornerA, t.CornerC, normal),
                _ => patch.Protrudes(t.CornerB, t.CornerC, normal)
            })) return;
        }
        else if (Dot(t.Normal, d) < 0) return;
        contacts.Add(normal, Middle(surface, normal, distance - radius, id));
    }

    // Halfway between a point on the ground and the shape above it.
    private static ManifoldPoint Middle(Vector3 ground, Vector3 normal, float separation, uint id) =>
        new() { Position = ground + Scale(normal, separation * .5f), Separation = separation, Id = id };

    // The closest point of a triangle, and a bit for each corner of the feature that it lies on (Ericson, 2005).
    private static Vector3 Closest(in GroundTriangle t, Vector3 p, out int corners) => Closest(t.A, t.B, t.C, t.Normal, p, out corners);

    internal static Vector3 Closest(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Vector3 p, out int corners)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a, bp = p - b, cp = p - c;
        float d1 = Dot(ab, ap), d2 = Dot(ac, ap), d3 = Dot(ab, bp), d4 = Dot(ac, bp), d5 = Dot(ab, cp), d6 = Dot(ac, cp);
        corners = 1;
        if (d1 <= 0 && d2 <= 0) return a;
        corners = 2;
        if (d3 >= 0 && d4 <= d3) return b;
        corners = 4;
        if (d6 >= 0 && d5 <= d6) return c;
        corners = 3;
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + Scale(ab, d1 / (d1 - d3));
        corners = 5;
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + Scale(ac, d2 / (d2 - d6));
        corners = 6;
        float va = d3 * d6 - d5 * d4;
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + Scale(c - b, (d4 - d3) / (d4 - d3 + (d5 - d6)));
        corners = 7;
        return p - Scale(normal, Dot(normal, ap));
    }

    private struct Axes
    {
        public float Plane, Face, Edge;
        public int FaceIndex, GroundEdge, HullEdge;
        public Vector3 EdgeNormal;
        public readonly float Most => MathF.Max(Plane, MathF.Max(Face, Edge));
    }

    // The normals beside an edge, negated, and their cross product.
    private struct EdgeArc
    {
        public Vector3 U, V, VxU;
    }

    private static void Prepare(RigidPart part, Span<EdgeArc> arcs)
    {
        for (int j = 0; j < arcs.Length; j++)
        {
            var edge = part.Shape.Hull!.Edges[j];
            Vector3 u = -part.Normals[edge.Left], v = -part.Normals[edge.Right];
            arcs[j] = new() { U = u, V = v, VxU = Cross(v, u) };
        }
    }

    // Separating axes between a hull and the column below a triangle. Any of them beyond the limit proves both apart.
    private static Axes Separate(RigidPart part, ReadOnlySpan<EdgeArc> arcs, in GroundTriangle t, int crests, float limit)
    {
        var axes = new Axes { Face = float.NegativeInfinity, Edge = float.NegativeInfinity, FaceIndex = -1, GroundEdge = -1 };
        float support = float.PositiveInfinity;
        foreach (var v in part.Vertices) support = MathF.Min(support, Dot(t.Normal, v - t.A));
        axes.Plane = support;
        if (support > limit) return axes;
        for (int f = 0; f < part.Normals.Length; f++)
        {
            var n = part.Normals[f];
            // The column has no bottom to separate from a face that looks up.
            if (n.Y > 1e-3f) continue;
            float s = MathF.Min(Dot(n, t.A), MathF.Min(Dot(n, t.B), Dot(n, t.C))) - part.Offsets[f];
            if (s > axes.Face) (axes.Face, axes.FaceIndex) = (s, f);
            if (s > limit) return axes;
        }
        // Edge pairs that form a face of the Minkowski difference, as in RigidCollision.
        var edges = part.Shape.Hull!.Edges;
        for (int i = 0; i < 3; i++)
        {
            if ((crests & 1 << i) == 0) continue;
            Vector3 p1 = t[i], e1 = t[(i + 1) % 3] - p1, u1 = t.Normal, v1 = RigidMath.Normalize(Side(p1, t[(i + 1) % 3])), vxu = Cross(v1, u1);
            for (int j = 0; j < arcs.Length; j++)
            {
                ref readonly var arc = ref arcs[j];
                float cba = Dot(arc.U, vxu), dba = Dot(arc.V, vxu);
                if (!(cba * dba < 0)) continue;
                float adc = Dot(u1, arc.VxU), bdc = Dot(v1, arc.VxU);
                if (!(adc * bdc < 0 && cba * bdc > 0)) continue;
                var p2 = part.Vertices[edges[j].A];
                var e2 = part.Vertices[edges[j].B] - p2;
                var n = Cross(e1, e2);
                float length = Length(n);
                if (length < 1e-3f * Length(e1) * Length(e2)) continue;
                n = Scale(n, 1 / length);
                if (Dot(n, u1) + Dot(n, v1) < 0) n = -n;
                float s = Dot(n, p2 - p1);
                if (s > axes.Edge) (axes.Edge, axes.GroundEdge, axes.HullEdge, axes.EdgeNormal) = (s, i, j, n);
                if (s > limit) return axes;
            }
        }
        return axes;
    }

    private static void Hull(RigidPart part, ReadOnlySpan<EdgeArc> arcs, GroundPatch patch, in GroundTriangle t, float margin, GroundContacts contacts, uint tag)
    {
        var axes = Separate(part, arcs, t, patch.Crests(t), margin);
        if (axes.Most > margin) return;
        // Take the shallowest direction in which the ground protrudes. The others belong to a neighboring triangle.
        float crest = MathF.Max(axes.Edge, axes.Face);
        bool edgeFirst = axes.Edge > axes.Face + Tolerance;
        if (crest > axes.Plane + Tolerance && Crest(axes, t, axes.Plane + Tolerance)) return;
        if (OntoTriangle(part, t, margin, contacts, tag) || crest > axes.Plane + Tolerance) return;
        Crest(axes, t, float.NegativeInfinity);

        bool Crest(in Axes axes, in GroundTriangle t, float limit) => edgeFirst
            ? OntoEdge(part, patch, axes, t, limit, contacts, tag) || OntoFace(part, patch, axes, t, limit, margin, contacts, tag)
            : OntoFace(part, patch, axes, t, limit, margin, contacts, tag) || OntoEdge(part, patch, axes, t, limit, contacts, tag);
    }

    // Two edges that cross.
    private static bool OntoEdge(RigidPart part, GroundPatch patch, in Axes axes, in GroundTriangle t, float limit, GroundContacts contacts, uint tag)
    {
        int a = axes.GroundEdge, b = (a + 1) % 3;
        if (a < 0 || axes.Edge <= limit || !patch.Protrudes(t.Corner(a), t.Corner(b), axes.EdgeNormal)) return false;
        var edge = part.Shape.Hull!.Edges[axes.HullEdge];
        var (ground, above) = RigidCollision.SegmentClosest(t[a], t[b], part.Vertices[edge.A], part.Vertices[edge.B]);
        // The lines can cross beyond the ends of the edges, where nothing touches.
        var aside = above - ground - Scale(axes.EdgeNormal, axes.Edge);
        if (Dot(aside, aside) > RigidWorld.LinearSlop * RigidWorld.LinearSlop) return false;
        contacts.Add(axes.EdgeNormal, Middle(ground, axes.EdgeNormal, axes.Edge, Mix(tag, 0x100u + (uint)(a << 12 | axes.HullEdge))));
        return true;
    }

    internal struct ClipVertex
    {
        public Vector3 Position;
        public uint Id;
    }

    // A crest or a peak carries a face of the hull: keep the part of the triangle within that face.
    private static bool OntoFace(RigidPart part, GroundPatch patch, in Axes axes, in GroundTriangle t, float limit, float margin, GroundContacts contacts, uint tag)
    {
        int face = axes.FaceIndex;
        if (face < 0 || axes.Face <= limit) return false;
        var hull = part.Shape.Hull!;
        int start = hull.FaceStart[face], sides = hull.FaceStart[face + 1] - start;
        Span<ClipVertex> polygon = stackalloc ClipVertex[ConvexHull.MaxVertices + 4], scratch = stackalloc ClipVertex[ConvexHull.MaxVertices + 4];
        for (int i = 0; i < 3; i++) polygon[i] = new() { Position = t[i], Id = Mix(tag, (uint)i) };
        int count = 3;
        var n = part.Normals[face];
        for (int i = 0; i < sides && count > 0; i++)
        {
            Vector3 a = part.Vertices[hull.FaceVertices[start + i]], b = part.Vertices[hull.FaceVertices[start + (i + 1) % sides]];
            count = Clip(polygon, scratch, count, Cross(b - a, n), a, (uint)i);
        }
        if (count == 0) return false;
        int top = 0;
        for (int i = 1; i < count; i++)
            if (Dot(n, polygon[i].Position - polygon[top].Position) < 0) top = i;
        // Its highest point lies on a corner or an edge of the triangle, or the face does not rest on a crest.
        int first = -1, second = -1;
        for (int i = 0; i < 3; i++)
        {
            var side = Side(t[i], t[(i + 1) % 3]);
            if (MathF.Abs(Dot(side, polygon[top].Position - t[i])) > 1e-3f * patch.Cell * Length(side)) continue;
            if (first < 0) first = i;
            else second = i;
        }
        if (first < 0) return false;
        if (second < 0)
        {
            // An edge carries the face along its length. One that rises through it touches the rim of the face instead.
            int next = (first + 1) % 3;
            var edge = t[next] - t[first];
            if (MathF.Abs(Dot(edge, n)) > .1f * Length(edge) || !patch.Protrudes(t.Corner(first), t.Corner(next), -n)) return false;
        }
        // Edges i and i + 1 meet in corner i + 1.
        else if (!patch.Protrudes(t.Corner(second - first == 1 ? second : 0), -n)) return false;
        bool any = false;
        foreach (ref readonly var p in polygon[..count])
        {
            float s = Dot(n, p.Position) - part.Offsets[face];
            if (s > margin) continue;
            contacts.Add(-n, Middle(p.Position, -n, s, p.Id));
            any = true;
        }
        return any;
    }

    // Keep what lies straight above or below the triangle of the hull face that looks at it. The triangles then
    // divide the hull between them, and a steep one beside a ledge claims nothing that rests on the ledge.
    private static bool OntoTriangle(RigidPart part, in GroundTriangle t, float margin, GroundContacts contacts, uint tag)
    {
        var hull = part.Shape.Hull!;
        int face = 0, deepest = 0;
        bool any = false;
        float least = float.PositiveInfinity, low = float.PositiveInfinity;
        for (int f = 0; f < part.Normals.Length; f++)
            if (Dot(part.Normals[f], t.Normal) is var d && d < least) (least, face) = (d, f);
        for (int i = 0; i < part.Vertices.Length; i++)
            if (Dot(part.Vertices[i] - t.A, t.Normal) is var d && d < low) (low, deepest) = (d, i);
        Span<ClipVertex> polygon = stackalloc ClipVertex[ConvexHull.MaxVertices + 4], scratch = stackalloc ClipVertex[ConvexHull.MaxVertices + 4];
        int count = 0;
        for (int i = hull.FaceStart[face]; i < hull.FaceStart[face + 1]; i++)
            polygon[count++] = new() { Position = part.Vertices[hull.FaceVertices[i]], Id = Corner(hull.FaceVertices[i]) };
        for (int i = 0; i < 3 && count > 0; i++)
            count = Clip(polygon, scratch, count, Side(t[i], t[(i + 1) % 3]), t[i], tag + (uint)i);
        foreach (ref readonly var p in polygon[..count]) Add(p.Position, p.Id, t);
        // The lowest corner of a slanted hull need not belong to that face.
        if (Covers(t, part.Vertices[deepest])) Add(part.Vertices[deepest], Corner(deepest), t);
        return any;

        void Add(Vector3 p, uint id, in GroundTriangle t)
        {
            float s = Dot(t.Normal, p - t.A);
            if (s > margin) return;
            contacts.Add(t.Normal, Middle(p - Scale(t.Normal, s), t.Normal, s, id));
            any = true;
        }
        // A corner keeps its impulse while it slides from one triangle to the next.
        static uint Corner(int vertex) => 0x8000_0000u | (uint)vertex;
    }

    // Cut a polygon to the inner side of a plane.
    internal static int Clip(Span<ClipVertex> polygon, Span<ClipVertex> scratch, int count, Vector3 side, Vector3 on, uint tag)
    {
        int kept = 0;
        for (int k = 0; k < count; k++)
        {
            ref readonly var p = ref polygon[k];
            ref readonly var q = ref polygon[(k + 1) % count];
            float dp = Dot(side, p.Position - on), dq = Dot(side, q.Position - on);
            if (dp <= 0) scratch[kept++] = p;
            if (dp <= 0 != dq <= 0)
                scratch[kept++] = new() { Position = p.Position + Scale(q.Position - p.Position, dp / (dp - dq)), Id = Mix(Mix(p.Id, q.Id), tag) };
        }
        scratch[..kept].CopyTo(polygon);
        return kept;
    }

    internal static uint Mix(uint a, uint b)
    {
        uint h = (a ^ b * 0x9E3779B1u) * 0x85EBCA6Bu;
        return (h ^ h >> 15) & 0x7FFF_FFFFu;
    }
}
