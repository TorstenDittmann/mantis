using System.Numerics;
using System.Runtime.Intrinsics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// One collision shape of a body, posed in the world for the current tick.
internal sealed class RigidPart
{
    public required RigidShape Shape;
    public required int Body;
    public required Vector3 LocalPosition; // relative to the body's center of mass, in the body frame
    public required Quaternion LocalRotation;
    public Vector3 Center;                 // world position of the shape origin (sphere center)
    public Vector3 Centroid;               // world hull centroid
    public Vector3[] Vertices = [];
    public Vector3[] Normals = [];
    public float[] Offsets = [];
    public Vector3 Min, Max;
    // World rotation of a mesh. A capsule keeps the ends of its core in Vertices.
    public Quaternion Rotation;
    private RigidPart? _probe;

    public bool Round => Shape.Kind is RigidShapeKind.Sphere or RigidShapeKind.Capsule;

    /// <summary>The points that the shape is the hull of, before its radius is added. A mesh has none.</summary>
    public ReadOnlySpan<Vector3> Points => Shape.Kind == RigidShapeKind.Sphere ? new ReadOnlySpan<Vector3>(in Center) : Vertices;

    // A copy for posing the shape along a sweep without disturbing the contact cache.
    public RigidPart Probe => _probe ??= new RigidPart { Shape = Shape, Body = Body, LocalPosition = LocalPosition, LocalRotation = LocalRotation };

    private RigidPart? _solid;

    /// <summary>The shape as a sphere or a hull for code that cuts it, such as buoyancy. A capsule becomes a hull of the same volume.</summary>
    public RigidPart Solid
    {
        get
        {
            if (Shape.Kind != RigidShapeKind.Capsule) return this;
            _solid ??= new RigidPart
            {
                Shape = RigidShape.Convex(ConvexHull.Capsule(Shape.HalfLength, Shape.Radius)), Body = Body,
                LocalPosition = default, LocalRotation = Quaternion.Identity
            };
            _solid.Pose(Center, Rotation);
            return _solid;
        }
    }

    private RigidPart? _core;

    // A small sphere at the shape's centroid. Sweeping it keeps a body that already touches
    // something from passing through it completely.
    public RigidPart Core => _core ??= new RigidPart
    {
        Shape = RigidShape.Sphere(RigidWorld.SpeculativeDistance),
        Body = Body,
        LocalPosition = LocalPosition + (Shape.Hull is { } hull ? Rotate(LocalRotation, hull.Centroid) : default),
        LocalRotation = Quaternion.Identity
    };

    public void Pose(Vector3 bodyCenter, Quaternion bodyRotation)
    {
        Center = bodyCenter + Rotate(bodyRotation, LocalPosition);
        if (Shape.Hull is not { } hull)
        {
            var r = new Vector3(Shape.Radius);
            Centroid = Center;
            if (Shape.Kind != RigidShapeKind.Sphere)
            {
                PoseLong(Multiply(bodyRotation, LocalRotation), r);
                return;
            }
            (Min, Max) = (Center - r, Center + r);
            return;
        }
        var rotation = Multiply(bodyRotation, LocalRotation);
        if (Vertices.Length == 0)
        {
            Vertices = new Vector3[hull.Vertices.Length];
            Normals = new Vector3[hull.Normals.Length];
            Offsets = new float[hull.Normals.Length];
        }
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (int i = 0; i < Vertices.Length; i++)
        {
            var v = Center + Rotate(rotation, hull.Vertices[i]);
            Vertices[i] = v;
            min = Vector3.Min(min, v);
            max = Vector3.Max(max, v);
        }
        for (int f = 0; f < Normals.Length; f++)
        {
            var n = Rotate(rotation, hull.Normals[f]);
            Normals[f] = n;
            float offset = float.NegativeInfinity;
            for (int i = hull.FaceStart[f]; i < hull.FaceStart[f + 1]; i++)
                offset = MathF.Max(offset, Dot(n, Vertices[hull.FaceVertices[i]]));
            Offsets[f] = offset;
        }
        Centroid = Center + Rotate(rotation, hull.Centroid);
        (Min, Max) = (min, max);
    }

    private void PoseLong(Quaternion rotation, Vector3 radius)
    {
        Rotation = rotation;
        if (Shape.Mesh is { } mesh)
        {
            (Min, Max) = Box(mesh.Min, mesh.Max, Center, rotation);
            return;
        }
        if (Vertices.Length == 0) Vertices = new Vector3[2];
        var half = Rotate(rotation, new(0, Shape.HalfLength, 0));
        (Vertices[0], Vertices[1]) = (Center - half, Center + half);
        (Min, Max) = (Vector3.Min(Vertices[0], Vertices[1]) - radius, Vector3.Max(Vertices[0], Vertices[1]) + radius);
    }

    /// <summary>The box around a box that is turned and then moved.</summary>
    public static (Vector3 Min, Vector3 Max) Box(Vector3 min, Vector3 max, Vector3 position, Quaternion rotation)
    {
        Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
        for (int i = 0; i < 8; i++)
        {
            var corner = position + Rotate(rotation, new((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z));
            (low, high) = (Vector3.Min(low, corner), Vector3.Max(high, corner));
        }
        return (low, high);
    }
}

// A contact point in world space. Separation is negative when the shapes overlap.
internal struct ManifoldPoint
{
    public Vector3 Position;
    public float Separation;
    public uint Id;
}

// Narrow phase. The returned normal points from part A toward part B.
internal static class RigidCollision
{
    public static int Collide(RigidPart a, RigidPart b, float margin, Span<ManifoldPoint> points, out Vector3 normal)
    {
        normal = default;
        if (a.Shape.Kind == RigidShapeKind.Capsule || b.Shape.Kind == RigidShapeKind.Capsule) return CapsuleCollision.Collide(a, b, margin, points, out normal);
        if (a.Shape.Hull is null && b.Shape.Hull is null) return Spheres(a, b, margin, points, out normal);
        if (a.Shape.Hull is null)
        {
            int count = SphereHull(a, b, margin, points, out normal);
            normal = -normal;
            return count;
        }
        if (b.Shape.Hull is null) return SphereHull(b, a, margin, points, out normal);
        return Hulls(a, b, margin, points, out normal);
    }

    /// <summary>A lower bound on the distance between two parts, negative when they overlap. A bound beyond
    /// <paramref name="enough"/> returns at once, without a search for a better one.</summary>
    public static float Separation(RigidPart a, RigidPart b, float enough)
    {
        if (a.Shape.Kind == RigidShapeKind.Mesh) return MeshCollision.Separation(b, a, enough);
        if (b.Shape.Kind == RigidShapeKind.Mesh) return MeshCollision.Separation(a, b, enough);
        if (a.Shape.Kind == RigidShapeKind.Capsule || b.Shape.Kind == RigidShapeKind.Capsule) return CapsuleCollision.Separation(a, b);
        if (a.Shape.Hull is null && b.Shape.Hull is null)
            return Length(b.Center - a.Center) - a.Shape.Radius - b.Shape.Radius;
        if (a.Shape.Hull is null) return SphereHullDistance(a, b, enough, out _, out _);
        if (b.Shape.Hull is null) return SphereHullDistance(b, a, enough, out _, out _);
        float separation = FaceQuery(a, b, enough).Separation;
        if (separation > enough) return separation;
        separation = MathF.Max(separation, FaceQuery(b, a, enough).Separation);
        return separation > enough ? separation : MathF.Max(separation, EdgeQuery(a, b, enough).Separation);
    }

    private static int Spheres(RigidPart a, RigidPart b, float margin, Span<ManifoldPoint> points, out Vector3 normal)
    {
        var delta = b.Center - a.Center;
        float distance = Length(delta);
        normal = distance > 1e-6f ? Scale(delta, 1 / distance) : Vector3.UnitY;
        float separation = distance - a.Shape.Radius - b.Shape.Radius;
        if (separation > margin) return 0;
        points[0] = new() { Position = a.Center + Scale(normal, a.Shape.Radius + separation * .5f), Separation = separation };
        return 1;
    }

    // Normal points from the hull toward the sphere.
    private static int SphereHull(RigidPart sphere, RigidPart hullPart, float margin, Span<ManifoldPoint> points, out Vector3 normal)
    {
        float separation = SphereHullDistance(sphere, hullPart, margin, out var surface, out normal);
        if (separation > margin) return 0;
        points[0] = new() { Position = surface + Scale(normal, separation * .5f), Separation = separation };
        return 1;
    }

    // Signed distance from the sphere surface to the hull. Returns early beyond the margin.
    private static float SphereHullDistance(RigidPart sphere, RigidPart hullPart, float margin, out Vector3 surface, out Vector3 normal)
    {
        var hull = hullPart.Shape.Hull!;
        var c = sphere.Center;
        float radius = sphere.Shape.Radius;
        int deepest = 0;
        float most = float.NegativeInfinity;
        for (int f = 0; f < hullPart.Normals.Length; f++)
        {
            float s = Dot(hullPart.Normals[f], c) - hullPart.Offsets[f];
            if (s > most) (most, deepest) = (s, f);
        }
        surface = c;
        normal = hullPart.Normals[deepest];
        if (most - radius > margin) return most - radius;
        if (most <= 0)
        {
            surface = c - Scale(normal, most);
            return most - radius;
        }
        // The closest point lies on a face that faces the center.
        float distance = float.PositiveInfinity;
        for (int f = 0; f < hullPart.Normals.Length; f++)
        {
            var n = hullPart.Normals[f];
            float s = Dot(n, c) - hullPart.Offsets[f];
            if (s <= 0) continue;
            var q = ClosestOnFace(hullPart, hull, f, c - Scale(n, s));
            float d = Length(c - q);
            if (d < distance) (distance, surface) = (d, q);
        }
        if (distance > 1e-6f) normal = Scale(c - surface, 1 / distance);
        return distance - radius;
    }

    // Closest point on a convex face to a point already projected onto its plane.
    private static Vector3 ClosestOnFace(RigidPart part, ConvexHull hull, int face, Vector3 p)
    {
        var n = part.Normals[face];
        int start = hull.FaceStart[face], end = hull.FaceStart[face + 1];
        bool inside = true;
        float best = float.PositiveInfinity;
        Vector3 closest = p;
        for (int i = start; i < end; i++)
        {
            var a = part.Vertices[hull.FaceVertices[i]];
            var b = part.Vertices[hull.FaceVertices[i + 1 < end ? i + 1 : start]];
            var edge = b - a;
            if (Dot(Cross(edge, n), p - a) <= 0) continue;
            inside = false;
            float t = Math.Clamp(Dot(p - a, edge) / Dot(edge, edge), 0, 1);
            var q = a + Scale(edge, t);
            float d = Dot(p - q, p - q);
            if (d < best) (best, closest) = (d, q);
        }
        return inside ? p : closest;
    }

    private static int Hulls(RigidPart a, RigidPart b, float margin, Span<ManifoldPoint> points, out Vector3 normal)
    {
        normal = default;
        var (faceA, separationA) = FaceQuery(a, b, margin);
        if (separationA > margin) return 0;
        var (faceB, separationB) = FaceQuery(b, a, margin);
        if (separationB > margin) return 0;
        var (edgeA, edgeB, separationE, axis) = EdgeQuery(a, b, margin);
        if (separationE > margin) return 0;

        // Prefer faces, which give a stable multi-point manifold.
        const float tolerance = .1f * RigidWorld.LinearSlop;
        float faceSeparation = MathF.Max(separationA, separationB);
        if (edgeA >= 0 && separationE > faceSeparation + 5 * tolerance)
        {
            var ea = a.Shape.Hull!.Edges[edgeA];
            var eb = b.Shape.Hull!.Edges[edgeB];
            var (pa, pb) = SegmentClosest(a.Vertices[ea.A], a.Vertices[ea.B], b.Vertices[eb.A], b.Vertices[eb.B]);
            normal = axis;
            points[0] = new() { Position = Scale(pa + pb, .5f), Separation = separationE, Id = 0x8000_0000u | (uint)(edgeA << 12 | edgeB) };
            return 1;
        }
        if (separationB > separationA + tolerance)
        {
            int count = Clip(b, faceB, a, margin, points, flip: true);
            normal = -b.Normals[faceB];
            return count;
        }
        normal = a.Normals[faceA];
        return Clip(a, faceA, b, margin, points, flip: false);
    }

    // Any axis with a separation beyond the limit proves the hulls apart, so both queries return it at once.
    private static (int Face, float Separation) FaceQuery(RigidPart reference, RigidPart other, float limit)
    {
        int best = 0;
        float most = float.NegativeInfinity;
        int f = 0;
        var normals = reference.Normals;
        // Project each vertex onto four faces at once. Preserve the scalar dot order,
        // then visit the four results in order for ties and the first separating plane.
        if (Vector128.IsHardwareAccelerated)
        {
            for (; f + 3 < normals.Length; f += 4)
            {
                Vector3 a = normals[f], b = normals[f + 1], c = normals[f + 2], d = normals[f + 3];
                var x = Vector128.Create(a.X, b.X, c.X, d.X);
                var y = Vector128.Create(a.Y, b.Y, c.Y, d.Y);
                var z = Vector128.Create(a.Z, b.Z, c.Z, d.Z);
                var min = Vector128.Create(float.PositiveInfinity);
                foreach (var v in other.Vertices)
                    min = Vector128.Min(min, x * v.X + y * v.Y + z * v.Z);
                for (int lane = 0; lane < 4; lane++)
                {
                    float s = min[lane] - reference.Offsets[f + lane];
                    if (s > most) (most, best) = (s, f + lane);
                    if (s > limit) return (best, most);
                }
            }
        }
        for (; f < normals.Length; f++)
        {
            var n = reference.Normals[f];
            float support = float.PositiveInfinity;
            foreach (var v in other.Vertices) support = MathF.Min(support, Dot(n, v));
            float s = support - reference.Offsets[f];
            if (s > most) (most, best) = (s, f);
            if (s > limit) break;
        }
        return (best, most);
    }

    // Separating axes from edge pairs that form a face of the Minkowski difference (Gregorius, GDC 2013).
    private static (int EdgeA, int EdgeB, float Separation, Vector3 Axis) EdgeQuery(RigidPart a, RigidPart b, float limit)
    {
        var hullA = a.Shape.Hull!;
        var hullB = b.Shape.Hull!;
        int bestA = -1, bestB = -1;
        float most = float.NegativeInfinity;
        Vector3 axis = default;
        var edgesB = hullB.Edges;
        // Two edges can only touch when their arcs cross on the sphere of normals. Few pairs do, so four at a time are tested.
        int lanes = (edgesB.Length + 3) / 4;
        // An uncut hull with V vertices has at most 3V - 6 edges (33 groups for
        // an ellipsoid). Bound the stack even for larger hulls produced by cuts.
        const int maxGroups = (3 * ConvexHull.MaxVertices - 6 + 3) / 4;
        Span<GaussArcs> arcs = lanes <= maxGroups ? stackalloc GaussArcs[lanes] : new GaussArcs[lanes];
        arcs.Clear();
        for (int j = 0; j < edgesB.Length; j++)
        {
            Vector3 u = -b.Normals[edgesB[j].Left], v = -b.Normals[edgesB[j].Right];
            arcs[j / 4].Set(j % 4, u, v, Cross(v, u));
        }
        for (int i = 0; i < hullA.Edges.Length; i++)
        {
            var ea = hullA.Edges[i];
            Vector3 u1 = a.Normals[ea.Left], v1 = a.Normals[ea.Right];
            var p1 = a.Vertices[ea.A];
            var e1 = a.Vertices[ea.B] - p1;
            var vxu = Cross(v1, u1);
            for (int lane = 0; lane < arcs.Length; lane++)
            {
                for (uint crossing = arcs[lane].Crossing(u1, v1, vxu); crossing != 0; crossing &= crossing - 1)
                {
                    int j = lane * 4 + BitOperations.TrailingZeroCount(crossing);
                    var eb = edgesB[j];
                    var p2 = b.Vertices[eb.A];
                    var e2 = b.Vertices[eb.B] - p2;
                    var n = Cross(e1, e2);
                    float length = Length(n);
                    // Skip nearly parallel edges. A face query covers them.
                    if (length < 1e-3f * Length(e1) * Length(e2)) continue;
                    n = Scale(n, 1 / length);
                    if (Dot(n, p1 - a.Centroid) < 0) n = -n;
                    float s = Dot(n, p2 - p1);
                    if (s > most) (most, bestA, bestB, axis) = (s, i, j, n);
                    if (s > limit) return (bestA, bestB, most, axis);
                }
            }
        }
        return (bestA, bestB, most, axis);
    }

    // The normals beside four edges, negated, and their cross products. Unused places hold zeros, which cross nothing.
    private struct GaussArcs
    {
        private Vector128<float> _ux, _uy, _uz, _vx, _vy, _vz, _cx, _cy, _cz;

        public void Set(int at, Vector3 u, Vector3 v, Vector3 cross)
        {
            (_ux, _uy, _uz) = (_ux.WithElement(at, u.X), _uy.WithElement(at, u.Y), _uz.WithElement(at, u.Z));
            (_vx, _vy, _vz) = (_vx.WithElement(at, v.X), _vy.WithElement(at, v.Y), _vz.WithElement(at, v.Z));
            (_cx, _cy, _cz) = (_cx.WithElement(at, cross.X), _cy.WithElement(at, cross.Y), _cz.WithElement(at, cross.Z));
        }

        // A bit for each of the four arcs that crosses the arc from u to v.
        public readonly uint Crossing(Vector3 u, Vector3 v, Vector3 cross)
        {
            var cba = _ux * cross.X + _uy * cross.Y + _uz * cross.Z;
            var dba = _vx * cross.X + _vy * cross.Y + _vz * cross.Z;
            var adc = _cx * u.X + _cy * u.Y + _cz * u.Z;
            var bdc = _cx * v.X + _cy * v.Y + _cz * v.Z;
            return (Vector128.LessThan(cba * dba, Vector128<float>.Zero) & Vector128.LessThan(adc * bdc, Vector128<float>.Zero)
                & Vector128.GreaterThan(cba * bdc, Vector128<float>.Zero)).ExtractMostSignificantBits();
        }
    }

    public static (Vector3, Vector3) SegmentClosest(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = Dot(d1, d1), e = Dot(d2, d2), f = Dot(d2, r), c = Dot(d1, r), b = Dot(d1, d2);
        float denominator = a * e - b * b;
        float s = denominator > 1e-12f ? Math.Clamp((b * f - c * e) / denominator, 0, 1) : 0;
        float t = (b * s + f) / e;
        if (t < 0) (t, s) = (0, Math.Clamp(-c / a, 0, 1));
        else if (t > 1) (t, s) = (1, Math.Clamp((b - c) / a, 0, 1));
        return (p1 + Scale(d1, s), p2 + Scale(d2, t));
    }

    private struct ClipVertex
    {
        public Vector3 Position;
        public uint Id;
    }

    // Clip the most anti-parallel face of the incident hull against the reference face's side planes.
    private static int Clip(RigidPart reference, int face, RigidPart incident, float margin, Span<ManifoldPoint> points, bool flip)
    {
        var refHull = reference.Shape.Hull!;
        var incHull = incident.Shape.Hull!;
        var n = reference.Normals[face];
        int incidentFace = 0;
        float least = float.PositiveInfinity;
        for (int f = 0; f < incident.Normals.Length; f++)
        {
            float d = Dot(incident.Normals[f], n);
            if (d < least) (least, incidentFace) = (d, f);
        }

        int start = incHull.FaceStart[incidentFace], end = incHull.FaceStart[incidentFace + 1];
        int capacity = (end - start) + (refHull.FaceStart[face + 1] - refHull.FaceStart[face]) + 1;
        Span<ClipVertex> polygon = stackalloc ClipVertex[capacity];
        Span<ClipVertex> scratch = stackalloc ClipVertex[capacity];
        int count = 0;
        uint tag = (uint)(face << 20 | incidentFace << 12) | (flip ? 0x4000_0000u : 0);
        for (int i = start; i < end; i++)
            polygon[count++] = new() { Position = incident.Vertices[incHull.FaceVertices[i]], Id = tag | (uint)(i - start) << 6 | 0x3F };

        int refStart = refHull.FaceStart[face], refEnd = refHull.FaceStart[face + 1];
        for (int i = refStart; i < refEnd && count > 0; i++)
        {
            var va = reference.Vertices[refHull.FaceVertices[i]];
            var vb = reference.Vertices[refHull.FaceVertices[i + 1 < refEnd ? i + 1 : refStart]];
            var side = Cross(vb - va, n);
            float offset = Dot(side, va);
            int kept = 0;
            for (int k = 0; k < count; k++)
            {
                var p = polygon[k];
                var q = polygon[(k + 1) % count];
                float dp = Dot(side, p.Position) - offset, dq = Dot(side, q.Position) - offset;
                if (dp <= 0) scratch[kept++] = p;
                if (dp <= 0 != dq <= 0)
                {
                    float t = dp / (dp - dq);
                    uint edge = (p.Id >> 6) & 0x3F;
                    scratch[kept++] = new()
                    {
                        Position = p.Position + Scale(q.Position - p.Position, t),
                        Id = tag | edge << 6 | (uint)(i - refStart) & 0x3F
                    };
                }
            }
            scratch[..kept].CopyTo(polygon);
            count = kept;
        }

        Span<ManifoldPoint> found = stackalloc ManifoldPoint[Math.Max(count, 1)];
        int total = 0;
        float plane = reference.Offsets[face];
        for (int k = 0; k < count; k++)
        {
            float s = Dot(n, polygon[k].Position) - plane;
            if (s > margin) continue;
            found[total++] = new() { Position = polygon[k].Position - Scale(n, s * .5f), Separation = s, Id = polygon[k].Id };
        }
        return Reduce(found[..total], n, points);
    }

    // Keep the deepest point and three more that span the largest area.
    private static int Reduce(Span<ManifoldPoint> found, Vector3 n, Span<ManifoldPoint> points)
    {
        if (found.Length <= 4)
        {
            found.CopyTo(points);
            return found.Length;
        }
        int a = 0;
        for (int i = 1; i < found.Length; i++)
            if (found[i].Separation < found[a].Separation) a = i;
        int b = -1;
        float far = -1;
        for (int i = 0; i < found.Length; i++)
        {
            var d = found[i].Position - found[a].Position;
            float distance = Dot(d, d);
            if (distance > far) (far, b) = (distance, i);
        }
        int c = -1, d4 = -1;
        float high = 0, low = 0;
        for (int i = 0; i < found.Length; i++)
        {
            if (i == a || i == b) continue;
            float area = Dot(Cross(found[b].Position - found[a].Position, found[i].Position - found[a].Position), n);
            if (c < 0 || area > high) (high, c) = (area, i);
            if (d4 < 0 || area < low) (low, d4) = (area, i);
        }
        if (d4 == c)
        {
            d4 = -1;
            far = -1;
            for (int i = 0; i < found.Length; i++)
            {
                if (i == a || i == b || i == c) continue;
                var d = found[i].Position - found[c].Position;
                if (Dot(d, d) > far) (far, d4) = (Dot(d, d), i);
            }
        }
        points[0] = found[a];
        points[1] = found[b];
        points[2] = found[c];
        points[3] = found[d4];
        return 4;
    }
}
