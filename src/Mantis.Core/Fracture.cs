using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>One piece of a broken solid. The hull is centered on its center of mass, which lies at Position.</summary>
public readonly record struct Shard(ConvexHull Hull, Vector3 Position);

/// <summary>Cuts convex solids into convex shards and measures where convex shapes touch. <see cref="Breakables"/> does it to bodies.</summary>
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
        var dice = new Dice(seed);
        var sites = new List<Vector3>();
        for (int tries = 0; sites.Count < pieces; tries++)
        {
            var p = new Vector3(halfSize.X * dice.Next(), halfSize.Y * dice.Next(), halfSize.Z * dice.Next());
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

    /// <summary>
    /// Cut a hull along a plane into the part behind it and the part in front, where the normal points. Null when the
    /// plane misses the hull or only grazes it. The new faces report <see cref="ConvexHull.IsInside"/>.
    /// </summary>
    public static (Shard Behind, Shard Front)? Cut(ConvexHull hull, Vector3 point, Vector3 normal)
    {
        ArgumentNullException.ThrowIfNull(hull);
        normal = Direction(point, normal);
        var (behind, front) = Split(hull, normal, Dot(normal, point));
        return behind is null || front is null ? null : (Centered(behind), Centered(front));
    }

    /// <summary>
    /// Break any hull into Voronoi cells around seeded random points. The shards fill it exactly, and the same seed gives
    /// the same shards on every runtime. With a point to break <paramref name="near"/>, the shards get smaller toward it.
    /// A narrow hull can give fewer pieces than asked for.
    /// </summary>
    public static IReadOnlyList<Shard> Shatter(ConvexHull hull, int pieces, uint seed, Vector3? near = null)
    {
        ArgumentNullException.ThrowIfNull(hull);
        if (pieces is < 1 or > 256) throw new ArgumentOutOfRangeException(nameof(pieces));
        if (near is { } at && !Physics3D.Finite(at)) throw new ArgumentOutOfRangeException(nameof(near));
        var parts = new List<BreakablePart> { new(0, RigidShape.Convex(hull)) };
        return [.. Cells(parts, pieces, seed, near).Select(cell => Centered(cell[0].Shape.Hull!))];
    }

    internal static Vector3 Direction(Vector3 point, Vector3 normal)
    {
        if (!Physics3D.Finite(point)) throw new ArgumentOutOfRangeException(nameof(point));
        if (!Physics3D.Finite(normal) || !(Length(normal) > 1e-9f)) throw new ArgumentOutOfRangeException(nameof(normal));
        return Normalize(normal);
    }

    private static Shard Centered(ConvexHull hull)
    {
        var center = hull.Centroid;
        return new(hull.Moved(-center), center);
    }

    /// <summary>
    /// Both sides of a plane. When one side would be thinner than the tolerance of a cut, the whole hull is returned as
    /// the other one, so nothing is lost.
    /// </summary>
    internal static (ConvexHull? Behind, ConvexHull? Front) Split(ConvexHull hull, Vector3 normal, float offset)
    {
        ConvexHull? behind = Clip(hull, normal, offset), front = Clip(hull, -normal, -offset);
        if (behind is not null && front is not null && behind != hull && front != hull) return (behind, front);
        return Dot(normal, hull.Centroid) <= offset ? (hull, null) : (null, hull);
    }

    // A cut that leaves a flake too thin to have a volume, or a face with too many corners, counts as a miss.
    private static ConvexHull? Clip(ConvexHull hull, Vector3 normal, float offset)
    {
        try
        {
            if (hull.Cut(normal, offset) is not { } cut) return null;
            for (int f = 0; f < cut.FaceCount; f++)
                if (cut.FaceStart[f + 1] - cut.FaceStart[f] > ConvexHull.MaxVertices) return null;
            return cut;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Divide a solid of several convex parts into Voronoi cells. A cell holds what it cuts out of each part.</summary>
    internal static List<List<BreakablePart>> Cells(List<BreakablePart> parts, int pieces, uint seed, Vector3? near)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        float volume = 0;
        foreach (var part in parts)
        {
            volume += part.Shape.Hull!.Volume;
            foreach (var v in part.Shape.Hull.Vertices)
            {
                var p = part.Shape.Position + Rotate(part.Shape.Rotation, v);
                (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
            }
        }
        float apart = .5f * CubeRoot(volume / pieces);
        apart *= apart;
        var dice = new Dice(seed);
        Vector3 middle = Scale(min + max, .5f), half = Scale(max - min, .5f);
        var sites = new List<Vector3>();
        // A thin rod in a corner of its bounds takes many tries. Give up on the rest at some point.
        for (int tries = 0; sites.Count < pieces && tries < 64 * pieces + 1024; tries++)
        {
            var p = middle + new Vector3(half.X * dice.Next(), half.Y * dice.Next(), half.Z * dice.Next());
            // Every other point moves toward the blow by a random share of the way.
            if (near is { } at && sites.Count % 2 == 1) p = at + Scale(p - at, .5f + .5f * dice.Next());
            if (tries % 32 == 31) apart *= .8f;
            if (Within(parts, p, 0) && sites.TrueForAll(s => Dot(s - p, s - p) >= apart)) sites.Add(p);
        }
        if (sites.Count < 2) return [parts];
        var cells = new List<List<BreakablePart>>(sites.Count);
        foreach (var site in sites)
        {
            var others = sites.Where(s => s != site).OrderBy(s => Dot(s - site, s - site)).ToArray();
            var cell = new List<BreakablePart>();
            foreach (var part in parts)
            {
                ConvexHull? hull = part.Shape.Hull!;
                foreach (var other in others)
                {
                    var normal = Normalize(other - site);
                    var (n, d) = Local(part.Shape, normal, Dot(normal, Scale(site + other, .5f)));
                    hull = Split(hull, n, d).Behind;
                    if (hull is null) break;
                }
                if (hull is not null) cell.Add(part.With(hull));
            }
            if (cell.Count > 0) cells.Add(cell);
        }
        return cells;
    }

    /// <summary>A plane of the solid's frame in the frame of one of its shapes.</summary>
    internal static (Vector3 Normal, float Offset) Local(in RigidShape shape, Vector3 normal, float offset) =>
        (Rotate(Conjugate(shape.Rotation), normal), offset - Dot(normal, shape.Position));

    /// <summary>Whether a point lies in any part, or outside by no more than the slack.</summary>
    internal static bool Within(List<BreakablePart> parts, Vector3 point, float slack)
    {
        foreach (var part in parts)
        {
            var hull = part.Shape.Hull!;
            var p = Rotate(Conjugate(part.Shape.Rotation), point - part.Shape.Position);
            bool inside = true;
            for (int f = 0; f < hull.Normals.Length && inside; f++) inside = Dot(hull.Normals[f], p) <= hull.Offsets[f] + slack;
            if (inside) return true;
        }
        return false;
    }

    /// <summary>Sort parts into groups that touch each other.</summary>
    internal static List<List<BreakablePart>> Groups(List<BreakablePart> parts)
    {
        if (parts.Count < 2) return parts.Count == 0 ? [] : [parts];
        var corners = parts.Select(p => p.Shape.Hull!.Vertices.Select(v => p.Shape.Position + Rotate(p.Shape.Rotation, v)).ToArray()).ToArray();
        var groups = new List<List<BreakablePart>>();
        var taken = new bool[parts.Count];
        for (int start = 0; start < parts.Count; start++)
        {
            if (taken[start]) continue;
            taken[start] = true;
            var members = new List<int> { start };
            for (int next = 0; next < members.Count; next++)
                for (int other = start + 1; other < parts.Count; other++)
                    if (!taken[other] && RigidDistance.Between(corners[members[next]], corners[other]).Distance <= Touch)
                    {
                        taken[other] = true;
                        members.Add(other);
                    }
            members.Sort();
            groups.Add([.. members.Select(m => parts[m])]);
        }
        return groups;
    }

    // SplitMix32, as numbers between -1 and 1.
    private struct Dice(uint seed)
    {
        private uint _state = seed * 2654435769 + 1013904223;

        public float Next()
        {
            uint z = _state += 0x9E3779B9;
            z = (z ^ z >> 16) * 0x85EBCA6B;
            z = (z ^ z >> 13) * 0xC2B2AE35;
            return ((z ^ z >> 16) >> 8) * (2f / (1 << 24)) - 1;
        }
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
