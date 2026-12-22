using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>One piece of a broken box. The hull is centered on its center of mass, which lies at Position.</summary>
public readonly record struct Shard(ConvexHull Hull, Vector3 Position);

/// <summary>Cuts boxes into convex shards and measures where convex shapes touch.</summary>
public static class Fracture
{
    // Faces closer than this, in world units, count as touching.
    internal const float Touch = 2e-3f;
    private const float SameNormal = .9995f;

    /// <summary>
    /// Break a box into Voronoi cells around seeded random points. The shards fill the box exactly, and the same
    /// seed gives the same shards on every runtime. The box is centered on the origin.
    /// </summary>
    public static IReadOnlyList<Shard> Shatter(Vector3 halfSize, int pieces, uint seed)
    {
        if (pieces is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(pieces));
        var box = ConvexHull.Box(halfSize);
        if (pieces == 1) return [new(box, default)];
        // Keep the points apart, so no shard is a sliver.
        float apart = .5f * MathF.Cbrt(8 * halfSize.X * halfSize.Y * halfSize.Z / pieces);
        apart *= apart;
        uint state = seed * 2654435769 + 1013904223;
        float Next()
        {
            // SplitMix32
            uint z = state += 0x9E3779B9;
            z = (z ^ z >> 16) * 0x85EBCA6B;
            z = (z ^ z >> 13) * 0xC2B2AE35;
            return ((z ^ z >> 16) >> 8) * (2f / (1 << 24)) - 1;
        }
        var sites = new List<Vector3>();
        for (int tries = 0; sites.Count < pieces; tries++)
        {
            var p = new Vector3(halfSize.X * Next(), halfSize.Y * Next(), halfSize.Z * Next());
            if (tries % 32 == 31) apart *= .8f;
            if (sites.TrueForAll(s => Dot(s - p, s - p) >= apart)) sites.Add(p);
        }
        var shards = new List<Shard>(pieces);
        foreach (var site in sites)
        {
            ConvexHull? cell = box;
            foreach (var other in sites.OrderBy(s => Dot(s - site, s - site)).Skip(1))
            {
                var normal = Normalize(other - site);
                cell = cell.Cut(normal, Dot(normal, Scale(site + other, .5f)));
                if (cell is null) break;
            }
            if (cell is null) continue;
            var center = cell.Centroid;
            shards.Add(new(cell.Moved(-center), center));
        }
        return shards;
    }

    /// <summary>The surface that two shapes share: its center, the normal from A to B and its section properties.</summary>
    internal readonly record struct Joint(Vector3 Point, Vector3 Normal, Vector3 Tangent1, Vector3 Tangent2,
        float Area, float Inertia1, float Inertia2, float Reach1, float Reach2);

    /// <summary>Find the largest pair of faces that lie flat on each other.</summary>
    internal static Joint? Seam(ConvexHull a, Vector3 atA, ConvexHull b, Vector3 atB)
    {
        Joint? best = null;
        Span<Vector2> polygon = stackalloc Vector2[2 * ConvexHull.MaxVertices], clipped = stackalloc Vector2[2 * ConvexHull.MaxVertices];
        for (int f = 0; f < a.Normals.Length; f++)
        {
            var n = a.Normals[f];
            float plane = a.Offsets[f] + Dot(n, atA);
            for (int g = 0; g < b.Normals.Length; g++)
            {
                if (Dot(n, b.Normals[g]) > -SameNormal || MathF.Abs(plane + b.Offsets[g] + Dot(b.Normals[g], atB)) > Touch) continue;
                var (t1, t2) = Basis(n);
                int count = 0;
                for (int i = a.FaceStart[f]; i < a.FaceStart[f + 1]; i++)
                {
                    var v = a.Vertices[a.FaceVertices[i]] + atA;
                    polygon[count++] = new(Dot(v, t1), Dot(v, t2));
                }
                // B's face runs clockwise about A's normal, so its inside is on the right of each edge.
                for (int i = b.FaceStart[g]; i < b.FaceStart[g + 1] && count > 0; i++)
                {
                    Vector3 p = b.Vertices[b.FaceVertices[i]] + atB;
                    Vector3 q = b.Vertices[b.FaceVertices[i + 1 < b.FaceStart[g + 1] ? i + 1 : b.FaceStart[g]]] + atB;
                    var from = new Vector2(Dot(p, t1), Dot(p, t2));
                    var along = new Vector2(Dot(q, t1), Dot(q, t2)) - from;
                    int kept = 0;
                    for (int k = 0; k < count; k++)
                    {
                        Vector2 u = polygon[k], w = polygon[(k + 1) % count];
                        float du = along.X * (u.Y - from.Y) - along.Y * (u.X - from.X), dw = along.X * (w.Y - from.Y) - along.Y * (w.X - from.X);
                        if (du <= 0) clipped[kept++] = u;
                        if (du < 0 && dw > 0 || du > 0 && dw < 0)
                        {
                            float t = du / (du - dw);
                            clipped[kept++] = new(u.X + (w.X - u.X) * t, u.Y + (w.Y - u.Y) * t);
                        }
                    }
                    count = kept;
                    clipped[..count].CopyTo(polygon);
                }
                if (count < 3) continue;
                float area = 0, cx = 0, cy = 0;
                var o = polygon[0];
                for (int k = 1; k + 1 < count; k++)
                {
                    float x1 = polygon[k].X - o.X, y1 = polygon[k].Y - o.Y, x2 = polygon[k + 1].X - o.X, y2 = polygon[k + 1].Y - o.Y;
                    float twice = x1 * y2 - x2 * y1;
                    area += twice * .5f;
                    cx += twice * (x1 + x2) / 6;
                    cy += twice * (y1 + y2) / 6;
                }
                if (!(area > 1e-4f) || best is { } b0 && b0.Area >= area) continue;
                var center = new Vector2(o.X + cx / area, o.Y + cy / area);
                // Second moments about both tangents through the center, and the farthest fibers.
                float xx = 0, yy = 0, reachX = 0, reachY = 0;
                for (int k = 0; k < count; k++)
                {
                    float x1 = polygon[k].X - center.X, y1 = polygon[k].Y - center.Y;
                    float x2 = polygon[(k + 1) % count].X - center.X, y2 = polygon[(k + 1) % count].Y - center.Y;
                    float twice = x1 * y2 - x2 * y1;
                    xx += twice * (x1 * x1 + x1 * x2 + x2 * x2) / 12;
                    yy += twice * (y1 * y1 + y1 * y2 + y2 * y2) / 12;
                    reachX = MathF.Max(reachX, MathF.Abs(x1));
                    reachY = MathF.Max(reachY, MathF.Abs(y1));
                }
                var point = Scale(n, plane) + Scale(t1, center.X) + Scale(t2, center.Y);
                // Bending about T1 stretches fibers along T2, and the other way around.
                best = new(point, n, t1, t2, area, yy, xx, reachY, reachX);
            }
        }
        return best;
    }

    /// <summary>
    /// Boxes that enclose a posed hull. A shape that fills its bounds gets one box. Others are cut into strips no
    /// wider than <paramref name="strip"/> along their longer horizontal side, so a beam that lies diagonally does not
    /// block the whole square around it.
    /// </summary>
    public static PhysicsBox[] Cover(ConvexHull hull, Vector3 center, Quaternion rotation, float strip)
    {
        var points = new Vector3[hull.Vertices.Length];
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = center + Rotate(rotation, hull.Vertices[i]);
            min = Vector3.Min(min, points[i]);
            max = Vector3.Max(max, points[i]);
        }
        var size = max - min;
        bool alongX = size.X >= size.Z;
        float length = alongX ? size.X : size.Z, start = alongX ? min.X : min.Z;
        int count = hull.Volume > .85f * size.X * size.Y * size.Z ? 1 : Math.Clamp((int)MathF.Ceiling(length / strip), 1, 32);
        if (count == 1) return [PhysicsBox.FromBounds(min, max)];
        var boxes = new PhysicsBox[count];
        for (int s = 0; s < count; s++)
        {
            float low = start + length * s / count, high = s + 1 == count ? start + length : start + length * (s + 1) / count;
            Vector3 from = new(float.PositiveInfinity), to = new(float.NegativeInfinity);
            void Include(Vector3 p)
            {
                from = Vector3.Min(from, p);
                to = Vector3.Max(to, p);
            }
            float Along(Vector3 p) => alongX ? p.X : p.Z;
            foreach (var p in points)
                if (Along(p) >= low && Along(p) <= high) Include(p);
            foreach (var (a, b, _, _) in hull.Edges)
                foreach (float cut in (ReadOnlySpan<float>)[low, high])
                {
                    float da = Along(points[a]) - cut, db = Along(points[b]) - cut;
                    if (da < 0 == db < 0) continue;
                    Include(points[a] + Scale(points[b] - points[a], da / (da - db)));
                }
            // Close the rounding gaps between neighbors.
            if (alongX) (from.X, to.X) = (low, high);
            else (from.Z, to.Z) = (low, high);
            boxes[s] = PhysicsBox.FromBounds(from, to);
        }
        return boxes;
    }
}
