using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// The depth that hosts store for a camera: 1 at the near plane and 0 at the far plane. Floating-point numbers are
/// finest near 0 and the distance shrinks toward it as well, so the two cancel out and depth stays about equally fine at
/// every distance. Cameras in the API and the depth maps of lights keep 0 at the near plane.
/// </summary>
internal static class ReversedDepth
{
    /// <summary>The camera with its depth turned around. Clip x, y and w stay exactly the same.</summary>
    internal static Matrix4x4 Of(in Matrix4x4 viewProjection) => viewProjection with
    {
        M13 = viewProjection.M14 - viewProjection.M13,
        M23 = viewProjection.M24 - viewProjection.M23,
        M33 = viewProjection.M34 - viewProjection.M33,
        M43 = viewProjection.M44 - viewProjection.M43
    };

    /// <summary>
    /// The inverse of <see cref="Of"/>, which places stored depths back in the world. Computed in double precision:
    /// a close near plane and a far one put very different numbers into one matrix.
    /// </summary>
    internal static bool Inverse(in Matrix4x4 viewProjection, out Matrix4x4 inverse)
    {
        var m = Of(viewProjection);
        double a = m.M11, b = m.M12, c = m.M13, d = m.M14, e = m.M21, f = m.M22, g = m.M23, h = m.M24,
            i = m.M31, j = m.M32, k = m.M33, l = m.M34, n = m.M41, o = m.M42, p = m.M43, q = m.M44;
        double kq = k * q - l * p, jq = j * q - l * o, jp = j * p - k * o, iq = i * q - l * n, ip = i * p - k * n,
            io = i * o - j * n;
        double c11 = f * kq - g * jq + h * jp, c12 = -(e * kq - g * iq + h * ip),
            c13 = e * jq - f * iq + h * io, c14 = -(e * jp - f * ip + g * io);
        double determinant = a * c11 + b * c12 + c * c13 + d * c14;
        if (determinant == 0 || !double.IsFinite(determinant))
        {
            inverse = default;
            return false;
        }
        double s = 1 / determinant;
        double gq = g * q - h * p, fq = f * q - h * o, fp = f * p - g * o, eq = e * q - h * n, ep = e * p - g * n,
            eo = e * o - f * n, gl = g * l - h * k, fl = f * l - h * j, fk = f * k - g * j, el = e * l - h * i,
            ek = e * k - g * i, ej = e * j - f * i;
        inverse = new(
            (float)(c11 * s), (float)(-(b * kq - c * jq + d * jp) * s), (float)((b * gq - c * fq + d * fp) * s), (float)(-(b * gl - c * fl + d * fk) * s),
            (float)(c12 * s), (float)((a * kq - c * iq + d * ip) * s), (float)(-(a * gq - c * eq + d * ep) * s), (float)((a * gl - c * el + d * ek) * s),
            (float)(c13 * s), (float)(-(a * jq - b * iq + d * io) * s), (float)((a * fq - b * eq + d * eo) * s), (float)(-(a * fl - b * el + d * ej) * s),
            (float)(c14 * s), (float)((a * jp - b * ip + c * io) * s), (float)(-(a * fp - b * ep + c * eo) * s), (float)((a * fk - b * ek + c * ej) * s));
        return true;
    }
}
