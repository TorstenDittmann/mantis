using System.Numerics;
using static System.MathF;

/// <summary>
/// The sheet of trees with broad leaves: four clumps of leaves as a brush would set them, two of a maple, one of an evergreen oak and one of a cherry in bloom. Each is one closed mass with a ragged edge and a few holes, and its leaves are larger than real ones,
/// because a tree in a painting is made of masses and not of leaves. They are pale, because the season gives them their colour.
/// </summary>
static class Boughs
{
    private static Vector2 Turned(Vector2 v, float a) { var (s, c) = SinCos(a); return new(v.X * c - v.Y * s, v.X * s + v.Y * c); }

    public static void Write(string path)
    {
        var sheet = new Sheet(2048, 2, false); // Each square is one unit wide.
        Clump(sheet, new(.5f, .5f), .46f, 5, 1, (d, at, turn, tone) => Maple(sheet, d, at, turn, .08f, .115f, tone)); Clump(sheet, new(1.5f, .5f), .46f, 12, .8f, (d, at, turn, tone) => Maple(sheet, d, at, turn, .08f, .115f, tone));
        Clump(sheet, new(.5f, 1.45f), .40f, 21, .9f, (d, at, turn, tone) => Oval(sheet, d, at, turn, tone, .125f), .50f); Clump(sheet, new(1.5f, 1.5f), .45f, 30, .9f, (d, at, turn, tone) => Blossom(sheet, d, at, turn, tone, .074f), .40f);
        // Single leaves for the ground lie in the corners below the oak.
        Maple(sheet, new Random(3), new(.055f, 1.985f), 0, .01f, .078f, 1); Maple(sheet, new Random(8), new(.445f, 1.985f), 0, .01f, .078f, 1);
        Console.WriteLine($"{sheet.Count} strokes"); sheet.Draw(); sheet.Write(path);
    }

    /// <summary>A few round lobes that grow into each other, dark between them and light on their backs, with leaves that stand out all round.</summary>
    /// <param name="dense">How many of them. Large blossoms need fewer, or none is seen whole.</param>
    private static void Clump(Sheet sheet, Vector2 middle, float reach, int seed, float flat, Action<Random, Vector2, float, float> leaf, float dense = 1)
    {
        var dice = new Random(seed); float R() => dice.NextSingle(); var lobes = new List<(Vector2 At, float R, float Tone)> { (new(0, .04f * reach), .40f * reach, .80f) };
        for (int k = 0; k < 8; k++) { float a = k * Tau / 8 + .7f * (R() - .5f), r = (.17f + .18f * R()) * reach; lobes.Add((new Vector2(Cos(a), Sin(a) * flat) * (reach * (.70f + .16f * R()) - r * .9f), r, .70f + .52f * R())); }
        var holes = Enumerable.Range(0, 9).Select(k => { float a = R() * Tau; return (At: new Vector2(Cos(a), Sin(a) * flat) * reach * (.36f + .44f * R()), R: reach * (.035f + .055f * R())); }).ToArray(); bool Open(Vector2 p, float by) => holes.Any(h => Vector2.Distance(h.At, p) < h.R + by);
        // The mass itself, so that nothing shines through where no leaf lies.
        foreach (var (at, r, tone) in lobes) for (int k = 0; k < 90; k++) { float a = R() * Tau, far = r * .74f * Sqrt(R()), dot = r * .16f; var p = at + new Vector2(Cos(a), Sin(a)) * far; if (Open(p, dot)) continue; leaf(dice, middle + p, R() * Tau, tone * .62f); }
        foreach (var (at, r, tone) in lobes.OrderBy(_ => R())) for (int ring = 0; ring < 4; ring++)
        {
            float far = r * (.95f - .24f * ring); int many = (int)((far * 58 / reach * .46f + 5) * dense); float first = R() * Tau;
            for (int k = 0; k < many; k++) { float a = first + (k + .6f * R()) * Tau / many; var way = new Vector2(Cos(a), Sin(a)); var p = at + way * far * (.72f + .42f * R()); if (Open(p, .012f) || ring == 0 && R() < .25f) continue; float light = .84f + .20f * -way.Y * far / r; leaf(dice, middle + p, a + PI / 2 + (R() - .5f) * 2.0f, tone * light * (.88f + .24f * R())); }
        }
    }

    // What is drawn later lies on top.
    private static float _top;
    /// <summary>A leaf like a hand with five broad fingers.</summary>
    private static void Maple(Sheet sheet, Random dice, Vector2 at, float turn, float z, float size, float tint)
    {
        float R() => dice.NextSingle(); z += _top += .00002f; size *= .8f + .4f * R(); var color = new Vector3(.62f, .60f, .58f) * tint; float narrow = .72f + .28f * R(), lean = R() * Tau; Vector2 Squeezed(Vector2 v) { var u = Turned(v, -lean); return Turned(new(u.X * narrow, u.Y), lean); }
        foreach (var (a, l) in ((float, float)[])[(0, 1), (.70f, .88f), (-.70f, .88f), (1.45f, .62f), (-1.45f, .62f)])
        {
            var way = Turned(new(0, -1), turn + a + (R() - .5f) * .1f); float len = size * l, w = size * .17f; var mid = at + Squeezed(way * len * .42f); var tip = at + Squeezed(way * len); var shade = color * (.94f + .12f * R());
            sheet.Add(new(new(at, z), new(mid, z), w * .85f, w, shade, shade) { Flat = .02f, Thin = .9f, Rough = .7f }); sheet.Add(new(new(mid, z), new(tip, z), w, w * .10f, shade, shade) { Flat = .02f, Thin = .9f, Rough = .7f });
        }
    }

    /// <summary>A blossom: five broad petals with a notch between them, and a heart that is darker and more red. Some are seen from the side and have only three.</summary>
    private static void Blossom(Sheet sheet, Random dice, Vector2 at, float turn, float tint, float size)
    {
        float R() => dice.NextSingle(); float z = .08f + (_top += .00002f); size *= .75f + .6f * R(); int petals = R() < .22f ? 3 : 5; float open = petals == 3 ? .62f : Tau / 5; // What lies deep in the clump is rose, so that each pale blossom before it has an edge.
        var pale = Vector3.Lerp(Vector3.Lerp(new(.80f, .71f, .74f), new(.76f, .55f, .62f), R() * R()), new(.66f, .36f, .46f), Math.Clamp((.86f - tint) * 2.6f, 0, 1)) * tint;
        for (int k = 0; k < petals; k++)
        {
            var way = Turned(new(0, -1), turn + (k - petals / 2) * open + .12f * (R() - .5f)); var c = pale * (.90f + .20f * R());
            sheet.Add(new(new(at + way * size * .30f, z), new(at + way * size * .74f, z), size * .15f, size * .33f, Vector3.Lerp(c, new Vector3(.62f, .28f, .38f) * tint, .60f), c) { Flat = .02f, Thin = .95f, Rough = .7f });
        }
        _top += .00001f; sheet.Add(new(new(at, z + .00001f), new(at + new Vector2(.001f, 0), z + .00001f), size * .19f, size * .17f, new Vector3(.52f, .15f, .22f) * tint, new Vector3(.52f, .15f, .22f) * tint) { Flat = .02f, Thin = .8f, Rough = .7f });
    }

    /// <summary>A leaf of the evergreen oak: a pointed oval in two halves, of which one lies in the light. Deep in the clump they are dark and blue, so that each one before them has an edge.</summary>
    private static void Oval(Sheet sheet, Random dice, Vector2 at, float turn, float tint, float size)
    {
        float R() => dice.NextSingle(); float z = .08f + (_top += .00002f); size *= .75f + .5f * R(); float wide = size * (.16f + .05f * R()); var way = Turned(new(0, -1), turn); var side = new Vector2(-way.Y, way.X) * wide * .55f; float lit = way.X > 0 ? 1 : -1;
        var color = Vector3.Lerp(Vector3.Lerp(new(.66f, .68f, .52f), new(.74f, .70f, .46f), R() * R()), new(.30f, .38f, .38f), Math.Clamp((.86f - tint) * 2.6f, 0, 1)) * tint;
        foreach (int half in (int[])[-1, 1])
        {
            var c = color * (half * lit > 0 ? 1.12f : .80f); var middle = at + way * size * .46f + side * half; _top += .000005f;
            sheet.Add(new(new(at + side * half * .4f, z), new(middle, z), wide * .40f, wide * .72f, c, c) { Flat = .02f, Thin = .75f, Rough = .7f }); sheet.Add(new(new(middle, z), new(at + way * size, z), wide * .72f, wide * .10f, c, c) { Flat = .02f, Thin = .75f, Rough = .7f });
        }
    }
}
