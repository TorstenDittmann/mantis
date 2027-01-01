using System.Numerics;

namespace Mantis.Core;

public enum Shape2DKind { Circle, Capsule, Polygon, Ledge }

/// <summary>
/// One convex piece of a body in a <see cref="World2D"/>, in pixels from the body's position. Several pieces make a
/// concave body.
/// </summary>
public readonly struct Shape2D
{
    internal readonly Vector2[] Points, Normals;

    private Shape2D(Shape2DKind kind, Vector2[] points, float radius, float density)
    {
        foreach (var p in points)
            if (!Math2D.Finite(p)) throw new ArgumentException("Expected finite points.");
        if (!(density >= 0) || !float.IsFinite(density)) throw new ArgumentOutOfRangeException(nameof(density));
        (Kind, Points, Radius, Density) = (kind, points, radius, density);
        Normals = kind switch
        {
            Shape2DKind.Circle => [],
            // A ledge has a front only.
            Shape2DKind.Ledge => [Convex2D.Normal(points[0], points[1])],
            _ => Convex2D.Normals(points)
        };
    }

    public Shape2DKind Kind { get; }
    /// <summary>Rounding around the points.</summary>
    public float Radius { get; }
    /// <summary>Mass per square pixel.</summary>
    public float Density { get; }

    public static Shape2D Circle(float radius, Vector2 at = default, float density = 1) =>
        new(Shape2DKind.Circle, [at], Positive(radius), density);

    /// <summary>A box from half its size, turned around its own center.</summary>
    public static Shape2D Box(float halfWidth, float halfHeight, Vector2 at = default, Rotation2D? rotation = null, float density = 1)
    {
        Positive(halfWidth);
        Positive(halfHeight);
        var turn = rotation ?? Rotation2D.Identity;
        return new(Shape2DKind.Polygon, [at + turn.Apply(new(-halfWidth, -halfHeight)), at + turn.Apply(new(halfWidth, -halfHeight)),
            at + turn.Apply(new(halfWidth, halfHeight)), at + turn.Apply(new(-halfWidth, halfHeight))], 0, density);
    }

    /// <summary>A line with round ends.</summary>
    public static Shape2D Capsule(Vector2 a, Vector2 b, float radius, float density = 1)
    {
        if (!(Math2D.Length(b - a) > 1e-3f)) throw new ArgumentException("The ends of a capsule must lie apart. Use a circle.");
        return new(Shape2DKind.Capsule, [a, b], Positive(radius), density);
    }

    /// <summary>A convex outline of 3 to 8 points in either direction.</summary>
    public static Shape2D Convex(ReadOnlySpan<Vector2> points, float density = 1) =>
        new(Shape2DKind.Polygon, Convex2D.Ordered(points, "a shape"), 0, density);

    /// <summary>
    /// A line that only stops what comes from its left on the way from a to b. From left to right with Y down that is what
    /// falls on it, so it makes a platform to jump through. For static and kinematic bodies.
    /// </summary>
    public static Shape2D Ledge(Vector2 a, Vector2 b)
    {
        if (!(Math2D.Length(b - a) > 1e-3f)) throw new ArgumentException("The ends of a ledge must lie apart.");
        return new(Shape2DKind.Ledge, [a, b], 0, 0);
    }

    private static float Positive(float value) => value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value), "Expected a positive size.");

    // Mass, center and rotational inertia about the center.
    internal (float Mass, Vector2 Center, float Inertia) MassOf()
    {
        float r = Radius;
        switch (Kind)
        {
            case Shape2DKind.Circle:
            {
                float mass = Density * MathF.PI * r * r;
                return (mass, Points[0], .5f * mass * r * r);
            }
            case Shape2DKind.Capsule:
            {
                float length = Math2D.Length(Points[1] - Points[0]);
                float round = Density * MathF.PI * r * r, box = Density * 2 * r * length;
                // Each half circle has its centroid 4r/3π beyond the end of the box.
                float lc = 4 * r / (3 * MathF.PI), h = .5f * length;
                return (round + box, Math2D.Scale(Points[0] + Points[1], .5f), round * (.5f * r * r + h * h + 2 * h * lc) + box * (4 * r * r + length * length) / 12);
            }
            case Shape2DKind.Polygon:
            {
                float area = 0, inertia = 0;
                Vector2 center = default, origin = Points[0];
                for (int i = 1; i < Points.Length - 1; i++)
                {
                    Vector2 a = Points[i] - origin, b = Points[i + 1] - origin;
                    float d = Math2D.Cross(a, b), triangle = .5f * d;
                    area += triangle;
                    center += Math2D.Scale(a + b, triangle / 3);
                    inertia += d / 12 * (Math2D.Dot(a, a) + Math2D.Dot(a, b) + Math2D.Dot(b, b));
                }
                center = Math2D.Scale(center, 1 / area);
                return (Density * area, origin + center, Density * (inertia - area * Math2D.Dot(center, center)));
            }
            default: return default;
        }
    }
}

// Contacts and distances between convex outlines with rounding. Points are in the world.
internal static class Collision2D
{
    public struct Point
    {
        public Vector2 At;
        public float Separation;
        public int Id;
    }

    // The face that separates the outlines the most.
    private static float Widest(ReadOnlySpan<Vector2> a, ReadOnlySpan<Vector2> normals, ReadOnlySpan<Vector2> b, out int face)
    {
        float best = float.NegativeInfinity;
        face = 0;
        for (int i = 0; i < normals.Length; i++)
        {
            float least = float.PositiveInfinity;
            foreach (var p in b) least = MathF.Min(least, Math2D.Dot(normals[i], p - a[i]));
            if (least > best) (best, face) = (least, i);
        }
        return best;
    }

    /// <summary>
    /// Up to two contact points where the outlines are closer than the margin. The normal points from a to b.
    /// </summary>
    public static int Collide(ReadOnlySpan<Vector2> a, ReadOnlySpan<Vector2> na, float ra, ReadOnlySpan<Vector2> b, ReadOnlySpan<Vector2> nb, float rb,
        float margin, Span<Point> found, out Vector2 normal)
    {
        float round = ra + rb;
        normal = default;
        if (na.Length == 0 && nb.Length == 0) return Round(a[0], ra, b[0], rb, margin, 0, found, out normal);
        float sa = Widest(a, na, b, out int fa), sb = Widest(b, nb, a, out int fb);
        if (MathF.Max(sa, sb) > margin + round) return 0;
        // Prefer the first outline when both are about as good, so the choice does not flicker.
        bool flip = sb > sa + .01f;
        int count = flip ? Clip(b, nb, fb, rb, a, na, ra, sb, margin, found, out normal) : Clip(a, na, fa, ra, b, nb, rb, sa, margin, found, out normal);
        if (!flip) return count;
        normal = -normal;
        for (int i = 0; i < count; i++) found[i].Id |= 1 << 16;
        return count;
    }

    private static int Round(Vector2 a, float ra, Vector2 b, float rb, float margin, int id, Span<Point> found, out Vector2 normal)
    {
        var d = b - a;
        float length = Math2D.Length(d);
        normal = length > 1e-6f ? Math2D.Scale(d, 1 / length) : new(0, -1);
        float separation = length - ra - rb;
        if (separation > margin) return 0;
        found[0] = new() { At = a + Math2D.Scale(normal, .5f * (ra + length - rb)), Separation = separation, Id = id };
        return 1;
    }

    /// <summary>Contacts against one face of the first outline. The normal is that of the face or of its corner.</summary>
    public static int Clip(ReadOnlySpan<Vector2> a, ReadOnlySpan<Vector2> na, int face, float ra, ReadOnlySpan<Vector2> b, ReadOnlySpan<Vector2> nb, float rb,
        float apart, float margin, Span<Point> found, out Vector2 normal)
    {
        normal = na[face];
        Vector2 v1 = a[face], v2 = a[(face + 1) % a.Length], along = v2 - v1;
        float length = Math2D.Length(along);
        along = Math2D.Scale(along, 1 / length);
        int i1 = 0, i2 = 0;
        if (b.Length > 1)
        {
            float least = float.PositiveInfinity;
            for (int i = 0; i < nb.Length; i++)
            {
                float facing = Math2D.Dot(normal, nb[i]);
                if (facing < least) (least, i1) = (facing, i);
            }
            i2 = (i1 + 1) % b.Length;
        }
        Vector2 w1 = b[i1], w2 = b[i2];
        if (apart > .001f)
        {
            // Corner against corner pushes along the line between them.
            var (s, t) = Closest(v1, v2, w1, w2);
            if ((s == 0 || s == 1) && (b.Length == 1 || t == 0 || t == 1))
                return Round(s == 0 ? v1 : v2, ra, t == 0 ? w1 : w2, rb, margin, face << 8 | (t == 0 ? i1 : i2) | (s == 0 ? 0 : 1 << 7), found, out normal);
        }
        // Where the other edge lies along the face.
        float x1 = Math2D.Dot(w1 - v1, along), x2 = Math2D.Dot(w2 - v1, along);
        int count = 0;
        if (b.Length == 1)
        {
            if (x1 >= 0 && x1 <= length) Add(w1, i1, normal, found);
            return count;
        }
        if (MathF.Max(x1, x2) < 0 || MathF.Min(x1, x2) > length) return 0;
        Add(At(x1, x2), i1, normal, found);
        Add(At(x2, x1), i2, normal, found);
        return count;

        Vector2 At(float x, float other)
        {
            var (from, to) = x == x1 ? (w1, w2) : (w2, w1);
            float limit = Math.Clamp(x, 0, length);
            return limit == x || x == other ? from : from + Math2D.Scale(to - from, (limit - x) / (other - x));
        }

        void Add(Vector2 w, int vertex, Vector2 n, Span<Point> into)
        {
            float d = Math2D.Dot(n, w - v1), separation = d - ra - rb;
            if (separation > margin) return;
            into[count++] = new() { At = w + Math2D.Scale(n, .5f * (ra - rb - d)), Separation = separation, Id = face << 8 | vertex };
        }
    }

    // Fractions of the closest points of two segments. A point is a segment of no length.
    private static (float S, float T) Closest(Vector2 p1, Vector2 q1, Vector2 p2, Vector2 q2)
    {
        Vector2 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = Math2D.Dot(d1, d1), e = Math2D.Dot(d2, d2), f = Math2D.Dot(d2, r), c = Math2D.Dot(d1, r);
        if (e <= 1e-12f) return (Math.Clamp(-c / a, 0, 1), 0);
        float b = Math2D.Dot(d1, d2), det = a * e - b * b, s = 0;
        if (det > 1e-6f * a * e) s = Math.Clamp((b * f - c * e) / det, 0, 1);
        float t = (b * s + f) / e;
        if (t < 0) (t, s) = (0, Math.Clamp(-c / a, 0, 1));
        else if (t > 1) (t, s) = (1, Math.Clamp((b - c) / a, 0, 1));
        return (s, t);
    }

    /// <summary>The distance between two outlines, or how deep they overlap as a negative number, and the way from a to b.</summary>
    public static float Distance(ReadOnlySpan<Vector2> a, ReadOnlySpan<Vector2> na, float ra, ReadOnlySpan<Vector2> b, ReadOnlySpan<Vector2> nb, float rb,
        out Vector2 normal, out Vector2 onA)
    {
        if (a.Length == 1 && b.Length == 1)
        {
            // Circles have no faces. Both nearest-point searches would give the two centers.
            var delta = b[0] - a[0];
            float length = Math2D.Length(delta);
            normal = length > 1e-6f ? Math2D.Scale(delta, 1 / length) : new(0, -1);
            onA = a[0] + Math2D.Scale(normal, ra);
            return length - (ra + rb);
        }
        float sa = Widest(a, na, b, out int fa), sb = Widest(b, nb, a, out int fb), round = ra + rb;
        if (MathF.Max(sa, sb) <= 0 && (na.Length > 0 || nb.Length > 0))
        {
            normal = sa >= sb ? na[fa] : -nb[fb];
            var deepest = a[0];
            foreach (var p in a)
                if (Math2D.Dot(p, normal) > Math2D.Dot(deepest, normal)) deepest = p;
            onA = deepest + Math2D.Scale(normal, ra);
            return MathF.Max(sa, sb) - round;
        }
        float best = float.PositiveInfinity;
        Vector2 from = a[0], to = b[0];
        foreach (var p in a)
            for (int i = 0; i < Math.Max(1, b.Length == 2 ? 1 : b.Length); i++)
            {
                var q = Nearest(p, b[i], b[(i + 1) % b.Length]);
                float square = Math2D.Dot(q - p, q - p);
                if (square < best) (best, from, to) = (square, p, q);
            }
        foreach (var p in b)
            for (int i = 0; i < Math.Max(1, a.Length == 2 ? 1 : a.Length); i++)
            {
                var q = Nearest(p, a[i], a[(i + 1) % a.Length]);
                float square = Math2D.Dot(q - p, q - p);
                if (square < best) (best, from, to) = (square, q, p);
            }
        float distance = MathF.Sqrt(best);
        normal = distance > 1e-6f ? Math2D.Scale(to - from, 1 / distance) : sa >= sb && na.Length > 0 ? na[fa] : nb.Length > 0 ? -nb[fb] : new(0, -1);
        onA = from + Math2D.Scale(normal, ra);
        return distance - round;
    }

    private static Vector2 Nearest(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a;
        float square = Math2D.Dot(d, d);
        return square == 0 ? a : a + Math2D.Scale(d, Math.Clamp(Math2D.Dot(p - a, d) / square, 0, 1));
    }

    /// <summary>Where a ray enters a convex outline with rounding. A start inside does not count.</summary>
    public static bool Ray(ReadOnlySpan<Vector2> points, ReadOnlySpan<Vector2> normals, float radius, Vector2 from, Vector2 d, out float t, out Vector2 normal)
    {
        (t, normal) = (float.PositiveInfinity, default);
        if (radius == 0)
        {
            float enter = 0, leave = 1;
            int hit = -1;
            for (int i = 0; i < normals.Length; i++)
            {
                float gap = Math2D.Dot(normals[i], points[i] - from), speed = Math2D.Dot(normals[i], d);
                if (speed == 0)
                {
                    if (gap < 0) return false;
                }
                else if (speed < 0 && gap / speed >= enter) (enter, hit) = (gap / speed, i);
                else if (speed > 0) leave = MathF.Min(leave, gap / speed);
                if (leave < enter) return false;
            }
            if (hit < 0) return false;
            (t, normal) = (enter, normals[hit]);
            return true;
        }
        // Rounded: the sides moved outward and a circle on every point.
        foreach (var p in points)
        {
            var m = from - p;
            float a = Math2D.Dot(d, d), b = Math2D.Dot(m, d), c = Math2D.Dot(m, m) - radius * radius;
            if (c <= 0) return false;
            if (a == 0 || b >= 0) continue;
            float root = b * b - a * c;
            if (root < 0) continue;
            float at = (-b - MathF.Sqrt(root)) / a;
            if (at <= 1 && at < t) (t, normal) = (at, Math2D.Scale(m + Math2D.Scale(d, at), 1 / radius));
        }
        for (int i = 0; i < normals.Length; i++)
        {
            Vector2 p = points[i], side = points[(i + 1) % points.Length] - p;
            float gap = Math2D.Dot(normals[i], from - p) - radius, speed = Math2D.Dot(normals[i], d);
            if (speed >= 0 || gap < 0) continue;
            float at = -gap / speed, x = Math2D.Dot(from + Math2D.Scale(d, at) - p, side);
            if (at <= 1 && at < t && x >= 0 && x <= Math2D.Dot(side, side)) (t, normal) = (at, normals[i]);
        }
        return t <= 1;
    }
}
