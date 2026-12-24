using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>The sky over the garden, and what polished things in the rooms reflect.</summary>
internal static class Night
{
    private static float Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ h >> 13) * 1274126177;
        return (h ^ h >> 16) / (float)uint.MaxValue;
    }
    private static float Noise(float x, float y)
    {
        int i = (int)Floor(x), j = (int)Floor(y);
        float u = x - i, v = y - j;
        (u, v) = (u * u * (3 - 2 * u), v * v * (3 - 2 * v));
        return float.Lerp(float.Lerp(Hash(i, j), Hash(i + 1, j), u), float.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
    }
    private static float Fbm(float x, float y) => .5f * Noise(x, y) + .27f * Noise(x * 2.1f + 7, y * 2.1f) + .14f * Noise(x * 4.3f, y * 4.3f + 11) + .09f * Noise(x * 8.7f + 3, y * 8.7f);

    /// <summary>Torn clouds around a full moon, or the first light behind the wood.</summary>
    private static Vector3 Heaven(Vector3 n, bool dawn)
    {
        float h = Pow(1 - Math.Clamp(n.Y, 0, 1), 3), stretch = 1 / (MathF.Max(0, n.Y) + .22f), x = n.X * stretch, z = n.Z * stretch;
        float cloud = Math.Clamp((Fbm(x * 1.6f + 3 + 1.4f * Fbm(x, z), z * 1.9f) - .36f) * 2.4f, 0, 1);
        float around = Atan2(n.Z, n.X), rim = .09f + .07f * Fbm(around * 5 + 20, 1) + .05f * Noise(around * 40 + 90, 5) + .03f * Noise(around * 150 + 400, 9);
        float trees = Math.Clamp((rim - n.Y) * 160, 0, 1);
        if (dawn)
        {
            float south = .5f + .5f * n.Z;
            var warm = Vector3.Lerp(new(.20f, .27f, .40f), Vector3.Lerp(new(.62f, .52f, .5f), new Vector3(1.5f, .74f, .36f), south * south), h);
            warm = Vector3.Lerp(warm, new Vector3(.95f, .55f, .42f) * (.35f + .8f * h), cloud * .6f);
            return Vector3.Lerp(warm, new Vector3(.06f, .06f, .06f) + warm * .12f, trees);
        }
        float moon = Vector3.Dot(n, House.Moon), halo = Pow(MathF.Max(0, moon), 40), disc = Math.Clamp((moon - .99955f) * 6000, 0, 1);
        var light = Vector3.Lerp(new(.006f, .010f, .021f), new(.018f, .025f, .036f), h);
        light += new Vector3(.04f, .055f, .08f) * cloud * (.25f + 2.4f * halo) + new Vector3(.10f, .13f, .17f) * halo * (1 - cloud * .4f);
        light += new Vector3(1.5f, 1.65f, 1.8f) * disc * (1 - cloud * .75f) * (.75f + .25f * Noise(n.X * 160, n.Y * 160));
        return Vector3.Lerp(light, new Vector3(.0025f, .003f, .004f), trees);
    }

    private static Vector3 Toward(float u, float v)
    {
        float a = (u - .5f) * Tau, b = (.5f - v) * PI;
        return new(Cos(b) * Cos(a), Sin(b), Cos(b) * Sin(a));
    }

    private static EnvironmentMap Bake(Func<Vector3, Vector3> light)
    {
        const int size = 96, width = size * 2, height = size;
        var pixels = new Vector3[width * height];
        for (int v = 0; v < height; v++)
        for (int u = 0; u < width; u++) pixels[v * width + u] = light(Toward((u + .5f) / width, (v + .5f) / height));
        return EnvironmentMap.Bake(width, height, pixels, size, samples: 64);
    }

    public static EnvironmentMap Around(bool dawn) => Bake(n => n.Y < 0 ? dawn ? new(.09f, .08f, .06f) : new(.004f, .005f, .006f) : Heaven(n, dawn));
    /// <summary>A dim room: brown below, a warm glow at the height of the lamps, and a dark ceiling.</summary>
    public static EnvironmentMap Room() => Bake(n =>
    {
        var wall = Vector3.Lerp(new(.05f, .034f, .02f), new(.028f, .022f, .018f), Math.Clamp(n.Y + .5f, 0, 1));
        float a = Pow(MathF.Max(0, Vector3.Dot(n, Vector3.Normalize(new(-.8f, .15f, .5f)))), 60), b = Pow(MathF.Max(0, Vector3.Dot(n, Vector3.Normalize(new(.7f, .2f, -.6f)))), 90);
        return wall + new Vector3(1.6f, .85f, .34f) * (a + .7f * b);
    });

    /// <summary>A dome with the sky on it. Its color scales with the instance.</summary>
    public static Mesh Dome(bool dawn)
    {
        const int width = 1536, height = 512, across = 48, down = 20;
        float peak = dawn ? 2 : 1.8f;
        const float reach = .56f;
        var pixels = new byte[width * height * 4];
        Parallel.For(0, height, v =>
        {
            for (int u = 0; u < width; u++)
            {
                var light = Heaven(Toward((u + .5f) / width, (v + .5f) / height * reach), dawn) / peak;
                int k = (v * width + u) * 4;
                for (int i = 0; i < 3; i++) pixels[k + i] = (byte)Math.Clamp(255 * (light[i] <= .0031308f ? 12.92f * MathF.Max(0, light[i]) : 1.055f * Pow(light[i], 1 / 2.4f) - .055f) + Hash(u * 3 + i, v), 0, 255);
                pixels[k + 3] = 255;
            }
        });
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int j = 0; j <= down; j++)
        for (int i = 0; i <= across; i++)
        {
            float u = i / (float)across, v = j / (float)down;
            var n = Toward(u, v * reach);
            vertices.Add(new(n * 150, -n, Vector4.One, new(u, v)));
            if (i == 0 || j == 0) continue;
            uint k = (uint)(j * (across + 1) + i), up = k - across - 1;
            indices.AddRange([up - 1, k - 1, k, up - 1, k, up]);
        }
        return new([.. vertices], [.. indices])
        {
            Uv1 = [.. vertices.Select(v => v.UV)], Material = new(new(0, 0, 0, 1), 0, 1, new(peak)),
            Maps = new(Emissive: new(new Atlas(width, height, pixels), WrapT: 33071, MinFilter: 9729), DoubleSided: true)
        };
    }
}
