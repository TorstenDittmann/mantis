using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// An immutable convex polyhedron in its own local frame. Coplanar triangles are merged into
/// polygon faces, so a box has six quads and twelve edges. Share one hull between many bodies.
/// </summary>
public sealed class ConvexHull
{
    /// <summary>
    /// The most vertices a hull starts with, and the most that one face can have. Cutting can add a few more. Collision
    /// cost grows with the edge count squared.
    /// </summary>
    public const int MaxVertices = 64;

    internal readonly Vector3[] Vertices;
    internal readonly Vector3[] Normals;
    internal readonly float[] Offsets;
    // Face f uses FaceVertices[FaceStart[f]..FaceStart[f + 1]], counter-clockwise about its normal.
    internal readonly int[] FaceStart;
    internal readonly int[] FaceVertices;
    // Each undirected edge once: endpoints and the faces on either side.
    internal readonly (int A, int B, int Left, int Right)[] Edges;
    internal readonly Vector3 Centroid;
    // Second moment ∫ r rᵀ dV about the centroid, at unit density.
    internal readonly Mat3 Covariance;
    // Which faces a cut made, or null when none did.
    private readonly bool[]? _inner;
    private readonly Plane[] _cuts = [];

    private ConvexHull(Vector3[] vertices, List<int[]> faces, bool[]? inner = null, Plane[]? cuts = null, Vector3 offset = default)
    {
        Vertices = vertices;
        _inner = inner;
        _cuts = cuts ?? [];
        Offset = offset;
        Normals = new Vector3[faces.Count];
        Offsets = new float[faces.Count];
        FaceStart = new int[faces.Count + 1];
        var loop = new List<int>();
        var edges = new Dictionary<(int, int), int>();
        var edgeList = new List<(int A, int B, int Left, int Right)>();
        for (int f = 0; f < faces.Count; f++)
        {
            var face = faces[f];
            FaceStart[f] = loop.Count;
            loop.AddRange(face);
            // Newell's method is exact for planar polygons with axis-aligned normals.
            Vector3 normal = default;
            for (int i = 0; i < face.Length; i++)
            {
                Vector3 a = vertices[face[i]], b = vertices[face[(i + 1) % face.Length]];
                normal += new Vector3((a.Y - b.Y) * (a.Z + b.Z), (a.Z - b.Z) * (a.X + b.X), (a.X - b.X) * (a.Y + b.Y));
            }
            normal = Normalize(normal);
            float reach = float.NegativeInfinity;
            foreach (var v in face) reach = MathF.Max(reach, Dot(normal, vertices[v]));
            Normals[f] = normal;
            Offsets[f] = reach;
            for (int i = 0; i < face.Length; i++)
            {
                int a = face[i], b = face[(i + 1) % face.Length];
                if (edges.TryGetValue((b, a), out int twin))
                    edgeList[twin] = edgeList[twin] with { Right = f };
                else
                {
                    edges[(a, b)] = edgeList.Count;
                    edgeList.Add((a, b, f, -1));
                }
            }
        }
        FaceStart[faces.Count] = loop.Count;
        FaceVertices = [.. loop];
        Edges = [.. edgeList];
        foreach (var edge in Edges)
            if (edge.Right < 0) throw new ArgumentException("The hull is not closed.");

        // Integrate tetrahedra from a point inside the hull (Blow and Binstock, 2004).
        var reference = Vector3.Zero;
        foreach (var v in vertices) reference += v;
        reference = Scale(reference, 1f / vertices.Length);
        var canonical = new Mat3(2, 1, 1, 1, 2, 1, 1, 1, 2) * (1f / 120);
        float volume = 0;
        Vector3 moment = default;
        Mat3 covariance = Mat3.Zero;
        for (int f = 0; f < faces.Count; f++)
        {
            var face = faces[f];
            var a = vertices[face[0]] - reference;
            for (int i = 1; i + 1 < face.Length; i++)
            {
                Vector3 b = vertices[face[i]] - reference, c = vertices[face[i + 1]] - reference;
                float det = Dot(a, Cross(b, c));
                var columns = new Mat3(a.X, b.X, c.X, a.Y, b.Y, c.Y, a.Z, b.Z, c.Z);
                covariance += columns * canonical * columns.Transpose() * det;
                volume += det / 6;
                moment += Scale(a + b + c, det / 24);
            }
        }
        if (!(volume > 0)) throw new ArgumentException("The hull has no volume.");
        var center = Scale(moment, 1 / volume);
        Volume = volume;
        Centroid = reference + center;
        Covariance = covariance - Mat3.Outer(center, center) * volume;
    }

    /// <summary>Vertices of the hull in its local frame.</summary>
    public ReadOnlySpan<Vector3> Points => Vertices;

    /// <summary>Volume in cubic world units.</summary>
    public float Volume { get; }

    public int FaceCount => Normals.Length;

    /// <summary>One flat face: indices into <see cref="Points"/>, counter-clockwise seen from outside, and its normal.</summary>
    public ReadOnlySpan<int> Face(int index, out Vector3 normal)
    {
        normal = Normals[index];
        return FaceVertices.AsSpan(FaceStart[index], FaceStart[index + 1] - FaceStart[index]);
    }

    /// <summary>Whether a face was inside the solid until a cut opened it.</summary>
    public bool IsInside(int face) => _inner is not null && _inner[face];

    /// <summary>
    /// The planes that cut this hull out of a larger solid, in the frame of that solid. Their normals point away
    /// from what is left. Empty for a hull that is still whole.
    /// </summary>
    public ReadOnlySpan<Plane> Cuts => _cuts;

    /// <summary>Where this hull's origin lay in the solid it was cut from. Add it to a point to get its place in that solid.</summary>
    public Vector3 Offset { get; }

    public int EdgeCount => Edges.Length;

    /// <summary>A box centered on the origin.</summary>
    public static ConvexHull Box(Vector3 halfSize)
    {
        if (!Physics3D.Finite(halfSize) || halfSize.X <= 0 || halfSize.Y <= 0 || halfSize.Z <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfSize));
        Span<Vector3> corners = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
            corners[i] = new((i & 1) == 0 ? -halfSize.X : halfSize.X, (i & 2) == 0 ? -halfSize.Y : halfSize.Y,
                (i & 4) == 0 ? -halfSize.Z : halfSize.Z);
        int[][] faces = [[0, 4, 6, 2], [1, 3, 7, 5], [0, 1, 5, 4], [2, 6, 7, 3], [0, 2, 3, 1], [4, 5, 7, 6]];
        return new ConvexHull(corners.ToArray(), [.. faces]);
    }

    /// <summary>A cylinder with 24 flat sides around the Y axis, centered on the origin. Its corners lie on the true circle.</summary>
    public static ConvexHull Cylinder(float halfHeight, float radius)
    {
        const int sides = 24;
        if (!float.IsFinite(halfHeight) || halfHeight <= 0) throw new ArgumentOutOfRangeException(nameof(halfHeight));
        if (!float.IsFinite(radius) || radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius));
        var corners = new Vector3[2 * sides];
        int[] top = new int[sides], bottom = new int[sides];
        var faces = new List<int[]>(sides + 2);
        for (int i = 0; i < sides; i++)
        {
            // Turn is exact enough within half a turn, and MathF.Sin differs between platforms.
            var at = Rotate(Turn(Vector3.UnitY, 2 * MathF.PI * (i - sides / 2) / sides), new(radius, 0, 0));
            corners[i] = new(at.X, halfHeight, at.Z);
            corners[sides + i] = new(at.X, -halfHeight, at.Z);
            top[i] = i;
            bottom[i] = 2 * sides - 1 - i;
            int next = (i + 1) % sides;
            faces.Add([i, sides + i, sides + next, next]);
        }
        faces.Add(top);
        faces.Add(bottom);
        return new ConvexHull(corners, faces);
    }

    /// <summary>
    /// An ellipsoid centered on the origin, or a ball when the three radii are equal. It has 72 faces and the volume of
    /// the smooth one, so its corners lie about 4% outside and the middles of its faces a little inside.
    /// </summary>
    public static ConvexHull Ellipsoid(Vector3 radii)
    {
        if (!Physics3D.Finite(radii) || radii.X <= 0 || radii.Y <= 0 || radii.Z <= 0) throw new ArgumentOutOfRangeException(nameof(radii));
        const int sides = 12, rings = 5;
        ConvexHull Build(Vector3 r)
        {
            var corners = new Vector3[sides * rings + 2];
            int top = corners.Length - 2, bottom = corners.Length - 1;
            for (int ring = 0; ring < rings; ring++)
            {
                // From the top down. Turn differs from MathF.Sin in that every platform agrees.
                var rise = Rotate(Turn(Vector3.UnitZ, MathF.PI * (rings - 1 - 2 * ring) / (2 * (rings + 1))), Vector3.UnitX);
                for (int i = 0; i < sides; i++)
                {
                    var way = Rotate(Turn(Vector3.UnitY, 2 * MathF.PI * (i - sides / 2) / sides), Vector3.UnitX);
                    corners[ring * sides + i] = new(r.X * rise.X * way.X, r.Y * rise.Y, r.Z * rise.X * way.Z);
                }
            }
            corners[top] = new(0, r.Y, 0);
            corners[bottom] = new(0, -r.Y, 0);
            var faces = new List<int[]>();
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                faces.Add([top, i, next]);
                for (int ring = 0; ring + 1 < rings; ring++)
                    faces.Add([ring * sides + i, (ring + 1) * sides + i, (ring + 1) * sides + next, ring * sides + next]);
                faces.Add([bottom, (rings - 1) * sides + next, (rings - 1) * sides + i]);
            }
            return new ConvexHull(corners, faces);
        }
        return Build(Scale(radii, CubeRoot(4f / 3 * MathF.PI / Build(Vector3.One).Volume)));
    }

    // A capsule along Y with eight sides and three rings at each end, widened to the volume of a round one.
    internal static ConvexHull Capsule(float halfLength, float radius)
    {
        ConvexHull Build(float r)
        {
            var points = new List<Vector3>(34);
            float slant = r * .70710678f;
            for (int end = -1; end <= 1; end += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    var way = Rotate(Turn(Vector3.UnitY, .25f * MathF.PI * (i - 4)), Vector3.UnitX);
                    points.Add(new(r * way.X, end * halfLength, r * way.Z));
                    points.Add(new(slant * way.X, end * (halfLength + slant), slant * way.Z));
                }
                points.Add(new(0, end * (halfLength + r), 0));
            }
            return FromPoints(points.ToArray());
        }
        float volume = MathF.PI * radius * radius * (2 * halfLength + 4f / 3 * radius);
        // The volume grows between the square and the cube of the radius, so this comes within a percent. MathF.Pow differs between platforms.
        return Build(radius * (1 + .4f * (volume / Build(radius).Volume - 1)));
    }

    /// <summary>
    /// The convex hull of a point cloud. Interior and coplanar points are discarded. The points
    /// must span a volume. The result is independent of the point order only up to coplanar ties.
    /// </summary>
    public static ConvexHull FromPoints(ReadOnlySpan<Vector3> points)
    {
        if (points.Length < 4) throw new ArgumentException("A hull needs at least four points.", nameof(points));
        float scale = 0;
        foreach (var p in points)
        {
            if (!Physics3D.Finite(p)) throw new ArgumentException("Expected finite points.", nameof(points));
            scale = MathF.Max(scale, MathF.Max(MathF.Abs(p.X), MathF.Max(MathF.Abs(p.Y), MathF.Abs(p.Z))));
        }
        float epsilon = MathF.Max(scale, 1e-3f) * 1e-5f * 3;

        // Initial tetrahedron from extreme points.
        int i0 = 0, i1 = 0;
        for (int i = 1; i < points.Length; i++)
        {
            if (points[i].X < points[i0].X) i0 = i;
            if (points[i].X > points[i1].X) i1 = i;
        }
        for (int i = 0; i < points.Length; i++)
            if (LengthSquared(points[i] - points[i0]) > LengthSquared(points[i1] - points[i0])) i1 = i;
        var line = Normalize(points[i1] - points[i0]);
        int i2 = -1;
        float best = epsilon;
        for (int i = 0; i < points.Length; i++)
        {
            float distance = Length(Cross(points[i] - points[i0], line));
            if (distance > best) (best, i2) = (distance, i);
        }
        if (i2 < 0) throw new ArgumentException("The points are collinear.", nameof(points));
        var plane = Normalize(Cross(points[i1] - points[i0], points[i2] - points[i0]));
        int i3 = -1;
        best = epsilon;
        for (int i = 0; i < points.Length; i++)
        {
            float distance = MathF.Abs(Dot(points[i] - points[i0], plane));
            if (distance > best) (best, i3) = (distance, i);
        }
        if (i3 < 0) throw new ArgumentException("The points are coplanar.", nameof(points));

        var triangles = new List<(int A, int B, int C)>();
        void AddOutward(int a, int b, int c, Vector3 inside, ReadOnlySpan<Vector3> p)
        {
            var n = Cross(p[b] - p[a], p[c] - p[a]);
            triangles.Add(Dot(n, inside - p[a]) > 0 ? (a, c, b) : (a, b, c));
        }
        var interior = Scale(points[i0] + points[i1] + points[i2] + points[i3], .25f);
        AddOutward(i0, i1, i2, interior, points);
        AddOutward(i0, i1, i3, interior, points);
        AddOutward(i0, i2, i3, interior, points);
        AddOutward(i1, i2, i3, interior, points);

        var visible = new List<int>();
        var horizon = new List<(int, int)>();
        var directed = new HashSet<(int, int)>();
        for (int p = 0; p < points.Length; p++)
        {
            if (p == i0 || p == i1 || p == i2 || p == i3) continue;
            visible.Clear();
            for (int t = 0; t < triangles.Count; t++)
            {
                var (a, b, c) = triangles[t];
                var n = Normalize(Cross(points[b] - points[a], points[c] - points[a]));
                if (Dot(n, points[p] - points[a]) > epsilon) visible.Add(t);
            }
            if (visible.Count == 0) continue;
            directed.Clear();
            foreach (int t in visible)
            {
                var (a, b, c) = triangles[t];
                directed.Add((a, b));
                directed.Add((b, c));
                directed.Add((c, a));
            }
            horizon.Clear();
            foreach (int t in visible)
            {
                var (a, b, c) = triangles[t];
                foreach (var edge in (ReadOnlySpan<(int, int)>)[(a, b), (b, c), (c, a)])
                    if (!directed.Contains((edge.Item2, edge.Item1))) horizon.Add(edge);
            }
            for (int i = visible.Count - 1; i >= 0; i--) triangles.RemoveAt(visible[i]);
            foreach (var (a, b) in horizon) triangles.Add((a, b, p));
        }

        // Merge coplanar triangles into faces and drop straight-through boundary vertices.
        var groups = new List<(Vector3 Normal, float Offset, List<(int, int, int)> Members)>();
        foreach (var t in triangles)
        {
            var n = Normalize(Cross(points[t.B] - points[t.A], points[t.C] - points[t.A]));
            float d = Dot(n, points[t.A]);
            int match = groups.FindIndex(g => Dot(g.Normal, n) > 1 - 1e-5f && MathF.Abs(g.Offset - d) <= epsilon);
            if (match < 0) groups.Add((n, d, [t]));
            else groups[match].Members.Add(t);
        }
        var used = new Dictionary<int, int>();
        var vertices = new List<Vector3>();
        var faces = new List<int[]>();
        foreach (var (normal, _, members) in groups)
        {
            var next = new Dictionary<int, int>();
            var inner = new HashSet<(int, int)>();
            foreach (var (a, b, c) in members)
                foreach (var e in (ReadOnlySpan<(int, int)>)[(a, b), (b, c), (c, a)]) inner.Add(e);
            foreach (var (a, b) in inner)
                if (!inner.Contains((b, a))) next[a] = b;
            int start = next.Keys.Min();
            var polygon = new List<int> { start };
            for (int v = next[start]; v != start; v = next[v])
            {
                polygon.Add(v);
                if (polygon.Count > next.Count) throw new ArgumentException("The hull boundary is not a simple loop.");
            }
            for (int i = 0; i < polygon.Count && polygon.Count > 3;)
            {
                var prev = points[polygon[(i + polygon.Count - 1) % polygon.Count]];
                var here = points[polygon[i]];
                var after = points[polygon[(i + 1) % polygon.Count]];
                if (Dot(Cross(here - prev, after - here), normal) <= epsilon * Length(after - prev)) polygon.RemoveAt(i);
                else i++;
            }
            var face = new int[polygon.Count];
            for (int i = 0; i < face.Length; i++)
            {
                if (!used.TryGetValue(polygon[i], out int index))
                {
                    index = vertices.Count;
                    used[polygon[i]] = index;
                    vertices.Add(points[polygon[i]]);
                }
                face[i] = index;
            }
            faces.Add(face);
        }
        if (vertices.Count > MaxVertices)
            throw new ArgumentException($"The hull has {vertices.Count} vertices. Simplify it to {MaxVertices} or fewer.", nameof(points));
        return new ConvexHull([.. vertices], faces);
    }

    /// <summary>The same hull with every vertex moved.</summary>
    internal ConvexHull Moved(Vector3 by)
    {
        var faces = new List<int[]>(FaceCount);
        for (int f = 0; f < FaceCount; f++) faces.Add(Face(f, out _).ToArray());
        return new ConvexHull([.. Vertices.Select(v => v + by)], faces, _inner, _cuts, Offset - by);
    }

    /// <summary>
    /// The part behind a plane, or null when nothing solid is left. Faces share their cut vertices, so the result is
    /// closed however the plane runs. Vertices within the tolerance of the plane stay where they are.
    /// </summary>
    internal ConvexHull? Cut(Vector3 normal, float offset, float tolerance = 1e-4f)
    {
        var height = new float[Vertices.Length];
        bool above = false, below = false;
        for (int i = 0; i < height.Length; i++)
        {
            height[i] = Dot(normal, Vertices[i]) - offset;
            above |= height[i] > tolerance;
            below |= height[i] < -tolerance;
        }
        if (!below) return null;
        if (!above) return this;

        var vertices = new List<Vector3>();
        var kept = new Dictionary<int, int>();
        var crossings = new Dictionary<(int, int), int>();
        int Keep(int v)
        {
            if (kept.TryGetValue(v, out int index)) return index;
            vertices.Add(Vertices[v]);
            return kept[v] = vertices.Count - 1;
        }
        int Cross(int inside, int outside)
        {
            if (height[inside] >= -tolerance) return Keep(inside);
            if (crossings.TryGetValue((inside, outside), out int index)) return index;
            float t = height[inside] / (height[inside] - height[outside]);
            vertices.Add(Vertices[inside] + Scale(Vertices[outside] - Vertices[inside], t));
            return crossings[(inside, outside)] = vertices.Count - 1;
        }
        var faces = new List<int[]>();
        var inner = new List<bool>();
        var rim = new Dictionary<int, int>();
        for (int f = 0; f < FaceCount; f++)
        {
            var face = Face(f, out _);
            var loop = new List<int>();
            int leave = -1, enter = -1;
            void Append(int v)
            {
                if (loop.Count == 0 || loop[^1] != v) loop.Add(v);
            }
            for (int i = 0; i < face.Length; i++)
            {
                int a = face[i], b = face[(i + 1) % face.Length];
                bool insideA = height[a] <= tolerance, insideB = height[b] <= tolerance;
                if (insideA) Append(Keep(a));
                if (insideA && !insideB) Append(leave = Cross(a, b));
                if (!insideA && insideB) Append(enter = Cross(b, a));
            }
            if (leave >= 0 && enter >= 0 && leave != enter) rim[enter] = leave;
            if (loop.Count > 1 && loop[0] == loop[^1]) loop.RemoveAt(loop.Count - 1);
            if (loop.Count < 3) continue;
            faces.Add([.. loop]);
            inner.Add(IsInside(f));
        }
        if (rim.Count < 3) return null;
        int start = rim.Keys.Min();
        var cap = new List<int> { start };
        for (int v = rim[start]; v != start && cap.Count <= rim.Count; v = rim[v]) cap.Add(v);
        faces.Add([.. cap]);
        inner.Add(true);
        // Drop vertices that only touched the plane from outside of every face.
        var used = faces.SelectMany(f => f).Distinct().Order().ToArray();
        if (used.Length < vertices.Count)
        {
            var renumber = used.Select((v, i) => (v, i)).ToDictionary(p => p.v, p => p.i);
            vertices = [.. used.Select(v => vertices[v])];
            faces = [.. faces.Select(f => f.Select(v => renumber[v]).ToArray())];
        }
        return new ConvexHull([.. vertices], faces, [.. inner], [.. _cuts, new Plane(normal, -(offset + Dot(normal, Offset)))], Offset);
    }

    // Everything the constructor needs, so a loaded hull has the same bits.
    internal void Write(BinaryWriter writer)
    {
        writer.Write(Vertices.Length);
        foreach (var v in Vertices) Put(v);
        writer.Write(FaceCount);
        for (int f = 0; f < FaceCount; f++)
        {
            var face = Face(f, out _);
            writer.Write(IsInside(f));
            writer.Write(face.Length);
            foreach (int v in face) writer.Write(v);
        }
        writer.Write(_cuts.Length);
        foreach (var cut in _cuts)
        {
            Put(cut.Normal);
            writer.Write(cut.D);
        }
        Put(Offset);

        void Put(Vector3 v)
        {
            writer.Write(v.X);
            writer.Write(v.Y);
            writer.Write(v.Z);
        }
    }

    internal static ConvexHull Read(BinaryReader reader)
    {
        Vector3 Vector() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        var vertices = new Vector3[reader.ReadInt32()];
        for (int i = 0; i < vertices.Length; i++) vertices[i] = Vector();
        int count = reader.ReadInt32();
        var faces = new List<int[]>(count);
        var inner = new bool[count];
        for (int f = 0; f < count; f++)
        {
            inner[f] = reader.ReadBoolean();
            var face = new int[reader.ReadInt32()];
            for (int i = 0; i < face.Length; i++) face[i] = reader.ReadInt32();
            faces.Add(face);
        }
        var cuts = new Plane[reader.ReadInt32()];
        for (int i = 0; i < cuts.Length; i++) cuts[i] = new(Vector(), reader.ReadSingle());
        return new ConvexHull(vertices, faces, inner, cuts, Vector());
    }

    private static float LengthSquared(Vector3 v) => Dot(v, v);
}

public enum RigidShapeKind
{
    Sphere,
    /// <summary>A box, a cylinder or any other <see cref="ConvexHull"/>.</summary>
    Hull,
    /// <summary>A segment along the shape's Y axis with a round skin.</summary>
    Capsule,
    /// <summary>A <see cref="TriangleMesh"/>. Only static bodies can have one.</summary>
    Mesh
}

/// <summary>A collision shape on a rigid body: a sphere, a capsule, a convex hull or a mesh at a local offset and rotation.</summary>
public readonly struct RigidShape
{
    private RigidShape(ConvexHull? hull, float radius, Vector3 position, Quaternion rotation, float density, RigidShapeKind kind = RigidShapeKind.Hull)
    {
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!RigidMath.Finite(rotation) || !(rotation.LengthSquared() > 0)) throw new ArgumentOutOfRangeException(nameof(rotation));
        if (!float.IsFinite(density) || density <= 0) throw new ArgumentOutOfRangeException(nameof(density));
        Hull = hull;
        Radius = radius;
        Position = position;
        Rotation = RigidMath.Normalize(rotation);
        Density = density;
        Kind = kind;
    }

    public RigidShapeKind Kind { get; }

    /// <summary>The hull, or null for the other kinds.</summary>
    public ConvexHull? Hull { get; }

    /// <summary>The mesh, or null for the other kinds.</summary>
    public TriangleMesh? Mesh { get; private init; }

    /// <summary>Radius of a sphere or capsule. Zero for the other kinds.</summary>
    public float Radius { get; }

    /// <summary>Half the straight part of a capsule, without its round ends. Zero for the other kinds.</summary>
    public float HalfLength { get; private init; }

    /// <summary>Offset from the body origin, in the body frame.</summary>
    public Vector3 Position { get; }

    public Quaternion Rotation { get; private init; }

    /// <summary>Mass per cubic world unit.</summary>
    public float Density { get; }

    public static RigidShape Sphere(float radius, Vector3 position = default, float density = 1)
    {
        if (!float.IsFinite(radius) || radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius));
        return new(null, radius, position, Quaternion.Identity, density, RigidShapeKind.Sphere);
    }

    public static RigidShape Box(Vector3 halfSize, Vector3 position = default, Quaternion? rotation = null, float density = 1) =>
        new(ConvexHull.Box(halfSize), 0, position, rotation ?? Quaternion.Identity, density);

    public static RigidShape Convex(ConvexHull hull, Vector3 position = default, Quaternion? rotation = null, float density = 1)
    {
        ArgumentNullException.ThrowIfNull(hull);
        return new(hull, 0, position, rotation ?? Quaternion.Identity, density);
    }

    /// <summary>
    /// A capsule that stands along Y. Its straight part is twice <paramref name="halfLength"/> long, and each end adds half a
    /// ball, so the whole is 2 · (halfLength + radius) tall.
    /// </summary>
    public static RigidShape Capsule(float halfLength, float radius, Vector3 position = default, Quaternion? rotation = null, float density = 1)
    {
        if (!float.IsFinite(halfLength) || halfLength <= 0) throw new ArgumentOutOfRangeException(nameof(halfLength));
        if (!float.IsFinite(radius) || radius <= 0) throw new ArgumentOutOfRangeException(nameof(radius));
        return new(null, radius, position, rotation ?? Quaternion.Identity, density, RigidShapeKind.Capsule) { HalfLength = halfLength };
    }

    /// <summary>
    /// A cylinder that stands along Y, as a hull with 24 sides. The sides lie less than 1% of the radius inside
    /// the true circle, so a drum of up to half a unit rolls within the <see cref="RigidWorld.LinearSlop"/> of a round one.
    /// </summary>
    public static RigidShape Cylinder(float halfHeight, float radius, Vector3 position = default, Quaternion? rotation = null, float density = 1) =>
        Convex(ConvexHull.Cylinder(halfHeight, radius), position, rotation, density);

    /// <summary>A triangle mesh for a static body. It has no mass, and a body behind its triangles passes through them.</summary>
    public static RigidShape Triangles(TriangleMesh mesh, Vector3 position = default, Quaternion? rotation = null)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        return new(null, 0, position, rotation ?? Quaternion.Identity, 1, RigidShapeKind.Mesh) { Mesh = mesh };
    }

    /// <summary>The same shape at another place on its body.</summary>
    public RigidShape At(Vector3 position, Quaternion rotation) =>
        new(Hull, Radius, position, rotation, Density, Kind) { HalfLength = HalfLength, Mesh = Mesh };

    // Every factory normalizes the rotation, which can change its last bit. A loaded shape needs the bits it had.
    internal RigidShape Turned(Quaternion exact) => this with { Rotation = exact };

    // Mass, center and inertia about the center, in the body frame.
    internal (float Mass, Vector3 Center, Mat3 Inertia) MassProperties()
    {
        if (Kind == RigidShapeKind.Sphere)
        {
            float mass = Density * 4f / 3 * MathF.PI * Radius * Radius * Radius;
            float i = .4f * mass * Radius * Radius;
            return (mass, Position, Mat3.Diagonal(i, i, i));
        }
        if (Kind == RigidShapeKind.Capsule)
        {
            // A cylinder and two half balls.
            float r = Radius * Radius, h = HalfLength;
            float middle = Density * MathF.PI * r * 2 * h, ends = Density * 4f / 3 * MathF.PI * r * Radius;
            float along = middle * .5f * r + ends * .4f * r;
            float across = middle * (.25f * r + h * h / 3) + ends * (.4f * r + h * h + .75f * h * Radius);
            return (middle + ends, Position, Mat3.Diagonal(across, along, across).Rotated(Mat3.FromQuaternion(Rotation)));
        }
        var rotation = Mat3.FromQuaternion(Rotation);
        var covariance = Hull!.Covariance.Rotated(rotation) * Density;
        var inertia = Mat3.Identity * covariance.Trace - covariance;
        return (Hull.Volume * Density, Position + RigidMath.Rotate(Rotation, Hull.Centroid), inertia);
    }
}
