using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Room;

namespace MantisProject;

/// <summary>The walled yard behind the boards: grass, a path, two trees, a hedge and the morning sky.</summary>
internal static class Yard
{
    public static void Build(Carpenter m)
    {
        const float outer = North - Thick;
        m.Passes = RenderPass.Color;
        for (int i = -7; i < 8; i++)
        for (int j = 0; j < 6; j++)
        {
            float x = i * 2, z = outer - j * 2;
            m.Quad(Stuff.Ground, new(x, Ground, z), new(x + 2, Ground, z), new(x + 2, Ground, z - 2), new(x, Ground, z - 2), Vector3.UnitY, new Vector3(.3f, .4f, .16f) * m.Range(.9f, 1));
        }
        // Tufts of grass stand beside the path that leads from the opening.
        for (int i = 0; i < 6500; i++)
        {
            float x = m.Range(YardWest, YardEast), z = m.Range(YardNorth, outer - .05f), path = Abs(x - .45f - .35f * Sin(z * .7f));
            if (path < .5f + .4f * m.Range(0, 1) || Noise(x * 1.3f + 40, z * 1.3f + 40) < .28f) continue;
            float tall = .5f + 1.1f * Noise(x * 1.7f, z * 1.7f), tone = m.Range(0, 1);
            for (int blade = 0; blade < 5; blade++)
            {
                float turn = m.Range(0, Tau), high = m.Range(.06f, .15f) * tall, lean = m.Range(.015f, .06f);
                Vector3 foot = new(x + m.Range(-.03f, .03f), Ground, z + m.Range(-.03f, .03f)), side = new Vector3(Cos(turn), 0, Sin(turn)) * m.Range(.005f, .009f);
                var tint = Vector3.Lerp(new(.1f, .2f, .035f), new(.22f, .3f, .07f), Math.Clamp(tone + m.Range(-.2f, .2f), 0, 1));
                var up = Vector3.Normalize(new Vector3(-Sin(turn) * .5f, 1, Cos(turn) * .5f));
                // A blade bends over in two pieces, dark at the foot and dry at the tip.
                var ahead = new Vector3(-Sin(turn), 0, Cos(turn));
                Vector3 knee = foot + ahead * lean * .35f + Vector3.UnitY * high * .62f, tip = foot + ahead * lean * 1.5f + Vector3.UnitY * high;
                var end = Vector3.Lerp(tint, new(.36f, .33f, .13f), m.Range(0, .6f));
                Vertex a = new(foot - side, up, new(tint * .4f, 1), default), b = new(foot + side, up, new(tint * .4f, 1), default), c = new(knee + side * .75f, up, new(tint, 1), default), d = new(knee - side * .75f, up, new(tint, 1), default);
                m.Quad(Stuff.Grass, a, b, c, d);
                m.Triangle(Stuff.Grass, d, c, new(tip, up, new(end, 1), default));
            }
        }
        m.Passes = RenderPass.Both;
        foreach (var (a, b) in (ReadOnlySpan<(Vector3, Vector3)>)[(new(YardWest - .35f, Ground - .1f, YardNorth), new(YardWest, 1.55f, outer)), (new(YardEast, Ground - .1f, YardNorth), new(YardEast + .35f, 1.55f, outer)),
            (new(YardWest - .35f, Ground - .1f, YardNorth - .35f), new(YardEast + .35f, 1.55f, YardNorth)),
            (new(YardWest, Ground - .1f, outer), new(West - Thick, 1.55f, outer + .3f)), (new(East + Thick, Ground - .1f, outer), new(YardEast, 1.55f, outer + .3f))])
        {
            m.Masonry(Stuff.Yard, a, b, new(.62f, .52f, .42f));
            m.Box(Stuff.Yard, new(a.X - .05f, 1.55f, a.Z - .05f), new(b.X + .05f, 1.62f, b.Z + .05f), new(.55f, .5f, .43f), .01f);
        }
        Tree(m, new(-3.3f, Ground, -7.6f), 3.1f, 1.55f, 620);
        Tree(m, new(4.4f, Ground, -7.4f), 2.6f, 1.25f, 480);
        // A hedge along the far wall.
        for (int i = 0; i < 900; i++)
        {
            var p = new Vector3(m.Range(YardWest, YardEast), m.Range(Ground, 1.95f), YardNorth + .25f + m.Range(-.15f, .3f));
            Leaves(m, p, Vector3.Normalize(new(m.Range(-.4f, .4f), .35f + .4f * p.Y, 1)), m.Range(.1f, .17f), .5f + .28f * p.Y);
        }
    }

    private static void Leaves(Carpenter m, Vector3 at, Vector3 normal, float size, float bright)
    {
        var facing = Vector3.Normalize(normal + new Vector3(m.Range(-.7f, .7f), m.Range(-.7f, .7f), m.Range(-.7f, .7f)));
        var right = Vector3.Normalize(Vector3.Cross(facing, Abs(facing.Y) < .9f ? Vector3.UnitY : Vector3.UnitX));
        var up = Vector3.Cross(right, facing);
        float turn = m.Range(0, Tau);
        var tint = Vector3.Lerp(new Vector3(.13f, .24f, .06f), new(.33f, .4f, .11f), m.Range(0, 1)) * bright;
        m.Card(Stuff.Leaf, at, (right * Cos(turn) + up * Sin(turn)) * size, (up * Cos(turn) - right * Sin(turn)) * size, normal, tint);
    }

    private static void Tree(Carpenter m, Vector3 foot, float height, float crown, int leaves)
    {
        var bark = Carpenter.Tone(0x6f6250);
        var top = foot + new Vector3(.18f, height * .62f, .1f);
        m.Tube(Stuff.Timber, [foot, foot + new Vector3(.05f, height * .3f, -.04f), top], [.13f, .095f, .075f], 12, bark);
        var clumps = new Vector3[7];
        for (int i = 0; i < clumps.Length; i++)
        {
            float a = i * 2.39996f, r = crown * (i == 0 ? 0 : .62f);
            clumps[i] = foot + new Vector3(.2f + Cos(a) * r, height * (.86f + .18f * Sin(i * 2.1f)) + (i == 0 ? .5f : 0), Sin(a) * r);
            m.Tube(Stuff.Timber, [top, Vector3.Lerp(top, clumps[i], .55f) - new Vector3(0, .12f, 0), clumps[i]], [.055f, .034f, .012f], 7, bark);
        }
        for (int i = 0; i < leaves; i++)
        {
            float y = m.Range(-1, 1), a = m.Range(0, Tau), s = Sqrt(1 - y * y), r = Pow(m.Range(.12f, 1), .4f);
            var n = new Vector3(Cos(a) * s, y, Sin(a) * s);
            Leaves(m, clumps[i % clumps.Length] + n * r * crown * .56f * new Vector3(1, .8f, 1), Vector3.Normalize(n + new Vector3(0, .3f, 0)), m.Range(.14f, .22f), .55f + .45f * r);
        }
    }

    // ---- Sky

    private static float Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ h >> 13) * 1274126177;
        return ((h ^ h >> 16) & 0xffff) / 65535f;
    }

    private static float Noise(float x, float y)
    {
        int i = (int)Floor(x), j = (int)Floor(y);
        float u = x - i, v = y - j;
        (u, v) = (u * u * (3 - 2 * u), v * v * (3 - 2 * v));
        return float.Lerp(float.Lerp(Hash(i, j), Hash(i + 1, j), u), float.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), u), v);
    }

    private static float Fbm(float x, float y) => .5f * Noise(x, y) + .27f * Noise(x * 2.1f + 7, y * 2.1f) + .14f * Noise(x * 4.3f, y * 4.3f + 11) + .09f * Noise(x * 8.7f + 3, y * 8.7f);

    /// <summary>A clear morning with thin clouds over a line of distant trees.</summary>
    public static Vector3 Heaven(Vector3 n, Vector3 sun)
    {
        float h = Pow(1 - Math.Clamp(n.Y, 0, 1), 3.5f), toward = MathF.Max(0, Vector3.Dot(n, sun));
        var light = Vector3.Lerp(new(.17f, .31f, .62f), new(.72f, .78f, .82f), h) + new Vector3(1.2f, .95f, .62f) * (.7f * Pow(toward, 60) + .22f * Pow(toward, 6));
        float stretch = 1 / (MathF.Max(0, n.Y) + .2f), x = n.X * stretch, z = n.Z * stretch;
        float cloud = Math.Clamp((Fbm(x * 1.4f + 3 + Fbm(x, z), z * 2.2f) - .48f) * 3, 0, 1) * .7f * Math.Clamp(n.Y * 8, 0, 1);
        light = Vector3.Lerp(light, new(1.05f, 1, .93f), cloud);
        float around = Atan2(n.Z, n.X), rim = .1f + .06f * Fbm(around * 5 + 20, 1) + .035f * Noise(around * 34 + 90, 5) + .012f * Noise(around * 120 + 400, 9);
        float trees = Math.Clamp((rim - n.Y) * 160, 0, 1);
        // Crowns catch the sun from the side and sink into the haze below.
        float crown = Noise(around * 95 + 7, n.Y * 90) * .6f + Noise(around * 230, n.Y * 210) * .4f;
        var wood = Vector3.Lerp(new Vector3(.05f, .075f, .045f), new(.19f, .21f, .11f), crown * crown * 1.4f);
        return Vector3.Lerp(light, Vector3.Lerp(wood, new(.3f, .36f, .38f), .35f + .4f * Math.Clamp(1 - n.Y * 9, 0, 1)), trees);
    }

    /// <summary>What a surface in the yard has around it, with the walls and the grass.</summary>
    public static Vector3 Around(Vector3 n, Vector3 sun) => n.Y < -.02f ? new Vector3(.13f, .15f, .06f) : n.Y < .2f ? new Vector3(.24f, .22f, .16f) : Heaven(n, sun);

    private static Vector3 Toward(float u, float v)
    {
        float a = (u - .5f) * Tau, b = (.5f - v) * PI;
        return new(Cos(b) * Cos(a), Sin(b), Cos(b) * Sin(a));
    }

    public static EnvironmentMap Bake(Func<Vector3, Vector3> light)
    {
        const int width = 128, height = 64;
        var pixels = new Vector3[width * height];
        for (int v = 0; v < height; v++)
        for (int u = 0; u < width; u++) pixels[v * width + u] = light(Toward((u + .5f) / width, (v + .5f) / height));
        return EnvironmentMap.Bake(width, height, pixels, size: 32, samples: 64);
    }

    public static Batch Sky(Vector3 sun)
    {
        const int width = 1536, height = 512, across = 48, down = 20;
        const float peak = 2.5f, reach = .56f;
        var pixels = new byte[width * height * 4];
        Parallel.For(0, height, v =>
        {
            for (int u = 0; u < width; u++)
            {
                var light = Heaven(Toward((u + .5f) / width, (v + .5f) / height * reach), sun) / peak;
                int k = (v * width + u) * 4;
                for (int i = 0; i < 3; i++) pixels[k + i] = (byte)(255 * MathF.Min(1, light[i] <= .0031308f ? 12.92f * MathF.Max(0, light[i]) : 1.055f * Pow(light[i], 1 / 2.4f) - .055f) + .5f);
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
        var mesh = new Mesh([.. vertices], [.. indices])
        {
            Uv1 = [.. vertices.Select(v => v.UV)], Material = new(new(0, 0, 0, 1), 0, 1, new(peak)),
            Maps = new(Emissive: new(new Atlas(width, height, pixels), WrapT: 33071, MinFilter: 9729), DoubleSided: true)
        };
        return new(mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color, Id = "sky" };
    }
}
