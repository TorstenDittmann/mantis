using System.Numerics;
using static System.MathF;

/// <summary>
/// The sheet of boughs for trees with broad leaves: two of a maple, one of an evergreen oak and one of a cherry in bloom. The leaves are pale, because the season gives them their colour.
/// </summary>
static class Boughs
{
    private static Vector2 Turned(Vector2 v, float a) { var (s, c) = SinCos(a); return new(v.X * c - v.Y * s, v.X * s + v.Y * c); }

    public static void Write(string path)
    {
        var sheet = new Sheet(4096, 2, false); // Each square is one unit wide, and 1.2 m in the world.
        Bough(sheet, new(.5f, .985f), 5, Maple); Bough(sheet, new(1.5f, .985f), 12, Maple); Bough(sheet, new(.5f, 1.985f), 21, Oak); Bough(sheet, new(1.5f, 1.985f), 30, Cherry);
        // Single leaves for the ground lie in the corners below the oak.
        Maple(sheet, new Random(3), new(.055f, 1.985f), 0, .01f, .078f); Maple(sheet, new Random(8), new(.445f, 1.985f), 0, .01f, .078f);
        Console.WriteLine($"{sheet.Count} strokes"); sheet.Draw(); sheet.Write(path);
    }

    private delegate void Leaf(Sheet sheet, Random dice, Vector2 at, float turn, float z);

    /// <summary>A flat bough: a twig that forks in pairs, with leaves at every joint. Those behind lie deeper and are darker.</summary>
    private static void Bough(Sheet sheet, Vector2 root, int seed, Leaf leaf)
    {
        var dice = new Random(seed); float R() => dice.NextSingle(); Vector3 wood = Matter.Hex(0x3e342e);
        void Twig(Vector2 at, float turn, float length, float r, float z, int depth)
        {
            int joints = Math.Max((int)(length / .055f), 2); float bend = (R() - .5f) * .5f;
            for (int j = 0; j < joints; j++)
            {
                float t = (j + 1f) / joints; var next = at + Turned(new(0, -1), turn) * (length / joints); sheet.Add(new(new(at, z), new(next, z), r * (1 - .75f * (t - 1f / joints)), r * (1 - .75f * t), wood, wood * 1.2f) { Rough = .8f });
                at = next; turn += bend / joints + (R() - .5f) * .16f; bool bare = depth == 0 && t < .16f; if (bare) continue;
                foreach (int side in (int[])[-1, 1])
                {
                    if (depth < 2 && t < .92f && R() < (depth == 0 ? .70f : .36f)) Twig(at, turn + side * (.62f + .35f * R()), Min(length * (1 - t) * .75f + .06f, .40f) * (.7f + .5f * R()), r * .55f, z + (R() - .5f) * .03f, depth + 1);
                    if (R() < .60f) leaf(sheet, dice, at, turn + side * (.8f + .6f * R()), z + .012f + .05f * R());
                }
            }
            leaf(sheet, dice, at, turn + (R() - .5f) * .4f, z + .05f);
        }
        Twig(root, (R() - .5f) * .1f, .80f, .0065f, .06f, 0);
    }

    /// <summary>A leaf like a hand with seven fingers.</summary>
    private static void Maple(Sheet sheet, Random dice, Vector2 at, float turn, float z) => Maple(sheet, dice, at, turn, z, .030f + .017f * dice.NextSingle());
    private static void Maple(Sheet sheet, Random dice, Vector2 at, float turn, float z, float size)
    {
        float R() => dice.NextSingle(); float tint = .62f + .5f * R(); var color = new Vector3(.62f, .60f, .58f) * tint; var stalk = at + Turned(new(0, -1), turn) * size * .55f; sheet.Add(new(new(at, z - .004f), new(stalk, z), .0009f, .0009f, color * .7f, color * .7f));
        // The leaf hangs a little to one side, so it looks narrower from here.
        float narrow = .62f + .38f * R(), lean = R() * Tau; Vector2 Squeezed(Vector2 v) { var u = Turned(v, -lean); return Turned(new(u.X * narrow, u.Y), lean); }
        foreach (var (a, l) in ((float, float)[])[(0, 1), (.62f, .93f), (-.62f, .93f), (1.22f, .74f), (-1.22f, .74f), (1.95f, .42f), (-1.95f, .42f)])
        {
            var way = Turned(new(0, -1), turn + a + (R() - .5f) * .1f); float len = size * l, w = size * .150f; var mid = stalk + Squeezed(way * len * .42f); var tip = stalk + Squeezed(way * len); var shade = color * (.9f + .2f * R());
            sheet.Add(new(new(stalk, z), new(mid, z + .003f), w * .75f, w, shade * .92f, shade) { Flat = .3f, Thin = .9f, Rough = .55f }); sheet.Add(new(new(mid, z + .003f), new(tip, z - .003f), w, w * .08f, shade, shade * 1.12f) { Flat = .3f, Thin = .9f, Rough = .55f }); sheet.Add(new(new(stalk, z + .0032f), new(tip, z + .002f), .0008f, .0003f, shade * 1.35f, shade * 1.3f) { Thin = .7f });
        }
    }

    /// <summary>A leaf of an evergreen oak: long, leathery, with a rib.</summary>
    private static void Oak(Sheet sheet, Random dice, Vector2 at, float turn, float z)
    {
        float R() => dice.NextSingle(); float size = .046f + .024f * R(), tint = .6f + .5f * R(), narrow = .6f + .4f * R(); var color = new Vector3(.60f, .62f, .55f) * tint; var way = Turned(new(0, -1), turn); var side = new Vector2(-way.Y, way.X); var p = at + way * size * .12f; const int Bits = 8; float bend = (R() - .5f) * .1f;
        for (int q = 0; q < Bits; q++)
        {
            float s = (q + .5f) / Bits, w = size * .20f * narrow * Pow(Sin(PI * Pow(s, .8f)), .7f); var next = p + (way + side * bend * s) * size / Bits;
            foreach (int k in (int[])[-1, 1]) { var c = color * (k < 0 ? .86f : 1.06f); sheet.Add(new(new(p + side * w * .45f * k, z), new(next + side * w * .45f * k, z), w * .56f, w * .56f, c, c) { Flat = .35f, Thin = .75f, Rough = .36f }); }
            sheet.Add(new(new(p, z + .004f), new(next, z + .004f), .0010f, .0008f, color * 1.4f, color * 1.4f) { Thin = .4f, Rough = .4f }); p = next;
        }
    }

    /// <summary>Blossoms in bunches, each with five notched petals. The middle of a flower is darker.</summary>
    private static void Cherry(Sheet sheet, Random dice, Vector2 from, float lean, float up)
    {
        float R() => dice.NextSingle(); int many = 3 + dice.Next(3);
        for (int k = 0; k < many; k++)
        {
            var at = from + Turned(new(0, -1), lean + (R() - .5f) * 2.6f) * (.012f + .034f * R()); float z = up + .02f * R(), size = .0155f + .005f * R(), turn = R() * Tau, narrow = .55f + .45f * R(), tilt = R() * Tau, tint = .82f + .3f * R(); var petal = new Vector3(.80f, .76f, .77f) * tint; var heart = new Vector3(.62f, .34f, .38f) * tint;
            Vector2 Squeezed(Vector2 v) { var u = Turned(v, -tilt); return Turned(new(u.X * narrow, u.Y), tilt); }
            sheet.Add(new(new(from, up - .004f), new(at, z - .003f), .0007f, .0007f, new(.22f, .20f, .10f), new(.30f, .16f, .14f)));
            for (int q = 0; q < 5; q++) { var way = Turned(new(0, -1), turn + q * Tau / 5); var mid = at + Squeezed(way * size * .62f); sheet.Add(new(new(at, z), new(mid, z + .002f), size * .16f, size * .40f, Vector3.Lerp(heart, petal, .35f), petal) { Flat = .35f, Thin = .95f, Rough = .6f }); }
            sheet.Add(new(new(at, z + .004f), new(at + new Vector2(.0001f, 0), z + .005f), size * .13f, size * .13f, new(.62f, .42f, .16f), new(.62f, .42f, .16f)));
        }
    }
}
