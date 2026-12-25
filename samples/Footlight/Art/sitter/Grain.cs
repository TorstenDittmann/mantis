using System.Numerics;
using static System.MathF;

/// <summary>Smooth numbers, cells and folds that depend only on a place in space, so that no seam of the unwrapping shows in them.</summary>
static class Grain
{
    public static float Ease(float a, float b, float x)
    {
        x = Math.Clamp((x - a) / (b - a), 0, 1);
        return x * x * (3 - 2 * x);
    }

    /// <summary>1 at a place, falling to 0 around it.</summary>
    public static float Blob(Vector3 p, Vector3 at, Vector3 size)
    {
        var d = (p - at) / size;
        return Exp(-Vector3.Dot(d, d));
    }

    private static uint Hash(int i, int j, int k, int seed)
    {
        uint h = (uint)(i * 73856093 ^ j * 19349663 ^ k * 83492791 ^ seed * unchecked((int)2654435761));
        h ^= h >> 15; h *= 2246822519; h ^= h >> 13; h *= 3266489917; h ^= h >> 16;
        return h;
    }

    /// <summary>From -1 to 1, with bumps about one unit wide.</summary>
    public static float Noise(Vector3 p, int seed)
    {
        int i = (int)Floor(p.X), j = (int)Floor(p.Y), k = (int)Floor(p.Z);
        float x = Fade(p.X - i), y = Fade(p.Y - j), z = Fade(p.Z - k);
        float R(int a, int b, int c) => Hash(i + a, j + b, k + c, seed) / 2147483648f - 1;
        float Row(int b, int c) => float.Lerp(R(0, b, c), R(1, b, c), x);
        return float.Lerp(float.Lerp(Row(0, 0), Row(1, 0), y), float.Lerp(Row(0, 1), Row(1, 1), y), z);
        static float Fade(float f) => f * f * f * (f * (f * 6 - 15) + 10);
    }

    public static float Noise(Vector3 p, float size, int seed) => Noise(p / size, seed);

    public static float Layers(Vector3 p, float size, int count, int seed)
    {
        float sum = 0, all = 0;
        for (int k = 0; k < count; k++)
        {
            float share = 1f / (1 << k);
            sum += share * Noise(p * (1 << k) / size, seed + 7 * k);
            all += share;
        }
        return sum / all;
    }

    /// <summary>Distances to the closest and second closest of many loose points, in units of size, and a number for the closest.</summary>
    public static (float Near, float Next, float Who) Cells(Vector3 p, float size, int seed)
    {
        p /= size;
        int i = (int)Floor(p.X), j = (int)Floor(p.Y), k = (int)Floor(p.Z);
        var f = p - new Vector3(i, j, k);
        float near = 9, next = 9, who = 0;
        for (int x = -1; x <= 1; x++)
        for (int y = -1; y <= 1; y++)
        for (int z = -1; z <= 1; z++)
        {
            uint h = Hash(i + x, j + y, k + z, seed);
            var at = new Vector3(h & 1023, h >> 10 & 1023, h >> 20 & 1023) / 1023;
            float d = (new Vector3(x, y, z) + at - f).LengthSquared();
            if (d < near) (next, near, who) = (near, d, (at.X * 7.3f + at.Y * 3.1f + at.Z) % 1);
            else next = Min(next, d);
        }
        return (Sqrt(near), Sqrt(next), who);
    }
}

/// <summary>A line on the skin along which it folds: a soft curve, how wide and how deep.</summary>
sealed class Fold
{
    private readonly List<Vector3> _curve = [];
    private readonly float _wide, _deep, _lip, _in, _out;
    private readonly Vector3 _low, _high;
    private readonly int _seed;

    public Fold(Func<Vector2, Vector3> onto, float wide, float deep, float lip, (float, float) ends, int seed, params ReadOnlySpan<Vector2> points)
    {
        (_wide, _deep, _lip, _seed) = (wide, deep, lip, seed);
        (_in, _out) = ends;
        for (int i = 0; i + 1 < points.Length; i++)
        {
            Vector2 a = points[Math.Max(0, i - 1)], b = points[i], c = points[i + 1], d = points[Math.Min(points.Length - 1, i + 2)];
            int steps = Math.Max(2, (int)((c - b).Length() / .0009f));
            for (int k = 0; k < steps; k++)
            {
                float t = (float)k / steps;
                _curve.Add(onto((b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t * t * t) / 2));
            }
        }
        _curve.Add(onto(points[^1]));
        _low = _curve.Aggregate(Vector3.Min) - new Vector3(wide * 6);
        _high = _curve.Aggregate(Vector3.Max) + new Vector3(wide * 6);
    }

    /// <summary>A groove with skin pushed up beside it. It runs out at both ends.</summary>
    public float At(Vector3 p)
    {
        if (!Vector3.LessThanAll(p, _high) || !Vector3.GreaterThanAll(p, _low)) return 0;
        p += new Vector3(Grain.Noise(p, .006f, _seed + 3), Grain.Noise(p, .006f, _seed + 4), 0) * (.00028f + .1f * _wide);
        float best = 9, along = 0;
        for (int i = 0; i + 1 < _curve.Count; i++)
        {
            Vector3 a = _curve[i], d = _curve[i + 1] - a;
            float t = Math.Clamp(Vector3.Dot(p - a, d) / Math.Max(1e-12f, d.LengthSquared()), 0, 1), far = (p - a - t * d).LengthSquared();
            if (far < best) (best, along) = (far, (i + t) / (_curve.Count - 1));
        }
        best = Sqrt(best);
        float live = Grain.Ease(0, _in, along) * Grain.Ease(1, 1 - _out, along) * (1 + .3f * Grain.Noise(p, _wide * 7, _seed)), w = _wide * (.55f + .45f * live);
        return _deep * live * (-Exp(-Pow(best / w, 1.5f)) + _lip * .55f * Exp(-(best - 2.2f * w) * (best - 2.2f * w) / (2.9f * w * w)));
    }
}
