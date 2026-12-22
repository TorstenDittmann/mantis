using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>A small repeatable source of chance. The same seed gives the same stones on every machine.</summary>
internal struct Dice(uint seed)
{
    private uint _state = seed * 747796405u + 2891336453u;
    public Dice(params ReadOnlySpan<int> parts) : this(Relief.Mix(parts)) { }
    public uint Roll() { uint x = _state; _state = x * 747796405u + 2891336453u; x = (x >> (int)(x >> 28) + 4 ^ x) * 277803737u; return x >> 22 ^ x; }
    /// <summary>From 0 up to 1.</summary>
    public float Next() => (Roll() >> 8) / 16777216f;
    public float Range(float low, float high) => low + (high - low) * Next();
    /// <summary>From -size to size.</summary>
    public float Swing(float size) => (Next() * 2 - 1) * size;
    public int Pick(int count) => (int)(Roll() % (uint)count);
    public bool Chance(float share) => Next() < share;
}

/// <summary>Noise in space that shapes stone and rock.</summary>
internal static class Relief
{
    public static uint Mix(params ReadOnlySpan<int> parts)
    {
        uint h = 2166136261u; foreach (int p in parts) { h = (h ^ (uint)p) * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; } return h;
    }
    private static float Hash(int x, int y, int z, int s)
    {
        uint v = (uint)x * 1597334677u ^ (uint)y * 3812015801u ^ (uint)z * 2798796415u ^ (uint)s * 1979697957u;
        v = (v ^ v >> 16) * 2246822519u; v = (v ^ v >> 13) * 3266489917u; return ((v ^ v >> 16) >> 8) / 16777216f;
    }
    public static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    /// <summary>Soft noise from -1 to 1 with features about one unit wide.</summary>
    public static float Noise(Vector3 p, int seed = 0)
    {
        float fx = Floor(p.X), fy = Floor(p.Y), fz = Floor(p.Z); int x = (int)fx, y = (int)fy, z = (int)fz; float u = p.X - fx, v = p.Y - fy, w = p.Z - fz;
        u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float a = float.Lerp(float.Lerp(Hash(x, y, z, seed), Hash(x + 1, y, z, seed), u), float.Lerp(Hash(x, y + 1, z, seed), Hash(x + 1, y + 1, z, seed), u), v);
        float b = float.Lerp(float.Lerp(Hash(x, y, z + 1, seed), Hash(x + 1, y, z + 1, seed), u), float.Lerp(Hash(x, y + 1, z + 1, seed), Hash(x + 1, y + 1, z + 1, seed), u), v);
        return float.Lerp(a, b, w) * 2 - 1;
    }

    /// <summary>Several sizes of noise at once, from about -1 to 1.</summary>
    public static float Cloud(Vector3 p, int octaves, int seed = 0, float fade = .5f)
    {
        float sum = 0, gain = 1, all = 0; for (int i = 0; i < octaves; i++) { sum += gain * Noise(p, seed + i * 7); all += gain; gain *= fade; p = new Vector3(p.Y + 13.7f, p.Z - 4.1f, p.X + 7.9f) * 2.03f; }
        return sum / all * 1.4f;
    }

    /// <summary>
    /// Broken stone: tilted flat facets about one unit wide that meet in sharp ridges and hollows, from about 0 to 1.
    /// </summary>
    public static float Facets(Vector3 p, int seed = 0, float tilt = 1)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float best = -9;
        for (int c = -1; c <= 1; c++) for (int b = -1; b <= 1; b++) for (int a = -1; a <= 1; a++)
        {
            int i = x + a, j = y + b, k = z + c;
            float dx = p.X - i - .1f - .8f * Hash(i, j, k, seed), dy = p.Y - j - .1f - .8f * Hash(i, j, k, seed + 1), dz = p.Z - k - .1f - .8f * Hash(i, j, k, seed + 2);
            float h = .55f * Hash(i, j, k, seed + 3) + tilt * ((Hash(i, j, k, seed + 4) - .5f) * dx + (Hash(i, j, k, seed + 5) - .5f) * dy + (Hash(i, j, k, seed + 6) - .5f) * dz) - .62f * (dx * dx + dy * dy + dz * dz);
            if (h > best) best = h;
        }
        return best * 1.5f + .2f;
    }
}
