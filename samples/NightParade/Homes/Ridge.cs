using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// What pilgrims left on the ridge of a hundred lights, where the first morning begins. The finest view of the island, and a bench that turns its back on it: whoever rested here did not want to see the mountain.
/// Beside it a pole with a hundred bells of which one still has its tongue, and on the other side of the path a cairn that leans toward the town.
/// Points are metres east, up and south of the middle of the place.
/// </summary>
internal static class Ridge
{
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Dice(int k) => Maker.Dice(k, 610);
    private static Vector3 On(float x, float z, float up = 0) => Ground.On(Isle.Of("ridge").At + new Vector3(x, 0, z), up);
    private static Matrix4x4 Put(Vector3 at, float turn) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);

    private static readonly Look Seat = new("cedar", new Wear(.62f, .55f, .22f) { Uneven = .9f, Tint = new(.62f, .61f, .60f, .75f) }), Hand = new("floor", new Wear(.05f, .8f) { Tint = new(1.05f, .92f, .80f, 1) }), Rusty = new("castiron", new Wear(.55f, .35f) { Tint = new(1.25f, .72f, .48f, .9f) }),
        Heap = new("fieldstone", new Wear(.50f, .5f, .62f) { Uneven = 1, Relief = 1.4f }, 1, true), New = new("fieldstone", new Wear(.15f, .2f) { Uneven = .5f, Tint = new(1.12f, 1.10f, 1.05f, 1) }, 1, true), Cut = new("smoked", new Wear(.5f, 0) { Tint = new(.32f, .26f, .20f, .4f) });

    // ---------------------------------------------------------------- the bench

    private static readonly Lazy<Vector3> Rest = new(() => On(-3.9f, 3.4f));
    // It looks east, where one comes from. After the mill somebody has turned it round.
    private const float Away = 1.93f; private static float Turn(ProjectGame w) => w.Fact("hunt.mill") is "killed" or "bound" or "settled" && !Tale.After.Led(w) ? Away + PI - .11f : Away;
    private const float Long = 1.86f, Deep = .235f, Top = .43f, Sitter = -.30f;

    /// <summary>A place on the ground before it, so far along the bench, and where it looks.</summary>
    internal static (Vector3 At, Vector3 Ahead) Before(float x) { var turn = Matrix4x4.CreateRotationY(Away); return (Ground.On(Rest.Value + Vector3.Transform(new Vector3(x, 0, .52f), turn)), Vector3.Transform(Vector3.UnitZ, turn)); }

    /// <summary>The top of the split trunk: hollow where one person has sat, always the same place.</summary>
    private static float Hollow(float x, float z) { float a = (x - Sitter) / .25f, b = (z + .02f) / .17f, f = (x - Sitter) / .30f, g = (z - .235f) / .10f; return .021f * Exp(-a * a - b * b) + .017f * Exp(-f * f - g * g); }

    private static void Bench(Maker m, Maker fine)
    {
        Vector3 Skin(float x, float a, float grow = 1)
        {
            float bow = .014f * Sin(x * 1.7f + 1), s = Sin(a), c = Cos(a), z = c * Deep * (1 + .04f * Maker.Wave(x * 1.6f, 3, 611)), lumps = 1 + .05f * Maker.Wave(x * 2.3f + c * 2, s * 2, 612);
            float y = s > 0 ? .040f * Tanh(7 * s) + (.004f * Maker.Wave(x * 5, z * 16, 613) - Hollow(x, z)) * Min(1, 5 * s) : .150f * s * lumps; return new(x, Top - .040f + y * grow, z * grow + bow);
        }
        // Half a trunk, flat above and round below, with the bark long gone.
        m.Sheet(Seat, (u, v) => Skin((u - .5f) * Long, v * Tau), 60, 56, Vector3.UnitY, (u, v) => new(u * Long, v * 1.05f), (u, v) =>
        {
            float x = (u - .5f) * Long, a = v * Tau, z = Cos(a) * Deep, under = Max(0, -Sin(a)), used = Smooth(-.35f, 0, Sin(a)) * Hollow(x, z) / .021f; return new(Vector3.Lerp(Vector3.One * (1 - .42f * under), new(1.75f, 1.36f, 1.0f), Min(1, used)), 1);
        }, (u, v, n) => { float a = v * Tau; var o = new Vector3(0, Sin(a) * .7f, Cos(a)); return Vector3.Dot(n, o) < 0 ? -n : n; });
        // The ends of the trunk, with rings and a crack from the heart to the bark.
        foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Looks.Damp, (u, v) => { var p = Skin(s * Long / 2, u * Tau, v); float d = (p.Y - Top + .04f) / .15f; return p + new Vector3(s * (.006f * (1 - v * v) - .010f * Exp(-Pow((p.Z + .02f * Sin(d * 5)) / .006f, 2)) * Max(0, -d)), 0, 0); }, 40, 9, new(s, 0, 0), (u, v) => new(.02f * Cos(u * Tau), v * .24f), (u, v) => new(Vector3.One * (.62f + .10f * Sin(v * 60) - .16f * v), 1));
            // It stands on two stones that were found here.
            m.Slab(Looks.Granite, new(s * .60f, .02f, 0), new(.27f, .64f, .37f), .1f * s, new(.86f), 4.5f);
            // Two posts behind, leaning out, with a rail that shoulders have polished.
            var foot = new Vector3(s * .78f, -.25f, -.30f); var head = new Vector3(s * .80f, .92f, -.41f); m.Log(Seat, foot, head, .036f, .029f, new(0, 0, .012f), new(.92f), .07f, 12); fine.Lash(Looks.Rope, Vector3.Lerp(foot, head, .90f), new(.2f * s, .5f, 1), .047f, .0052f, 5);
        }
        m.Timber(Seat, new(-1.02f, .80f, -.372f), new(1.04f, .785f, -.368f), .125f, .030f, new(0, 1, .10f), new(1.02f), .006f, new(0, .012f, 0), .009f);
        // Pilgrims hang up the sandals that carried them so far.
        for (int i = 0; i < 5; i++) { float x = .16f + i * .155f + .04f * Dice(i), y = .70f - .10f * Dice(i + 9); fine.Cord(Looks.Hemp, .0028f, new(x - .02f, y + .02f, -.408f), new(x - .012f, .855f, -.375f), new(x + .012f, .855f, -.362f), new(x + .02f, y + .015f, -.405f)); int k = i; Things.Put(fine, new(x, y - .10f, -.418f), 0, q => { var keep = q.At; q.At = Matrix4x4.CreateRotationZ(PI / 2) * Matrix4x4.CreateRotationY(PI / 2 + .5f * (Dice(k + 30) - .5f)) * Matrix4x4.CreateRotationZ(.3f * (Dice(k + 20) - .5f)) * keep; Sandal(q, .24f); q.At = keep; }); }
        // Very neat, on the lower side of the edge, where only somebody finds it who sits on the ground.
        for (int i = 0; i < 3; i++)
        {
            // The three signs stand in a row and follow the round of the trunk.
            float x = Sitter + .10f + .045f * i, a = -.42f; var p = Skin(x, a); var q = Skin(x, a - .12f); var fall = Vector3.Normalize(q - p) * .040f; Brushed.Write(fine, "五十九"[i].ToString(), p + new Vector3(-.018f, 0, 0) + Vector3.Normalize(new Vector3(0, fall.Z, -fall.Y)) * .0016f, new(.036f, 0, 0), fall, .085f, Cut);
        }
    }
    /// <summary>Under the edge, where the carving is.</summary>
    private static Vector3 Edge(float turn) => Rest.Value + Vector3.Transform(new Vector3(Sitter + .14f, .34f, .23f), Matrix4x4.CreateRotationY(turn));

    // ---------------------------------------------------------------- the pole with a hundred bells

    private static readonly Lazy<Vector3> Mast = new(() => On(-8.2f, 4.6f));
    private static readonly Vector3 Lean = new(.10f, 5.35f, -.16f);
    private static readonly (float Y, float R, int Many)[] Hoops = [(2.42f, .98f, 28), (3.02f, .82f, 24), (3.62f, .66f, 20), (4.18f, .50f, 16), (4.70f, .34f, 12)];
    private const int Tongue = 5;

    private static void Pole(Maker m, Maker fine)
    {
        m.Log(Seat, new(-.01f, -.4f, .02f), Lean, .088f, .046f, new(.05f, 0, .03f), new(.96f), .06f, 16);
        // Hands have polished it where one holds on to look up.
        m.Tube(Hand, [new(.006f, 1.02f, -.010f), new(.012f, 1.22f, -.016f), new(.018f, 1.45f, -.021f)], t => .0845f - .004f * t + .0025f * Sin(PI * t), new(1.05f), 16, null, 0, false);
        m.Turned(Looks.Brass, Lean + new Vector3(0, -.01f, 0), [new(.052f, -.05f), new(.058f, 0), new(.040f, .03f), new(.052f, .075f), new(.030f, .125f), new(0, .15f)], new(.36f, .46f, .38f), 18);
        for (int k = 0; k < 11; k++) { float a = k * 2.4f, r = .19f + .16f * Dice(k + 100), s = .16f + .13f * Dice(k + 120); m.Stone(Heap, new(Cos(a) * r, .02f + (k % 3 == 0 ? .10f : 0), Sin(a) * r), new(s * 1.25f, s * .8f, s), a, .55f, null, 14); }
        foreach (var (y, r, _) in Hoops)
        {
            var middle = Vector3.Lerp(default, Lean, y / Lean.Y); float off = y * 1.7f; int n = Math.Max(20, (int)(r * 44));
            // Split bamboo bent to a ring, and four spokes through the pole.
            m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, n + 1).Select(i => { float a = i * Tau / n; return Rim(middle, r, a); })], _ => .0095f, new(.86f, .80f, .70f), 7, null, 0, false, .05f);
            for (int i = 0; i < 2; i++) { float a = off + i * PI / 2; var d = new Vector3(Cos(a), 0, Sin(a)); m.Bamboo(Looks.Bamboo, Rim(middle, r * 1.05f, a) + new Vector3(0, .018f + i * .022f, 0), Rim(middle, r * 1.05f, a + PI) + new Vector3(0, .018f + i * .022f, 0), .0125f, new(.8f, .75f, .66f), 8); foreach (int s in (int[])[-1, 1]) fine.Lash(Looks.Rope, Rim(middle, r, s < 0 ? a + PI : a) + new Vector3(0, .008f, 0), new(-d.Z, .7f, d.X), .019f, .0032f, 3); }
            fine.Lash(Looks.Rope, middle + new Vector3(0, .03f, 0), Lean, .072f, .0062f, 5);
        }
    }
    private static Vector3 Rim(Vector3 middle, float r, float a) => middle + new Vector3(Cos(a) * r, .022f * Sin(a * 2 + middle.Y * 3) + .012f * Sin(a * 3 + middle.Y), Sin(a) * r * (1 + .05f * Sin(middle.Y * 5)));

    /// <summary>Where each of them hangs, how long its cord is and how large it is.</summary>
    private static readonly (Vector3 At, float Size, float Turn)[] Bells = [.. Hoops.SelectMany((h, k) => Enumerable.Range(0, h.Many).Select(i =>
    {
        int n = k * 40 + i; float a = (i + .55f * (Dice(n + 200) - .5f)) * Tau / h.Many; return (Rim(Vector3.Lerp(default, Lean, h.Y / Lean.Y), h.R, a), .82f + .42f * Dice(n + 400), Dice(n + 600) * Tau);
    }))];

    // One hangs down from the origin: the cord first, then the bell.
    private static Mesh[] Bell(bool rings)
    {
        var m = new Maker(); float y = -.145f; int sides = rings ? 20 : 12; m.Tube(Looks.Hemp, [new(0, .010f, 0), new(.0015f, -.07f, 0), new(0, y + .012f, 0)], _ => .0021f, new(.62f, .56f, .48f), 5);
        m.Tube(rings ? Looks.Brass : Rusty, [new(-.008f, y, 0), new(-.006f, y + .013f, 0), new(.006f, y + .013f, 0), new(.008f, y, 0)], _ => .0026f, null, 5);
        m.Turned(rings ? Looks.Brass : Rusty, new(0, y - .062f, 0), [new(.0355f, .001f), new(.0375f, 0), new(.0385f, .004f), new(.0325f, .016f), new(.0285f, .040f), new(.0215f, .056f), new(.0100f, .062f), new(0, .063f)], rings ? new(1.05f, .92f, .70f) : null, sides); m.Turned(rings ? Looks.Brass : Rusty, new(0, y - .062f, 0), [new(0, .056f), new(.018f, .050f), new(.0255f, .036f), new(.030f, .014f), new(.0355f, .001f)], new(.28f, .22f, .18f), sides);
        if (rings) { m.Tube(Looks.Hemp, [new(0, y - .004f, 0), new(0, y - .070f, 0)], _ => .0014f, null, 5); m.Stone(Looks.Iron, new(0, y - .068f, 0), new(.013f, .017f, .013f), 0, .2f, null, 10); } return m.Done();
    }
    /// <summary>The same as a plain cone without a cord. From some steps away it is as large as a dab of the brush, and its shadow always is.</summary>
    private static Mesh[] Small() { var m = new Maker(); m.Turned(Rusty, new(0, -.207f, 0), [new(.016f, .020f), new(.0375f, .001f), new(.0290f, .040f), new(.0110f, .064f), new(0, .078f)], null, 6); return m.Done(); }
    private static readonly Lazy<Mesh[]> Cones = new(Small), Dumb = new(() => Bell(false)), Living = new(() => Bell(true)), Strip = new(() =>
    {
        // The wind takes hold of a strip of paper, and the paper of the tongue. Somebody ties on a new one each year.
        var m = new Maker(); m.Tube(Looks.Red, [new(0, 0, 0), new(0, -.055f, 0)], _ => .0012f, null, 5); m.Sheet(Looks.Sheet, (u, v) => new((u - .5f) * .044f, -.052f - v * .19f, .010f * Sin(v * 4.4f) + .004f * Sin(u * 5 + v * 3)), 4, 14, Vector3.UnitZ, (u, v) => new(u * .05f, v * .2f), (_, v) => new(1.0f, .96f - .05f * v, .84f, 1)); Brushed.Scrawl(m, new(-.011f, -.068f, .0075f), new(.022f, 0, 0), new(0, -.026f, .0015f), 77, 4, .13f); return m.Done();
    });

    // ---------------------------------------------------------------- the cairn

    private static readonly Lazy<Vector3> Pile = new(() => On(-8.6f, -8.4f));
    // The town lies in the west, and everybody has put a stone on that side.
    private static Vector3 Slide(float y) => new(-.10f * y - .20f * y * y, 0, .02f * y);

    private static void Cairn(Maker m, Maker fine)
    {
        int n = 0; float y = -.08f;
        for (int row = 0; row < 11; row++)
        {
            float t = row / 10f, r = .60f * Pow(1 - t, .62f) + .02f, high = float.Lerp(.17f, .085f, t); int around = Math.Max(1, (int)(Tau * r / float.Lerp(.44f, .19f, Pow(t, .7f)))); float a = row * 1.9f;
            // No two are alike: a wide flat one, then a narrow one that fills what is left.
            var share = new float[around]; float sum = 0; for (int i = 0; i < around; i++) sum += share[i] = .45f + 1.1f * Dice(++n + 700);
            for (int i = 0; i < around; i++)
            {
                n++; float wide = share[i] / sum * Tau, at = a + wide / 2, w = Max(.10f, wide * r * .96f), h = high * (.75f + .5f * Dice(n + 900)), deep = float.Lerp(.36f, .16f, t) * (.8f + .4f * Dice(n + 1000)), off = r - .03f + .12f * (Dice(n + 1200) - .5f); a += wide; float tone = .52f + .50f * Dice(n + 1300);
                m.Slab(Dice(n + 30) > .9f ? New : Heap, Slide(y) + new Vector3(Cos(at) * off, y + h * .5f + .035f * (Dice(n + 1450) - .5f), Sin(at) * off), new(w, h * (.95f + .3f * Dice(n + 1460)), deep), PI / 2 - at + .8f * (Dice(n + 1100) - .5f), new Vector3(tone, tone * .93f, tone * .82f), 2.5f + 2.5f * Dice(n + 1400), null, 22);
                if (Dice(n + 1500) > .45f) { float s = .05f + .04f * Dice(n + 1600); m.Stone(Heap, Slide(y) + new Vector3(Cos(a) * (off + .10f), y + high * .4f, Sin(a) * (off + .10f)), new(s * 1.3f, s * .8f, s), a, .6f, new(.62f), 9); }
            }
            // The middle, so that one does not look through.
            m.Stone(Heap, Slide(y) + new Vector3(0, y + high * .5f, 0), new(r * 1.55f, high * 1.8f, r * 1.55f), row, .3f, new(.12f, .11f, .10f), 14); y += high * .96f;
        }
        m.Slab(New, Slide(y) + new Vector3(.01f, y + .03f, 0), new(.17f, .06f, .12f), 1, new(.9f), 3.4f, null, 22);
        // Small ones on the side of the town, wherever there was room. On the other side are three.
        for (int k = 0; k < 62; k++) { bool town = k < 59; float a = (town ? PI : 0) + 2.1f * (Dice(k + 1500) - .5f), t = Dice(k + 1700), h = t * y * .92f, r = .60f * Pow(1 - t, .62f) + .10f, s = .045f + .055f * Dice(k + 1900); m.Stone(Dice(k + 1950) > .5f ? New : Heap, Slide(h) + new Vector3(Cos(a) * r, h + .05f, Sin(a) * r), new(s * 1.3f, s * .7f, s), a, .5f, new(.75f), 9); }
        for (int k = 0; k < 24; k++) { float a = PI + 2.4f * (Dice(k + 2100) - .5f), r = .82f + .75f * Dice(k + 2300) * Dice(k + 2310), s = .05f + .09f * Dice(k + 2500); fine.Stone(Heap, new(Cos(a) * r, Ground.Height(Pile.Value.X + Cos(a) * r, Pile.Value.Z + Sin(a) * r) - Pile.Value.Y, Sin(a) * r), new(s * 1.3f, s * .7f, s), a, .5f, null, 9); }
    }
    private static Vector3 Hold(bool town) => town ? new Vector3(-.80f, .62f, .05f) : new Vector3(.40f, .60f, .10f);
    private static readonly House Yours = new("ridge-yours", (m, _, _) => m.Stone(New, default, new(.125f, .070f, .095f), .4f, .45f, new(1.12f), 18), 1);

    // ---------------------------------------------------------------- the place

    private static readonly House Benches = new("ridge-bench", (m, fine, _) => Bench(m, fine), 2) { Plain = 40 }, Poles = new("ridge-pole", (m, fine, _) => Pole(m, fine), 4) { Plain = 30 }, Heaps = new("ridge-cairn", (m, fine, _) => Cairn(m, fine), 2) { Plain = 12 };

    /// <summary>Nothing grows where people sit, hold on to a pole or look for a stone.</summary>
    public static bool Tended(Vector3 p)
    {
        var place = Isle.Of("ridge").At; if (Abs(p.X - place.X) > 16 || Abs(p.Z - place.Z) > 16) return false;
        foreach (var (at, r) in ((Vector3, float)[])[(Rest.Value, 1.25f), (Mast.Value, .75f), (Pile.Value, 1.15f)]) { float x = p.X - at.X, z = p.Z - at.Z; if (x * x + z * z < r * r) return true; } return false;
    }

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); plan.Box(Rest.Value, new(1.9f, .85f, .74f), Away, clear); plan.Post(Mast.Value, .13f, 5.4f); plan.Box(Pile.Value, new(1.25f, 1.15f, 1.25f), 0, clear);
        foreach (bool turned in (bool[])[false, true]) plan.Handles.Add(new("ridge.edge." + (turned ? "round" : "first"), Edge(turned ? Away + PI - .11f : Away), "Feel along the edge", g => { g.Facts["ridge.edge"] = "1"; g.Tell("Three signs, cut very neatly where nobody looks: “59 more”. Below them the wood is smooth, as if a thumb had gone over it many times.", 380); g.Cue("wood", Rest.Value, .25f); }) { Reach = 1.9f, When = g => g.Fact("ridge.edge") == "" && turned == (Turn(g) != Away) });
        plan.Handles.Add(new("ridge.bell", Mast.Value + Lean * .24f, "Push the pole", g => { g.Facts["ridge.rung"] = g.Tick.ToString(); g.Cue("bell", Mast.Value + Bells[Tongue].At, .8f); if (g.Facts.TryAdd("ridge.heard", "1")) g.Tell("A hundred bells swing, and one of them rings.", 260); }) { Reach = 2.0f, When = g => Rung(g) is < 0 or > 240 });
        foreach (bool town in (bool[])[true, false]) plan.Handles.Add(new("ridge.stone." + (town ? "town" : "other"), Pile.Value + Hold(town), town ? "Lay a stone where all the others lie" : "Lay a stone on the empty side", g => { g.Facts["ridge.stone"] = town ? "town" : "other"; g.Cue("stone", Pile.Value + Hold(town), .35f); }) { Reach = 2.1f, When = g => g.Fact("ridge.stone") == "" });
    }
    /// <summary>How many ticks ago somebody pushed the pole, or less than 0.</summary>
    private static int Rung(ProjectGame w) => int.TryParse(w.Fact("ridge.rung"), out int then) && then <= w.Tick ? (int)(w.Tick - then) : -1;

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Vector3.Distance(canvas.Eye, Mast.Value) > 420) return; Benches.Draw(canvas, Put(Rest.Value, Turn(w))); Poles.Draw(canvas, Matrix4x4.CreateTranslation(Mast.Value)); Heaps.Draw(canvas, Matrix4x4.CreateTranslation(Pile.Value));
        if (w.Fact("ridge.stone") is { Length: > 0 } side) Yours.Draw(canvas, Matrix4x4.CreateTranslation(Pile.Value + Hold(side == "town")));
        float far = Vector3.Distance(canvas.Eye, Mast.Value + new Vector3(0, 3.5f, 0)); if (far > 160 || !canvas.Sees(Mast.Value + new Vector3(0, 3.5f, 0), 2.5f, 200)) return;
        // Gusts run through them from the west, and each follows its own cord. A push goes through all of them at once.
        float t = canvas.Time, push = Rung(w) is >= 0 and var ago ? Exp(-ago / 110f) : 0; var hang = new Instance[Bells.Length - 1]; Matrix4x4 one = default; float swing = 0; int n = 0;
        for (int i = 0; i < Bells.Length; i++)
        {
            var (at, size, turn) = Bells[i]; float own = 6.4f / Sqrt(size) + .5f * Dice(i + 3000), gust = .5f + .5f * Sin(t * .53f + at.X * .5f + 1.3f * Sin(t * .21f)); gust *= gust; float a = (.035f + .13f * gust) * Sin(t * own + i * 1.7f) + .10f * gust + .42f * push * Sin(t * own + at.Y), b = (.03f + .07f * gust) * Sin(t * own * .93f + i * 2.9f) + .25f * push * Cos(t * own + i);
            var m = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationZ(a) * Matrix4x4.CreateRotationX(b) * Matrix4x4.CreateTranslation(Mast.Value + at); if (i == Tongue) { one = m; swing = a; } else hang[n++] = new(m, new Vector4(new Vector3(.75f + .5f * Dice(i + 3200)), 1));
        }
        void Add(Mesh[] meshes, Instance[] all, string id, RenderPass passes) { for (int k = 0; k < meshes.Length; k++) canvas.Scene.Batches.Add(new(meshes[k], all) { Id = "ridge-" + id + k, Passes = passes, ShadowCascades = 0b0011 }); }
        Add(far < 6 ? Dumb.Value : Cones.Value, hang, "bells", RenderPass.Color); if (far < 24) foreach (var cone in Cones.Value) canvas.Scene.Batches.Add(new(cone, hang) { Id = "ridge-cones", Passes = RenderPass.Shadow, ShadowCascades = 0b0001 }); if (far > 60) return; Add(Living.Value, [new(one, Vector4.One)], "bell", RenderPass.Both);
        var paper = Vector3.Transform(new(0, -.215f, 0), one); Add(Strip.Value, [new(Matrix4x4.CreateRotationY(.5f + .9f * Sin(t * 1.3f) + .5f * Sin(t * 3.1f)) * Matrix4x4.CreateRotationZ(swing * 1.6f + .30f + .22f * Sin(t * 2.2f) + .09f * Sin(t * 7.3f)) * Matrix4x4.CreateTranslation(paper), Vector4.One)], "strip", RenderPass.Both);
    }
}
