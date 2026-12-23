using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The oath on the knight's armour, written with a broad pen and cut into brass: slopes in RG, the filled letters in B
/// and in A the chisel marks of whoever tried to take the first word off again.
/// </summary>
internal static class Inscription
{
    public const string Oath = "FIDEM+SERVABO+VSQVE+AD+MORTEM";
    // Pen strokes on a letter one unit high. Each letter starts with its width.
    private static readonly Dictionary<char, (float Width, float[][] Strokes)> Letters = new()
    {
        ['F'] = (.62f, [[.14f, 1, .14f, 0], [.14f, .97f, .56f, .97f], [.14f, .54f, .46f, .54f]]),
        ['I'] = (.30f, [[.14f, 1, .14f, 0]]),
        ['D'] = (.78f, [[.14f, 1, .14f, 0], [.06f, 1, .40f, .99f, .62f, .78f, .64f, .45f, .52f, .12f, .30f, .01f, .06f, 0]]),
        ['E'] = (.64f, [[.56f, .93f, .34f, 1, .16f, .78f, .13f, .45f, .20f, .12f, .38f, 0, .58f, .08f], [.13f, .52f, .52f, .52f]]),
        ['M'] = (1.02f, [[.14f, .96f, .14f, 0], [.14f, .88f, .34f, 1, .50f, .86f, .50f, 0], [.50f, .88f, .70f, 1, .87f, .86f, .87f, .12f, .97f, 0]]),
        ['S'] = (.60f, [[.52f, .88f, .34f, 1, .16f, .88f, .18f, .66f, .46f, .42f, .48f, .16f, .30f, 0, .08f, .10f]]),
        ['R'] = (.70f, [[.14f, 1, .14f, 0], [.06f, 1, .38f, 1, .54f, .84f, .48f, .60f, .16f, .50f], [.30f, .52f, .48f, .16f, .66f, 0]]),
        ['V'] = (.70f, [[.08f, 1, .20f, .84f, .30f, .02f], [.30f, .02f, .52f, .40f, .60f, .84f, .50f, 1]]),
        ['A'] = (.74f, [[.08f, 0, .22f, .34f, .40f, 1], [.36f, 1, .58f, .16f, .68f, 0], [.18f, .36f, .54f, .36f]]),
        ['B'] = (.68f, [[.14f, 1, .14f, 0], [.06f, 1, .36f, 1, .50f, .84f, .42f, .60f, .16f, .54f], [.30f, .54f, .54f, .42f, .56f, .16f, .38f, 0, .06f, 0]]),
        ['O'] = (.76f, [[.38f, 1, .17f, .80f, .13f, .45f, .22f, .12f, .38f, 0], [.34f, 1, .56f, .84f, .62f, .5f, .54f, .14f, .34f, 0]]),
        ['Q'] = (.80f, [[.38f, 1, .17f, .80f, .13f, .45f, .22f, .12f, .38f, 0], [.34f, 1, .56f, .84f, .62f, .5f, .54f, .14f, .34f, 0], [.40f, .20f, .62f, -.10f, .78f, -.12f]]),
        ['T'] = (.64f, [[.04f, .90f, .16f, .98f, .58f, .97f], [.32f, .97f, .26f, .5f, .30f, .12f, .46f, 0, .58f, .08f]]),
        ['+'] = (.56f, [[.28f, .72f, .28f, .28f], [.08f, .5f, .48f, .5f], [.17f, .61f, .39f, .39f], [.17f, .39f, .39f, .61f]]),
    };

    public static Atlas Bake(int tall)
    {
        int width = tall * 22; var ink = new float[width * tall]; var hack = new float[width * tall];
        float size = tall * .52f, foot = tall * .25f, gap = .20f;
        float length = Oath.Sum(c => Letters[c].Width + gap) * size, x = (width - length) / 2, firstWord = 0;
        void Stamp(float[] into, Vector2 at, Vector2 nib, float thick, float value)
        {
            int steps = (int)(nib.Length() * 2) + 1;
            for (int k = 0; k <= steps; k++)
            {
                var c = at + nib * (k / (float)steps - .5f);
                for (int v = (int)(c.Y - thick - 1); v <= c.Y + thick + 1; v++) for (int u = (int)(c.X - thick - 1); u <= c.X + thick + 1; u++)
                {
                    if ((uint)u >= width || (uint)v >= tall) continue;
                    float w = value * Math.Clamp(thick + .5f - Vector2.Distance(new(u + .5f, v + .5f), c), 0, 1); int a = v * width + u;
                    if (w > into[a]) into[a] = w;
                }
            }
        }
        var pen = new Vector2(Cos(.72f), -Sin(.72f)) * size * .185f;
        foreach (char letter in Oath)
        {
            var (wide, strokes) = Letters[letter];
            foreach (var stroke in strokes)
            {
                var points = Enumerable.Range(0, stroke.Length / 2).Select(i => new Vector2(x + stroke[2 * i] * size, tall - foot - stroke[2 * i + 1] * size)).ToArray();
                for (int i = 1; i < points.Length; i++)
                {
                    // Round the corners of a stroke of several points.
                    Vector2 a = points[Math.Max(0, i - 2)], b = points[i - 1], c = points[i], d = points[Math.Min(points.Length - 1, i + 1)];
                    int n = (int)Vector2.Distance(b, c) + 2;
                    for (int k = 0; k <= n; k++)
                    {
                        float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                        var p = points.Length == 2 ? Vector2.Lerp(b, c, t) : .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3);
                        Stamp(ink, p, pen, tall * .008f, 1);
                    }
                }
            }
            x += (wide + gap) * size;
            if (letter == '+' && firstWord == 0) firstWord = x;
        }
        // Two fine lines frame the text.
        for (int i = 0; i < width; i++) foreach (float y in (float[])[.115f, .885f]) Stamp(ink, new(i, tall * y), Vector2.Zero, tall * .011f, 1);
        // The chisel went over the word for faith, again and again.
        var random = new Random(12); float start = (width - length) / 2;
        for (int k = 0; k < 15; k++)
        {
            var a = new Vector2(start + (firstWord - start) * (.02f + .96f * random.NextSingle()), tall * (.12f + .2f * random.NextSingle()));
            var b = a + new Vector2((random.NextSingle() - .35f) * tall * .75f, tall * (.45f + .28f * random.NextSingle()));
            int n = (int)Vector2.Distance(a, b) * 2; float strong = .55f + .45f * random.NextSingle(), thick = tall * (.010f + .017f * random.NextSingle());
            for (int i = 0; i <= n; i++) { float t = i / (float)n; Stamp(hack, Vector2.Lerp(a, b, t), Vector2.Zero, thick * (.35f + 1.1f * Sin(PI * t)), strong); }
        }
        var pixels = new byte[width * tall * 4];
        Parallel.For(0, tall, y =>
        {
            for (int i = 0; i < width; i++)
            {
                float Depth(int u, int v) { int a = Math.Clamp(v, 0, tall - 1) * width + Math.Clamp(u, 0, width - 1); return -(.55f * ink[a] * (1 - hack[a]) + 1.1f * hack[a]); }
                float sx = (Depth(i + 1, y) - Depth(i - 1, y)) * .5f + (Depth(i + 2, y) - Depth(i - 2, y)) * .2f;
                float sy = (Depth(i, y - 1) - Depth(i, y + 1)) * .5f + (Depth(i, y - 2) - Depth(i, y + 2)) * .2f;
                int at = y * width + i, o = at * 4;
                pixels[o] = Pack(.5f + .5f * sx); pixels[o + 1] = Pack(.5f + .5f * sy); pixels[o + 2] = Pack(ink[at]); pixels[o + 3] = Pack(hack[at]);
            }
        });
        return new Atlas(width, tall, pixels);
    }
    private static byte Pack(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
}
