using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What the street of Momiji shows of the mill pond. While it is feared, cucumbers with the name of a child cut into them lie on every slab over the channel, all buckets stand upside down, and Mei is held by the hand where there is water.
/// When it is over nothing lies there any more and the children stand in the channel up to the ankles. Where it was bound the cucumbers are old, nobody has laid new ones, and a child looks at the water and keeps its feet dry.
/// </summary>
internal static class Waded
{
    private const string Hunt = "mill";
    public static bool Fears(ProjectGame w) => Tale.Givers.Fears(w, "momiji") == Hunt;
    private static bool Free(ProjectGame w) => Lane.Free(w) && w.Running is not Tale.Basket && !Tale.Quiet.Here(w);
    /// <summary>Whether Mei is at the water now, and so neither with her mother's bucket nor at the gate.</summary>
    public static bool Has(ProjectGame w) => Lane.Free(w) && !Hounds.Fort.Out(w, "kichi") && (Fears(w) ? w.Hour is > 6.4f and < 17.8f : Plays(w));
    /// <summary>In the hours when it is warm. They come and go while nobody is close enough to see it.</summary>
    public static bool Plays(ProjectGame w) => !Fears(w) && !Pasted.Fears(w) && !Hounds.Fort.Out(w, "kichi") && Answers.How(w, Hunt) != "" && Of(w).On && w.Hour is > 11.5f and < 18.2f;
    /// <summary>Who of those with a name is in the channel and not where they are on other days.</summary>
    public static bool Out(ProjectGame w, string id) => id is "kichi" or "suzu" && Plays(w) && Free(w) && Answers.How(w, Hunt) is "killed" or "settled" && (id == "kichi" || With(w));
    /// <summary>Suzu is only ever there when somebody has made it so that she may be.</summary>
    private static bool With(ProjectGame w) => Answers.How(w, Hunt) == "settled" && w.Fact("mill.suzu") == "free";

    private sealed class Now { public bool On, Known; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());
    public static void Forget(ProjectGame w) => Games.Remove(w);
    public static void Tick(ProjectGame w)
    {
        var n = Of(w); if (n.Known && Exact.Far(w.Hunter.Feet, On(Middle)) < 70) return; n.Known = true; n.On = Free(w) && w.Hour is > 12.4f and < 16.6f && !w.Wetted;
    }

    // ---------------------------------------------------------------- where

    private static readonly Vector2 Middle = new(54.2f, Street.Channel);
    private static Vector3 On(Vector2 at) => Momiji.On(at.X, at.Y);
    private static Matrix4x4 Set(Vector2 at, float quarters, float up = 0) => Matrix4x4.CreateRotationY(Momiji.Toward(quarters)) * Matrix4x4.CreateTranslation(On(at) + new Vector3(0, up, 0));
    private static Vector3 Way(Vector2 from, Vector2 to) => Vector3.Normalize((On(to) - On(from)) with { Y = 0 });
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // ---------------------------------------------------------------- what lies and stands there

    private static readonly Look Rind = new("ash", default) { Plain = new(new(1, 1, 1, 1), 0, .46f, default) };
    /// <summary>Water in the air, as a brush would set it down: one light stroke.</summary>
    private static readonly Look Foam = new("ash", default) { Plain = new(new(.62f, .78f, .86f, 1), 0, .30f, default) };
    /// <summary>The names of the three children of the street, as strokes of a knife in a square of one by one.</summary>
    private static readonly (float X0, float Y0, float X1, float Y1)[][][] Names =
    [
        [[(.84f, .95f, .12f, .05f), (.22f, .66f, .78f, .26f)], [(.78f, .95f, .12f, .44f), (.50f, .66f, .50f, .02f)]],
        [[(.14f, .66f, .84f, .76f), (.08f, .36f, .92f, .48f), (.40f, .98f, .62f, .02f)], [(.78f, .95f, .22f, .80f), (.06f, .54f, .94f, .54f), (.52f, .84f, .32f, .02f)]],
        [[(.78f, .95f, .22f, .80f), (.06f, .54f, .94f, .54f), (.52f, .84f, .32f, .02f)], [(.18f, .88f, .82f, .88f), (.82f, .88f, .82f, .06f), (.20f, .50f, .82f, .50f), (.16f, .08f, .84f, .08f)]]
    ];
    /// <summary>As long as a forearm, and fat: the best of the garden. Old ones are yellow, have fallen in, and the cuts have gone brown.</summary>
    private static void Grow(Maker m, Vector3 at, float turn, int name, bool old)
    {
        const float l = .54f; var (sin, cos) = SinCos(turn); float bend = .035f + .02f * Maker.Dice(name, 8101); float Thick(float t) => (old ? .058f : .074f) * Pow(Sin(PI * Math.Clamp(t * .94f + .03f, .02f, .98f)), .34f) * (old ? 1 + .16f * Sin(t * 23 + name) : 1);
        Vector3 Point(float t, float a, float off) { float r = Thick(t) + off; var p = new Vector3(bend * Sin(t * PI) + Cos(a) * r, .066f + Sin(a) * r * (old ? .74f : 1), (t - .5f) * l); return at + new Vector3(p.X * cos + p.Z * sin, p.Y, -p.X * sin + p.Z * cos); }
        Vector3 dark = old ? new(.20f, .105f, .026f) : new(.018f, .062f, .026f), light = old ? new(.33f, .20f, .050f) : new(.030f, .090f, .032f), cut = old ? new(.115f, .055f, .020f) : new(.80f, .84f, .62f);
        m.Sheet(Rind, (u, v) => Point(u, v * Tau, 0), 14, 12, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(Vector3.Lerp(dark, light, Math.Clamp(.5f + .8f * Cos(v * Tau * 6 + name), 0, 1) * .7f + .3f * Smooth(.75f, 1, u)), 1), (u, v, n) => Vector3.Dot(n, Point(u, v * Tau, 1) - Point(u, v * Tau, 0)) < 0 ? -n : n);
        m.Tube(Rind, [Point(.01f, PI / 2, -.05f), Point(0, PI / 2, -.03f) + new Vector3(-.03f * sin, .02f, -.03f * cos)], _ => .010f, old ? new(.16f, .09f, .03f) : new(.16f, .24f, .07f), 6, null, 0, true);
        for (int c = 0; c < 2; c++) foreach (var (x0, y0, x1, y1) in Names[name % 3][c]) m.Tube(Rind, [.. Enumerable.Range(0, 4).Select(i => { float k = i / 3f, x = float.Lerp(x0, x1, k), y = float.Lerp(y0, y1, k); return Point(.31f + c * .31f + (.5f - y) * .25f, PI / 2 - (x - .5f) * 1.95f, .001f); })], _ => .0086f, cut, 5);
    }
    private static House Laid(bool old, int seed) => new((old ? "waded-laid-old" : "waded-laid") + seed, (m, _, _) =>
    {
        // On the leaf of a taro, as one gives something to somebody who has a house of his own. The stems look to the village.
        var leaf = old ? new Vector3(.155f, .080f, .034f) : new Vector3(.020f, .048f, .038f); m.Sheet(Rind, (u, v) => { float a = u * Tau, r = v * (1 + .10f * Cos(a) + (old ? .09f * Sin(a * 5) : .03f * Sin(a * 7))); return new(Sin(a) * r * .43f, .010f + (old ? .075f : .035f) * Pow(v, 4) * (1.2f + Sin(a * 3)), Cos(a) * r * .34f); }, 26, 5, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(leaf * (.72f + .5f * v) * (Abs(Sin(u * Tau * 4)) < .16f ? 1.5f : 1), 1));
        for (int i = 0; i < 2; i++) Grow(m, new(-.135f + .25f * i, .012f, .03f * i), old ? -.35f + .6f * i : -.06f + .10f * i, i + seed, old);
    }, .6f) { Plain = 22 };
    private static readonly House Fresh = Laid(false, 0), Other = Laid(false, 1), Old = Laid(true, 1);
    private static readonly House Cane = new("waded-cane", (m, _, _) =>
    {
        // A cane beside the channel, and the bucket over its end like a hat. Nobody fetches anything here, and nothing can sit in it.
        m.Log(Looks.Bamboo, new(0, -.2f, 0), new(.02f, 1.34f, .01f), .030f, .027f, default, new(.72f, .76f, .46f), .02f, 8); Turn(m, new(.02f, 1.40f, .01f), .205f, .37f, .07f);
    }, 1.6f) { Plain = 30 },
        Over = new("waded-over", (m, _, _) => { Turn(m, new(0, .36f, 0), .205f, .36f, 0); Turn(m, new(.43f, .30f, .10f), .165f, .30f, 0); m.Log(Looks.Bamboo, new(-.25f, .385f, .05f), new(.33f, .400f, -.12f), .014f, .013f, default, new(1.1f, .95f, .62f), .01f, 7); m.Turned(Looks.Bamboo, new(.36f, .365f, -.13f), [new(0, .09f), new(.062f, .088f), new(.068f, 0), new(.060f, 0), new(0, .075f)], new(1.15f, .98f, .64f), 14); }, .8f) { Plain = 20 },
        // Two rows of small sandals on the slab, and a cloth.
        Shoes = new("waded-shoes", (m, _, _) => { foreach (int k in (int[])[0, 1]) foreach (int s in (int[])[-1, 1]) Things.Put(m, new(-.20f + k * .31f + s * .062f, 0, .03f * k), -PI / 2 + .08f * s + .2f * k, q => Things.Sandal(q, .19f)); }, .6f) { Plain = 16 },
        Third = new("waded-third", (m, _, _) => { foreach (int s in (int[])[-1, 1]) Things.Put(m, new(.43f + s * .066f, 0, -.02f), -PI / 2 - .06f * s, q => Things.Sandal(q, .21f)); }, .6f) { Plain = 16 },
        Drop = new("waded-drop", (m, _, _) => m.Turned(Foam, default, [new(0, -.034f), new(.026f, -.018f), new(.030f, 0), new(.016f, .026f), new(0, .054f)], null, 7), .1f),
        Ring = new("waded-ring", (m, _, _) => m.Sheet(Foam, (u, v) => { float a = u * Tau, r = .89f + .11f * v; return new(Cos(a) * r, 0, Sin(a) * r); }, 22, 1, Vector3.UnitY, (u, v) => new(u, v), (_, _) => Vector4.One), 1);
    /// <summary>A bucket with its bottom up, its hoops of bamboo, and its handle hanging.</summary>
    private static void Turn(Maker m, Vector3 top, float r, float high, float roll)
    {
        var was = m.At; m.At = Matrix4x4.CreateRotationX(PI) * Matrix4x4.CreateRotationZ(roll) * Matrix4x4.CreateTranslation(top) * was; Things.Tub(m, r, high); m.Sheet(Looks.Hinoki, (u, v) => new(Cos(u * Tau) * v * r * .95f, .014f, Sin(u * Tau) * v * r * .95f), 18, 1, -Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * r, (_, _) => new(1.35f, 1.2f, .98f, 1)); m.At = was;
    }
    private static readonly (float S, float L)[] Canes = [(56.2f, -1.72f), (53.9f, -1.76f), (48.4f, -1.72f), (42.1f, -1.76f), (36.4f, -1.72f), (28.6f, -1.74f), (19.6f, -1.72f)];

    public static IEnumerable<Action> Parts()
    {
        foreach (var thing in (House[])[Fresh, Other, Old, Cane, Over, Shoes, Third, Drop, Ring]) yield return () => { while (thing.Ahead()) { } };
        foreach (var part in People.Ahead(("wife", default, false), ("mei", default, false), ("kichi", default, false), ("suzu", default, false))) yield return part;
    }

    // ---------------------------------------------------------------- the picture

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (w.Fact("parade.end") != "" || !canvas.Sees(On(new(36, 0)), 40, 160)) return; string how = Answers.How(w, Hunt); if (Fears(w)) Before(canvas, w); else if (how == "bound") Bound(canvas, w); else if (how != "") After(canvas, w);
    }
    private static void Lay(Canvas canvas, House what, float every)
    {
        for (int i = 0; i < Street.Bridges.Length; i++) if (every == 1 || i % 2 == 0) (what == Fresh && i % 2 == 0 ? Other : what).Draw(canvas, Matrix4x4.CreateRotationY(Momiji.Toward(1) + .18f * Sin(i * 2.3f)) * Matrix4x4.CreateTranslation(On(new(Street.Bridges[i] + .12f * Sin(i * 1.7f), Street.Channel + .18f)) + new Vector3(0, .255f, 0)), copy: i);
    }

    private static readonly Vector2 Mother = new(52.9f, -.10f), Small = new(53.33f, -.66f);
    private static void Before(Canvas canvas, ProjectGame w)
    {
        Lay(canvas, Fresh, 1); for (int i = 0; i < Canes.Length; i++) Cane.Draw(canvas, Matrix4x4.CreateRotationY(i * 1.9f) * Matrix4x4.CreateTranslation(On(new(Canes[i].S, Canes[i].L))), copy: i);
        int k = 0; foreach (var (_, at, out_) in Momiji.Doors) { k++; if (canvas.Sees(at, 3, 60)) Over.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(out_.X, out_.Z) + .2f * Sin(k)) * Matrix4x4.CreateTranslation(Ground.On(at + Exact.Right(out_) * (k % 2 == 0 ? .95f : -1.05f) + out_ * .05f)), copy: k); }
        // The leaf nearest to the gate lies on the edge itself, where one sees it first.
        Fresh.Draw(canvas, Matrix4x4.CreateScale(1.1f) * Set(new(55.1f, Street.Channel + .44f), 1, .17f), copy: 9);
        if (!Has(w)) return; Vector3 a = On(Mother), b = On(Small); if (!canvas.Sees(a, 3, 100)) return; float t = canvas.Time, tugs = .5f + .5f * Sin(t * .8f) * Sin(t * .33f + 1); bool near = Vector3.Distance(canvas.Eye, a) < 6;
        // The small one leans to what lies there, and is held. Her mother looks at the water and at nothing else.
        Vector3 toLeaf = Way(Small, new(54.6f, Street.Channel)), hers = Vector3.Normalize(Way(Mother, new(55, Street.Channel)) + Way(Mother, Small) * .4f), grip = Vector3.Lerp(a, b, .56f) + new Vector3(0, .70f + .03f * tugs, 0); var leaf = On(new(55.1f, Street.Channel + .3f));
        People.Draw(canvas, new("wife/holds", a, hers, near ? canvas.Eye : leaf, Lean: -.06f - .04f * tugs, Idles: false, Stance: s => { s.Hips(new(0, -.03f, -.03f), 0, 0).Bend("chest", 0, .06f); Reach(s, grip, a, hers, "wife", b - a); s.Arm(!Left(hers, b - a), new(Left(hers, b - a) ? -.03f : .03f, 1.06f, .17f), new(Left(hers, b - a) ? .8f : -.8f, .5f, .1f), new(0, .1f, -1), .25f); }));
        People.Draw(canvas, new("mei/held", b, toLeaf, leaf + new Vector3(0, .1f, 0), Idles: false, Stance: s =>
        {
            bool left = Left(toLeaf, a - b); s.Hips(new(0, -.05f, .05f + .04f * tugs), 0, .16f + .08f * tugs); Reach(s, grip, b, toLeaf, "mei", a - b); float x = left ? -1 : 1; s.Arm(!left, new(x * .16f, 1.02f, .40f + .05f * tugs), new(0, .05f, 1), new(0, -1, 0), .05f); s.Leg(!left, new(x * .10f, .06f, .20f), new(x * .1f, 0, 1), new(0, 0, 1)).Leg(left, new(-x * .10f, .07f, -.14f), new(-x * .1f, 0, 1), new(0, -.05f, 1));
        }));
    }
    /// <summary>Whether something is on the left of somebody who looks that way.</summary>
    private static bool Left(Vector3 ahead, Vector3 to) => to.X * ahead.Z - to.Z * ahead.X > 0;
    /// <summary>The hand on that side goes to a place of the world, and closes round another hand.</summary>
    private static void Reach(Stance s, Vector3 grip, Vector3 feet, Vector3 ahead, string who, Vector3 side)
    {
        var d = (grip - feet) / Likeness.High(who); var local = new Vector3(d.X * ahead.Z - d.Z * ahead.X, d.Y, d.X * ahead.X + d.Z * ahead.Z); bool left = Left(ahead, side); var way = new Vector3(local.X, 0, local.Z); way = way.Length() > .01f ? Vector3.Normalize(way) : Vector3.UnitZ; s.Arm(left, local - way * .05f, Vector3.Normalize(way + new Vector3(0, -.5f, 0)), new(0, 0, left ? -1 : 1), .55f);
    }

    private static void Bound(Canvas canvas, ProjectGame w)
    {
        Lay(canvas, Old, 2); Old.Draw(canvas, Matrix4x4.CreateScale(1.1f) * Set(new(55.1f, Street.Channel + .44f), 1, .17f), copy: 9); if (!Plays(w) || !Free(w)) return;
        // She kneels on the slab and looks into it. Her feet stay dry, and her sandals stay on.
        var at = new Vector2(50.8f, Street.Channel + .34f); var feet = On(at) + new Vector3(0, .255f, 0); if (!canvas.Sees(feet, 2, 90)) return; var ahead = Way(at, new(52.6f, Street.Channel)); People.Draw(canvas, new("mei/looks", feet, ahead, Vector3.Distance(canvas.Eye, feet) < 3.4f ? canvas.Eye : On(new(51.9f, Street.Channel)), true, Lean: .22f, Idles: false));
    }

    private static readonly Vector2 Stamps = new(55.35f, Street.Channel), Scoops = new(53.75f, Street.Channel), Kicks = new(52.35f, Street.Channel);
    private static void After(Canvas canvas, ProjectGame w)
    {
        if (!Plays(w) || !Free(w) || !canvas.Sees(On(Middle), 5, 110)) return; float t = canvas.Time; bool three = With(w); List<Instance> drops = [], rings = []; var slab = Matrix4x4.CreateRotationY(Momiji.Toward(1)) * Matrix4x4.CreateTranslation(On(new(50.8f, Street.Channel + .18f)) + new Vector3(0, .255f, 0)); Shoes.Draw(canvas, slab); if (three) Third.Draw(canvas, slab);
        // Mei stamps with both feet, one after the other, as hard as she can.
        float a = t * 1.15f, step = a - Floor(a), high = Pow(Max(0, Sin(step * PI)), .8f); bool left = (int)Floor(a) % 2 == 0; Vector3 mei = On(Stamps), toKichi = Way(Stamps, Scoops), kichi = On(Scoops), toMei = Way(Scoops, Stamps); bool sees = Vector3.Distance(canvas.Eye, mei) < 3;
        People.Draw(canvas, new("mei/wades", mei, toKichi, sees ? canvas.Eye : kichi + new Vector3(0, .9f, 0), Barefoot: true, Idles: false, Stance: s =>
        {
            float x = left ? 1 : -1; s.Hips(new(-.05f * x * high, -.04f, 0), 0, .08f, -.06f * x * high).Bend("chest", 0, -.04f); s.Leg(left, new(x * .11f, .06f + .34f * high, .13f * high), new(x * .25f, .2f, 1), new(x * .1f, -.25f * high, 1)).Leg(!left, new(-x * .09f, .06f, -.01f), new(-x * .15f, 0, 1), new(-x * .1f, 0, 1));
            foreach (int k in (int[])[-1, 1]) s.Arm(k > 0, new(k * (.46f + .04f * high), 1.02f + .16f * high + .05f * Sin(t * 5 + k), .08f), new(k, .35f, .1f), new(0, -1, .1f), .05f, new(k, -.4f, -.3f));
        }));
        Throws(drops, rings, mei + Side(toKichi, left ? -.06f : .06f), a, (Floor(a), .92f), 9, .85f, null);
        // Kichi has both hands in it, and then it is in the air.
        float c = t / 3.4f, turn = c - Floor(c), down = Smooth(.10f, .30f, turn) * Smooth(.56f, .44f, turn), up = Smooth(.44f, .56f, turn) * Smooth(.98f, .74f, turn);
        People.Draw(canvas, new("kichi/wades", kichi, toMei, mei + new Vector3(0, .8f, 0), Barefoot: true, Idles: false, Stance: s =>
        {
            s.Hips(new(0, -.10f - .24f * down, -.10f * down + .05f * up), 0, .14f + .62f * down - .18f * up).Bend("spine", 0, .30f * down - .08f * up).Bend("neck", 0, -.42f * down); foreach (int k in (int[])[-1, 1]) { s.Leg(k > 0, new(k * .17f, .06f, k * .07f), new(k * .45f, 0, 1), new(k * .2f, 0, 1)); s.Arm(k > 0, Vector3.Lerp(new(k * .17f, .78f, .24f), new Vector3(k * .10f, .22f, .40f) * down + new Vector3(k * .17f, 1.34f, .44f) * up, Max(down, up)), new(0, -.6f * down + .9f * up, 1), new(-k * .3f, 1, -.2f), .1f, new(k, -.5f, -.4f)); }
        }));
        Throws(drops, rings, kichi + toMei * .42f, c, (Floor(c), .46f), 24, 3.4f, toMei * 1.35f + new Vector3(0, 2.5f, 0)); if (three) Third_(canvas, t, kichi, drops, rings);
        Ring.Many(canvas, [.. rings], "waded-rings"); Drop.Many(canvas, [.. drops], "waded-drops");
    }
    /// <summary>She holds her hem in one hand and kicks, and the water goes a long way.</summary>
    private static void Third_(Canvas canvas, float t, Vector3 kichi, List<Instance> drops, List<Instance> rings)
    {
        float c = t / 4.1f + .5f, turn = c - Floor(c), back = Smooth(.12f, .34f, turn) * Smooth(.46f, .40f, turn), kick = Smooth(.40f, .50f, turn) * Smooth(.86f, .62f, turn); var feet = On(Kicks); var ahead = Way(Kicks, Scoops);
        People.Draw(canvas, new("suzu/wades", feet, ahead, Vector3.Distance(canvas.Eye, feet) < 3 ? canvas.Eye : kichi + new Vector3(0, 1, 0), Barefoot: true, Idles: false, Stance: s =>
        {
            s.Hips(new(.04f, -.04f, -.04f * kick), 0, .05f - .16f * kick + .06f * back); s.Leg(true, new(.09f, .06f, 0), new(.15f, 0, 1), new(.1f, 0, 1)).Leg(false, new(-.10f, .06f + .10f * back + .36f * kick, -.24f * back + .46f * kick), new(-.1f, .1f, 1), new(0, -.5f * back + .2f * kick, 1));
            s.Arm(false, new(-.17f, .74f, .17f), new(.1f, -.8f, .5f), new(.6f, 0, -.7f), .8f).Arm(true, new(.48f, 1.02f + .14f * kick, .02f), new(1, .25f, .1f), new(0, -1, 0), .05f, new(1, -.4f, -.3f));
        }));
        Throws(drops, rings, feet + ahead * .30f - Side(ahead, -.08f), c, (Floor(c), .47f), 12, 4.1f, ahead * 1.5f + new Vector3(0, 2.1f, 0));
    }
    private static Vector3 Side(Vector3 ahead, float much) => Exact.Right(ahead) * much;
    /// <summary>Drops that leave the water at one moment of every turn and fall back into it, and a ring that goes out from there.</summary>
    private static void Throws(List<Instance> drops, List<Instance> rings, Vector3 from, float turn, (float Round, float At) when, int many, float lasts, Vector3? way)
    {
        float round = turn - when.At < when.Round ? when.Round - 1 : when.Round, since = (turn - round - when.At) * lasts; from.Y = Ground.On(from).Y + .085f; if (since is >= 0 and < 1.1f) { float r = .07f + .22f * Min(1, since * 1.5f); rings.Add(new(Matrix4x4.CreateScale(r) * Matrix4x4.CreateTranslation(from + new Vector3(0, .004f, 0)), new(Vector3.One * (1 - .5f * since), 1))); }
        for (int i = 0; i < many; i++)
        {
            int seed = i + (int)round * 31 % 997; float a = Maker.Dice(seed, 8110) * Tau, q = Maker.Dice(seed, 8111); var v = way is { } goes ? goes * (.62f + .55f * q) + new Vector3(Cos(a), 0, Sin(a)) * .42f : new Vector3(Cos(a) * (.5f + .7f * q), 1.4f + 1.2f * Maker.Dice(seed, 8112), Sin(a) * (.5f + .7f * q)); var p = from + v * since - new Vector3(0, 4.9f * since * since, 0); if (since < 0 || p.Y < from.Y - .01f) continue;
            float size = .55f + .9f * Maker.Dice(seed, 8113); drops.Add(new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(p), Vector4.One));
        }
    }

    /// <summary>waded, waded:killed, waded:bound, waded:free and waded:given: some steps inside the gate, with the channel on the right. With :near one stands beside it.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.Length > 1 ? words[1] : ""; (w.Facts["hunt.ape"], w.Facts["hunt.wake"], w.Facts["hunt.home"]) = ("killed", "none", "none"); if (how != "") w.Facts["hunt.mill"] = how is "free" or "given" ? "settled" : how; if (how is "free" or "given") w.Facts["mill.suzu"] = how; if (how != "") w.Facts["mill.night"] = "over"; if (how != "") w.Facts["hunt.lantern"] = "killed";
        bool near = words.Contains("near"), leaf = words.Contains("leaf"); var at = On(leaf ? new(56.9f, -.9f) : near ? new(57.9f, -.3f) : new(58.6f, .9f)); var to = On(leaf ? new(54.4f, -2.6f) : near ? new(53.9f, -2.1f) : new(53.6f, -1.7f)) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
