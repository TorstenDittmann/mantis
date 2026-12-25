using System.Numerics;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>Words that somebody wrote with a brush, stroke after stroke in the right order. Each sign stands in a square from 0 to 1, Y down.</summary>
internal static class Brushed
{
    private static readonly Dictionary<char, float[][]> Known = new()
    {
        ['百'] = [[.06f, .12f, .94f, .08f], [.52f, .11f, .46f, .24f, .36f, .33f], [.24f, .34f, .26f, .95f], [.24f, .36f, .78f, .33f, .77f, .94f], [.27f, .62f, .76f, .60f], [.27f, .90f, .76f, .88f]],
        ['鬼'] = [[.54f, .02f, .48f, .10f, .38f, .17f], [.20f, .20f, .23f, .54f], [.20f, .21f, .82f, .17f, .77f, .52f], [.50f, .19f, .50f, .52f], [.24f, .37f, .78f, .34f], [.24f, .53f, .77f, .51f],
            [.42f, .54f, .36f, .76f, .06f, .96f], [.55f, .53f, .54f, .84f, .66f, .94f, .95f, .93f, .95f, .78f], [.74f, .58f, .64f, .77f, .84f, .74f], [.78f, .63f, .88f, .80f]],
        ['狩'] = [[.36f, .06f, .24f, .20f, .06f, .32f], [.10f, .12f, .28f, .30f, .34f, .60f, .29f, .90f, .18f, .82f], [.31f, .42f, .20f, .60f, .04f, .76f], [.68f, .03f, .70f, .13f], [.47f, .17f, .44f, .32f], [.47f, .20f, .92f, .17f, .87f, .30f], [.44f, .49f, .97f, .45f], [.76f, .32f, .77f, .90f, .66f, .84f], [.54f, .60f, .62f, .72f]],
        ['無'] = [[.30f, .02f, .20f, .14f, .08f, .22f], [.20f, .14f, .86f, .11f], [.06f, .36f, .95f, .33f], [.12f, .60f, .90f, .58f], [.24f, .14f, .25f, .60f], [.41f, .14f, .41f, .59f], [.58f, .13f, .58f, .59f], [.75f, .12f, .75f, .58f], [.17f, .72f, .10f, .92f], [.36f, .72f, .40f, .88f], [.57f, .71f, .63f, .87f], [.78f, .70f, .92f, .90f]],
        ['湯'] = [[.10f, .06f, .22f, .16f], [.04f, .32f, .16f, .41f], [.05f, .92f, .13f, .80f, .24f, .56f], [.42f, .05f, .43f, .40f], [.42f, .06f, .84f, .04f, .83f, .38f], [.43f, .21f, .82f, .20f], [.43f, .38f, .83f, .37f], [.32f, .50f, .97f, .47f], [.46f, .50f, .38f, .66f, .28f, .74f], [.42f, .62f, .88f, .60f, .86f, .90f, .74f, .86f], [.58f, .62f, .48f, .80f, .32f, .92f], [.72f, .61f, .64f, .82f, .50f, .97f]],
        ['人'] = [[.50f, .06f, .42f, .50f, .06f, .92f], [.46f, .34f, .64f, .66f, .96f, .90f]], ['一'] = [[.08f, .52f, .92f, .48f]], ['二'] = [[.20f, .28f, .80f, .25f], [.06f, .80f, .94f, .76f]], ['三'] = [[.16f, .18f, .84f, .15f], [.22f, .48f, .78f, .46f], [.06f, .84f, .94f, .80f]],
        ['四'] = [[.14f, .20f, .18f, .86f], [.14f, .22f, .88f, .19f, .82f, .84f], [.40f, .24f, .36f, .46f, .26f, .60f], [.60f, .24f, .60f, .50f, .76f, .54f], [.18f, .80f, .82f, .78f]], ['五'] = [[.12f, .14f, .88f, .12f], [.46f, .14f, .34f, .84f], [.20f, .46f, .74f, .44f, .70f, .84f], [.05f, .87f, .95f, .84f]],
        ['七'] = [[.06f, .46f, .94f, .34f], [.42f, .08f, .44f, .78f, .62f, .90f, .90f, .80f]], ['八'] = [[.36f, .22f, .28f, .58f, .06f, .86f], [.54f, .14f, .70f, .56f, .96f, .84f]], ['九'] = [[.40f, .06f, .34f, .56f, .08f, .92f], [.10f, .36f, .66f, .30f, .64f, .80f, .92f, .84f, .93f, .68f]], ['十'] = [[.06f, .46f, .94f, .43f], [.50f, .06f, .50f, .96f]],
        ['年'] = [[.30f, .04f, .22f, .20f, .10f, .32f], [.26f, .20f, .86f, .18f], [.28f, .44f, .80f, .42f], [.28f, .44f, .28f, .66f], [.04f, .68f, .96f, .65f], [.55f, .20f, .55f, .98f]], ['千'] = [[.76f, .08f, .52f, .20f, .22f, .25f], [.06f, .50f, .94f, .47f], [.50f, .20f, .50f, .96f]], ['代'] = [[.32f, .06f, .22f, .34f, .04f, .56f], [.22f, .34f, .22f, .96f], [.36f, .40f, .94f, .32f], [.58f, .06f, .64f, .60f, .82f, .92f, .94f, .76f], [.76f, .10f, .84f, .20f]],
        ['七'] = [[.10f, .46f, .90f, .36f], [.44f, .10f, .42f, .74f, .52f, .86f, .88f, .82f, .88f, .70f]], ['リ'] = [[.28f, .14f, .28f, .56f], [.72f, .10f, .72f, .56f, .40f, .92f]], ['ン'] = [[.16f, .20f, .34f, .36f], [.18f, .84f, .56f, .72f, .88f, .34f]], ['エ'] = [[.20f, .20f, .80f, .18f], [.50f, .20f, .50f, .78f], [.08f, .80f, .92f, .78f]], ['デ'] = [[.24f, .16f, .70f, .15f], [.08f, .40f, .88f, .38f], [.50f, .40f, .46f, .70f, .22f, .92f], [.80f, .06f, .85f, .16f], [.91f, .03f, .96f, .13f]],
        ['カ'] = [[.12f, .34f, .84f, .30f, .78f, .86f, .64f, .80f], [.46f, .08f, .42f, .50f, .14f, .90f]], ['ッ'] = [[.24f, .48f, .32f, .64f], [.46f, .44f, .53f, .60f], [.80f, .46f, .70f, .74f, .42f, .92f]], ['パ'] = [[.32f, .36f, .26f, .62f, .08f, .86f], [.58f, .34f, .74f, .56f, .88f, .84f], [.84f, .10f, .94f, .16f, .86f, .24f, .78f, .16f, .85f, .10f]], ['ワ'] = [[.16f, .20f, .18f, .46f], [.16f, .20f, .84f, .17f, .76f, .58f, .34f, .92f]], ['ウ'] = [[.50f, .06f, .50f, .24f], [.16f, .26f, .18f, .48f], [.16f, .27f, .86f, .24f, .76f, .62f, .38f, .94f]], ['ソ'] = [[.20f, .18f, .32f, .42f], [.82f, .14f, .70f, .58f, .28f, .92f]], ['ス'] = [[.18f, .20f, .78f, .17f, .56f, .54f, .10f, .90f], [.56f, .54f, .88f, .88f]], ['イ'] = [[.78f, .08f, .52f, .36f, .10f, .56f], [.54f, .36f, .54f, .94f]], ['コ'] = [[.16f, .22f, .82f, .20f, .80f, .84f], [.12f, .84f, .86f, .82f]],
        ['酒'] = [[.10f, .10f, .20f, .20f], [.05f, .36f, .16f, .45f], [.04f, .90f, .13f, .76f, .24f, .58f], [.32f, .14f, .97f, .11f], [.38f, .34f, .40f, .93f], [.38f, .35f, .92f, .33f, .90f, .93f], [.56f, .14f, .54f, .46f, .46f, .58f], [.74f, .14f, .74f, .50f, .86f, .54f], [.42f, .68f, .88f, .67f], [.40f, .88f, .90f, .87f]],
        ['櫛'] = [[.03f, .32f, .36f, .28f], [.20f, .05f, .20f, .95f], [.19f, .34f, .03f, .68f], [.22f, .40f, .34f, .54f], [.50f, .04f, .40f, .20f], [.48f, .12f, .64f, .11f], [.80f, .04f, .70f, .18f], [.76f, .12f, .97f, .10f], [.46f, .30f, .47f, .88f], [.46f, .30f, .66f, .29f, .65f, .58f], [.47f, .44f, .64f, .43f], [.47f, .58f, .64f, .57f], [.47f, .88f, .66f, .74f], [.76f, .30f, .95f, .28f, .93f, .66f, .85f, .62f], [.76f, .30f, .76f, .98f]],
        ['止'] = [[.52f, .06f, .52f, .88f], [.54f, .42f, .88f, .40f], [.22f, .36f, .23f, .88f], [.04f, .90f, .96f, .87f]],
        ['解'] = [[.24f, .04f, .16f, .20f, .04f, .30f], [.22f, .12f, .42f, .11f, .36f, .24f], [.12f, .28f, .12f, .66f, .04f, .94f], [.12f, .28f, .46f, .27f, .45f, .94f, .36f, .88f], [.13f, .46f, .44f, .45f], [.13f, .62f, .44f, .61f], [.28f, .28f, .28f, .92f], [.54f, .10f, .94f, .08f, .90f, .42f, .80f, .38f], [.72f, .10f, .66f, .30f, .52f, .44f], [.62f, .50f, .54f, .66f], [.58f, .60f, .92f, .58f], [.50f, .76f, .98f, .74f], [.76f, .48f, .76f, .98f]],
        ['鍛'] = [[.24f, .04f, .02f, .34f], [.26f, .06f, .44f, .26f], [.12f, .34f, .38f, .32f], [.06f, .50f, .42f, .48f], [.24f, .34f, .24f, .88f], [.10f, .60f, .16f, .76f], [.38f, .58f, .32f, .74f], [.04f, .92f, .44f, .86f], [.62f, .08f, .50f, .16f], [.50f, .14f, .50f, .86f], [.50f, .32f, .64f, .30f], [.50f, .50f, .64f, .48f], [.46f, .76f, .66f, .68f], [.74f, .12f, .72f, .32f, .64f, .44f], [.74f, .12f, .90f, .10f, .90f, .34f, .97f, .36f], [.66f, .54f, .92f, .52f, .82f, .78f, .62f, .96f], [.70f, .64f, .82f, .82f, .97f, .94f]],
        ['冶'] = [[.10f, .16f, .22f, .28f], [.06f, .86f, .26f, .58f], [.64f, .08f, .50f, .40f, .90f, .38f], [.80f, .26f, .92f, .46f], [.46f, .56f, .48f, .92f], [.46f, .56f, .90f, .54f, .86f, .92f], [.47f, .88f, .86f, .87f]],
        ['大'] = [[.06f, .34f, .94f, .30f], [.50f, .06f, .46f, .50f, .06f, .94f], [.50f, .36f, .66f, .68f, .95f, .92f]], ['口'] = [[.18f, .22f, .22f, .84f], [.18f, .24f, .84f, .20f, .80f, .82f], [.21f, .78f, .80f, .76f]],
        ['真'] = [[.14f, .15f, .86f, .12f], [.50f, .02f, .48f, .24f], [.28f, .26f, .29f, .68f], [.28f, .27f, .74f, .25f, .73f, .67f], [.29f, .40f, .73f, .39f], [.29f, .53f, .73f, .52f], [.29f, .66f, .73f, .65f], [.05f, .77f, .95f, .74f], [.36f, .82f, .14f, .96f], [.62f, .81f, .88f, .95f]],
        ['神'] = [[.20f, .04f, .28f, .14f], [.06f, .26f, .38f, .23f, .05f, .60f], [.23f, .46f, .23f, .96f], [.28f, .50f, .38f, .60f], [.48f, .24f, .50f, .70f], [.48f, .25f, .92f, .22f, .90f, .69f], [.50f, .46f, .90f, .44f], [.50f, .67f, .90f, .66f], [.70f, .04f, .70f, .97f]],
        ['正'] = [[.10f, .14f, .90f, .11f], [.52f, .13f, .51f, .88f], [.53f, .48f, .84f, .46f], [.24f, .46f, .25f, .88f], [.04f, .90f, .96f, .87f]],
        ['頼'] = [[.04f, .20f, .46f, .17f], [.10f, .32f, .42f, .30f, .40f, .50f], [.10f, .32f, .11f, .52f], [.11f, .50f, .40f, .49f], [.25f, .04f, .25f, .96f], [.24f, .52f, .03f, .80f], [.27f, .54f, .46f, .70f], [.52f, .12f, .97f, .09f], [.72f, .12f, .66f, .24f], [.58f, .26f, .58f, .72f], [.58f, .26f, .91f, .25f, .90f, .72f], [.59f, .41f, .89f, .40f], [.59f, .56f, .89f, .55f], [.59f, .71f, .89f, .70f], [.66f, .76f, .50f, .93f], [.80f, .76f, .96f, .92f]],
    };

    /// <summary>Write signs one below the other. <paramref name="at"/> is the upper left corner, <paramref name="right"/> and <paramref name="down"/> are as long as one sign.</summary>
    public static void Write(Maker m, string text, Vector3 at, Vector3 right, Vector3 down, float brush = .10f, Look? ink = null, float gap = 1.12f)
    {
        var out_ = Vector3.Normalize(Vector3.Cross(down, right)); float size = right.Length();
        for (int k = 0; k < text.Length; k++) foreach (var way in Known[text[k]]) Stroke(m, at + down * k * gap, right, down, out_ * .0012f, brush, way, ink ?? Looks.Brush, size);
    }
    /// <summary>Lines of writing that nobody can read from here: small marks under each other.</summary>
    public static void Scrawl(Maker m, Vector3 at, Vector3 right, Vector3 down, int seed, int marks, float brush = .16f)
    {
        var out_ = Vector3.Normalize(Vector3.Cross(down, right)) * .0010f; string all = "人一二三四五七八九十年千代酒"; for (int i = 0; i < marks; i++) foreach (var way in Known[all[(int)(Maker.Dice(seed * 7 + i, 430) * all.Length) % all.Length]]) Stroke(m, at + down * i * 1.2f + right * .15f * (Maker.Dice(seed + i, 431) - .5f), right, down, out_, brush, way, Looks.Brush, right.Length(), 4);
    }
    private static void Stroke(Maker m, Vector3 at, Vector3 right, Vector3 down, Vector3 off, float brush, float[] way, Look ink, float size, int rows = 12)
    {
        int n = way.Length / 2; Vector2 P(int i) { i = Math.Clamp(i, 0, n - 1); return new(way[i * 2], way[i * 2 + 1]); }
        m.Sheet(ink, (u, v) =>
        {
            float t = v * (n - 1); int i = Math.Min((int)t, n - 2); float f = t - i; Vector2 a = P(i - 1), b = P(i), c = P(i + 1), d = P(i + 2), q = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f), to = Vector2.Normalize(c - b + .3f * (d - a));
            // The brush sets down broad, runs thin and leaves in a point or a stop.
            float wide = brush * (.62f + .55f * Exp(-Pow(v * 5.5f, 2)) + .25f * Exp(-Pow((v - .86f) * 6, 2))) * (v > .94f ? (1 - v) * 14 + .12f : 1); q += new Vector2(-to.Y, to.X) * (u - .5f) * wide; return at + right * q.X + down * q.Y + off;
        }, 1, rows, off, (u, v) => new(u * .02f, v * size), (_, v) => new(Vector3.One * (.7f + 1.1f * v), 1));
    }
}
