using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Hounds;

/// <summary>
/// The things that lie on the trail of a beast. Each says something about it to whoever looks closely,
/// and the prints around it, see <see cref="Marks"/>, say the rest.
/// </summary>
internal static class Finds
{
    private static readonly ConditionalWeakTable<Sign, Batch[]> Known = [];

    public static void Draw(Canvas canvas, Sign sign)
    {
        if (!canvas.Sees(sign.At + new Vector3(0, 1, 0), 4, 60)) return;
        foreach (var batch in Known.GetValue(sign, s => Make(s.Look, s.At) is { } mesh ? [new(mesh, [new(Matrix4x4.CreateTranslation(s.At), Vector4.One)]) { Id = "find" }] : [])) canvas.Scene.Batches.Add(batch);
    }

    private static readonly string[] All = ["branch", "stones", "jar", "camp", "Hihi0", "Hihi1", "Hihi2", "Hihi3", "Satori0", "Satori2", "Satori3", "Sarugami0", "Sarugami1", "Sarugami2"];
    public static void Shows() { foreach (string look in All) { Mesh? mesh = null; Show.Add("find-" + look, c => c.Scene.Batches.Add(new(mesh ??= Make(look, null)!, [new(Matrix4x4.Identity, Vector4.One)]))); } }

    private static Vector3 V(float x, float y, float z) => new(x, y, z);

    /// <param name="at">Where it lies. Its foot follows the land there, or a flat table without a place.</param>
    private static Mesh? Make(string look, Vector3? at)
    {
        var c = new Craft();
        if (at is { } p) c.Bend = q => q with { Y = q.Y + Ground.Height(p.X + q.X, p.Z + q.Z) - p.Y };
        switch (look)
        {
            case "branch": Branch(c); break; case "stones": Stones(c); break; case "jar": Jar(c); break; case "camp": Camp(c); break;
            case "Hihi0": Doll(c); break; case "Hihi1": Bitten(c); break; case "Hihi2": Hat(c); break; case "Hihi3": Mask(c); break;
            case "Satori0": Snares(c); break; case "Satori2": Pit(c); break; case "Satori3": Pine(c); break;
            case "Sarugami0": Offering(c); break; case "Sarugami1": Grave(c); break; case "Sarugami2": Combs(c); break;
            default: return null;
        }
        return c.Done();
    }

    /// <summary>A trunk with bark. <paramref name="scar"/> tells for an angle and a height how deep it is opened, up to 1.</summary>
    private static void Trunk(Craft c, Vector3 foot, float high, float thick, Func<float, float, float>? scar = null, int rows = 60, int wide = 64)
    {
        for (int part = 0; part < 2; part++)
        {
            // The bark, and the bare wood that lies under it where it is torn.
            bool wood = part == 1; if (wood && scar == null) break;
            c.Net(wide, rows, true, (u, v) =>
            {
                float y = v * high, a = u * Tau, r = thick * (1 - .35f * v) * (1 + .75f * Exp(-y * 4.5f) * (.55f + .45f * Sin(a * 5 + 1))) + .012f * (Grain.Cloud(V(Cos(a) * 5, y * 1.6f, Sin(a) * 5)) - .5f), open = scar?.Invoke(u, y) ?? 0;
                r += wood ? -.022f - .016f * Max(0, open - 1) : -.050f * Grain.Smooth(.35f, .65f, open); var (s, k) = SinCos(a); return foot + V(k * r, y, s * r);
            }, (u, v) => wood ? new((int)Stuff.Wood / 20f, .95f, .3f, 1 - .30f * Max(0, (scar?.Invoke(u, v * high) ?? 0) - 1)) : new((int)Stuff.Bark / 20f, .5f, .7f, 1), (u, v) => new(u * Tau * thick, v * high), true);
        }
    }

    // ---- The way of the wounded beast

    private static void Branch(Craft c)
    {
        Trunk(c, V(-.9f, 0, .1f), 6, .17f); var root = V(-.80f, 2.95f, .1f);
        // The bough broke off and hangs by its bark. Fresh splinters are paler than the rest.
        c.Stalk(Stuff.Bark, [V(-.84f, 3.0f, .1f), V(-.62f, 2.98f, .10f), V(-.42f, 2.86f, .11f)], .085f, .074f, 12);
        for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = .062f * Sqrt((i + .5f) / 26); var o = V(-.42f, 2.86f + r * Sin(a), .11f + r * Cos(a)); float l = .07f + .17f * Craft.Roll(i, 1); c.Stalk(Stuff.Wood, o - V(.04f, 0, 0), o + V(l, -l * .5f + .05f * (Craft.Roll(i, 2) - .5f), .05f * (Craft.Roll(i, 3) - .5f)), .0085f, .0012f, 4, .95f); }
        c.Stalk(Stuff.Bark, [V(-.40f, 2.80f, .11f), V(-.28f, 2.62f, .13f), V(-.20f, 2.48f, .16f)], .030f, .022f, 6); c.Stalk(Stuff.Bark, [V(-.24f, 2.60f, .15f), V(.25f, 1.75f, .22f), V(.85f, .75f, .36f), V(1.35f, .06f, .5f)], .076f, .030f, 12);
        for (int i = 0; i < 34; i++) { float a = i * 2.4f, r = .066f * Sqrt((i + .5f) / 34); var o = V(-.24f, 2.60f + r * Sin(a) * .5f, .15f + r * Cos(a)); c.Stalk(Stuff.Wood, o, o + V(-.05f, .09f + .10f * Craft.Roll(i, 5), .04f * (Craft.Roll(i, 6) - .5f)), .008f, .001f, 4, .95f); }
        for (int i = 0; i < 9; i++) { float t = .3f + .075f * i; var o = Vector3.Lerp(V(-.24f, 2.6f, .15f), V(1.35f, .1f, .5f), t); float s = i % 2 == 0 ? 1 : -1; var tip = o + V(.28f, .10f - .25f * t, s * (.40f - .2f * t)); c.Stalk(Stuff.Bark, [o, Vector3.Lerp(o, tip, .5f) + V(0, .05f, 0), tip], .016f, .005f, 5); for (int k = 0; k < 9; k++) { var q = Vector3.Lerp(o, tip, .35f + .075f * k); c.Leaf(Stuff.Leaf, q, V(Craft.Roll(i * 9 + k, 1) - .3f, -.7f, s * Craft.Roll(i * 9 + k, 2)), V(0, .3f, 1), .022f, .065f, .5f, Craft.Roll(i * 9 + k, 3)); } }
        for (int i = 0; i < 40; i++) c.Leaf(Stuff.Leaf, V(.5f + 1.3f * (Craft.Roll(i, 11) - .4f), .012f, .3f + 1.4f * (Craft.Roll(i, 12) - .5f)), V(Craft.Roll(i, 13) - .5f, .1f, Craft.Roll(i, 14) - .5f), Vector3.UnitY, .022f, .060f, 1.2f, Craft.Roll(i, 15));
    }

    private static void Stones(Craft c)
    {
        // Seven stones on the bank, wet where something large waded out of the water between them.
        for (int i = 0; i < 7; i++)
        {
            float size = .15f + .15f * Craft.Roll(i, 1); var clay = new Clay().Egg(0, V(0, .3f * size, 0), V(1.15f, .62f, .9f) * size, .06f).Egg(0, V(.35f * size, .35f * size, .2f * size), V(.7f, .5f, .7f) * size, .1f).Egg(0, V(-.4f * size, .2f * size, -.25f * size), V(.6f, .45f, .65f) * size, .08f);
            c.Place = Matrix4x4.CreateRotationY(i * 1.9f) * Matrix4x4.CreateTranslation(-1.7f + i * .58f, -.07f, .5f * (i % 2) + .3f * Craft.Roll(i, 2)); bool wet = i is 2 or 3 or 5; c.Carve(clay, .018f, (q, n) => (Stuff.Stone, wet ? Grain.Smooth(-.1f, .25f, q.Y / size + n.Z * .3f) : .05f, 1));
        }
        c.Place = Matrix4x4.Identity;
    }

    private static void Jar(Craft c)
    {
        // A tray of cedar on four feet, the full jar with a cord around its neck, and two cups turned over.
        for (int i = 0; i < 5; i++) c.Net(1, 1, false, (u, v) => V(-.30f + i * .121f + u * .117f, .105f, .26f - v * .52f), (_, _) => new((int)Stuff.Wood / 20f, .55f, i * .19f, 1), (u, v) => new(u * .117f + i, v * .52f), false, true);
        void Bar(Vector3 a, Vector3 b, float w, float h) { var clay = new Clay().Rod(0, a, b, h, h, w / h, .004f); c.Carve(clay, .006f, (_, _) => (Stuff.Wood, .5f, 1)); }
        Bar(V(-.31f, .115f, -.26f), V(.31f, .115f, -.26f), .012f, .014f); Bar(V(-.31f, .115f, .26f), V(.31f, .115f, .26f), .012f, .014f); Bar(V(-.31f, .115f, -.26f), V(-.31f, .115f, .26f), .012f, .014f); Bar(V(.31f, .115f, -.26f), V(.31f, .115f, .26f), .012f, .014f);
        for (int i = 0; i < 4; i++) c.Stalk(Stuff.Wood, V(i % 2 == 0 ? -.27f : .27f, -.02f, i < 2 ? -.22f : .22f), V(i % 2 == 0 ? -.27f : .27f, .10f, i < 2 ? -.22f : .22f), .017f, .017f, 8, .4f);
        c.Place = Matrix4x4.CreateTranslation(-.03f, .108f, 0);
        c.Turn(Stuff.Clay, [new(0, 0), new(.002f, .092f), new(.02f, .108f), new(.09f, .142f), new(.17f, .152f), new(.24f, .132f), new(.29f, .084f), new(.33f, .046f), new(.375f, .036f), new(.405f, .040f), new(.425f, .056f), new(.432f, .058f), new(.430f, .050f), new(.40f, .031f)], y => Math.Clamp((y - .11f) * 6 + .3f, 0, 1), 56);
        var ring = new Vector3[17]; for (int k = 0; k < 17; k++) { var (s, q) = SinCos(k / 16f * Tau); ring[k] = V(q * .045f, .335f + .004f * Sin(k * 2.1f), s * .045f); } c.Rope(ring, .009f, .9f); c.Rope([V(0, .335f, .048f), V(.02f, .28f, .098f), V(.03f, .235f, .137f)], .007f, .9f);
        c.Leaf(Stuff.Paper, V(.032f, .235f, .146f), V(.1f, -1, .18f), V(0, .1f, 1), .020f, .085f, .3f, 1, false);
        c.Turn(Stuff.Paper, [new(.425f, 0), new(.436f, .054f), new(.428f, .063f), new(.405f, .056f)], _ => .8f, 24, .05f);
        for (int i = 0; i < 2; i++) { c.Place = Matrix4x4.CreateRotationX(i == 0 ? PI : .2f) * Matrix4x4.CreateTranslation(.20f, i == 0 ? .147f : .112f, -.10f + .19f * i); c.Turn(Stuff.Clay, [new(0, 0), new(.001f, .018f), new(.008f, .020f), new(.022f, .036f), new(.036f, .040f), new(.036f, .036f), new(.012f, .018f), new(.010f, 0)], _ => .9f, 28); }
        c.Place = Matrix4x4.Identity;
    }

    private static void Camp(Craft c)
    {
        // Strips of paper on a line between two sticks, a brush in its dish, and two coils of rope with bells.
        var o = V(-.45f, 0, -.35f); c.Stalk(Stuff.Wood, o + V(-.45f, -.1f, 0), o + V(-.42f, .85f, 0), .014f, .010f, 6, .3f); c.Stalk(Stuff.Wood, o + V(.45f, -.1f, .05f), o + V(.43f, .80f, .05f), .014f, .010f, 6, .3f);
        c.Rope([o + V(-.42f, .82f, 0), o + V(0, .72f, .02f), o + V(.43f, .77f, .05f)], .004f, .7f);
        for (int i = 0; i < 5; i++) { var top = o + V(-.30f + i * .15f, .745f - .022f * Sin(i / 4f * PI), .02f); c.Leaf(Stuff.Paper, top, V(.06f * (Craft.Roll(i, 1) - .5f), -1, .12f * (Craft.Roll(i, 2) - .5f)), V(0, .1f, 1), .033f, .27f, .02f, Craft.Roll(i, 3), false);
            // Three signs one under the other, each of two level strokes, one down and two that sweep out.
            for (int k = 0; k < 3; k++) for (int side = -1; side < 2; side += 2) { var m = top + V(0, -.045f - k * .078f, .007f * side); float r = Craft.Roll(i * 4 + k, 4); void Stroke(float x0, float y0, float x1, float y1) => c.Leaf(Stuff.Ink, m + V(x0, y0, 0), V(x1 - x0, y1 - y0, 0), V(0, 0, 1), .0030f, Vector2.Distance(new(x0, y0), new(x1, y1)), 0, 0); Stroke(-.018f, .012f, .019f, .015f); Stroke(-.021f, -.002f - .008f * r, .022f, .001f - .008f * r); Stroke(.001f, .026f, -.001f, -.026f); Stroke(-.003f, -.006f, -.022f, -.028f); if (r > .3f) Stroke(.003f, -.006f, .024f, -.027f); if (r > .6f) Stroke(-.020f, .024f, -.012f, .016f); } }
        c.Place = Matrix4x4.CreateTranslation(.30f, .012f, .15f); c.Turn(Stuff.Clay, [new(0, 0), new(.001f, .040f), new(.016f, .056f), new(.018f, .051f), new(.006f, .036f), new(.005f, 0)], _ => .9f, 28); c.Place = Matrix4x4.Identity;
        c.Stalk(Stuff.Wood, V(.18f, .035f, .20f), V(.33f, .040f, .13f), .0045f, .0045f, 6, .9f); c.Stalk(Stuff.Ink, V(.33f, .040f, .13f), V(.365f, .030f, .114f), .0055f, .0008f, 6);
        for (int k = 0; k < 2; k++)
        {
            var coil = new Vector3[42]; for (int i = 0; i < 42; i++) { var (s, q) = SinCos(i * .47f); float r = .13f + .012f * Sin(i * 1.7f); coil[i] = V(.05f + k * .42f + q * r, .02f + i * .0018f, .62f + s * r); } c.Rope(coil, .013f, .5f);
            for (int b = 0; b < 3; b++) { c.Place = Matrix4x4.CreateRotationZ(1.2f + b) * Matrix4x4.CreateTranslation(.05f + k * .42f + .15f * Cos(b * 2.1f), .05f, .62f + .15f * Sin(b * 2.1f)); c.Carve(new Clay().Egg(0, default, V(.020f, .021f, .020f), .004f).Egg(0, V(0, .021f, 0), V(.006f, .008f, .003f), .004f).Cut(V(-.03f, -.012f, 0), V(.03f, -.012f, 0), .0022f, .0022f, .002f).Cut(V(0, -.012f, -.03f), V(0, -.012f, .03f), .0022f, .0022f, .002f), .0022f, (_, n) => (Stuff.Bronze, .8f, 1)); } c.Place = Matrix4x4.Identity;
        }
    }

    // ---- The laughing one

    private static void Doll(Craft c)
    {
        // A stake, a sheaf for the body, one for the arms, a round head, and charcoal for its eyes and its wide mouth.
        c.Stalk(Stuff.Bark, [V(.02f, -.2f, -.02f), V(0, .6f, -.01f), V(.01f, 1.28f, 0)], .026f, .020f, 8);
        c.Sheaf(V(0, .86f, 0), V(0, 1.44f, 0), .115f, 230, t => .62f + .95f * Pow(Abs(t - .52f) * 1.75f, 1.6f)); c.Sheaf(V(-.42f, 1.30f, .01f), V(.42f, 1.33f, .01f), .046f, 90, t => .75f + 1.1f * Pow(Abs(t - .5f) * 2, 6));
        void Tie(Vector3 at, float r, Vector3 axis, float thick) { var x = Vector3.Normalize(Vector3.Cross(axis, V(.1f, .2f, 1))); var y = Vector3.Cross(axis, x); for (int turn = 0; turn < 3; turn++) { var ring = new Vector3[15]; for (int k = 0; k < 15; k++) { var (s, q) = SinCos(k / 14f * Tau); ring[k] = at + axis * ((turn - 1) * thick * 1.6f + .004f * Sin(k * 1.3f + turn)) + (x * q + y * s) * r; } c.Rope(ring, thick, .3f); } }
        Tie(V(0, 1.16f, 0), .082f, Vector3.UnitY, .0085f); Tie(V(0, 1.415f, 0), .072f, Vector3.UnitY, .0085f); Tie(V(-.33f, 1.303f, .01f), .040f, Vector3.UnitX, .006f); Tie(V(.33f, 1.327f, .01f), .040f, Vector3.UnitX, .006f);
        // The head is straw bent over, with a cloth of paper drawn over the front.
        c.Turn(Stuff.Hair, [new(1.40f, .04f), new(1.48f, .085f), new(1.56f, .100f), new(1.62f, .080f), new(1.67f, .01f)], null, 16);
        for (int i = 0; i < 300; i++) { float a = i * 2.39996f; var (s, q) = SinCos(a); float r = .115f * (.86f + .2f * Craft.Roll(i, 1)); c.Stalk(Stuff.Straw, [V(q * .05f, 1.40f, s * .05f), V(q * r * .9f, 1.49f, s * r * .9f), V(q * r, 1.56f, s * r), V(q * r * .72f, 1.645f, s * r * .72f), V(q * .012f, 1.685f + .02f * Craft.Roll(i, 2), s * .012f)], .0024f, .0020f, 3, .5f + .4f * Craft.Roll(i, 3), 2); }
        var face = V(0, 1.555f, 0); Vector3 On(float x, float y, float r) { var d = Vector3.Normalize(V(x, y, .115f)); return face + d * r; }
        c.Net(14, 14, false, (u, v) => { float x = (u * 2 - 1), y = (v * 2 - 1), k = Sqrt(Max(0, 1 - y * y * .55f)); return On(x * .088f * k, y * .100f * Sqrt(Max(0, 1 - x * x * .45f)), .132f + .0025f * Sin(x * 9 + y * 5) + .002f * Sin(y * 17)); }, (_, _) => new((int)Stuff.Paper / 20f, .6f, .2f, 1), (u, v) => new(u * .18f, v * .2f), both: true);
        void Coal(Vector2[] way, float w) => c.Stalk(Stuff.Ink, [.. way.Select(q => On(q.X, q.Y, .1335f))], w, w * .6f, 6, 1, 4);
        for (int s = -1; s < 2; s += 2) { Coal([new(.018f * s, .020f), new(.036f * s, .036f), new(.058f * s, .022f)], .0062f); Coal([new(.014f * s, .054f), new(.040f * s, .066f), new(.066f * s, .052f)], .0045f); }
        Coal([new(-.062f, -.022f), new(-.036f, -.054f), new(0, -.064f), new(.036f, -.054f), new(.062f, -.022f)], .0072f); Coal([new(-.060f, -.022f), new(0, -.030f), new(.060f, -.022f)], .0048f); for (int i = -2; i < 3; i++) Coal([new(i * .019f, -.028f), new(i * .018f, -.056f + .002f * i * i)], .0028f);
    }

    private static void Bitten(Craft c)
    {
        // Two half rings of teeth, higher than a head, and the bark between them torn away. It pulled down.
        float Scar(float u, float y)
        {
            // The south side, metres around. Every tooth went in deep and tore down; the eye teeth went deepest.
            float a = (u - .25f) * Tau * .30f, open = .34f * Grain.Cloud(V(a * 45, y * 9, 2));
            for (int bow = 0; bow < 2; bow++) for (int i = -4; i < 5; i++)
            {
                bool fang = Abs(i) == 3; float at = i * .046f + .008f * (Craft.Roll(i + 9 + bow * 20, 1) - .5f), top = bow == 0 ? 2.42f - at * at * 2.4f : 1.84f + at * at * 2.0f, length = (bow == 0 ? .20f : .09f) * (fang ? 1.7f : .75f + .6f * Craft.Roll(i + 9 + bow * 20, 2)), t = (top - y) / length;
                if (t is < 0 or > 1) continue; float wide = (fang ? .021f : .015f) * Pow(1 - t, .6f) * Grain.Smooth(0, .12f, t) + .002f, off = Abs(a - at * (1 - .12f * t)) / wide; if (off < 1.5f) open = Max(open, (1.5f - off) * (fang ? 1.8f : 1.5f));
            }
            // Between the two rows a flap of bark came off with it.
            float torn = 1 - Sqrt((a + .035f) * (a + .035f) / .0052f + (y - 2.02f) * (y - 2.02f) / .009f); return Max(open, .5f + 1.0f * torn + .9f * (Grain.Cloud(V(a * 60, y * 11, 7)) - .5f));
        }
        Trunk(c, default, 6.5f, .32f, Scar, 420, 220);
        // Spit has run down from it and dried in threads.
        for (int i = 0; i < 9; i++) { float x = -.13f + .032f * i, l = .15f + .4f * Craft.Roll(i, 1); c.Stalk(Stuff.Clay, [V(x, 2.16f, .292f), V(x + .004f, 2.16f - l * .5f, .299f), V(x, 2.16f - l, .303f)], .0030f, .0042f, 5, .95f); }
        for (int i = 0; i < 26; i++) c.Leaf(Stuff.Bark, V(.9f * (Craft.Roll(i, 2) - .5f), .012f, .42f + .5f * Craft.Roll(i, 3)), V(Craft.Roll(i, 4) - .5f, .08f, Craft.Roll(i, 5) - .5f), Vector3.UnitY, .018f, .075f, .8f, .4f, false);
    }

    private static void Hat(Craft c)
    {
        // Sedge sewn in rings on ribs of bamboo. The rim is torn on one side, where a foot came down.
        c.Place = Matrix4x4.CreateRotationX(.10f) * Matrix4x4.CreateTranslation(0, .015f, 0);
        float Rim(float u) => 1 - .30f * Exp(-Pow((u - .62f) * 13, 2)) - .02f * Grain.Cloud(V(u * 30, 0, 0));
        for (int side = 0; side < 2; side++) c.Net(120, 44, true, (u, v) => { var (s, q) = SinCos(u * Tau); float r = v * .33f * Rim(u), dent = .05f * Exp(-Pow((u - .62f) * 9, 2)) * v; return V(q * r, .185f * (1 - v * .94f) - dent + .0022f * Abs(Sin(v * 44 * PI / 2)) + .0014f * Sin(u * 240 * PI) - side * .004f, s * r); }, (u, v) => new((int)Stuff.Straw / 20f, .55f + .3f * Grain.Cloud(V(u * 14, v * 3, 1)), .4f, .55f + .45f * Abs(Sin(v * 44 * PI / 2))), (u, v) => new(v * .33f, u * 2), side == 0);
        for (int i = 0; i < 12; i++) { var (s, q) = SinCos(i * Tau / 12 + .1f); c.Stalk(Stuff.Wood, V(q * .02f, .185f, s * .02f), V(q * .315f * Rim((i * Tau / 12 + .1f) / Tau), .018f, s * .315f * Rim((i * Tau / 12 + .1f) / Tau)), .0035f, .0030f, 5, .8f); }
        for (int i = 0; i < 40; i++) { float a = (.60f + .06f * (Craft.Roll(i, 1) - .5f) * 2) * Tau; var (s, q) = SinCos(a); c.Stalk(Stuff.Straw, V(q * .23f, .035f, s * .23f), V(q * (.27f + .07f * Craft.Roll(i, 2)), .012f + .05f * Craft.Roll(i, 3), s * (.27f + .07f * Craft.Roll(i, 2)) + .03f * (Craft.Roll(i, 4) - .5f)), .0016f, .0010f, 3, .8f); }
        c.Rope([V(.12f, .10f, .06f), V(.22f, .015f, .22f), V(.36f, .004f, .30f), V(.46f, .004f, .22f)], .006f, .8f); c.Place = Matrix4x4.Identity;
    }

    private static void Mask(Craft c)
    {
        // It hangs on a stake by its cord: an old face that laughs, with crescents for eyes and a mouth that somebody has licked clean.
        c.Stalk(Stuff.Bark, [V(0, -.2f, -.04f), V(.01f, .8f, -.04f), V(0, 1.86f, -.045f)], .032f, .024f, 9);
        var clay = new Clay().Egg(0, V(0, 0, -.045f), V(.100f, .140f, .085f), .02f).Egg(0, V(0, .055f, -.010f), V(.075f, .055f, .045f), .03f).Egg(0, V(0, -.095f, .006f), V(.038f, .034f, .034f), .03f).Rod(0, V(0, .035f, .040f), V(0, -.020f, .066f), .011f, .017f, 1.1f, .018f);
        for (int s = -1; s < 2; s += 2)
            clay.Egg(0, V(.058f * s, -.018f, .018f), V(.032f, .030f, .028f), .022f).Rod(0, V(.018f * s, .062f, .044f), V(.066f * s, .066f, .018f), .009f, .006f, 1, .014f).Egg(0, V(.014f * s, -.022f, .058f), V(.010f, .009f, .010f), .008f).Rod(0, V(.026f * s, -.030f, .046f), V(.056f * s, -.078f, .016f), .007f, .005f, 1, .010f)
                .Cut(V(.019f * s, .016f, .044f), V(.038f * s, .029f, .040f), .0040f, .0062f, .003f).Cut(V(.038f * s, .029f, .040f), V(.062f * s, .015f, .026f), .0062f, .0034f, .003f).Cut(V(.024f * s, .090f, .055f), V(.070f * s, .098f, .025f), .0016f, .0014f, .006f).Cut(V(.004f * s, .108f, .060f), V(.055f * s, .114f, .025f), .0014f, .0012f, .006f);
        for (int i = 0; i < 8; i++) { float a = -1 + i / 7f * 2, b = -1 + (i + 1) / 7f * 2; if (i < 7) clay.Cut(V(a * .047f, -.066f + .030f * a * a, .075f - .032f * a * a), V(b * .047f, -.066f + .030f * b * b, .075f - .032f * b * b), .0105f * (1.1f - a * a * .7f), .0105f * (1.1f - b * b * .7f), .005f); }
        c.Place = Matrix4x4.CreateScale(1.25f) * Matrix4x4.CreateRotationZ(.10f) * Matrix4x4.CreateTranslation(0, 1.62f, .045f);
        c.Carve(clay, .0025f, (q, n) =>
        {
            float x = Abs(q.X), lip = Abs(q.Y - (-.066f + .030f * x * x / .0022f)) - .0125f; if (x < .054f && q.Z > .012f && lip < .0055f) return (Stuff.Lacquer, .95f, lip < -.006f ? .2f : 1);
            float bow = q.Y - (.029f - 28 * (x - .039f) * (x - .039f)); if (Abs(bow) < .0058f && x is > .018f and < .063f && q.Z > 0) return (Stuff.Black, 1, .4f);
            return (Vector2.Distance(new(x, q.Y * 1.8f), new(.042f, .150f)) < .017f && q.Z > 0 ? Stuff.Ink : Stuff.Mask, .7f, q.Z < -.04f ? .5f : 1);
        });
        // Teeth that shine, and a beard of horse hair.
        for (int i = -3; i < 4; i++) c.Net(5, 4, false, (u, v) => V(i * .0095f + (u - .5f) * .0086f, -.0565f + i * i * .0010f - v * .0095f, .052f - i * i * .0011f + .0025f * Sin(u * PI)), (_, _) => new((int)Stuff.Mask / 20f, 1, .6f, 1), (u, v) => new(u * .01f, v * .01f), true, true);
        for (int i = 0; i < 90; i++) { float a = (Craft.Roll(i, 1) - .5f) * .030f, l = .05f + .05f * Craft.Roll(i, 2); c.Stalk(Stuff.Paper, [V(a, -.122f, .026f + .010f * Craft.Roll(i, 3)), V(a * 1.4f, -.122f - l * .5f, .040f), V(a * 1.7f + .01f * (Craft.Roll(i, 4) - .5f), -.122f - l, .034f)], .0007f, .0003f, 3, .8f, 2); }
        c.Place = Matrix4x4.Identity; c.Rope([V(-.125f, 1.63f, .0f), V(-.06f, 1.76f, -.03f), V(0, 1.80f, -.075f), V(.06f, 1.77f, -.03f), V(.12f, 1.655f, 0)], .006f, .3f, what: Stuff.Rope);
    }

    // ---- The one who hears thoughts

    private static void Snares(Craft c)
    {
        for (int i = 0; i < 5; i++)
        {
            // A bent sapling, its cord with a noose, and two pegs that hold the trigger.
            float x = -1.6f + .8f * i, z = .10f * Sin(i * 2.3f); var top = V(x + .32f, .52f + .04f * Craft.Roll(i, 1), z);
            c.Stalk(Stuff.Bark, [V(x - .12f, -.1f, z), V(x - .08f, .38f, z), V(x + .08f, .60f, z), top], .017f, .006f, 7); for (int k = 0; k < 5; k++) c.Leaf(Stuff.Leaf, Vector3.Lerp(V(x - .02f, .54f, z), top, k / 5f), V(.4f, .5f - k * .2f, (k % 2 - .5f) * 2), Vector3.UnitY, .018f, .055f, .4f, .4f);
            c.Rope([top, V(x + .325f, .36f, z), V(x + .33f, .155f, z)], .0035f, .8f); var loop = new Vector3[13]; for (int k = 0; k < 13; k++) { var (s, q) = SinCos(k / 12f * Tau + PI / 2); loop[k] = V(x + .33f + .012f * Sin(k * .9f), .085f + s * .072f, z + q * .072f); } c.Rope(loop, .003f, .8f);
            for (int s = -1; s < 2; s += 2) { c.Stalk(Stuff.Wood, V(x + .33f, -.05f, z + .10f * s), V(x + .33f, .17f, z + .10f * s), .008f, .007f, 6, .9f); } c.Stalk(Stuff.Wood, V(x + .33f, .155f, z - .115f), V(x + .33f, .160f, z + .115f), .006f, .006f, 6, .9f);
            for (int k = 0; k < 5; k++) c.Turn2(V(x + .33f + .03f * (Craft.Roll(i * 5 + k, 2) - .5f), .006f, z + .05f * (Craft.Roll(i * 5 + k, 3) - .5f)), .008f);
        }
    }
    /// <summary>A chestnut or a grain for bait.</summary>
    private static void Turn2(this Craft c, Vector3 at, float r) { var was = c.Place; c.Place = Matrix4x4.CreateTranslation(at) * was; c.Turn(Stuff.Black, [new(-r * .6f, 0), new(-r * .3f, r), new(r * .3f, r * .9f), new(r, 0)], null, 8); c.Place = was; }

    private static void Pit(Craft c)
    {
        // Leaves on a lattice of thin poles. A corner has sunk in, and under it there is nothing.
        c.Net(24, 5, true, (u, v) => { var (s, q) = SinCos(u * Tau); float r = .78f * (1 + .06f * Sin(u * 19)) * (1 - v); return V(q * r, .010f, s * r); }, (_, _) => new((int)Stuff.Ink / 20f, 0, .1f, .2f), (u, v) => new(u, v), true);
        for (int i = 0; i < 13; i++) { float o = -.78f + i * .13f + .03f * (Craft.Roll(i, 1) - .5f), l = Sqrt(Max(.05f, .88f * .88f - o * o)); c.Stalk(Stuff.Bark, [V(-l - .1f, .022f, o), V(0, .012f, o + .02f), V(l + .1f, .022f, o + .04f * (Craft.Roll(i, 2) - .5f))], .009f, .007f, 5); c.Stalk(Stuff.Bark, [V(o, .036f, -l - .1f), V(o + .02f, .026f, 0), V(o + .03f * (Craft.Roll(i, 3) - .5f), .036f, l + .1f)], .008f, .006f, 5); }
        for (int i = 0; i < 620; i++) { float a = i * 2.39996f, r = .98f * Sqrt((i + .5f) / 620); var (s, q) = SinCos(a); var p = V(q * r, .040f + .025f * Craft.Roll(i, 1), s * r); if (Vector3.Distance(p, V(.42f, .05f, .34f)) < .20f + .05f * Craft.Roll(i, 5)) continue; c.Leaf(Stuff.Leaf, p, V(Craft.Roll(i, 2) - .5f, .22f * (Craft.Roll(i, 3) - .5f), Craft.Roll(i, 4) - .5f), Vector3.UnitY, .030f, .085f, .7f * Craft.Roll(i, 6), Craft.Roll(i, 7)); }
    }

    private static void Pine(Craft c)
    {
        // One half of the cone still holds together. The rest is trodden flat, with long dark hairs stuck in the resin.
        c.Place = Matrix4x4.CreateRotationZ(1.35f) * Matrix4x4.CreateRotationY(.7f) * Matrix4x4.CreateTranslation(-.02f, .035f, 0);
        for (int i = 0; i < 74; i++) { float t = i / 74f, a = i * 2.39996f, r = .040f * Pow(Sin(PI * (.12f + .84f * t)), .8f); if (t > .45f && Cos(a) > .1f) continue; var (s, q) = SinCos(a); c.Leaf(Stuff.Cone, V(q * r * .3f, -.05f + t * .105f, s * r * .3f), V(q, .55f, s), V(-q, 1.2f, -s), .0125f, .022f + r * .55f, .9f, .3f + .6f * Craft.Roll(i, 1)); }
        c.Stalk(Stuff.Cone, V(0, -.06f, 0), V(0, .05f, 0), .009f, .003f, 6); c.Place = Matrix4x4.Identity;
        for (int i = 0; i < 130; i++) { float a = i * 2.39996f, r = .34f * Pow(Craft.Roll(i, 2), .8f); c.Leaf(Stuff.Cone, V(r * Cos(a), .007f + .008f * Craft.Roll(i, 3), r * Sin(a)), V(Craft.Roll(i, 4) - .5f, .15f * Craft.Roll(i, 5), Craft.Roll(i, 6) - .5f), Vector3.UnitY, .008f + .005f * Craft.Roll(i, 7), .016f + .016f * Craft.Roll(i, 8), .9f, Craft.Roll(i, 9)); }
        for (int i = 0; i < 46; i++) { float a = i * 1.7f, r = .20f * Craft.Roll(i, 11); var p = V(r * Cos(a), .012f, r * Sin(a)); var way = V(Craft.Roll(i, 12) - .5f, .10f, Craft.Roll(i, 13) - .5f) * .22f; c.Stalk(Stuff.Hair, [p, p + way * .5f + V(0, .02f * Craft.Roll(i, 14), 0), p + way with { Y = .003f }], .0007f, .0003f, 3, .5f, 3); }
    }

    // ---- The monkey god

    private static void Shide(Craft c, Vector3 at, float size, float turn, bool flat)
    {
        // A strip folded into lightning.
        var was = c.Place; c.Place = (flat ? Matrix4x4.CreateRotationX(-1.5f) : Matrix4x4.Identity) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at) * was;
        for (int k = 0; k < 4; k++) { float x = (k % 2 == 0 ? 0 : .55f) * size, y = -k * .85f * size; c.Net(3, 4, false, (u, v) => V(x + (u - .5f) * size + v * .18f * size, y - v * size, .012f * k * size + .10f * size * Sin(u * 2 + v * 3 + k)), (_, _) => new((int)Stuff.Paper / 20f, 1, .3f, 1), (u, v) => new(u * size, v * size + k), both: true); }
        c.Place = was;
    }

    private static void Offering(Craft c)
    {
        // The rope of a shrine, torn through, and rice for the harvest under a great foot.
        c.Rope([V(-.85f, .045f, .10f), V(-.45f, .050f, -.05f), V(.05f, .052f, .10f), V(.42f, .048f, .32f)], .044f, .85f, 10, Stuff.Straw, 1.35f); c.Rope([V(.60f, .030f, .05f), V(.75f, .040f, -.15f), V(.72f, .038f, -.42f)], .036f, .85f, 10, Stuff.Straw, 1.2f);
        for (int i = 0; i < 60; i++) { bool one = i % 2 == 0; var p = one ? V(.42f, .048f, .32f) : V(.60f, .030f, .05f); var way = one ? V(.10f, 0, .10f) : V(-.10f, 0, .12f); c.Stalk(Stuff.Straw, p + V(.03f * (Craft.Roll(i, 1) - .5f), .05f * (Craft.Roll(i, 2) - .5f), .03f * (Craft.Roll(i, 3) - .5f)) - way * .6f, p + way * (.4f + Craft.Roll(i, 4)) + V(.10f * (Craft.Roll(i, 5) - .5f), .05f * (Craft.Roll(i, 6) - .5f), .10f * (Craft.Roll(i, 7) - .5f)), .0022f, .0012f, 3, .8f); }
        Shide(c, V(-.45f, .035f, .16f), .075f, .4f, true); Shide(c, V(.10f, .035f, .30f), .075f, -.5f, true); Shide(c, V(.78f, .035f, -.10f), .070f, 1.4f, true);
        for (int i = 0; i < 420; i++) { float a = i * 2.39996f, r = .42f * Pow(Craft.Roll(i, 8), .7f); var p = V(.12f + r * Cos(a), .006f, -.38f + r * Sin(a) * .8f); var w = V(Craft.Roll(i, 9) - .5f, .1f * (Craft.Roll(i, 10) - .5f), Craft.Roll(i, 11) - .5f); w = Vector3.Normalize(w) * .0036f; c.Stalk(Stuff.Rice, [p - w, p, p + w], .0016f, .0012f, 4, 1, 2); }
        c.Place = Matrix4x4.CreateRotationZ(2.0f) * Matrix4x4.CreateTranslation(.52f, .055f, -.55f); c.Turn(Stuff.Lacquer, [new(0, 0), new(.001f, .034f), new(.014f, .032f), new(.020f, .050f), new(.055f, .066f), new(.058f, .063f), new(.024f, .045f), new(.022f, 0)], _ => .8f, 36); c.Place = Matrix4x4.Identity;
    }

    private static void Grave(Craft c)
    {
        // A river stone set on end over a heap of small ones. The sign for a dog is cut into it.
        static Clay Heart() => new Clay().Egg(0, V(0, .26f, 0), V(.170f, .330f, .105f), .05f).Egg(0, V(.03f, .10f, .01f), V(.19f, .20f, .12f), .08f).Egg(0, V(-.04f, .42f, -.01f), V(.12f, .16f, .085f), .06f);
        var clay = Heart();
        var whole = Heart(); float Front(float x, float y) { float z = .2f; for (int i = 0; i < 24; i++) z -= whole.Distance(V(x, y, z)) * .8f; return z; }
        void Cut(float x0, float y0, float x1, float y1, float a, float b) { const int parts = 5; for (int i = 0; i < parts; i++) { Vector3 At(float t) { float x = float.Lerp(x0, x1, t), y = float.Lerp(y0, y1, t); return V(x, y, Front(x, y)); } float s = i / (float)parts, e = (i + 1f) / parts; clay.Cut(At(s), At(e), float.Lerp(a, b, s), float.Lerp(a, b, e), .003f); } }
        Cut(-.085f, .345f, .085f, .350f, .0100f, .0085f); Cut(.002f, .435f, -.006f, .335f, .0095f, .0095f); Cut(-.006f, .335f, -.040f, .250f, .0095f, .0080f); Cut(-.040f, .250f, -.092f, .195f, .0080f, .0035f); Cut(.002f, .335f, .040f, .250f, .0070f, .0095f); Cut(.040f, .250f, .098f, .200f, .0095f, .0060f); Cut(.050f, .420f, .074f, .395f, .0075f, .0095f);
        c.Carve(clay, .0052f, (q, n) => (whole.Distance(q) < -.0022f ? Stuff.Ink : Stuff.Stone, .15f, 1));
        for (int i = 0; i < 24; i++) { float a = i * 2.39996f, r = .18f + .26f * Craft.Roll(i, 1); float s = .035f + .045f * Craft.Roll(i, 2); c.Place = Matrix4x4.CreateRotationY(a * 3) * Matrix4x4.CreateTranslation(r * Cos(a), s * .25f, r * Sin(a)); c.Carve(new Clay().Egg(0, default, V(1.2f, .65f, .9f) * s, .02f).Egg(0, V(.3f, .1f, .2f) * s, V(.8f, .6f, .8f) * s, .03f), s * .22f, (_, _) => (Stuff.Stone, .1f, 1)); }
        // Somebody still brings water, and has left his collar.
        c.Place = Matrix4x4.CreateTranslation(.05f, .02f, .33f); c.Turn(Stuff.Clay, [new(0, 0), new(.001f, .040f), new(.012f, .042f), new(.045f, .072f), new(.050f, .068f), new(.018f, .038f), new(.016f, 0)], y => .4f + y * 8, 36); c.Place = Matrix4x4.Identity;
        var ring = new Vector3[21]; for (int k = 0; k < 21; k++) { var (s, q) = SinCos(k / 20f * Tau); ring[k] = V(q * .196f + .012f, .125f + .025f * q - .015f * s, s * .136f + .008f); } c.Rope(ring, .009f, .1f);
    }

    private static void Combs(Craft c)
    {
        // A root that comes out of the ground, and on it seven combs of brides. The oldest has lost its red and most of its teeth.
        c.Stalk(Stuff.Bark, [V(-1.6f, -.16f, .10f), V(-1.0f, .06f, .02f), V(-.3f, .085f, .02f), V(.45f, .080f, .05f), V(1.05f, .05f, .14f), V(1.5f, -.12f, .28f)], .115f, .085f, 18, .5f, 8); c.Stalk(Stuff.Bark, [V(-.5f, .10f, .02f), V(-.7f, .06f, .30f), V(-.95f, -.08f, .55f)], .055f, .030f, 10); c.Stalk(Stuff.Bark, [V(.7f, .11f, .08f), V(.85f, .06f, -.2f), V(1.1f, -.08f, -.45f)], .050f, .028f, 10);
        for (int i = 0; i < 7; i++)
        {
            float x = -.93f + i * .31f, age = (i + 1) / 7f; var stuff = i == 3 ? Stuff.Black : i == 5 ? Stuff.Wood : Stuff.Lacquer; float high = .186f - .045f * Abs(x) * Abs(x);
            c.Place = Matrix4x4.CreateRotationX(-.30f + .1f * Craft.Roll(i, 1)) * Matrix4x4.CreateRotationZ(.16f * (Craft.Roll(i, 2) - .5f)) * Matrix4x4.CreateRotationY(.3f * (Craft.Roll(i, 3) - .5f)) * Matrix4x4.CreateTranslation(x, high + .012f, .085f);
            for (int side = 0; side < 2; side++) c.Net(26, 4, false, (u, v) => { float a = (u * 2 - 1), t = .0045f * (1 - .6f * v) * (side == 0 ? 1 : -1); return V(a * .062f, .026f * Sqrt(Max(0, 1 - a * a * .96f)) * v + .004f, t * (v > .99f ? .15f : 1)); }, (u, v) => new((int)stuff / 20f, age, i * .13f, 1), (u, v) => new(u * .12f, v * .03f), side == 1);
            // A flower of gold on the back of each.
            for (int k = 0; k < 5; k++) { var (s, q) = SinCos(k * Tau / 5); c.Leaf(Stuff.Bronze, V(q * .0015f, .0165f + s * .0015f, .0046f), V(q, s, .12f), V(0, 0, 1), .0030f, .0072f, .1f, .5f + .5f * age); }
            for (int k = 0; k < 23; k++) { if (Craft.Roll(i * 31 + k, 5) > .35f + .75f * age) continue; float a = (k - 11) / 11.5f; c.Stalk(stuff, V(a * .060f, .006f, 0), V(a * .058f, -.038f * (1 - .12f * a * a) * (Craft.Roll(i * 31 + k, 6) > .3f + age ? .5f : 1), 0), .0016f, .0007f, 4, age); }
        }
        c.Place = Matrix4x4.Identity;
    }
}
