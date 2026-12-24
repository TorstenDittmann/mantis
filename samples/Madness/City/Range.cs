using System.IO.Compression;
using System.Numerics;

namespace MantisProject;

/// <summary>
/// The land of chapters 3 to 14, in metres, with Lake's camp at the origin and the mountains to the north (-Z). Height zero is the camp, which lies
/// 12,000 feet above the sea. Each chapter moves the origin to where it plays, so that numbers stay small. Art/city/range.cs raised the mountains and wore
/// them down to range.bin, one point every 40 metres. <see cref="Mountains"/> draws them.
/// </summary>
internal static class Range
{
    private const float Foot = .3048f;
    /// <summary>The camp lies this high above the sea.</summary>
    public const float Sea = 12000 * Foot;
    /// <summary>The pass between two peaks, 23,570 feet above the sea. This is the height at which the plane goes through, some 170 metres over the ice.</summary>
    public static readonly Vector3 Gap = new(2400, 23570 * Foot - Sea, -21000);
    /// <summary>The city stands on a plateau 20,000 feet above the sea.</summary>
    public const float Plateau = 20000 * Foot - Sea;
    /// <summary>Where the plane lands on the far side: a smooth snowfield above the city.</summary>
    public static readonly Vector3 Landing = new(3000, Plateau + 62, -25200);
    /// <summary>The peaks rise more than 34,000 feet above the sea.</summary>
    public const float Peaks = 34000 * Foot - Sea;
    /// <summary>Snow does not cling to the rock above 21,000 feet.</summary>
    public const float Snowline = 21000 * Foot - Sea;

    private static readonly int Wide, Deep; private static readonly float X0, Z0, Cell; private static readonly float[] High;
    static Range()
    {
        using var file = typeof(Range).Assembly.GetManifestResourceStream("city/range.bin")!; using var read = new BinaryReader(file); (Wide, Deep, X0, Z0, Cell) = (read.ReadInt32(), read.ReadInt32(), read.ReadSingle(), read.ReadSingle(), read.ReadSingle()); float low = read.ReadSingle(), step = read.ReadSingle();
        using var open = new DeflateStream(file, CompressionMode.Decompress); var bytes = new byte[Wide * Deep * 2]; open.ReadExactly(bytes); var code = new ushort[Wide * Deep]; High = new float[code.Length];
        for (int j = 0, n = 0; j < Deep; j++) for (int i = 0; i < Wide; i++, n++) { int zig = bytes[n] << 8 | bytes[code.Length + n], e = zig >> 1 ^ -(zig & 1), a = i > 0 ? code[n - 1] : 0, b = j > 0 ? code[n - Wide] : 0, c = i > 0 && j > 0 ? code[n - Wide - 1] : 0; code[n] = (ushort)(a + b - c + e); High[n] = low + code[n] * step; }
    }

    private static float Hash(int x, int z) { uint h = (uint)(x * 374761393 + z * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
    /// <summary>Soft hills between 0 and 1, one to each unit.</summary>
    public static float Noise(float x, float z)
    {
        int ix = (int)MathF.Floor(x), iz = (int)MathF.Floor(z); float u = x - ix, v = z - iz; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        float a = Hash(ix, iz), b = Hash(ix + 1, iz), c = Hash(ix, iz + 1), d = Hash(ix + 1, iz + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // The worn heights between their points. The range goes on for ever: beyond its ends it turns back like a picture in a mirror.
    private static float Worn(float x, float z)
    {
        float wide = (Wide - 1) * Cell; x = (x - X0) / wide; x -= 2 * MathF.Floor(x / 2); if (x > 1) x = 2 - x; float u = x * (Wide - 1), v = Math.Clamp((z - Z0) / Cell, 0, Deep - 1); int i = Math.Min((int)u, Wide - 2), j = Math.Min((int)v, Deep - 2); u -= i; v -= j;
        if (i < 1 || j < 1 || i > Wide - 3 || j > Deep - 3) { int k = j * Wide + i; float p = High[k] + (High[k + 1] - High[k]) * u, q = High[k + Wide] + (High[k + Wide + 1] - High[k + Wide]) * u; return p + (q - p) * v; }
        float Row(int r) { int k = r * Wide + i; float a = High[k - 1], b = High[k], c = High[k + 1], d = High[k + 2]; return b + .5f * u * (c - a + u * (2 * a - 5 * b + 4 * c - d + u * (3 * (b - c) + d - a))); }
        float A = Row(j - 1), B = Row(j), C = Row(j + 1), D = Row(j + 2); return B + .5f * v * (C - A + v * (2 * A - 5 * B + 4 * C - D + v * (3 * (B - C) + D - A)));
    }

    /// <summary>How far a place is from the middle of the old river, in metres, and how far it lies up the stream. The river ran out of the plateau into the mountains, about a mile to the left of the pass.</summary>
    public static float River(float x, float z) { float along = -24500 - z; return MathF.Abs(x - (780 + 420 * (Noise(along / 1900, 3.5f) - .5f) * Smooth(0, 1500, along) + 2600 * (Noise(along / 8200, 9.5f) - .5f) * Smooth(1000, 7000, along))); }

    /// <summary>The ice of the plateau between the buildings: long swells, the bed of the river, and land that rises again toward the far mountains.</summary>
    private static float Ice(float x, float z)
    {
        float far = Smooth(-26400, -29000, z); if (far <= 0 && z > -24500) return 0;
        float swell = 120 * (Noise(x / 2600, z / 2600) - .5f) + 16 * (Noise(x / 700 + 5, z / 700) - .5f), bed = 1 - Smooth(90, 260, River(x, z)); return far * swell - 13 * bed * Smooth(-24500, -25400, z) + 5 * (Noise(x / 210 + 3, z / 90) - .5f) * Smooth(-24500, -25000, z) + 260 * Smooth(-60000, -90000, z);
    }

    /// <summary>Height of the land over the camp.</summary>
    public static float Height(float x, float z)
    {
        float height = Worn(x, z); if (z < -24300) height += Ice(x, z);
        // What the grid is too coarse for: gullies and ribs in the steep rock.
        if (z < -4500 && z > -26500)
        {
            float slope = MathF.Min(1, (MathF.Abs(Worn(x + 30, z) - height) + MathF.Abs(Worn(x, z + 30) - height)) / 45) - .25f;
            if (slope > 0) { float rib = 0, much = 1, size = 1 / 150f; for (int i = 0; i < 4; i++) { float n = 2 * Noise(x * size + 31 * i, z * size - 17 * i) - 1; rib += much * (.5f - MathF.Abs(n)); size *= 2.1f; much *= .5f; } height += slope * 34 * rib; }
        }
        return height + (z > -3000 ? 3 * Noise(x / 60, z / 60) * Smooth(0, 160, MathF.Sqrt(x * x + z * z)) : 0);
    }
}

/// <summary>How much sky a place in the mountains sees, and how far it stands above what is around it. Only the picture reads it.</summary>
internal static class RangeLight
{
    private const float Step = 80, X0 = -32000, Z0 = -33000; private const int Wide = 801, Deep = 463;
    private static (float Open, float Over)[]? s_map; private static readonly Lock s_one = new();
    private static void Heights(float[] high, int j) { for (int i = 0; i < Wide; i++) high[j * Wide + i] = Range.Height(X0 + i * Step, Z0 + j * Step); }
    private static void Row(float[] high, (float, float)[] map, int j)
    {
        for (int i = 0; i < Wide; i++)
        {
            float here = high[j * Wide + i], sky = 0, near = 0;
            for (int d = 0; d < 12; d++) { var (s, c) = MathF.SinCos(d * MathF.Tau / 12); float most = 0; for (float r = 1; r < 40; r *= 1.45f) { int x = Math.Clamp((int)MathF.Round(i + c * r), 0, Wide - 1), z = Math.Clamp((int)MathF.Round(j + s * r), 0, Deep - 1); float up = high[z * Wide + x] - here; most = MathF.Max(most, up / (r * Step)); if (r is > 2 and < 4) near += up / 24; } sky += 1 - most / MathF.Sqrt(1 + most * most); }
            map[j * Wide + i] = (MathF.Min(1, sky / 12 * 1.08f), -near / 60);
        }
    }
    private static (float Open, float Over)[] Map
    {
        get { if (s_map is { } there) return there; lock (s_one) { if (s_map is { } now) return now; var high = new float[Wide * Deep]; Parallel.For(0, Deep, j => Heights(high, j)); var map = new (float, float)[high.Length]; Parallel.For(0, Deep, j => Row(high, map, j)); return s_map = map; } }
    }
    /// <summary>Make the map ahead of time. A browser does it a few rows at a time and says how far it has come.</summary>
    public static IEnumerable<float> Steps()
    {
        if (s_map == null && OperatingSystem.IsBrowser())
        {
            var high = new float[Wide * Deep]; var map = new (float, float)[high.Length]; for (int j = 0; j < Deep; j++) { Heights(high, j); if (j % 8 == 7) yield return .4f * j / Deep; }
            for (int j = 0; j < Deep; j++) { Row(high, map, j); if (j % 4 == 3) yield return .4f + .6f * j / Deep; } s_map = map;
        }
        _ = Map; yield return 1;
    }
    public static Vector2 At(float x, float z)
    {
        float wide = (Wide - 1) * Step; x = (x - X0) / wide; x -= 2 * MathF.Floor(x / 2); if (x > 1) x = 2 - x; float u = x * (Wide - 1), v = Math.Clamp((z - Z0) / Step, 0, Deep - 1.001f); int i = Math.Min((int)u, Wide - 2), j = (int)v, k = j * Wide + i; u -= i; v -= j; var m = Map;
        float L(float a, float b, float c, float d) => a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v; return new(L(m[k].Open, m[k + 1].Open, m[k + Wide].Open, m[k + Wide + 1].Open), L(m[k].Over, m[k + 1].Over, m[k + Wide].Over, m[k + Wide + 1].Over));
    }
}
