using System.Numerics;

namespace Mantis.Rendering;

public static partial class ShaderPrimitives
{
    /// <summary>Velocity from the curl of three drifting Perlin fields. One lattice cell is one eddy.</summary>
    public static Vector3 CurlNoise(Vector3 position, float time = 0, uint seed = 0)
    {
        if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(position))) throw new ArgumentOutOfRangeException(nameof(position));
        if (!float.IsFinite(time)) throw new ArgumentOutOfRangeException(nameof(time));
        Vector3 a = PerlinGradient(position + time * new Vector3(.31f, .17f, .47f), seed);
        Vector3 b = PerlinGradient(position + time * new Vector3(-.23f, .41f, .13f), unchecked(seed + 1));
        Vector3 c = PerlinGradient(position + time * new Vector3(.19f, -.37f, .29f), unchecked(seed + 2));
        return new(c.Y - b.Z, a.Z - c.X, b.X - a.Y);
    }

    private static Vector3 Floor(Vector3 p) => new(MathF.Floor(p.X), MathF.Floor(p.Y), MathF.Floor(p.Z));

    private static Vector3 PerlinGradient(Vector3 p, uint seed)
    {
        Vector3 cell = Floor(p), f = p - cell, one = Vector3.One;
        Vector3 s = f * f * f * (f * (6 * f - 15 * one) + 10 * one);
        Vector3 ds = 30 * f * f * (f - one) * (f - one);
        Vector3 sum = default;
        for (int k = 0; k < 8; k++)
        {
            Vector3 corner = new(k & 1, (k >> 1) & 1, k >> 2);
            Vector3 g = LatticeGradient(cell + corner, seed);
            Vector3 w = Vector3.Lerp(one - s, s, corner);
            Vector3 dw = (2 * corner - one) * ds * new Vector3(w.Y * w.Z, w.Z * w.X, w.X * w.Y);
            sum += g * (w.X * w.Y * w.Z) + Vector3.Dot(g, f - corner) * dw;
        }
        return sum;
    }

    /// <summary>Parallel brush strokes along a local XY direction. XYZ is a bump slope and W is signed grain.</summary>
    public static Vector4 BrushedGrain(Vector3 p, Vector2 along, Vector3 frequency, uint seed = 0)
    {
        float length = along.Length();
        if (!float.IsFinite(length)) throw new ArgumentOutOfRangeException(nameof(along));
        Vector2 axis = length > 1e-8f ? along / length : Vector2.UnitX;
        Vector2 across = new(-axis.Y, axis.X);
        Vector2 xy = new(p.X, p.Y);
        return GrainSample(new(Vector2.Dot(xy, across), p.Z, Vector2.Dot(xy, axis)), across, frequency, seed);
    }

    /// <summary>Concentric brush strokes around local Z. Radius controls the slope fade near the center.</summary>
    public static Vector4 BrushedGrain(Vector3 p, Vector3 frequency, uint seed = 0)
    {
        Vector2 xy = new(p.X, p.Y);
        float r = xy.Length();
        Vector2 across = xy * (frequency.X / Math.Max(1, r * frequency.X));
        return GrainSample(new(r, p.Z, p.Y), across, frequency, seed);
    }

    // The X and Y partial derivatives of 3D simplex noise and its value. The slow axis
    // breaks up the pattern without adding a slope along the brush strokes.
    private static Vector4 GrainSample(Vector3 q, Vector2 across, Vector3 frequency, uint seed)
    {
        if (!Vector3.GreaterThanOrEqualAll(frequency, Vector3.Zero) || !Vector3.AllWhereAllBitsSet(Vector3.IsFinite(frequency)))
            throw new ArgumentOutOfRangeException(nameof(frequency));
        Vector3 p = q * frequency;
        if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(p))) throw new ArgumentOutOfRangeException(nameof(p));
        Vector3 cell = Floor(p + new Vector3((p.X + p.Y + p.Z) / 3));
        Vector3 d0 = p - cell + new Vector3((cell.X + cell.Y + cell.Z) / 6);
        int x = (d0.Y > d0.X ? 1 : 0) + (d0.Z > d0.X ? 1 : 0);
        int y = (d0.X >= d0.Y ? 1 : 0) + (d0.Z > d0.Y ? 1 : 0);
        int z = 3 - x - y;
        Vector3 sum = default;
        for (int k = 0; k < 4; k++)
        {
            Vector3 corner = new(x < k ? 1 : 0, y < k ? 1 : 0, z < k ? 1 : 0);
            Vector3 d = d0 - corner + new Vector3(k / 6f);
            float t = Math.Max(.5f - d.LengthSquared(), 0);
            Vector3 g = LatticeGradient(cell + corner, seed);
            float h = Vector3.Dot(g, d);
            sum += t * t * t * new Vector3(t * g.X - 8 * h * d.X, t * g.Y - 8 * h * d.Y, t * h);
        }
        return 76 * new Vector4(across * sum.X, sum.Y, sum.Z);
    }

    // PCG RXS-M-XS (MIT, see vgpu-LICENSE.txt). Seed before coordinates for independent fields.
    // Copyright 2014-2019 Melissa O'Neill <oneill@pcg-random.org>, and the PCG Project contributors.
    internal static uint Pcg(uint v)
    {
        uint state = unchecked(v * 747796405u + 2891336453u);
        uint word = unchecked(((state >> (int)((state >> 28) + 4)) ^ state) * 277803737u);
        return (word >> 22) ^ word;
    }

    private static Vector3 LatticeGradient(Vector3 cell, uint seed)
    {
        uint h = unchecked(Pcg(Pcg(Pcg((uint)(int)cell.X + Pcg(seed)) + (uint)(int)cell.Y) + (uint)(int)cell.Z)) & 15;
        int a = (h & 1) == 0 ? 1 : -1, b = (h & 2) == 0 ? 1 : -1;
        if (h < 4 || h is 12 or 13) return new(a, b, 0);
        if (h < 8) return new(a, 0, b);
        return h >= 14 ? new(0, -1, a) : new(0, a, b);
    }
}
