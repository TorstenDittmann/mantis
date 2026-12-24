using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Orders splats so that neighbours follow each other, and replaces four neighbours by one splat of the same shape and color.</summary>
internal static class SplatMerge
{
    /// <summary>
    /// Halve the box along its longest side again and again. Pieces hold a power of two of splats, so every aligned run
    /// of 4, 16, 64 and so on is compact.
    /// </summary>
    public static int[] Order(Vector3[] positions)
    {
        var order = Enumerable.Range(0, positions.Length).ToArray();
        Split(positions, order, 0, order.Length);
        return order;
    }

    private static void Split(Vector3[] positions, int[] order, int first, int count)
    {
        while (count > 4)
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (int i in order.AsSpan(first, count)) (min, max) = (Vector3.Min(min, positions[i]), Vector3.Max(max, positions[i]));
            var size = max - min;
            int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            const int group = SplatCloud.GroupSize;
            int half = count > group ? group * Math.Max(1, (count + group) / (2 * group)) : 1 << (31 - BitOperations.LeadingZeroCount((uint)(count - 1)));
            var keys = new float[count];
            for (int i = 0; i < count; i++) keys[i] = positions[order[first + i]][axis];
            keys.AsSpan().Sort(order.AsSpan(first, count));
            if (count > 65536)
            {
                int rest = count - half, second = first + half;
                Parallel.Invoke(() => Split(positions, order, first, half), () => Split(positions, order, second, rest));
                return;
            }
            Split(positions, order, first, half);
            (first, count) = (first + half, count - half);
        }
    }

    /// <summary>One splat for each run of four, and how far 90 percent of the splats lie from their substitute at most.</summary>
    public static (SplatSource Splats, float Error) Merge(SplatSource source)
    {
        int count = (source.Count + 3) / 4, each = SplatHarmonics.Count(source.Degree);
        var (positions, rotations, scales) = (new Vector3[count], new Quaternion[count], new Vector3[count]);
        var (opacities, colors, harmonics) = (new float[count], new Vector3[count], new Vector3[count * each]);
        var moved = new float[source.Count];
        Span<double> c = stackalloc double[6], between = stackalloc double[6];
        for (int m = 0; m < count; m++)
        {
            int first = 4 * m, last = Math.Min(first + 4, source.Count);
            float total = 0;
            Vector3 center = default, color = default;
            for (int i = first; i < last; i++)
            {
                float weight = source.Opacities[i] * Area(source.Scales[i]) + 1e-20f;
                total += weight;
                center += weight * source.Positions[i];
                color += weight * source.Colors[i];
                for (int k = 0; k < each; k++) harmonics[m * each + k] += weight * source.Harmonics[i * each + k];
            }
            center /= total;
            for (int k = 0; k < each; k++) harmonics[m * each + k] /= total;
            // The covariance of the sum: that of each splat, and that of their centers.
            c.Clear();
            between.Clear();
            for (int i = first; i < last; i++)
            {
                double weight = (source.Opacities[i] * Area(source.Scales[i]) + 1e-20f) / total;
                var offset = source.Positions[i] - center;
                moved[i] = offset.Length();
                Add(between, offset, weight);
                var axes = Matrix4x4.CreateFromQuaternion(source.Rotations[i]);
                Add(c, new Vector3(axes.M11, axes.M12, axes.M13) * source.Scales[i].X, weight);
                Add(c, new Vector3(axes.M21, axes.M22, axes.M23) * source.Scales[i].Y, weight);
                Add(c, new Vector3(axes.M31, axes.M32, axes.M33) * source.Scales[i].Z, weight);
            }
            (scales[m], rotations[m]) = Joined(c, between, 1);
            // A splat cannot cover more than fully. Side by side, four opaque splats fill a wider area than the exact sum has,
            // and a wall would let light through. Move the centers apart until the splat covers what they did.
            if (Area(scales[m]) < total)
            {
                double low = 1, high = Widest;
                (scales[m], rotations[m]) = Joined(c, between, high);
                for (int step = 0; step < 6 && Area(scales[m]) != total; step++)
                {
                    double middle = (low + high) / 2;
                    var (s, r) = Joined(c, between, middle);
                    if (Area(s) < total) low = middle;
                    else (high, scales[m], rotations[m]) = (middle, s, r);
                }
            }
            (positions[m], colors[m]) = (center, color / total);
            opacities[m] = MathF.Min(1, total / MathF.Max(Area(scales[m]), 1e-20f));
        }
        Array.Sort(moved);
        return (new(positions, rotations, scales, opacities, colors, harmonics) { Linear = source.Linear }, moved[(moved.Length - 1) * 9 / 10]);
    }

    // How far the centers may move apart, as a factor for their variance. A square lattice whose splats overlap by a usual
    // amount keeps its look with this one. More would blur stacks of splats that already overlap a lot.
    private const double Widest = 4.6;

    private static (Vector3, Quaternion) Joined(ReadOnlySpan<double> within, ReadOnlySpan<double> between, double apart)
    {
        Span<double> sum = stackalloc double[6];
        for (int k = 0; k < 6; k++) sum[k] = within[k] + apart * between[k];
        return Axes(sum);
    }

    private static float Area(Vector3 s) => s.X * s.Y + s.Y * s.Z + s.Z * s.X;

    // xx, yy, zz, xy, xz, yz
    private static void Add(Span<double> c, Vector3 v, double weight)
    {
        c[0] += weight * v.X * v.X;
        c[1] += weight * v.Y * v.Y;
        c[2] += weight * v.Z * v.Z;
        c[3] += weight * v.X * v.Y;
        c[4] += weight * v.X * v.Z;
        c[5] += weight * v.Y * v.Z;
    }

    /// <summary>The ellipsoid with a covariance: standard deviations along the axes, and the rotation of those axes.</summary>
    internal static (Vector3 Scales, Quaternion Rotation) Axes(ReadOnlySpan<double> c)
    {
        // Jacobi rotations. Five sweeps leave nothing off the diagonal that a float could hold.
        Span<double> a = [c[0], c[3], c[4], c[3], c[1], c[5], c[4], c[5], c[2]];
        Span<double> v = [1, 0, 0, 0, 1, 0, 0, 0, 1];
        for (int sweep = 0; sweep < 5; sweep++)
            for (int p = 0; p < 2; p++)
                for (int q = p + 1; q < 3; q++)
                {
                    double off = a[3 * p + q];
                    if (Math.Abs(off) < 1e-300) continue;
                    double theta = (a[4 * q] - a[4 * p]) / (2 * off);
                    double t = (theta < 0 ? -1 : 1) / (Math.Abs(theta) + Math.Sqrt(theta * theta + 1)), cos = 1 / Math.Sqrt(t * t + 1), sin = t * cos;
                    for (int k = 0; k < 3; k++)
                        (a[3 * k + p], a[3 * k + q]) = (cos * a[3 * k + p] - sin * a[3 * k + q], sin * a[3 * k + p] + cos * a[3 * k + q]);
                    for (int k = 0; k < 3; k++)
                        (a[3 * p + k], a[3 * q + k]) = (cos * a[3 * p + k] - sin * a[3 * q + k], sin * a[3 * p + k] + cos * a[3 * q + k]);
                    // Rows of v are the axes.
                    for (int k = 0; k < 3; k++)
                        (v[3 * p + k], v[3 * q + k]) = (cos * v[3 * p + k] - sin * v[3 * q + k], sin * v[3 * p + k] + cos * v[3 * q + k]);
                }
        Vector3 x = new((float)v[0], (float)v[1], (float)v[2]), y = new((float)v[3], (float)v[4], (float)v[5]);
        var z = Vector3.Cross(x, y);
        var turn = new Matrix4x4(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1);
        static float Root(double value) => (float)Math.Sqrt(Math.Max(value, 0));
        return (new(Root(a[0]), Root(a[4]), Root(a[8])), Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(turn)));
    }
}
