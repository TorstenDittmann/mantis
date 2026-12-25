using System.Numerics;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>Who looks through a door that is a hand's breadth open: half a face, and fingers that hold the leaf.</summary>
internal static class Behind
{
    private static readonly Look Skin = new("ash", default) { Plain = new(new(.26f, .150f, .095f, 1), 0, .58f, default) }, White = new("ash", default) { Plain = new(new(.62f, .57f, .50f, 1), 0, .12f, default) }, Pupil = new("ash", default) { Plain = new(new(.010f, .006f, .004f, 1), 0, .06f, default) }, Hair = new("ash", default) { Plain = new(new(.018f, .015f, .013f, 1), 0, .42f, default) };

    /// <summary>A dark hall. X is the left end of the bay, Z the front of the house.</summary>
    public static void Hall(Maker m, float x, float z)
    {
        float back = z - .95f; m.Flat(Looks.Sooty, new(x, .3f, back), new(1.8f, 0, 0), new(0, 2, 0), Vector3.UnitZ, new(.35f)); m.Flat(Looks.Dark, new(x + .05f, .3f, back), new(0, 0, .9f), new(0, 2, 0), Vector3.UnitX); m.Flat(Looks.Dark, new(x + 1.75f, .3f, back), new(0, 0, .9f), new(0, 2, 0), -Vector3.UnitX); m.Flat(Looks.Dark, new(x, 2.2f, back), new(1.8f, 0, 0), new(0, 0, .9f), -Vector3.UnitY); m.Flat(Looks.Floor, new(x, .34f, back), new(1.8f, 0, 0), new(0, 0, .9f), Vector3.UnitY, new(.5f));
        // A step up into the house, and somebody's shoes before it.
        m.Timber(Looks.Smoked, new(x + .06f, .47f, z - .74f), new(x + 1.74f, .47f, z - .74f), .40f, .06f, Vector3.UnitZ, new(.7f), .003f); foreach (int i in (int[])[0, 1]) Things.Put(m, new(x + .62f + i * .11f, .37f, z - .42f), 1.5f + .12f * i, q => Things.Sandal(q, .22f));
    }
    /// <summary>Who stands in it.</summary>
    public static void Shape(Maker m, float x, float z, int seed)
    {
        float tall = 1.40f + .16f * Maker.Dice(seed, 520); var head = new Vector3(x + .148f, tall, z - .24f);
        Vector3 Round(float u, float v, float r) { float a = u * Tau, b = v * PI; return new(Sin(b) * Cos(a) * r, Cos(b) * r, Sin(b) * Sin(a) * r); }
        // The head: brow, the hollow of the eye, cheek and jaw.
        float Face(Vector3 d) { float front = Max(0, d.Z), eyes = Exp(-Pow((Abs(d.X) - .36f) / .20f, 2) - Pow((d.Y - .06f) / .14f, 2)) * front, brow = Exp(-Pow((d.Y - .27f) / .10f, 2) - Pow((Abs(d.X) - .30f) / .30f, 2)) * front, nose = Exp(-Pow(d.X / .13f, 2) - Pow((d.Y + .14f) / .20f, 2)) * front, cheek = Exp(-Pow((Abs(d.X) - .48f) / .22f, 2) - Pow((d.Y + .20f) / .18f, 2)) * front, lips = Exp(-Pow(d.X / .24f, 2) - Pow((d.Y + .52f) / .06f, 2)) * front; return 1 - .13f * eyes + .05f * brow + .22f * nose + .05f * cheek + .05f * lips - .16f * Max(0, -d.Y - .35f) * Abs(d.X); }
        var size = new Vector3(.074f, .108f, .090f); m.Sheet(Skin, (u, v) => { var d = Round(u, v, 1); return head + d * size * Face(d); }, 64, 48, Vector3.UnitZ, (u, v) => new(u, v), (u, v) => { var d = Round(u, v, 1); float dark = Exp(-Pow((Abs(d.X) - .36f) / .24f, 2) - Pow((d.Y - .02f) / .16f, 2)) * Max(0, d.Z), mouth = Exp(-Pow(d.X / .26f, 2) - Pow((d.Y + .52f) / .035f, 2)) * Max(0, d.Z); return new(new Vector3(1, 1 - .15f * mouth, 1 - .15f * mouth) * (1 - .45f * dark - .4f * mouth), 1); }, (u, v, n) => { var d = Round(u, v, 1); return Vector3.Dot(n, d) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1]) { var eye = head + new Vector3(s * .0275f, .0075f, .0685f); Ball(White, eye, new(.0125f, .0070f, .0085f)); Ball(Pupil, eye + new Vector3(-.0008f, 0, .0050f), new(.0056f, .0058f, .0044f)); foreach (int lid in (int[])[-1, 1]) m.Tube(Skin, [eye + new Vector3(-.0145f, -.001f, .003f), eye + new Vector3(-.006f, lid * .0062f, .0078f), eye + new Vector3(.006f, lid * .0062f, .0078f), eye + new Vector3(.0145f, -.001f, .003f)], _ => .0027f, new(.72f, .66f, .62f), 7); m.Tube(Hair, [eye + new Vector3(-.016f, .019f, .008f), eye + new Vector3(0, .0235f, .011f), eye + new Vector3(.016f, .019f, .008f)], t => .0012f + .0022f * Sin(t * PI), null, 6); }
        void Ball(Look look, Vector3 at, Vector3 r) => m.Sheet(look, (u, v) => at + Round(u, v, 1) * r, 16, 12, Vector3.UnitZ, (u, v) => new(u, v), null, (u, v, n) => Vector3.Dot(n, Round(u, v, 1)) < 0 ? -n : n);
        m.Sheet(Hair, (u, v) => { var d = Round(u, v * .62f, 1); float cut = Max(0, d.Z - .35f) * Max(0, .55f - d.Y); return head + new Vector3(0, .004f, -.006f) + d * size * (1.09f - .35f * cut); }, 48, 26, Vector3.UnitY, (u, v) => new(u, v), null, (u, v, n) => Vector3.Dot(n, Round(u, v * .62f, 1)) < 0 ? -n : n); Ball(Hair, head + new Vector3(0, .11f, -.05f), new(.034f, .026f, .040f));
        m.Tube(Skin, [head + new Vector3(0, -.06f, -.025f), head + new Vector3(0, -.17f, -.03f)], _ => .042f, new(.6f), 16);
        // A collar and a shoulder.
        m.Sheet(seed % 2 == 0 ? Looks.Indigo : Looks.Hemp, (u, v) => { float a = u * Tau, r = float.Lerp(.052f, .19f, Sin(v * PI / 2)); return new(head.X + Cos(a) * r, tall - .125f - .10f * v * v - 2.0f * Max(0, v - .5f), head.Z - .02f + Sin(a) * r * .62f); }, 40, 20, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.55f, .5f, .45f, 1), (u, v, n) => Vector3.Dot(n, new(Cos(u * Tau), .3f, Sin(u * Tau))) < 0 ? -n : n);
        // Four fingers round the edge of the leaf, which stands .15 further than when it is shut.
        for (int i = 0; i < 4; i++) { float y = tall - .30f - i * .0195f, edge = x + .222f, reach = .034f + (i is 1 or 2 ? .010f : 0); m.Tube(Skin, [new(edge - .030f, y + .003f, z - .03f), new(edge - .012f, y + .002f, z + .034f), new(edge + .006f, y, z + .047f), new(edge + reach, y - .002f, z + .044f)], t => .0088f - .0018f * t, null, 9, null, 0, true); }
    }
}
