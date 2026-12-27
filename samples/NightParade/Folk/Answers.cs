using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What people do where a great contract has come to its end, and did not do before. Nobody thanks anybody: a child has a ball in the street again, a pier gets new boards, somebody bows, somebody brings back empty sacks.
/// It lasts as long as the game does, by day, and says nothing. After the dark ending nobody is there who could do it, see <see cref="Tale.Quiet"/>.
/// The evening on the beach is in <see cref="Coast.Supper"/>, and the warm water in <see cref="Pass.Footbath"/>.
/// </summary>
internal static class Answers
{
    /// <summary>How something has ended that the hunter was there for: killed, bound, settled, or nothing.</summary>
    public static string How(ProjectGame w, string hunt) => !Tale.Quiet.Here(w) && w.Fact("hunt." + hunt) is ("killed" or "bound" or "settled") and var how && !Tale.Quiet.Fell(w, hunt) ? how : "";
    private static bool Free(ProjectGame w) => w.Running == null && w.Chapter == Chapter.Free;

    // ---------------------------------------------------------------- Momiji: the boy and his ball

    /// <summary>He may be in the street again when the wake is over. Nobody has taken the ball away from him if it was killed. He does not throw it.</summary>
    public static Chores.Ball Ball(ProjectGame w) => How(w, "ape") is var how && how != "" && w.Fact("hunt.wake") == "none" ? how == "killed" ? Chores.Ball.Held : Chores.Ball.Thrown : Chores.Ball.None;
    /// <summary>Where he plays: here and there round the maple, and never long. Whoever comes near has him for as long as they stand there.</summary>
    public static Vector3? Plays(ProjectGame w, Soul soul)
    {
        if (soul.Id != "kichi" || w.Hour is < 9.5f or > 17.2f || !Free(w) || Ball(w) != Chores.Ball.Thrown || w.Wetted) return null; if (soul.Here && Exact.Far(soul.Feet, w.Hunter.Feet) < Chores.Near) return soul.Feet;
        var (s, side) = Places[(int)(w.Tick / 780 % Places.Length)]; return Ground.On(Tale.Wake.On(s, side));
    }
    private static readonly (float S, float Side)[] Places = [(6.5f, 1.5f), (9.5f, -1.7f), (13.5f, .6f), (10.0f, 1.9f)];

    // ---------------------------------------------------------------- Tokowa: how one digs

    /// <summary>Where Denzo has made the first grave in forty years, and where he works at the next, which nobody needs yet.</summary>
    private static readonly Vector2 Grave = new(13.5f, 8.2f);
    public static bool Digs(ProjectGame w) => How(w, "roots") != "" && w.Hour is > 7 and < 16.8f;
    public static Vector3 Digger => White.Yard.On(Grave.X + 1.75f, Grave.Y + .55f); public static Vector3 Into => -Vector3.UnitZ;
    private static readonly House Mound = new("answers-mound", (m, fine, _) =>
    {
        // Long, not high, and beaten flat with the back of the hoe. At its head a stone from the brook, and her broom, because she would have wanted it.
        m.Sheet(Looks.Loam, (u, v) => { float a = u * Tau, r = v; float up = .30f * Pow(MathF.Max(0, 1 - r * r), .8f) * (1 + .10f * Sin(a * 3 + 1)); return new(Cos(a) * r * .52f * (1 + .06f * Sin(a * 5)), up - .05f * r, Sin(a) * r * .98f); }, 30, 7, Vector3.UnitY, (u, v) => new(u * 2, v), (u, v) => new(new Vector3(.95f, .74f, .62f) * (1.1f - .25f * v), 1));
        m.Stone(Looks.Field, new(0, .28f, -1.06f), new(.36f, .62f, .26f), .2f, .5f, new(.86f, .84f, .88f), 9); Things.Put(fine, new(.46f, .02f, -.92f), .5f, Things.Broom, .10f);
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .10f + .028f * i; var at = new Vector3(Cos(a) * r, .20f, .10f + Sin(a) * r * 1.3f); fine.Turned(Looks.Fruit, at, [new(0, 0), new(.020f, .010f), new(.036f, .030f), new(.012f, .026f), new(0, .022f)], i % 3 == 0 ? new(.95f, .90f, .82f) : new(.95f, .50f, .58f), 7); }
    }, 1.8f) { Plain = 16 }, Pit = new("answers-pit", (m, _, _) =>
    {
        m.Sheet(Looks.Loam, (u, v) => { float a = u * Tau, r = v * 1.15f; return new(Cos(a) * r * .55f, .012f + .10f * Exp(-Pow((r - .95f) / .14f, 2)), Sin(a) * r * .85f); }, 26, 8, Vector3.UnitY, (u, v) => new(u * 2, v), (u, v) => new(new Vector3(.72f, .56f, .50f) * (v < .7f ? .55f : 1.15f), 1));
        for (int i = 0; i < 12; i++) { float a = i * 1.7f; m.Stone(Looks.Loam, new(.72f + .26f * Cos(a) * Maker.Dice(i, 5301), .06f + .10f * Maker.Dice(i, 5302), .1f + .42f * Sin(a)), new Vector3(.20f, .16f, .19f) * (.7f + .6f * Maker.Dice(i, 5303)), a, .5f, new(.88f, .68f, .58f), 6); }
    }, 1.6f) { Plain = 12 }, Hoe = new("answers-hoe", (m, _, _) => { m.Log(Looks.Bamboo, new(0, 0, -.30f), new(0, 0, .92f), .017f, .016f, default, new(.9f, .72f, .48f), .02f, 7); m.Box(Looks.Iron, new(.13f, .30f, .016f), Matrix4x4.CreateRotationX(-.18f) * Matrix4x4.CreateTranslation(0, -.13f, .90f), new(.55f), .004f); }, 1.2f);
    /// <summary>One stroke: the hoe goes up over the shoulder, falls, and is drawn toward the feet. The first is its upper end, the second its iron, in the measure of a body of a metre and a half.</summary>
    private static (Vector3 End, Vector3 Iron) Stroke(float t)
    {
        t -= Floor(t); static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        float up = S(.05f, .46f, t) * (1 - Pow(Math.Clamp((t - .52f) / .10f, 0, 1), 1.6f)), pull = S(.66f, .95f, t) * (1 - S(0, .05f, t) * 0); if (t < .05f) pull = 1; else if (t < .46f) pull = 1 - S(.05f, .30f, t); float a = float.Lerp(-.52f - .14f * pull, .95f, up); var grip = Vector3.Lerp(new(.02f, .86f, .24f - .10f * pull), new(-.02f, 1.12f, .16f), up); var way = new Vector3(0, Sin(a), Cos(a)); return (grip, grip + way * .92f);
    }
    public static float Turn(ProjectGame w, float blend) => (w.Tick % 100000 + blend) / 60f * .34f;
    public static Action<Stance> Swings(float turn) => s =>
    {
        var (end, iron) = Stroke(turn); var way = Vector3.Normalize(iron - end); float low = Math.Clamp((1.0f - iron.Y) / 1.0f, 0, 1); Vector3 l = s.At("foot.L"), r = s.At("foot.R"); s.Hips(new(0, -.05f - .06f * low, -.05f * low), 0, .10f * low).Bend("spine", -.10f, .06f + .26f * low).Bend("chest", -.06f, -.06f + .24f * low).Bend("neck", 0, .10f * low);
        s.Leg(true, l + new Vector3(.03f, 0, .13f), new(.25f, 0, 1), new(.2f, 0, 1)).Leg(false, r + new Vector3(-.03f, 0, -.10f), new(-.25f, 0, 1), new(-.35f, 0, 1)); s.Hold(true, end + way * .36f, way, new(-.45f, .5f, .5f), 1, new(1, -.6f, -.1f)).Hold(false, end + way * .02f, way, new(.45f, .5f, .5f), 1, new(-1, -.6f, -.2f));
    };
    public static void Tokowa(Canvas canvas, ProjectGame w)
    {
        if (How(w, "roots") == "") return; var at = White.Yard.On(Grave.X, Grave.Y); if (!canvas.Sees(at, 3, 130)) return; Mound.Draw(canvas, Matrix4x4.CreateTranslation(at)); Pit.Draw(canvas, Matrix4x4.CreateTranslation(White.Yard.On(Grave.X + 1.75f, Grave.Y - .35f)));
        if (!Digs(w) || !People.Has("denzo")) return; var (end, iron) = Stroke(Turn(w, canvas.Blend)); var way = Vector3.Normalize(iron - end); Hoe.Draw(canvas, Matrix4x4.CreateWorld(end, -way, Vector3.UnitY) * People.Place("denzo"), moves: true);
    }

    // ---------------------------------------------------------------- the monastery: nine, and one

    private static readonly House Mat = new("answers-tenth-mat", (m, _, _) =>
    {
        foreach (float x in (float[])[-1.15f, 1.15f]) m.Bamboo(Looks.Bamboo, new(x, -.2f, 0), new(x, 1.50f, 0), .030f); m.Bamboo(Looks.Bamboo, new(-1.35f, 1.44f, 0), new(1.35f, 1.44f, 0), .024f);
        // Over the cane, the front longer than the back, with a dark hem along both sides.
        Vector3 On(float u, float v) { float y = (v - .42f) * 2.0f, z = .045f + .03f * Abs(y); return Abs(y) < .06f ? new((u - .5f) * 1.7f, 1.472f - y * y * 2, y * .75f) : new((u - .5f) * 1.7f, 1.465f - Abs(y), y < 0 ? -z : z); }
        m.Sheet(Looks.Tatami, On, 6, 26, Vector3.UnitZ, (u, v) => new(u * 1.7f, v * 2), (u, v) => new(Abs(u - .5f) > .44f ? new Vector3(.10f, .14f, .26f) : new(1.12f, 1.10f, .78f), 1)); m.Sheet(Looks.Tatami, (u, v) => On(1 - u, v) - new Vector3(0, .008f, 0), 6, 26, -Vector3.UnitZ, (u, v) => new(u * 1.7f, v * 2), (u, v) => new(Abs(u - .5f) > .44f ? new Vector3(.10f, .14f, .26f) : new(1.0f, .98f, .70f), 1));
    }, 1.8f) { Plain = 12 }, Left = new("answers-broom", (m, _, _) => { Things.Put(m, new(0, .10f, 0), 0, Things.Broom, .13f); for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = .23f * Sqrt(i); m.Box(Looks.Flower, new(.12f, .010f, .095f), Matrix4x4.CreateRotationZ(.3f * Sin(a)) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(.55f + Cos(a) * r, .030f + .02f * (i % 3), Sin(a) * r), i % 3 == 0 ? new(.85f, .20f, .06f) : i % 3 == 1 ? new(.95f, .52f, .12f) : new(.70f, .13f, .06f), .003f); } }, 1.6f);
    /// <summary>In the numbers of the hall. Killed: beside those who sweep a broom stands in the snow, and the leaves next to it stay. Settled: somebody has hung the tenth mat into the sun.</summary>
    public static void Monastery(Canvas canvas, ProjectGame w, in Matrix4x4 place)
    {
        string how = How(w, "tengu"); if (how == "killed") Left.Draw(canvas, Matrix4x4.CreateRotationY(.35f) * Matrix4x4.CreateTranslation(3.9f, 0, 5.2f) * place); else if (how == "settled" && w.Hour is > 7.5f and < 17) Mat.Draw(canvas, Matrix4x4.CreateRotationY(-.12f) * Matrix4x4.CreateTranslation(6.9f, 0, 7.4f) * place);
    }

    // ---------------------------------------------------------------- the orchard: somebody bows

    private static bool Comes(ProjectGame w) => How(w, "sarugami") == "settled" && w.Hour is > 7 and < 11.5f && Free(w);
    private static readonly House Pears = new("answers-pears", (m, _, _) => { White.Plain.Basket(m, .22f, .22f); for (int i = 0; i < 8; i++) { float a = i * 2.4f, r = .045f * Sqrt(i) + .01f; m.Turned(Looks.Fruit, new(Cos(a) * r, .17f + .03f * (1 - r * 6), Sin(a) * r), [new(0, 0), new(.034f, .006f), new(.050f, .036f), new(.042f, .072f), new(.014f, .088f), new(0, .084f)], new(1.0f, .78f, .28f), 9); } }, .8f);
    /// <summary>The aunt of Otama, before the table of the shrine. She bows, stays down for as long as one breathes twice, and claps for nobody.</summary>
    public static void Orchard(Canvas canvas, ProjectGame w)
    {
        if (!Comes(w)) return; var feet = Ground.On(Great.Shrine.On(-.35f, 1.75f)); var table = Great.Shrine.On(0, 3.9f); if (!canvas.Sees(feet, 2, 90)) return; var to = Vector3.Normalize(Exact.Flat(table - feet)); float t = canvas.Time % 14, down = Math.Clamp((t - 2) / 1.6f, 0, 1) * Math.Clamp((9.5f - t) / 1.8f, 0, 1); down = down * down * (3 - 2 * down);
        bool near = Vector3.Distance(canvas.Eye, feet) < 3.2f && down <= 0; People.Draw(canvas, new("aunt", feet, to, near ? canvas.Eye : table + new Vector3(0, 1.1f, 0), Bow: .92f * down, Idles: false, Stance: near ? null : Hands)); Pears.Draw(canvas, Matrix4x4.CreateTranslation(Ground.On(feet + new Vector3(-to.Z, 0, to.X) * .62f + to * .15f)));
    }
    /// <summary>The hands lie on each other before the belt.</summary>
    private static void Hands(Stance s) => s.Arm(true, new(.055f, .845f, .150f), new(-.95f, -.30f, .10f), new(0, -.1f, -1), .1f).Arm(false, new(-.050f, .850f, .165f), new(.95f, -.32f, .10f), new(0, -.1f, -1), .1f);

    // ---------------------------------------------------------------- the mill: the sacks from the castle

    private static bool Brings(ProjectGame w) => How(w, "lord") != "" && w.Hour is > 8 and < 12 && Free(w);
    private static void Folded(Maker m, float x, float y, float z, int k) { for (int f = 0; f < 3; f++) m.Box(Looks.Hemp, new(.46f - .02f * f, .024f, .32f - .012f * f), Matrix4x4.CreateRotationY(.10f * (Maker.Dice(k * 3 + f, 5310) - .5f)) * Matrix4x4.CreateTranslation(x, y + .012f + f * .024f, z), new Vector3(1.05f, .93f, .72f) * (.86f + .2f * Maker.Dice(k, 5311)), .010f); m.Box(Looks.Rope, new(.018f, .080f, .33f), new Vector3(x, y + .038f, z), new(.72f, .16f, .10f), .002f); }
    private static readonly House Stack = new("answers-sacks", (m, _, _) => { m.Timber(Looks.Cedar, new(-.34f, .31f, 0), new(.88f, .31f, 0), .40f, .045f, Vector3.UnitY, new(.95f, .78f, .62f), .004f); foreach (float x in (float[])[-.20f, .74f]) m.Timber(Looks.Cedar, new(x, -.1f, 0), new(x, .29f, 0), .34f, .05f, Vector3.UnitX, new(.85f, .70f, .56f), .004f); for (int i = 0; i < 7; i++) Folded(m, i < 4 ? 0 : .54f, .332f + .072f * (i < 4 ? i : i - 4), .02f * (i % 2), i); }, 1), One = new("answers-sack", (m, _, _) => Folded(m, 0, 0, 0, 9), .6f), Cart = new("answers-cart", (m, _, _) =>
    {
        // Two wheels, two shafts that rest on the ground, and a box with what is still to come.
        for (int s = -1; s <= 1; s += 2) { m.Tube(Looks.Smoked, [.. Enumerable.Range(0, 19).Select(i => { float a = i * Tau / 18; return new Vector3(s * .56f, .42f + .40f * Sin(a), .40f * Cos(a)); })], _ => .034f, null, 6); for (int i = 0; i < 4; i++) { float a = i * PI / 4; var o = new Vector3(0, Sin(a), Cos(a)) * .39f; m.Log(Looks.Smoked, new Vector3(s * .56f, .42f, 0) - o, new Vector3(s * .56f, .42f, 0) + o, .017f, .017f, default, null, 0, 5); } m.Log(Looks.Damp, new(s * .34f, .60f, -.75f), new(s * .30f, .05f, 1.75f), .036f, .028f, default, new(.95f, .78f, .60f), .03f, 7); }
        m.Log(Looks.Smoked, new(-.66f, .42f, 0), new(.66f, .42f, 0), .034f, .034f, default, null, 0, 7); for (int i = 0; i < 5; i++) m.Timber(Looks.Cedar, new(-.36f + i * .18f, .60f, -.72f), new(-.36f + i * .18f, .43f, .62f), .17f, .03f, Vector3.UnitY, new Vector3(.95f, .78f, .62f) * (.85f + .06f * (i % 3)), .002f);
        for (int i = 0; i < 6; i++) Folded(m, i < 3 ? -.18f : .20f, .60f + .074f * (i % 3), -.36f, i + 20);
    }, 2) { Plain = 18 };
    private static Vector3 Down => Ground.On(Yokai.MillHouse.On(-5.35f, 5.05f)); private static Vector3 Stands => Ground.On(Yokai.MillHouse.On(-5.35f, 5.95f)); private static Vector3 Wheels => Ground.On(Yokai.MillHouse.On(-6.35f, 7.75f));
    /// <summary>He takes one from the cart, turns, sets it down on the others, and pushes the edges straight.</summary>
    public static void Mill(Canvas canvas, ProjectGame w)
    {
        if (How(w, "lord") == "" || w.Hour is < 8 or > 18.5f || !canvas.Sees(Down, 4, 120)) return; var to = Exact.Flat(Down - Stands); var set = Matrix4x4.CreateRotationY(Atan2(to.X, to.Z)); Stack.Draw(canvas, set * Matrix4x4.CreateTranslation(Down)); if (!Brings(w)) return;
        var back = Vector3.Normalize(Exact.Flat(Wheels - Stands)); Cart.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(back.X, back.Z)) * Matrix4x4.CreateTranslation(Wheels)); static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        float t = canvas.Time % 13, faces = S(3.2f, 4.6f, t) * (1 - S(10.6f, 12.0f, t)), low = S(5.0f, 6.4f, t) * (1 - S(8.6f, 9.8f, t)), takes = S(.6f, 1.6f, t) * (1 - S(2.0f, 3.0f, t)); bool has = t is > 1.5f and < 6.7f; var front = Vector3.Normalize(to); float a0 = Atan2(back.X, back.Z), a1 = Atan2(front.X, front.Z), turn = a0 + IEEERemainder(a1 - a0, Tau) * faces; var ahead = new Vector3(Sin(turn), 0, Cos(turn));
        bool near = Vector3.Distance(canvas.Eye, Stands) < 3 && low + takes <= 0; float reach = MathF.Max(low, takes * .45f); People.Draw(canvas, new("carter", Stands, ahead, near ? canvas.Eye : Stands + ahead * .8f + new Vector3(0, .5f, 0), Idles: false, Stance: s =>
        {
            Vector3 l = s.At("foot.L"), r = s.At("foot.R"); s.Hips(new(0, -.12f * low, -.10f * reach), 0, .26f * reach).Bend("spine", 0, .30f * reach).Bend("chest", 0, .20f * reach).Leg(true, l, new(.25f, 0, 1), new(.2f, 0, 1)).Leg(false, r, new(-.25f, 0, 1), new(-.2f, 0, 1));
            var hold = Vector3.Lerp(new Vector3(0, .93f, .26f), new(0, .68f, .58f), low); hold = Vector3.Lerp(hold, new(0, .78f, .52f), takes); foreach (int k in (int[])[1, -1]) s.Arm(k > 0, hold + new Vector3(k * (has ? .17f : .19f), -.02f, -.03f), new(-k * .25f, -.1f, 1), new(-k * .75f, .65f, 0), .25f);
        })); if (!has || !People.Has("carter")) return; var (left, right) = People.Tools("carter"); var mid = (left.Translation + right.Translation) / 2; One.Draw(canvas, Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(mid - new Vector3(0, .02f, 0)), moves: true);
    }

    // ---------------------------------------------------------------- what is made ahead

    public static IEnumerable<Action> Ahead() { foreach (var h in (House[])[Mound, Pit, Hoe, Mat, Left]) yield return () => { while (h.Ahead()) { } }; }
    public static IEnumerable<Action> OrchardParts() { yield return () => { while (Pears.Ahead()) { } }; foreach (var part in People.Ahead(("aunt", Likeness.Kind.Out, false))) yield return part; }
    public static IEnumerable<Action> MillParts() { foreach (var h in (House[])[Stack, One, Cart]) yield return () => { while (h.Ahead()) { } }; foreach (var part in People.Ahead(("carter", Likeness.Kind.Out, false))) yield return part; }
}
