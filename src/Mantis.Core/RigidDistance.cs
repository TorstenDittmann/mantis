using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Core;

/// <summary>
/// The distance between two convex point sets by the algorithm of Gilbert, Johnson and Keerthi, and the first time
/// that one of them touches the other on a straight path (van den Bergen, 2004). Double precision keeps the small
/// tetrahedra of nearly parallel faces from collapsing. It uses basic arithmetic only, so every runtime agrees.
/// </summary>
internal static class RigidDistance
{
    private readonly record struct Vec(double X, double Y, double Z)
    {
        public static Vec operator +(Vec a, Vec b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec operator -(Vec a, Vec b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec operator *(Vec a, double s) => new(a.X * s, a.Y * s, a.Z * s);
        public static Vec Of(Vector3 v) => new(v.X, v.Y, v.Z);
        public Vector3 Single() => new((float)X, (float)Y, (float)Z);
    }

    private static double Dot(Vec a, Vec b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    private static Vec Cross(Vec a, Vec b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    private struct Corner
    {
        public int A, B;
        public Vec At; // A's point minus B's.
        public double Weight;
    }

    /// <summary>The nearest points of two sets. The normal points from A to B, and is zero where they overlap.</summary>
    public struct Result
    {
        public float Distance;
        public Vector3 OnA, OnB, Normal;
    }

    public static Result Between(ReadOnlySpan<Vector3> a, ReadOnlySpan<Vector3> b) => Between(a, b, default);

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static Result Between(ReadOnlySpan<Vector3> a, ReadOnlySpan<Vector3> b, Vec shift)
    {
        Span<Corner> simplex = stackalloc Corner[4], best = stackalloc Corner[4];
        simplex[0] = new() { At = Vec.Of(a[0]) - Vec.Of(b[0]) - shift, Weight = 1 };
        int count = 1, kept = 0;
        double least = double.PositiveInfinity;
        Vec nearest = default;
        for (int iteration = 0; iteration < 64; iteration++)
        {
            Vec v;
            if (count == 1) v = simplex[0].At;
            else if (count == 2) v = Segment(simplex, ref count);
            else if (count == 3) v = Triangle(simplex, ref count);
            else if (!ReduceTetrahedron(simplex, ref count, out v)) return default;
            double squared = Dot(v, v);
            // Without progress the last answer is as good as it gets.
            if (squared >= least) break;
            (least, nearest, kept) = (squared, v, count);
            // Only the indices and weights are needed to reconstruct the two witnesses.
            for (int i = 0; i < count; i++)
            {
                best[i].A = simplex[i].A;
                best[i].B = simplex[i].B;
                best[i].Weight = simplex[i].Weight;
            }
            if (squared < 1e-14) return default;
            var next = new Corner { A = Support(a, v * -1), B = Support(b, v) };
            bool known = false;
            for (int i = 0; i < count; i++) known |= simplex[i].A == next.A && simplex[i].B == next.B;
            if (known) break;
            next.At = Vec.Of(a[next.A]) - Vec.Of(b[next.B]) - shift;
            if (squared - Dot(v, next.At) <= 1e-10 * squared) break;
            simplex[count++] = next;
        }
        Vec onA = default, onB = default;
        for (int i = 0; i < kept; i++)
        {
            onA += Vec.Of(a[best[i].A]) * best[i].Weight;
            onB += (Vec.Of(b[best[i].B]) + shift) * best[i].Weight;
        }
        double length = Math.Sqrt(least);
        return new() { Distance = (float)length, OnA = onA.Single(), OnB = onB.Single(), Normal = (nearest * (-1 / length)).Single() };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Support(ReadOnlySpan<Vector3> points, Vec direction)
    {
        if (points.Length == 1) return 0;
        int best = 0;
        double most = Dot(direction, Vec.Of(points[0]));
        for (int i = 1; i < points.Length; i++)
            if (Dot(direction, Vec.Of(points[i])) is var d && d > most) (most, best) = (d, i);
        return best;
    }

    // Keep the corners that carry the point nearest to the origin. False when the origin lies inside.
    private static bool ReduceTetrahedron(Span<Corner> s, ref int count, out Vec nearest)
    {
        Span<Corner> face = stackalloc Corner[3], best = stackalloc Corner[3];
        double least = double.PositiveInfinity;
        nearest = default;
        for (int skip = 3; skip >= 0; skip--)
        {
            for (int i = 0, k = 0; i < 4; i++)
                if (i != skip) face[k++] = s[i];
            var normal = Cross(face[1].At - face[0].At, face[2].At - face[0].At);
            // The origin lies beyond this face, or the corners span no volume.
            if (-Dot(normal, face[0].At) * Dot(normal, s[skip].At - face[0].At) > 0) continue;
            int corners = 3;
            var v = Triangle(face, ref corners);
            double squared = Dot(v, v);
            if (squared >= least) continue;
            (least, nearest, count) = (squared, v, corners);
            face[..corners].CopyTo(best);
        }
        if (double.IsPositiveInfinity(least)) return false;
        best[..count].CopyTo(s);
        return true;
    }

    private static Vec Segment(Span<Corner> s, ref int count)
    {
        var d = s[1].At - s[0].At;
        double length = Dot(d, d), t = length > 0 ? -Dot(s[0].At, d) / length : 0;
        if (t <= 0) return Only(s, 0, ref count);
        if (t >= 1) return Only(s, 1, ref count);
        (s[0].Weight, s[1].Weight, count) = (1 - t, t, 2);
        return s[0].At + d * t;
    }

    private static Vec Only(Span<Corner> s, int corner, ref int count)
    {
        s[0] = s[corner];
        s[0].Weight = 1;
        count = 1;
        return s[0].At;
    }

    private static Vec Pair(Span<Corner> s, int a, int b, ref int count)
    {
        (s[0], s[1]) = (s[a], s[b]);
        return Segment(s, ref count);
    }

    private static Vec Triangle(Span<Corner> s, ref int count)
    {
        Vec a = s[0].At, b = s[1].At, c = s[2].At, ab = b - a, ac = c - a;
        double d1 = -Dot(ab, a), d2 = -Dot(ac, a), d3 = -Dot(ab, b), d4 = -Dot(ac, b), d5 = -Dot(ab, c), d6 = -Dot(ac, c);
        if (d1 <= 0 && d2 <= 0) return Only(s, 0, ref count);
        if (d3 >= 0 && d4 <= d3) return Only(s, 1, ref count);
        if (d6 >= 0 && d5 <= d6) return Only(s, 2, ref count);
        double vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return Pair(s, 0, 1, ref count);
        double vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return Pair(s, 0, 2, ref count);
        double va = d3 * d6 - d5 * d4;
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return Pair(s, 1, 2, ref count);
        double sum = 1 / (va + vb + vc), v = vb * sum, w = vc * sum;
        (s[0].Weight, s[1].Weight, s[2].Weight, count) = (1 - v - w, v, w, 3);
        return a + ab * v + ac * w;
    }

    // A cast stops this close to a surface.
    public const float Touch = 1e-4f;

    /// <summary>
    /// Move set B along a vector until it comes within the radius of A. Sets that already touch count only while the
    /// motion brings them closer, and sets whose cores overlap at the start never do: the caller looks at those first.
    /// </summary>
    public static bool Cast(ReadOnlySpan<Vector3> a, ReadOnlySpan<Vector3> b, float radius, Vector3 along, float limit, out float time, out Result at)
    {
        double t = 0;
        var d = Vec.Of(along);
        double speed = Math.Sqrt(Dot(d, d));
        time = 1;
        at = default;
        for (int iteration = 0; iteration < 64; iteration++)
        {
            at = Between(a, b, d * t);
            time = (float)t;
            if (at.Normal == Vector3.Zero) return iteration > 0;
            // Both sets lie on their own side of a plane across the normal, so nothing touches before B crosses it.
            double gap = at.Distance - radius, closing = -Dot(Vec.Of(at.Normal), d);
            if (closing <= 1e-4 * speed) return false;
            if (gap <= Touch) return true;
            t += (gap - .5 * Touch) / closing;
            if (t >= limit) return false;
        }
        return true;
    }
}
