using System.Numerics;
using System.Runtime.CompilerServices;
using static System.MathF;

/// <summary>Distance to a surface in metres, negative inside. Every carved thing in the castle is one of these.</summary>
delegate float Field(Vector3 p);

/// <summary>Shapes, joints and noise that the carvings are put together from.</summary>
static class Shape
{
    // ---- two dimensions, for sections and plans
    public static float Circle(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;
    public static float Box(Vector2 p, Vector2 half, float round = 0)
    {
        var q = Vector2.Abs(p) - half + new Vector2(round);
        return Vector2.Max(q, Vector2.Zero).Length() + Min(Max(q.X, q.Y), 0) - round;
    }
    public static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a; return Vector2.Distance(p, a + d * Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0, 1));
    }
    /// <summary>Signed distance to a closed polygon.</summary>
    public static float Polygon(Vector2 p, ReadOnlySpan<Vector2> v)
    {
        float d = Vector2.DistanceSquared(p, v[0]), s = 1;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            var e = v[j] - v[i]; var w = p - v[i];
            d = Min(d, (w - e * Math.Clamp(Vector2.Dot(w, e) / e.LengthSquared(), 0, 1)).LengthSquared());
            bool a = p.Y >= v[i].Y, b = p.Y < v[j].Y, c = e.X * w.Y > e.Y * w.X;
            if (a && b && c || !a && !b && !c) s = -s;
        }
        return s * Sqrt(d);
    }
    /// <summary>A regular polygon with a flat side toward +X.</summary>
    public static float Regular(Vector2 p, int sides, float inner)
    {
        float a = Tau / sides, t = Atan2(p.Y, p.X); t -= a * Round(t / a); float l = p.Length();
        var q = new Vector2(l * Cos(t) - inner, Abs(l * Sin(t)) - inner * Tan(a / 2));
        return q.X <= 0 || q.Y <= 0 ? q.X : q.Length();
    }

    // ---- three dimensions
    public static float Sphere(Vector3 p, Vector3 c, float r) => Vector3.Distance(p, c) - r;
    public static float Ellipsoid(Vector3 p, Vector3 r)
    {
        float k = (p / r).Length(), l = (p / (r * r)).Length(); return l < 1e-9f ? -Min(r.X, Min(r.Y, r.Z)) : k * (k - 1) / l;
    }
    public static float Box(Vector3 p, Vector3 half, float round = 0)
    {
        var q = Vector3.Abs(p) - half + new Vector3(round);
        return Vector3.Max(q, Vector3.Zero).Length() + Min(Max(q.X, Max(q.Y, q.Z)), 0) - round;
    }
    public static float Capsule(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        var d = b - a; float t = Math.Clamp(Vector3.Dot(p - a, d) / d.LengthSquared(), 0, 1);
        return Vector3.Distance(p, a + d * t) - (ra + (rb - ra) * t);
    }
    public static float Torus(Vector3 p, float ring, float tube) { float q = Sqrt(p.X * p.X + p.Z * p.Z) - ring; return Sqrt(q * q + p.Y * p.Y) - tube; }
    public static float Cylinder(Vector3 p, float r, float half, float round = 0) => Box(new Vector2(Sqrt(p.X * p.X + p.Z * p.Z), p.Y), new(r, half), round);
    /// <summary>A solid between two heights whose plan is another shape. The rounding softens the edge where they meet.</summary>
    public static float Extrude(float plan, float y, float low, float high, float round = 0)
    {
        var q = new Vector2(plan, Max(low - y, y - high)) + new Vector2(round);
        return Vector2.Max(q, Vector2.Zero).Length() + Min(Max(q.X, q.Y), 0) - round;
    }

    // ---- joining. k is the width over which two shapes flow together
    public static float Blend(float a, float b, float k) { float h = Max(k - Abs(a - b), 0) / k; return Min(a, b) - h * h * k * .25f; }
    public static float Carve(float a, float cut, float k) { float h = Max(k - Abs(a + cut), 0) / k; return Max(a, -cut) + h * h * k * .25f; }
    public static float Meet(float a, float b, float k) { float h = Max(k - Abs(a - b), 0) / k; return Max(a, b) + h * h * k * .25f; }
    public static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static float Bell(float x, float w) => Exp(-x * x / (w * w));
    public static Vector2 Turn(Vector2 p, float a) { var (s, c) = SinCos(a); return new(c * p.X + s * p.Y, c * p.Y - s * p.X); }
    /// <summary>Fold the plan into one of n equal wedges around the axis, centred on +X. Gives the wedge's number.</summary>
    public static Vector2 Fold(Vector2 p, int n, out int wedge, float turn = 0)
    {
        float a = Tau / n, t = Atan2(p.Y, p.X) - turn; wedge = ((int)Round(t / a) % n + n) % n; t -= a * Round(t / a);
        float l = p.Length(); return new(l * Cos(t), l * Sin(t));
    }

    // ---- noise
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static uint Mix(int x, int y, int z, uint seed)
    {
        uint h = (uint)x * 0x8da6b343u ^ (uint)y * 0xd8163841u ^ (uint)z * 0xcb1ab31fu ^ seed * 0x9e3779b9u;
        h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; return h ^ h >> 15;
    }
    public static float Hash(int x, int y = 0, int z = 0, uint seed = 0) => (Mix(x, y, z, seed) >> 8) / 16777216f;
    /// <summary>Smooth noise from -1 to 1 with features one unit wide.</summary>
    public static float Noise(Vector3 p, uint seed = 0)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float u = p.X - x, v = p.Y - y, w = p.Z - z;
        u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w);
        float a = Hash(x, y, z, seed), b = Hash(x + 1, y, z, seed), c = Hash(x, y + 1, z, seed), d = Hash(x + 1, y + 1, z, seed);
        float e = Hash(x, y, z + 1, seed), f = Hash(x + 1, y, z + 1, seed), g = Hash(x, y + 1, z + 1, seed), h = Hash(x + 1, y + 1, z + 1, seed);
        a += (b - a) * u; c += (d - c) * u; e += (f - e) * u; g += (h - g) * u; a += (c - a) * v; e += (g - e) * v;
        return 2 * (a + (e - a) * w) - 1;
    }
    public static float Cloud(Vector3 p, int octaves, uint seed = 0)
    {
        float sum = 0, gain = .5f; for (int i = 0; i < octaves; i++) { sum += gain * Noise(p, seed + (uint)i); p = p * 2.03f + new Vector3(17.3f, 5.1f, 9.7f); gain *= .5f; }
        return sum;
    }
    /// <summary>Distance to the nearest and to the second nearest of scattered points, one in every unit cell.</summary>
    public static (float Near, float Next, uint Id) Cells(Vector3 p, uint seed = 0)
    {
        int x = (int)Floor(p.X), y = (int)Floor(p.Y), z = (int)Floor(p.Z); float a = 9, b = 9; uint id = 0;
        for (int k = z - 1; k <= z + 1; k++) for (int j = y - 1; j <= y + 1; j++) for (int i = x - 1; i <= x + 1; i++)
        {
            uint h = Mix(i, j, k, seed); var q = new Vector3(i + (h & 1023) / 1024f, j + (h >> 10 & 1023) / 1024f, k + (h >> 20 & 1023) / 1024f);
            float d = Vector3.DistanceSquared(p, q); if (d < a) { b = a; a = d; id = h; } else if (d < b) b = d;
        }
        return (Sqrt(a), Sqrt(b), id);
    }

    /// <summary>
    /// How much weather, tools and blows take from a stone whose arrises run where <paramref name="arris"/> is near zero.
    /// Chips bite where the noise allows it, and the rest of the edge is only worn round.
    /// </summary>
    public static float Chips(Vector3 p, float arris, float size, float amount, uint seed)
    {
        if (arris > size * 2.2f) return 0;
        float where = Noise(p / (size * 3.1f), seed) + .6f * Noise(p / (size * 1.3f), seed + 7), bite = Max(0, where - 1 + amount) * size * .8f;
        return bite <= 0 ? 0 : Max(0, bite * (1.15f + .5f * Noise(p / (size * .42f), seed + 3)) - arris * .55f);
    }
    /// <summary>Uneven dressing left by a mason's chisel, about a millimetre deep, and the slow warp of a hand-cut face.</summary>
    public static float Dressing(Vector3 p, uint seed, float deep = .0012f) =>
        deep * (.9f * Noise(p * 9, seed) + .6f * Noise(p * 27, seed + 1) + .35f * Noise(p * 71, seed + 2));
}
