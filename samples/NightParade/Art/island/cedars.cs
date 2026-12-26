using System.Numerics;
using static System.MathF;

/// <summary>
/// The sheet of a cedar's crown: two whole boughs seen from above, and two seen from the side, where everything hangs. Each square is one unit wide, and about two metres in the world.
/// A bough is a limb with twigs, and each twig carries cords of awl-shaped needles that bend towards its end. Last year's are dark, this year's are pale.
/// </summary>
static class Cedars
{
    private static Vector2 Turned(Vector2 v, float a) { var (s, c) = SinCos(a); return new(v.X * c - v.Y * s, v.X * s + v.Y * c); }

    public static void Write(string path)
    {
        var sheet = new Sheet(2048, 2, false); Flat(sheet, new(.5f, .985f), 11); Flat(sheet, new(1.5f, .985f), 29); Hangs(sheet, new(.20f, 1.985f), 43); Hangs(sheet, new(1.20f, 1.985f), 61);
        Console.WriteLine($"{sheet.Count} strokes"); sheet.Draw(); sheet.Write(path);
    }

    private static readonly Vector3 Dark = Matter.Hex(0x1a2a1b), Green = Matter.Hex(0x344c2a), Fresh = Matter.Hex(0x6d8046), Wood = Matter.Hex(0x553a28);

    /// <summary>From above: twigs to both sides, longest at a third of the way, and each forks once more.</summary>
    private static void Flat(Sheet sheet, Vector2 root, int seed)
    {
        var dice = new Random(seed); float R() => dice.NextSingle(); var at = root; float turn = (R() - .5f) * .1f, step = .84f / 31; int side = 1;
        for (int j = 0; j < 31; j++)
        {
            float t = j / 31f; var next = at + Turned(new(0, -1), turn) * step; sheet.Add(new(new(at, .03f), new(next, .03f), .0085f * (1 - .85f * t), .0085f * (1 - .85f * t - .018f), Wood, Wood * 1.2f) { Rough = .85f }); at = next; turn += (R() - .5f) * .07f - turn * .05f;
            if (t < .05f) continue; float l = .43f * Pow(Sin(PI * Pow(Min(t * .93f + .07f, 1), .62f)), .75f) * (.62f + .55f * R());
            Twig(sheet, dice, at, turn + side * (1.02f - .45f * t + .35f * (R() - .5f)), Max(l, .09f), .035f + .05f * R(), -side * (.35f + .3f * R()), 0); side = -side;
        }
        Twig(sheet, dice, at, turn, .10f, .06f, 0, 0);
    }

    /// <summary>From the side: tassels fall from the limb toward the right of the sheet, and only short green stands up on it.</summary>
    private static void Hangs(Sheet sheet, Vector2 root, int seed)
    {
        var dice = new Random(seed); float R() => dice.NextSingle(); var at = root; float step = .87f / 38, long_ = .6f;
        for (int j = 0; j < 38; j++)
        {
            float t = j / 38f, turn = .10f * Sin(t * 5 + seed); var next = at + Turned(new(0, -1), turn) * step; sheet.Add(new(new(at, .03f), new(next, .03f), .0090f * (1 - .85f * t), .0090f * (1 - .85f * t - .018f), Wood, Wood * 1.2f) { Rough = .85f }); at = next;
            if (t < .04f) continue; if (j % 4 == 0) long_ = .30f + .95f * R(); if (j % 4 == 3 && t < .85f) continue; float l = .56f * Pow(Sin(PI * Pow(Min(t * .90f + .10f, 1), .60f)), .7f) * long_ * (.7f + .4f * R());
            Twig(sheet, dice, at, turn + .75f + .35f * R(), Max(l, .08f), .035f + .06f * R(), .75f + .3f * R(), 0); if (j % 2 == 0) Twig(sheet, dice, at, turn - .70f - .3f * R(), .06f + .09f * R(), .03f + .03f * R(), .7f, 1);
        }
        Twig(sheet, dice, at, .2f, .09f, .06f, .3f, 1);
    }

    private static void Twig(Sheet sheet, Random dice, Vector2 at, float turn, float length, float z, float curl, int depth)
    {
        float R() => dice.NextSingle(); const float Step = .0046f; int joints = Math.Max((int)(length / Step), 4); float tint = (.50f + .62f * R()) * (.60f + 7f * z), r = depth == 0 ? .0026f : .0016f, side = R() < .5f ? 1 : -1; float first = depth == 0 ? .06f : 0;
        for (int j = 0; j < joints; j++)
        {
            float t = (float)j / joints; var way = Turned(new(0, -1), turn); var next = at + way * Step; float zz = z + .012f * Sin(t * 3); var wood = Vector3.Lerp(Wood, Green, depth == 0 ? t : .6f + .4f * t); sheet.Add(new(new(at, zz), new(next, zz), r * (1 - .7f * t), r * (1 - .7f * t), wood, wood));
            if (t >= first) for (int q = 0; q < 5; q++)
            {
                float row = (q + j % 2 * .5f) * Tau / 5, s = Sin(row), up = Cos(row); if (up < -.65f) continue; float l = (.0112f + .0050f * R()) * (1 - .40f * t * t), aside = s * (.75f + .2f * R()); var mid = at + Turned(way, aside) * l * .55f * (.65f + .55f * Abs(s)); var tip = mid + Turned(way, aside * .35f) * l * .6f; float za = zz + up * r, zb = zz + up * l * .5f;
                var c0 = Vector3.Lerp(Dark, Green, .5f + .5f * up) * tint; var c1 = Vector3.Lerp(Green, Fresh, Math.Clamp(.12f + .75f * t * t + .22f * up, 0, 1)) * tint; const float W = .00165f;
                sheet.Add(new(new(at, za), new(mid, zb), W, W * .95f, c0, Vector3.Lerp(c0, c1, .6f)) { Thin = .5f, Rough = .5f }); sheet.Add(new(new(mid, zb), new(tip, zb - .001f), W * .95f, W * .2f, Vector3.Lerp(c0, c1, .6f), c1) { Thin = .8f, Rough = .5f });
            }
            if (depth < 2 && t > .10f && t < .95f && j % (depth == 0 ? 6 : 5) == 0) { float left = length * (1 - t), l = depth == 0 ? Min(left * .75f + .025f, .15f) * (.55f + .75f * R()) : Min(left * .8f, .05f) * (.5f + .8f * R()); Twig(sheet, dice, next, turn + side * (.55f + .35f * R()), l, zz + (R() - .5f) * .03f, -side * .5f, depth + 1); side = -side; }
            at = next; turn += curl * Step / Max(length, .05f) + (R() - .5f) * .05f;
        }
    }
}
