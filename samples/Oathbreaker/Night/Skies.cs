using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What the sky is painted with: a noise for the clouds, the moon's face, and the light that skies and rooms throw on things.</summary>
internal static class Skies
{
    /// <summary>Four tileable noises: broad banks in R, torn edges in G, wisps in B and a warp in A.</summary>
    public static Atlas Clouds(int size)
    {
        var random = new Random(1476);
        var broad = Grain.Fractal(size, 4, 6, random); var a = Grain.Fractal(size, 5, 6, random); var b = Grain.Fractal(size, 6, 6, random); var fine = Grain.Fractal(size, 14, 5, random);
        var pixels = new byte[size * size * 4]; int mask = size - 1;
        float At(float[] n, float x, float y)
        {
            int i = (int)Floor(x), j = (int)Floor(y); float u = x - i, v = y - j;
            float p = n[(j & mask) * size + (i & mask)], q = n[(j & mask) * size + (i + 1 & mask)], r = n[(j + 1 & mask) * size + (i & mask)], s = n[(j + 1 & mask) * size + (i + 1 & mask)];
            return p + (q - p) * u + (r - p + (p - q - r + s) * u) * v;
        }
        Parallel.For(0, size, y =>
        {
            for (int x = 0; x < size; x++)
            {
                int i = y * size + x; float pull = size * .11f;
                // Pull one noise along another, twice, which draws threads out of the edges.
                float ux = (At(a, x, y) - .5f) * pull, uy = (At(b, x, y) - .5f) * pull;
                float vx = (At(a, x + ux * 2, y + uy * 2) - .5f) * pull, vy = (At(b, x + ux * 2, y + uy * 2) - .5f) * pull;
                float torn = 1 - Abs(2 * At(broad, x * 2 + vx * 2.2f, y * 2 + vy * 2.2f) - 1), wisp = At(fine, x + vx * .8f, y + vy * .8f);
                pixels[4 * i] = Pack(At(broad, x + ux * .7f, y + uy * .7f)); pixels[4 * i + 1] = Pack(Pow(torn, 1.3f)); pixels[4 * i + 2] = Pack(wisp); pixels[4 * i + 3] = Pack(b[i]);
            }
        });
        return new Atlas(size, size, pixels);
    }

    /// <summary>A full moon: dark seas, bright highlands, craters with rays.</summary>
    public static Atlas Moon(int size)
    {
        var random = new Random(7); var seas = Grain.Fractal(256, 3, 5, random); var rough = Grain.Fractal(256, 16, 4, random);
        var light = new float[size * size];
        float At(float[] n, float u, float v) => n[((int)(v * 256) & 255) * 256 + ((int)(u * 256) & 255)];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            float u = (x + .5f) / size, v = (y + .5f) / size, sea = Smooth(.50f, .66f, At(seas, u * .9f + .13f, v * .9f + .31f) + .10f * (At(rough, u, v) - .5f) + .10f * (.55f - v));
            light[y * size + x] = .94f - .44f * sea + .16f * (At(rough, u * 1.7f, v * 1.7f) - .5f);
        }
        void Crater(float u, float v, float r, float deep, bool rays)
        {
            float reach = rays ? r * 13 : r * 1.7f; int cx = (int)(u * size), cy = (int)(v * size), n = (int)(reach * size) + 1;
            for (int y = Math.Max(0, cy - n); y <= Math.Min(size - 1, cy + n); y++) for (int x = Math.Max(0, cx - n); x <= Math.Min(size - 1, cx + n); x++)
            {
                float dx = (x + .5f) / size - u, dy = (y + .5f) / size - v, d = Sqrt(dx * dx + dy * dy) / r; if (d > reach / r) continue;
                ref float l = ref light[y * size + x];
                if (d < 1) l -= deep * (.55f + .45f * dy / r) * (1 - Pow(d, 6));
                l += deep * .9f * Exp(-Pow((d - 1.05f) / .16f, 2));
                if (rays && d > 1) { float turn = Atan2(dy, dx), streak = Pow(.5f + .5f * Sin(turn * 11 + 2 * Sin(turn * 3 + u * 40)), 3); l += .20f * streak * Exp(-d * .30f) + .12f * Exp(-d * .55f); }
            }
        }
        for (int i = 0; i < 420; i++) Crater(random.NextSingle(), random.NextSingle(), .003f + .020f * Pow(random.NextSingle(), 5), .05f + .10f * random.NextSingle(), false);
        Crater(.44f, .81f, .021f, .16f, true); Crater(.30f, .42f, .016f, .14f, true); Crater(.71f, .33f, .011f, .12f, true); Crater(.62f, .60f, .009f, .10f, true);
        var pixels = new byte[size * size * 4];
        for (int i = 0; i < size * size; i++) { byte p = Pack(light[i]); (pixels[4 * i], pixels[4 * i + 1], pixels[4 * i + 2], pixels[4 * i + 3]) = (p, p, p, 255); }
        return new Atlas(size, size, pixels);
    }

    /// <summary>
    /// The light the open night throws on things. It is painted for the bodies rather than copied from the sky: the moon stands
    /// in front of the player all game long, so a broad cold light on the clouds behind the player keeps faces and armour readable.
    /// </summary>
    public static Vector3 Night(Vector3 d)
    {
        float h = d.Y, north = .5f - .5f * d.Z / Max(.0001f, Sqrt(d.X * d.X + d.Z * d.Z));
        var air = Vector3.Lerp(new(.030f, .040f, .066f), new(.012f, .017f, .034f), Smooth(0, .8f, h));
        // Clouds in the south that face the moon, high and wide, with a colder patch on the west for shape.
        air += new Vector3(.110f, .140f, .205f) * (Soft(d, new(.35f, .55f, .76f), .62f) + .55f * Soft(d, new(-.85f, .35f, .30f), .38f));
        air += new Vector3(.10f, .13f, .19f) * Soft(d, Layout.ToMoon, .45f) + new Vector3(.9f, .9f, .85f) * Soft(d, Layout.ToMoon, .10f);
        air += new Vector3(.20f, .014f, .010f) * (Exp(-13 * Abs(h - .05f)) * Smooth(.5f, .98f, north));
        // Snow below gives a little of it back.
        var ground = new Vector3(.034f, .042f, .062f);
        return Vector3.Lerp(ground, air, Smooth(-.06f, .05f, h));
    }

    /// <summary>First light from the north-east, warm and wide.</summary>
    public static Vector3 Dawn(Vector3 d)
    {
        var level = Vector3.Normalize(new(d.X, 0, d.Z)); float east = Max(0, Vector3.Dot(level, Vector3.Normalize(new(Layout.ToDawn.X, 0, Layout.ToDawn.Z))));
        var air = Vector3.Lerp(new(1.1f, .42f, .16f), new(.16f, .19f, .28f), Smooth(0, .5f, d.Y)) * (.3f + .7f * Pow(east, 2)) + new Vector3(3, 1.6f, .7f) * Soft(d, Layout.ToDawn, .22f);
        return Vector3.Lerp(new(.12f, .085f, .07f), air, Smooth(-.06f, .05f, d.Y));
    }

    /// <summary>A stone room: nearly black, with the warmth of low flames around, cold windows in the given directions and a dark vault.</summary>
    public static Func<Vector3, Vector3> Room(Vector3 low, Vector3 high, params (Vector3 To, float Wide, Vector3 Light)[] windows) => d =>
    {
        var light = Vector3.Lerp(low, high, Smooth(-.35f, .7f, d.Y)) * (d.Y < 0 ? .75f : 1);
        foreach (var (to, wide, glow) in windows) light += glow * Soft(d, Vector3.Normalize(to), wide);
        return light;
    };

    public static EnvironmentMap Bake(Func<Vector3, Vector3> light)
    {
        const int width = 96, height = 48; var pixels = new Vector3[width * height];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            float turn = ((x + .5f) / width - .5f) * Tau, up = (.5f - (y + .5f) / height) * PI;
            pixels[y * width + x] = Vector3.Max(Vector3.Zero, light(new(Cos(turn) * Cos(up), Sin(up), Sin(turn) * Cos(up))));
        }
        return EnvironmentMap.Bake(width, height, pixels, size: 32, samples: 64);
    }

    /// <summary>The light between two maps. Filtering is linear, so this is the map of the light between.</summary>
    public static EnvironmentMap Between(EnvironmentMap a, EnvironmentMap b, float t)
    {
        var map = a.Tinted(Vector3.One); for (int i = 0; i < map.Pixels.Length; i++) map.Pixels[i] = (Half)float.Lerp((float)a.Pixels[i], (float)b.Pixels[i], t);
        return map;
    }

    private static float Soft(Vector3 d, Vector3 to, float wide) { float away = Vector3.Distance(d, to) / wide; return Exp(-away * away); }
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
}
