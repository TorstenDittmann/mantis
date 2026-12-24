using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Capsules against spheres, hulls and each other. Spheres and hulls among themselves stay in RigidCollision.
internal static class CapsuleCollision
{
    // Cores nearer than this count as crossing, because the direction between them means nothing.
    private const float Crossing = 1e-3f;

    /// <summary>The normal points from part A toward part B, at least one of which is a capsule.</summary>
    public static int Collide(RigidPart a, RigidPart b, float margin, Span<ManifoldPoint> points, out Vector3 normal)
    {
        if (b.Shape.Hull is not null)
        {
            int count = Hull(a, b, margin, points, out normal);
            normal = -normal;
            return count;
        }
        return a.Shape.Hull is not null ? Hull(b, a, margin, points, out normal) : Rounds(a, b, margin, points, out normal);
    }

    /// <summary>The distance between two parts, or minus the depth of the overlap.</summary>
    public static float Separation(RigidPart a, RigidPart b)
    {
        if (a.Shape.Hull is not null) (a, b) = (b, a);
        if (b.Shape.Hull is null)
        {
            var (p, q) = Nearest(a, b);
            return Length(q - p) - a.Shape.Radius - b.Shape.Radius;
        }
        var near = RigidDistance.Between(b.Points, a.Points);
        return (near.Distance > Crossing ? near.Distance : Depth(a.Points, b, out _, out _)) - a.Shape.Radius;
    }

    // Nearest points of two cores, each a point or a segment.
    private static (Vector3, Vector3) Nearest(RigidPart a, RigidPart b)
    {
        ReadOnlySpan<Vector3> p = a.Points, q = b.Points;
        if (p.Length == 1) return (p[0], OnSegment(q[0], q[1], p[0]));
        return q.Length == 1 ? (OnSegment(p[0], p[1], q[0]), q[0]) : RigidCollision.SegmentClosest(p[0], p[1], q[0], q[1]);
    }

    private static Vector3 OnSegment(Vector3 from, Vector3 to, Vector3 p)
    {
        var along = to - from;
        return from + Scale(along, Math.Clamp(Dot(p - from, along) / Dot(along, along), 0, 1));
    }

    private static int Rounds(RigidPart a, RigidPart b, float margin, Span<ManifoldPoint> points, out Vector3 normal)
    {
        var (p, q) = Nearest(a, b);
        var delta = q - p;
        float distance = Length(delta), radius = a.Shape.Radius, both = radius + b.Shape.Radius;
        // Crossed capsules part along the direction across both.
        normal = distance > 1e-6f ? Scale(delta, 1 / distance) : a.Points.Length == 2 ? Basis(RigidMath.Normalize(a.Points[1] - a.Points[0])).T1 : Vector3.UnitY;
        if (distance <= 1e-6f && a.Points.Length == 2 && b.Points.Length == 2 &&
            RigidMath.Normalize(Cross(a.Points[1] - a.Points[0], b.Points[1] - b.Points[0])) is var across && across != Vector3.Zero) normal = across;
        if (distance - both > margin) return 0;
        if (a.Points.Length == 2 && b.Points.Length == 2)
        {
            // Two capsules side by side rest on both ends of the stretch they share.
            Vector3 from = a.Points[0], along = a.Points[1] - from, other = b.Points[1] - b.Points[0];
            float square = Dot(along, along), length = Dot(other, other);
            var turn = Cross(along, other);
            if (Dot(turn, turn) < .0025f * square * length)
            {
                float t0 = Dot(b.Points[0] - from, along) / square, t1 = Dot(b.Points[1] - from, along) / square;
                bool same = t0 <= t1;
                float low = Math.Clamp(same ? t0 : t1, 0, 1), high = Math.Clamp(same ? t1 : t0, 0, 1);
                if ((high - low) * MathF.Sqrt(square) > .1f * radius)
                {
                    int count = 0;
                    for (int end = 0; end < 2; end++)
                    {
                        var on = from + Scale(along, end == 0 ? low : high);
                        float gap = Dot(OnSegment(b.Points[0], b.Points[1], on) - on, normal) - both;
                        if (gap <= margin) points[count++] = Point(on + Scale(normal, radius + gap * .5f), gap, (uint)end);
                    }
                    if (count > 0) return count;
                }
            }
        }
        points[0] = Point(p + Scale(normal, radius + (distance - both) * .5f), distance - both, 2);
        return 1;
    }

    private static ManifoldPoint Point(Vector3 position, float separation, uint id) => new() { Position = position, Separation = separation, Id = id };

    // The normal points from the hull toward the capsule.
    private static int Hull(RigidPart capsule, RigidPart hullPart, float margin, Span<ManifoldPoint> points, out Vector3 normal)
    {
        float radius = capsule.Shape.Radius;
        var near = RigidDistance.Between(hullPart.Points, capsule.Points);
        float distance = near.Distance;
        normal = near.Normal;
        if (distance - radius > margin) return 0;
        var on = near.OnA;
        if (distance <= Crossing) distance = Depth(capsule.Points, hullPart, out normal, out on);

        // A capsule that lies on a face touches it along a line.
        int face = 0;
        float most = float.NegativeInfinity;
        for (int f = 0; f < hullPart.Normals.Length; f++)
            if (Dot(normal, hullPart.Normals[f]) is var d && d > most) (most, face) = (d, f);
        if (most > .999f)
        {
            var n = hullPart.Normals[face];
            Vector3 p = capsule.Points[0], along = capsule.Points[1] - p;
            float enter = 0, exit = 1;
            var hull = hullPart.Shape.Hull!;
            int start = hull.FaceStart[face], end = hull.FaceStart[face + 1];
            for (int i = start; i < end && enter <= exit; i++)
            {
                Vector3 a = hullPart.Vertices[hull.FaceVertices[i]], b = hullPart.Vertices[hull.FaceVertices[i + 1 < end ? i + 1 : start]];
                var side = Cross(b - a, n);
                float gap = Dot(side, p - a), speed = Dot(side, along);
                if (speed == 0)
                {
                    if (gap > 0) exit = -1;
                }
                else if (speed > 0) exit = MathF.Min(exit, -gap / speed);
                else enter = MathF.Max(enter, -gap / speed);
            }
            int count = 0;
            if (enter <= exit)
                for (int k = 0; k < 2; k++)
                {
                    var q = p + Scale(along, k == 0 ? enter : exit);
                    float height = Dot(n, q) - hullPart.Offsets[face];
                    if (height - radius > margin) continue;
                    points[count++] = Point(q - Scale(n, .5f * (height + radius)), height - radius, (uint)k);
                }
            // Keep the deepest place even if the line leaves the face before it.
            if (count > 0 && MathF.Min(points[0].Separation, points[count - 1].Separation) <= distance - radius + RigidWorld.LinearSlop)
            {
                normal = n;
                return count;
            }
        }
        points[0] = Point(on + Scale(normal, .5f * (distance - radius)), distance - radius, 2);
        return 1;
    }

    // How deep the core lies inside a hull, as a negative distance along the shortest way out.
    internal static float Depth(ReadOnlySpan<Vector3> core, RigidPart hullPart, out Vector3 normal, out Vector3 surface)
    {
        Vector3 p = core[0], q = core[1], along = q - p;
        float most = float.NegativeInfinity;
        (normal, surface) = (Vector3.UnitY, p);
        for (int f = 0; f < hullPart.Normals.Length; f++)
        {
            var n = hullPart.Normals[f];
            float a = Dot(n, p), b = Dot(n, q), s = MathF.Min(a, b) - hullPart.Offsets[f];
            if (s > most) (most, normal, surface) = (s, n, (a < b ? p : q) - Scale(n, s));
        }
        // An edge can carry the core only where the core runs along both faces beside it in opposite senses.
        foreach (var edge in hullPart.Shape.Hull!.Edges)
        {
            if (Dot(hullPart.Normals[edge.Left], along) * Dot(hullPart.Normals[edge.Right], along) >= 0) continue;
            Vector3 from = hullPart.Vertices[edge.A], to = hullPart.Vertices[edge.B];
            var n = Cross(to - from, along);
            float length = Length(n);
            if (length < 1e-3f * Length(to - from) * Length(along)) continue;
            n = Scale(n, 1 / length);
            if (Dot(n, from - hullPart.Centroid) < 0) n = -n;
            float s = Dot(n, p - from);
            if (s > most + 1e-4f) (most, normal, surface) = (s, n, RigidCollision.SegmentClosest(from, to, p, q).Item1);
        }
        return most;
    }
}
