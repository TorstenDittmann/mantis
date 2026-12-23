using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The name of the game as it might stand on a blade: letters written with a broad pen, raised in brass and lit from
/// above. Someone has gone over the first four with a chisel.
/// </summary>
internal static class Letters
{
    public const int Wide = 1900, Tall = 300;
    // Pen strokes on a letter one unit high, as points of a smooth line. Each letter starts with its width.
    private static readonly Dictionary<char, (float Width, float[][] Strokes)> Shapes = new()
    {
        ['O'] = (.80f, [[.42f, 1, .20f, .84f, .13f, .48f, .22f, .14f, .42f, 0], [.38f, 1, .60f, .88f, .68f, .52f, .60f, .15f, .38f, 0]]),
        ['A'] = (.78f, [[.05f, .02f, .16f, .06f, .28f, .42f, .42f, 1.02f], [.30f, 1.03f, .42f, 1.0f, .62f, .16f, .74f, 0], [.20f, .36f, .56f, .36f]]),
        ['T'] = (.70f, [[.03f, .88f, .12f, .99f, .36f, .97f, .66f, 1.0f], [.36f, .97f, .27f, .62f, .26f, .24f, .40f, .02f, .62f, .10f]]),
        ['H'] = (.76f, [[.06f, 1.10f, .15f, 1.05f, .15f, .0f], [.15f, .50f, .34f, .66f, .56f, .58f, .60f, .28f, .50f, -.04f, .36f, -.16f]]),
        ['B'] = (.70f, [[.05f, 1.04f, .15f, 1.0f, .15f, 0], [.10f, 1, .36f, 1.01f, .50f, .82f, .42f, .60f, .18f, .54f], [.28f, .55f, .54f, .46f, .60f, .20f, .42f, 0, .08f, .01f]]),
        ['R'] = (.74f, [[.05f, 1.04f, .15f, 1.0f, .15f, -.10f], [.10f, 1, .38f, 1.02f, .54f, .82f, .44f, .58f, .20f, .50f], [.32f, .54f, .48f, .20f, .60f, .0f, .74f, .04f]]),
        ['E'] = (.66f, [[.60f, .90f, .40f, 1.01f, .18f, .82f, .13f, .46f, .22f, .12f, .42f, -.01f, .62f, .12f], [.14f, .52f, .56f, .54f]]),
        ['K'] = (.74f, [[.05f, 1.10f, .15f, 1.05f, .15f, 0], [.17f, .44f, .36f, .62f, .52f, .90f, .64f, .98f], [.28f, .56f, .44f, .22f, .58f, .0f, .74f, .05f]]),
    };

    public static UiTexture Bake(string word = "OATHBREAKER", int struck = 4)
    {
        var ink = new float[Wide * Tall]; var hack = new float[Wide * Tall];
        const float size = Tall * .60f, foot = Tall * .22f, gap = .11f;
        float length = word.Sum(c => Shapes[c].Width + gap) * size - gap * size, x = (Wide - length) / 2, start = x, end = x;
        var pen = new Vector2(Cos(.66f), -Sin(.66f)) * size * .150f;
        void Stamp(float[] into, Vector2 at, Vector2 nib, float thick, float value)
        {
            // The distance to a short line, which is the nib.
            var a = at - nib / 2; float square = Max(nib.LengthSquared(), 1e-6f); var reach = new Vector2(Abs(nib.X), Abs(nib.Y)) / 2 + new Vector2(thick + 1);
            for (int v = Math.Max(0, (int)(at.Y - reach.Y)); v <= Math.Min(Tall - 1, at.Y + reach.Y); v++)
                for (int u = Math.Max(0, (int)(at.X - reach.X)); u <= Math.Min(Wide - 1, at.X + reach.X); u++)
                {
                    var p = new Vector2(u + .5f, v + .5f) - a; float t = Math.Clamp(Vector2.Dot(p, nib) / square, 0, 1), w = value * Math.Clamp(thick + .5f - (p - nib * t).Length(), 0, 1); int i = v * Wide + u;
                    if (w > into[i]) into[i] = w;
                }
        }
        for (int n = 0; n < word.Length; n++)
        {
            var (wide, strokes) = Shapes[word[n]];
            foreach (var stroke in strokes)
            {
                var points = Enumerable.Range(0, stroke.Length / 2).Select(i => new Vector2(x + stroke[2 * i] * size, Tall - foot - stroke[2 * i + 1] * size)).ToArray();
                for (int i = 1; i < points.Length; i++)
                {
                    Vector2 a = points[Math.Max(0, i - 2)], b = points[i - 1], c = points[i], d = points[Math.Min(points.Length - 1, i + 1)]; int steps = (int)(Vector2.Distance(b, c) * 1.6f) + 2;
                    for (int k = 0; k <= steps; k++)
                    {
                        float t = k / (float)steps, t2 = t * t, t3 = t2 * t;
                        var p = points.Length == 2 ? Vector2.Lerp(b, c, t) : .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3);
                        Stamp(ink, p, pen, size * .012f, 1);
                    }
                }
            }
            x += (wide + gap) * size; if (n == struck - 1) end = x - gap * size;
        }
        // Strokes of a chisel, driven in from above by somebody who was not careful: grooves that run out to a point at both ends.
        var random = new Random(23);
        void Groove(Vector2 a, Vector2 b, float half, float strong)
        {
            var way = b - a; float square = way.LengthSquared(); int left = Math.Max(0, (int)(Min(a.X, b.X) - half - 1)), right = Math.Min(Wide - 1, (int)(Max(a.X, b.X) + half + 1)), top = Math.Max(0, (int)(Min(a.Y, b.Y) - half - 1)), low = Math.Min(Tall - 1, (int)(Max(a.Y, b.Y) + half + 1));
            for (int v = top; v <= low; v++) for (int u = left; u <= right; u++)
            {
                var p = new Vector2(u + .5f, v + .5f) - a; float t = Vector2.Dot(p, way) / square; if (t is <= 0 or >= 1) continue;
                float wide = half * Pow(Sin(PI * Pow(t, .62f)), .8f) * (.86f + .28f * Noise(v * .22f, u * .05f + 7)); if (wide < .3f) continue; float w = strong * Math.Clamp(1 - (p - way * t).Length() / wide, 0, 1); int i = v * Wide + u; if (w > hack[i]) hack[i] = w;
            }
        }
        for (int k = 0; k < 17; k++)
        {
            var a = new Vector2(start + (end - start) * (.03f + .97f * (k + .8f * random.NextSingle()) / 17), Tall * (.13f + .22f * random.NextSingle())); float long_ = Tall * (.34f + .34f * random.NextSingle()), lean = -.34f + .30f * random.NextSingle() + (k % 5 == 3 ? .75f : 0);
            Groove(a, a + new Vector2(lean * long_, long_), Tall * (.014f + .013f * random.NextSingle()), .8f + .2f * random.NextSingle());
        }

        // How deep each point lies inside its letter gives the slope of the brass.
        var deep = Distance(ink); const float edge = Tall * .030f; var pixels = new byte[Wide * Tall * 4];
        Parallel.For(0, Tall, y =>
        {
            for (int u = 0; u < Wide; u++)
            {
                int at = y * Wide + u, o = at * 4; float cover = ink[at], cut = hack[at];
                float High(int a, int b) { int i = Math.Clamp(b, 0, Tall - 1) * Wide + Math.Clamp(a, 0, Wide - 1); return Sin(Min(1, deep[i] / edge) * PI / 2) * edge * .9f - Tall * .036f * hack[i]; }
                var normal = Vector3.Normalize(new((High(u - 1, y) - High(u + 1, y)) / 2, (High(u, y - 1) - High(u, y + 1)) / 2, 1));
                float grain = Noise(u * .035f, y * .035f) * .6f + Noise(u * .17f, y * .17f) * .4f, light = Max(0, Vector3.Dot(normal, Vector3.Normalize(new(-.45f, -.75f, .55f)))), shine = Pow(Max(0, Vector3.Dot(normal, Vector3.Normalize(new(-.25f, -.5f, .85f)))), 24);
                float down = y / (float)Tall; var brass = Vector3.Lerp(new(.80f, .62f, .34f), new(.42f, .27f, .13f), Turn.Smooth(.15f, .85f, down)) * (.72f + .5f * grain);
                var color = brass * (.22f + 1.05f * light) + new Vector3(1, .88f, .62f) * shine * .55f * grain;
                // A cut shows raw metal on the side that faces the light and a shadow on the other.
                float bare = Turn.Smooth(.02f, .25f, cut); color = Vector3.Lerp(color, new Vector3(1.0f, .86f, .60f) * (.05f + 1.25f * Pow(light, 1.5f)) + new Vector3(1, .95f, .85f) * shine * .5f, bare * .92f);
                float alpha = cover;
                for (int c = 0; c < 3; c++) pixels[o + c] = (byte)Math.Clamp(color[c] * 255, 0, 255);
                pixels[o + 3] = (byte)Math.Clamp(alpha * 255, 0, 255);
            }
        });
        return new(Wide, Tall, UiTextureFormat.Rgba, pixels);
    }

    /// <summary>A soft dark frame, thicker at the corners. It carries blood, breath and the edge of the picture.</summary>
    public static UiTexture Edge(int width = 160, int height = 90)
    {
        var pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            var p = new Vector2((x + .5f) / width * 2 - 1, (y + .5f) / height * 2 - 1); float d = Pow(Pow(Abs(p.X), 2.6f) + Pow(Abs(p.Y), 2.6f), 1 / 2.6f); int o = (y * width + x) * 4;
            pixels[o] = pixels[o + 1] = pixels[o + 2] = 255; pixels[o + 3] = (byte)Math.Clamp(255 * Turn.Smooth(.55f, 1.18f, d) + (((x * 7 + y * 13) % 5) - 2) * .4f, 0, 255);
        }
        return new(width, height, UiTextureFormat.Rgba, pixels);
    }

    /// <summary>A band that fades out to all sides, to lay behind words.</summary>
    public static UiTexture Shade(int width = 128, int height = 32)
    {
        var pixels = new byte[width * height * 4];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            float u = Abs((x + .5f) / width * 2 - 1), v = Abs((y + .5f) / height * 2 - 1); pixels[(y * width + x) * 4 + 3] = (byte)(255 * (1 - Turn.Smooth(0, 1, u)) * (1 - Turn.Smooth(0, 1, v)));
        }
        return new(width, height, UiTextureFormat.Rgba, pixels);
    }

    // Two sweeps over the picture measure the way to the nearest point outside the letters, near enough.
    private static float[] Distance(float[] ink)
    {
        var d = new float[ink.Length]; for (int i = 0; i < d.Length; i++) d[i] = ink[i] < .5f ? 0 : 999;
        void Try(int at, int x, int y, float far) { if (x >= 0 && x < Wide && y >= 0 && y < Tall) d[at] = Min(d[at], d[y * Wide + x] + far); }
        for (int y = 0; y < Tall; y++) for (int x = 0; x < Wide; x++) { int i = y * Wide + x; Try(i, x - 1, y, 1); Try(i, x, y - 1, 1); Try(i, x - 1, y - 1, 1.414f); Try(i, x + 1, y - 1, 1.414f); }
        for (int y = Tall - 1; y >= 0; y--) for (int x = Wide - 1; x >= 0; x--) { int i = y * Wide + x; Try(i, x + 1, y, 1); Try(i, x, y + 1, 1); Try(i, x + 1, y + 1, 1.414f); Try(i, x - 1, y + 1, 1.414f); }
        // Smooth it a little, or the ridge shows the steps of the grid.
        for (int pass = 0; pass < 3; pass++) { var s = (float[])d.Clone(); for (int y = 1; y < Tall - 1; y++) for (int x = 1; x < Wide - 1; x++) { int i = y * Wide + x; if (s[i] > 0) d[i] = (s[i] * 4 + s[i - 1] + s[i + 1] + s[i - Wide] + s[i + Wide]) / 8; } }
        return d;
    }

    private static float Noise(float x, float y)
    {
        static float At(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 1023) / 1023f; }
        int i = (int)Floor(x), j = (int)Floor(y); float u = Turn.Smooth(x - i), v = Turn.Smooth(y - j);
        return float.Lerp(float.Lerp(At(i, j), At(i + 1, j), u), float.Lerp(At(i, j + 1), At(i + 1, j + 1), u), v);
    }
}
