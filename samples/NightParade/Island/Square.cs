using System.Numerics;
using MantisProject.Homes;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// What stands around the old maple of Momiji: the well, a cart with rice on it, the rope that says that somebody lives in the tree, and the tracks of wheels
/// and feet between them. S and L are the street's own numbers, see <see cref="Momiji"/>.
/// </summary>
internal static class Square
{
    private static readonly Homestead Well = Stand(-.8f, -9.6f, .85f), Cart = Stand(-3.4f, 9.2f, 2.45f), Tree = Stand(0, .3f, 0);
    private static Homestead Stand(float s, float l, float quarters) => new() { House = null!, At = Momiji.On(s, l) with { Y = 0 }, Turn = Momiji.Toward(quarters) };
    private static readonly House TheWell = new("well", (shell, fine, _) => Water(shell, fine), 2.6f) { Plain = 16 }, TheCart = new("cart", (shell, fine, _) => Load(shell, fine), 2.6f) { Plain = 16 }, Rope = new("maple-rope", (shell, _, _) => Holy(shell), 1.6f) { Plain = 9, Casts = 0b0011 };

    /// <summary>The boards that lie over half of the well, where the sun comes first, and a dry place beside the wheel of the cart.</summary>
    public static Vector3 Lid => Well.On(.34f, .792f, .46f);
    public static Vector3 ByCart => Ground.On(Cart.On(1.35f, 0, -1.0f));

    public static void Draw(Canvas canvas)
    {
        if (Vector3.Distance(canvas.Eye, Tree.At) > 400) return;
        TheWell.Draw(canvas, Well.Place); TheCart.Draw(canvas, Cart.Place); Rope.Draw(canvas, Matrix4x4.CreateTranslation(Forest.Old.Value.Foot));
    }

    public static void Solids(Plan plan)
    {
        Well.Solid(plan, 0, 0, 1.6f, 1.6f, -.2f, .78f); foreach (int s in (int[])[-1, 1]) Well.Solid(plan, s * .92f, 0, .2f, .2f, -.2f, 2.3f); Well.Solid(plan, 1.45f, .95f, .7f, .7f, -.2f, .4f);
        Cart.Solid(plan, 0, -.15f, 1.5f, 2.3f, -.2f, 1.5f); Cart.Solid(plan, 0, 1.8f, .9f, 1.2f, -.2f, .85f);
    }

    // ---------------------------------------------------------------- the ground

    // Where carts turn and where feet go: points of the street, and how far the way reaches to each side. The wheels run where it has a fifth less than its middle.
    private static readonly (Vector2[] Way, float Wide, float Most)[] Tracks =
    [
        (Round([new(13, .4f), new(8, 1.6f), new(4.4f, 5.2f), new(1.2f, 9.0f), new(-3.4f, 9.2f)]), 3.1f, 1), (Round([new(12, -.2f), new(6.5f, -2.8f), new(2.0f, -5.4f), new(-4.6f, -5.0f), new(-10.5f, -3.4f), new(-12.4f, 3)]), 3.1f, 1),
        (Round([new(9, -2.6f), new(4, -6.6f), new(1.4f, -8.8f)]), 1.5f, .74f), (Round([new(-11.4f, -2), new(-6.4f, -6.8f), new(-2.4f, -8.4f)]), 1.5f, .74f), (Round([new(-1.2f, -10.6f), new(-1.8f, -9.6f), new(-1.0f, -8.4f), new(.6f, -8.8f), new(.6f, -10.6f)]), 2.0f, .74f)
    ];
    private static Vector2 Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t) => .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
    private static Vector2[] Round(Vector2[] p)
    {
        var line = new List<Vector2>(); for (int i = 0; i + 1 < p.Length; i++) for (int k = 0; k < 5; k++) line.Add(Curve(p[Math.Max(0, i - 1)], p[i], p[i + 1], p[Math.Min(p.Length - 1, i + 2)], k / 5f)); line.Add(p[^1]);
        return [.. line.Select(q => { var at = Momiji.On(q.X, q.Y); return new Vector2(at.X, at.Z); })];
    }
    /// <summary>How much the ground is trodden by what goes on in the square, from 0 to 1. For the picture only.</summary>
    public static float Worn(float x, float z)
    {
        var middle = Isle.Of("momiji").At; if (Abs(x - middle.X) > 22 || Abs(z - middle.Z) > 22) return 0; var p = new Vector2(x, z); float best = 0;
        foreach (var (way, wide, most) in Tracks)
        {
            float off = 99; for (int i = 0; i + 1 < way.Length; i++) { var d = way[i + 1] - way[i]; float t = Math.Clamp(Vector2.Dot(p - way[i], d) / d.LengthSquared(), 0, 1); off = Min(off, Vector2.Distance(p, way[i] + d * t)); }
            best = Max(best, most * Math.Clamp(1 - off / wide, 0, 1));
        }
        return best;
    }

    // ---------------------------------------------------------------- the well

    private static float Dice(int k) => Maker.Dice(k, 733);
    private static void Water(Maker m, Maker fine)
    {
        const float half = .62f; Vector3 Grey(int k) => new Vector3(1.05f, .98f, .88f) * (.75f + .4f * Dice(k));
        // Stones around it, so that nobody stands in the mud.
        for (int ring = 0; ring < 2; ring++) for (int i = 0; i < 9 + ring * 5; i++) { int n = 9 + ring * 5; float a = (i + .5f * ring + .3f * Dice(i + 40 * ring)) * Tau / n, r = 1.08f + .56f * ring + .10f * Dice(i + 90); if (ring == 1 && Dice(i + 60) < .2f) continue; m.Slab(Looks.Granite, new(Cos(a) * r, -.030f + .025f * Dice(i + 20), Sin(a) * r), new(.50f + .16f * Dice(i + 30), .20f, .52f + .14f * Dice(i + 31)), -a + .3f * (Dice(i + 32) - .5f), Grey(i + 50), 5, null, m.Coarse ? 12 : 26); }
        // The curb: beams laid crosswise as in a log house, black with water below and silver above.
        for (int k = 0; k < 4; k++) foreach (int s in (int[])[-1, 1])
        {
            float y = .10f + k * .185f, over = .20f + .05f * Dice(k * 2 + s); var look = k < 2 ? Looks.Damp : Looks.Cedar; var tint = new Vector3(1.0f, .93f, .84f) * (.62f + .12f * k);
            m.Timber(look, new(-half - over, y, s * half), new(half + over, y, s * half), .183f, .15f, Vector3.UnitY, tint, .008f, default, .014f); m.Timber(look, new(s * half, y - .005f, -half - over), new(s * half, y - .005f, half + over), .183f, .15f, Vector3.UnitY, tint * .95f, .008f, default, .014f);
        }
        m.Sheet(Looks.Water, (u, v) => new((u * 2 - 1) * half, .20f, (v * 2 - 1) * half), 1, 1, Vector3.UnitY, (u, v) => new(u, v));
        // Two posts, a beam with a wheel, and a roof against the leaves of the maple.
        foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Cedar, new(s * .92f, -.2f, 0), new(s * .92f, 2.42f, 0), .13f, .13f, Vector3.UnitX, new(.85f, .78f, .70f), .005f, default, .016f); m.Slab(Looks.Granite, new(s * .92f, .03f, 0), new(.36f, .22f, .36f), s, Grey(70 + s), 4, null, 16); foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .92f, 1.92f, 0), new(s * .92f, 2.21f, z * .50f), .07f, .06f, Vector3.UnitX, new(.8f, .74f, .66f), .003f); m.Timber(Looks.Cedar, new(s * .92f, 2.24f, -.72f), new(s * .92f, 2.24f, .72f), .10f, .08f, Vector3.UnitY, new(.8f, .74f, .66f), .004f); }
        m.Timber(Looks.Cedar, new(-1.16f, 2.10f, 0), new(1.16f, 2.10f, 0), .14f, .10f, Vector3.UnitY, new(.88f, .80f, .72f), .006f); m.Timber(Looks.Cedar, new(-1.30f, 2.60f, 0), new(1.30f, 2.60f, 0), .09f, .09f, Vector3.UnitY, new(.8f, .74f, .66f), .004f);
        foreach (int z in (int[])[-1, 1])
        {
            m.Timber(Looks.Cedar, new(-1.24f, 2.265f, z * .66f), new(1.24f, 2.265f, z * .66f), .07f, .06f, Vector3.UnitY, new(.8f, .74f, .66f), .003f);
            // Three rows of split boards, each over the end of the one below.
            for (int row = 0; row < 3; row++) for (int i = 0; i < 13; i++) { int k = row * 13 + i + (z + 1) * 50; float x = -1.36f + (i + .5f + .5f * (row % 2)) * .21f, near = .90f - row * .31f, far = near - .40f; if (x > 1.42f) continue; float Up(float d) => 2.70f - d * .52f + row * .012f; m.Timber(Looks.Shingle, new(x, Up(near + .03f * Dice(k)) + .008f * Dice(k + 9), z * (near + .03f * Dice(k))), new(x + .01f * (Dice(k + 3) - .5f), Up(far) + .012f, z * far), .205f, .017f, Vector3.UnitX, new Vector3(.95f, .88f, .80f) * (.62f + .5f * Dice(k + 5)), .002f); }
        }
        m.Timber(Looks.Shingle, new(-1.44f, 2.735f, .06f), new(1.44f, 2.735f, .06f), .20f, .025f, new(0, -.45f, 1), new(.7f, .66f, .6f), .004f); m.Timber(Looks.Shingle, new(-1.44f, 2.745f, -.06f), new(1.44f, 2.745f, -.06f), .20f, .025f, new(0, .45f, 1), new(.76f, .7f, .64f), .004f);
        // The wheel hangs under the beam. One end of the rope goes down to the bucket, the other is wound around a peg.
        var lie = Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2); m.Turned(Looks.Hinoki, new(0, 1.80f, -.045f), [new(0, 0), new(.17f, 0), new(.175f, .012f), new(.145f, .034f), new(.145f, .056f), new(.175f, .078f), new(.17f, .09f), new(0, .09f)], new(.62f, .54f, .46f), 28, lie);
        foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Hinoki, new(0, 1.75f, z * .068f), new(0, 2.10f, z * .068f), .06f, .025f, Vector3.UnitX, new(.6f, .54f, .48f), .001f); m.Tube(Looks.Iron, [new(0, 1.80f, -.10f), new(0, 1.80f, .10f)], _ => .014f, null, 8, null, 0, true);
        m.Cord(Looks.Rope, .013f, new(.155f, 1.80f, 0), new(.17f, 1.4f, .02f), new(.235f, 1.12f, .09f)); m.Cord(Looks.Rope, .013f, new(-.155f, 1.80f, 0), new(-.20f, 1.5f, .01f), new(-.46f, 1.16f, .05f), new(-.84f, 1.24f, .06f)); var over_ = new Vector3[9]; for (int i = 0; i <= 8; i++) { float a = PI * i / 8; over_[i] = new(.155f * Cos(a), 1.80f + .155f * Sin(a), 0); } m.Tube(Looks.Rope, over_, _ => .013f, null, 6);
        m.Tube(Looks.Hinoki, [new(-.84f, 1.24f, .02f), new(-.84f, 1.27f, .20f)], _ => .017f, new(.7f, .6f, .5f), 8, null, 0, true); fine.Lash(Looks.Rope, new(-.84f, 1.25f, .10f), new(0, .1f, 1), .018f, .012f, 5);
        // Boards over half of the mouth, with the bucket on them.
        for (int i = 0; i < 3; i++) m.Timber(Looks.Hinoki, new(.12f + i * .195f, .775f, -half - .12f), new(.12f + i * .195f, .775f, half + .12f), .185f, .03f, Vector3.UnitX, new Vector3(.62f, .56f, .50f) * (.85f + .3f * Dice(i + 200)), .002f);
        Things.Put(m, new(.24f, .79f, .09f), .5f, b => Things.Tub(b, .155f, .25f, true, .82f)); Things.Put(m, new(1.45f, .04f, .95f), .2f, b => Things.Tub(b, .33f, .30f, false, .70f)); Things.Put(fine, new(1.30f, .33f, .92f), 2.4f, Things.Ladle); Things.Put(m, new(-1.42f, .03f, .55f), 1.2f, b => Things.Tub(b, .15f, .24f, true));
    }

    // ---------------------------------------------------------------- the cart

    private static void Load(Maker m, Maker fine)
    {
        const float r = .53f, gauge = .62f; var old = new Vector3(.80f, .72f, .62f);
        // A wheel: seven felloes, two spokes in each, and a nave that was turned from one block. Clay sticks to the rim.
        foreach (int s in (int[])[-1, 1])
        {
            float x = s * gauge; int parts = m.Coarse ? 14 : 28; for (int i = 0; i < parts; i++) { float a = i * Tau / parts, b = (i + 1.04f) * Tau / parts; Vector3 P(float t) => new(x, r + (r - .055f) * Sin(t), (r - .055f) * Cos(t)); float mud = Math.Clamp(1.1f - P(a).Y * 1.6f, 0, 1); m.Timber(Looks.Cedar, P(a), P(b), .075f, .11f, Vector3.UnitX, Vector3.Lerp(old * (.72f + .1f * (i / 4 % 2)), new(.50f, .37f, .26f), mud * .8f), .0008f); }
            for (int i = 0; i < 14; i++) { float a = (i + .5f) * Tau / 14; var way = new Vector3(0, Sin(a), Cos(a)); m.Timber(Looks.Hinoki, new Vector3(x + s * .02f, r, 0) + way * .06f, new Vector3(x, r, 0) + way * (r - .10f), .034f, .052f, Vector3.UnitX, old * .72f, .001f); }
            m.Turned(Looks.Hinoki, new(x - s * .11f, r, 0), [new(0, 0), new(.070f, 0), new(.085f, .02f), new(.098f, .08f), new(.098f, .15f), new(.080f, .22f), new(.066f, .25f), new(0, .25f)], old * .62f, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -s * PI / 2)); foreach (float at in (float[])[.03f, .215f]) m.Turned(Looks.Iron, new(x - s * .11f + s * (at - .012f), r, 0), [new(.07f, 0), new(.090f, 0), new(.090f, .024f), new(.07f, .024f)], null, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -s * PI / 2));
        }
        m.Tube(Looks.Hinoki, [new(-gauge - .20f, r, 0), new(gauge + .20f, r, 0)], _ => .034f, old * .6f, 10, null, 0, true); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Iron, [new(s * (gauge + .165f), r - .075f, 0), new(s * (gauge + .165f), r + .075f, 0)], _ => .009f, null, 6, null, 0, true);
        // The bed and its two long shafts lie on the axle and lean forward onto a prop.
        Maker bed = new() { Coarse = m.Coarse }, small = new() { Coarse = m.Coarse };
        foreach (int s in (int[])[-1, 1]) { bed.Timber(Looks.Hinoki, new(s * .38f, 0, -1.22f), new(s * .34f, .02f, 2.38f), .075f, .095f, Vector3.UnitX, old * .85f, .004f, default, .014f); bed.Timber(Looks.Hinoki, new(s * .38f, -.085f, -.16f), new(s * .38f, -.085f, .16f), .085f, .09f, Vector3.UnitX, old * .7f, .002f); }
        for (int i = 0; i < 9; i++) bed.Timber(Looks.Hinoki, new(-.47f, .062f, -1.12f + i * .245f), new(.47f, .062f, -1.12f + i * .245f), i % 4 == 0 ? .11f : .07f, .032f, Vector3.UnitZ, old * (.75f + .3f * Dice(i + 300)), .002f);
        bed.Tube(Looks.Hinoki, [new(-.46f, .02f, 2.28f), new(.46f, .02f, 2.28f)], _ => .025f, old * 1.05f, 10, null, 0, true); foreach (int s in (int[])[-1, 1]) small.Lash(Looks.Rope, new(s * .34f, .02f, 2.28f), Vector3.UnitX, .05f, .008f, 4);
        // Rice for the mill: four bales below, two above, and a rope over all.
        for (int i = 0; i < 6; i++) { float z = i < 4 ? -.88f + i * .475f : -.64f + (i - 4) * .475f; Things.Put(bed, new(.03f * (Dice(i + 310) - .5f), i < 4 ? .075f : .465f, z), .07f * (Dice(i + 320) - .5f), Things.Bale); }
        foreach (int s in (int[])[-1, 1]) bed.Cord(Looks.Rope, .011f, new(s * .40f, -.02f, -1.18f), new(s * .27f, .30f, -1.13f), new(s * .24f, .76f, -.83f), new(s * .22f, .955f, -.62f), new(s * .22f, .955f, -.18f), new(s * .24f, .74f, .06f), new(s * .27f, .42f, .66f), new(s * .33f, .20f, .86f), new(s * .39f, -.02f, .98f));
        var lean = Matrix4x4.CreateRotationX(.075f) * Matrix4x4.CreateTranslation(0, r + .165f, 0); m.Join(bed, lean); fine.Join(small, lean);
        m.Timber(Looks.Cedar, new(.02f, -.06f, 1.98f), new(0, .60f, 2.10f), .05f, .05f, Vector3.UnitX, old * .8f, .003f); m.Timber(Looks.Hinoki, new(-.36f, .575f, 2.10f), new(.36f, .575f, 2.10f), .05f, .04f, Vector3.UnitZ, old * .8f, .002f);
        // A stone behind one wheel. What did not fit stands beside it.
        m.Stone(Looks.Field, new(gauge, .05f, -.50f), new(.26f, .20f, .20f), .4f); Things.Put(m, new(1.25f, 0, -.45f), 1.35f, Things.Bale); Things.Put(m, new(1.18f, .02f, .62f), .4f, b => Things.Basket(b, .24f, .30f));
        for (int i = 0; i < 22; i++) { float a = Dice(i + 340) * Tau, d = .17f * Sqrt(Dice(i + 350)); fine.Turned(Looks.Fruit, new(1.18f + d * Cos(a), .245f + .05f * (1 - d / .17f) + .02f * Dice(i + 360), .62f + d * Sin(a)), [new(0, 0), new(.022f, .002f), new(.036f, .016f), new(.038f, .032f), new(.026f, .050f), new(0, .052f)], new Vector3(1, .9f, .8f) * (.8f + .4f * Dice(i + 370)), 12); }
    }

    // ---------------------------------------------------------------- the maple

    /// <summary>A rope of straw as thick as an arm, wound of three, with paper in it. It hangs where the trunk is slimmest.</summary>
    private static void Holy(Maker m)
    {
        var (middle, r) = Broadleaf.All[^1].Girth(1.78f); r -= .02f; Vector3 At(float a) => new(middle.X + Cos(a) * r, 1.78f + .05f * Sin(a * 2 + 1) - .05f * Cos(a), middle.Z + Sin(a) * r);
        for (int k = 0; k < 3; k++) { var line = new Vector3[181]; for (int i = 0; i <= 180; i++) { float a = i * Tau / 180, turn = a * 17 + k * Tau / 3; var o = new Vector3(Cos(a), 0, Sin(a)); float thick = .034f + .016f * Cos(a - PI / 2); line[i] = At(a) + (o * Cos(turn) + Vector3.UnitY * Sin(turn)) * thick; } m.Tube(Looks.Rope, line, t => .036f + .016f * Cos(t * Tau - PI / 2), new(.98f, .93f, .84f), 8); }
        for (int i = 0; i < 6; i++) { float a = (i + .5f) * Tau / 6; Things.Put(m, At(a) + new Vector3(Cos(a) * .07f, -.06f, Sin(a) * .07f), PI / 2 - a, b => Things.Strip(b, .42f)); for (int k = 0; k < 9; k++) { float c = a + .20f + .012f * k; var top = At(c) + new Vector3(Cos(c), 0, Sin(c)) * .04f; m.Stalk(Looks.Straw, top, top + new Vector3(Cos(c) * .02f, -.30f - .06f * Dice(i * 9 + k), Sin(c) * .02f), .006f, new(.62f, .56f, .46f)); } }
    }
}
