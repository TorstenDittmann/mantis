using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// The real spherical harmonics of Gaussian splats, with the signs that both 3DGS files and KHR_gaussian_splatting use.
/// A direction points from the camera to the splat.
/// </summary>
internal static class SplatHarmonics
{
    /// <summary>The constant of degree 0. A stored color is <c>.5 + Zero * coefficient</c>.</summary>
    public const float Zero = .2820947917738781f;

    /// <summary>Coefficients above degree 0.</summary>
    public static int Count(int degree) => (degree + 1) * (degree + 1) - 1;

    /// <summary>The functions of degree 1 to 3 in file order: by degree, then by order from -degree.</summary>
    public static void Evaluate(Vector3 d, Span<float> values)
    {
        float x = d.X, y = d.Y, z = d.Z;
        if (values.Length >= 3)
        {
            values[0] = -.4886025119029199f * y;
            values[1] = .4886025119029199f * z;
            values[2] = -.4886025119029199f * x;
        }
        if (values.Length >= 8)
        {
            values[3] = 1.092548430592079f * x * y;
            values[4] = -1.092548430592079f * y * z;
            values[5] = .315391565252520f * (2 * z * z - x * x - y * y);
            values[6] = -1.092548430592079f * x * z;
            values[7] = .5462742152960395f * (x * x - y * y);
        }
        if (values.Length >= 15)
        {
            values[8] = -.5900435899266435f * y * (3 * x * x - y * y);
            values[9] = 2.890611442640554f * x * y * z;
            values[10] = -.4570457994644657f * y * (4 * z * z - x * x - y * y);
            values[11] = .3731763325901154f * z * (2 * z * z - 3 * x * x - 3 * y * y);
            values[12] = -.4570457994644657f * x * (4 * z * z - x * x - y * y);
            values[13] = 1.445305721320277f * z * (x * x - y * y);
            values[14] = -.5900435899266435f * x * (x * x - 3 * y * y);
        }
    }

    /// <summary>
    /// One matrix per degree that turns coefficients with <paramref name="rotation"/>: the functions of a degree only mix
    /// among themselves, so a few directions determine how.
    /// </summary>
    public static double[][,] Rotation(Quaternion rotation, int degree)
    {
        var back = Quaternion.Conjugate(rotation);
        var result = new double[degree][,];
        const int directions = 32;
        Span<float> before = stackalloc float[15], after = stackalloc float[15];
        for (int l = 1; l <= degree; l++)
        {
            int size = 2 * l + 1, first = l * l - 1;
            // Solve Y(d) M = Y(R^-1 d) in the least squares sense. Its residual is rounding alone.
            var normal = new double[size, size];
            var right = new double[size, size];
            for (int i = 0; i < directions; i++)
            {
                float z = 1 - (2 * i + 1f) / directions, r = MathF.Sqrt(1 - z * z);
                var (sin, cos) = MathF.SinCos(i * 2.3999632f);
                var d = new Vector3(r * cos, r * sin, z);
                Evaluate(d, after);
                Evaluate(Vector3.Transform(d, back), before);
                for (int a = 0; a < size; a++)
                    for (int b = 0; b < size; b++)
                    {
                        normal[a, b] += (double)after[first + a] * after[first + b];
                        right[a, b] += (double)after[first + a] * before[first + b];
                    }
            }
            result[l - 1] = Solve(normal, right, size);
        }
        return result;
    }

    private static double[,] Solve(double[,] a, double[,] b, int n)
    {
        for (int i = 0; i < n; i++)
        {
            int pivot = i;
            for (int r = i + 1; r < n; r++) if (Math.Abs(a[r, i]) > Math.Abs(a[pivot, i])) pivot = r;
            for (int c = 0; c < n; c++)
            {
                (a[i, c], a[pivot, c]) = (a[pivot, c], a[i, c]);
                (b[i, c], b[pivot, c]) = (b[pivot, c], b[i, c]);
            }
            for (int r = 0; r < n; r++)
            {
                if (r == i) continue;
                double f = a[r, i] / a[i, i];
                for (int c = 0; c < n; c++)
                {
                    a[r, c] -= f * a[i, c];
                    b[r, c] -= f * b[i, c];
                }
            }
        }
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++) b[r, c] /= a[r, r];
        return b;
    }

    /// <summary>Turn one splat's coefficients of degree 1 and above in place.</summary>
    public static void Rotate(double[][,] rotation, Span<Vector3> coefficients)
    {
        Span<Vector3> turned = stackalloc Vector3[7];
        for (int l = 1; l <= rotation.Length; l++)
        {
            int size = 2 * l + 1;
            var band = coefficients.Slice(l * l - 1, size);
            var m = rotation[l - 1];
            for (int a = 0; a < size; a++)
            {
                turned[a] = default;
                for (int b = 0; b < size; b++) turned[a] += (float)m[a, b] * band[b];
            }
            turned[..size].CopyTo(band);
        }
    }
}
