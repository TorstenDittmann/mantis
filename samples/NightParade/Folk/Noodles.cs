using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// Gosuke carries wood by day. At night he cooks noodles in the street of Momiji, over what nobody has bought. His stall stands beside the gate by day as well, under a mat, and as long as the great ape comes down it stays under it.
/// Once that has ended he comes out of his house when it has got dark, lights the lantern and lifts the mat, and the two from the gate come and eat. One after the other they go home, and after midnight so does he.
/// Who is where follows from the clock of the game alone. Facts: "noodles.full" until the next noon when one has eaten there, "said.noodles" how often one has talked to him.
/// </summary>
internal static class Noodles
{
    private const float S0 = 57.75f, L0 = 2.1f, Opens = 20.45f, Shuts = 24.35f, Seconds = 150; private const int Price = 4, Home = 11;
    private static Vector3 On(float s, float l) => Momiji.On(s, l);
    private static readonly Lazy<(Vector3 At, Vector3 Out, Matrix4x4 Place)> Where = new(() => { var at = On(S0, L0); var out_ = Vector3.Normalize((On(S0, L0 - 2) - at) with { Y = 0 }); return (at, out_, Matrix4x4.CreateRotationY(Atan2(out_.X, out_.Z)) * Matrix4x4.CreateTranslation(at)); });
    public static Vector3 Middle => Where.Value.At;
    private static Vector3 P(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Where.Value.Place);

    // ---------------------------------------------------------------- who is where

    /// <summary>The hour, and after midnight it goes on counting.</summary>
    private static float Late(ProjectGame w) => w.Hour < 12 ? w.Hour + 24 : w.Hour;
    private static bool Sells(ProjectGame w) => Marked.Eases(w);

    /// <summary>One of them: where they come from, when, how long they stay, and behind which door they go in.</summary>
    private sealed record Guest(string Id, float Comes, float Goes, int House, Footway In, Footway Out, Vector3 Looks) { public float Pace = .95f; }
    private static readonly Lazy<Guest[]> All = new(() =>
    {
        Vector3[] Door(int house) { var d = Momiji.Doors.First(d => d.House == house); return [Ground.On(d.At + d.Out * .9f), Ground.On(d.At - d.Out * .8f)]; }
        Vector3 cooks = Ground.On(P(.10f, 0, -.80f)), one = Ground.On(P(-.62f, 0, 1.02f)), other = Ground.On(P(.72f, 0, 1.06f)), pot = P(0, 1.1f, 0); var own = Door(Home); Vector3[] round = [On(54.8f, .6f), On(56.2f, 1.5f), On(56.45f, 2.75f)];
        var mine = Door(13); var hers = Door(25);
        return
        [
            new("woodman/noodles", Opens, Shuts, Home, new([own[1], own[0], .. round, cooks]), new([cooks, .. round.Reverse(), own[0], own[1]]), pot),
            new("carter/gate", 20.6f, 22.9f, 13, new(Marked.Gate(0), On(61.6f, .7f), one), new([one, On(53.5f, .2f), On(41, -.2f), .. mine]), pot),
            new("aunt/gate", 20.6f, 21.8f, 25, new(Marked.Gate(1), On(62.2f, 1.1f), On(60.2f, .2f), other), new([other, On(53.5f, .7f), On(40, .2f), On(18, .3f), .. hers]), pot) { Pace = .9f },
        ];
    });
    /// <summary>Where one of them is now: on the way in or out, or at the stall with nothing left to walk. Null while they are somewhere else. Left is how far it is to the door.</summary>
    private static (Vector3 At, Vector3 Ahead, float Pace, bool There, float Left)? Is(ProjectGame w, Guest g, float blend = 0)
    {
        float h = Late(w), b = blend / 60, s = ((h - g.Comes) * Seconds + b) * g.Pace; bool cook = g.House == Home; if (s <= 0 || !Sells(w)) return null;
        if (s < g.In.Long) { var (at, ahead) = g.In.On(s); return (at, ahead, g.Pace, false, cook ? s : 99); }
        float gone = ((h - g.Goes) * Seconds + b) * g.Pace; if (gone > g.Out.Long) return null;
        if (gone > 0) { var (at, ahead) = g.Out.On(gone); return (at, ahead, g.Pace, false, g.Out.Long - gone); }
        var (stands, _) = g.In.On(g.In.Long); return (stands, Vector3.Normalize((g.Looks - stands) with { Y = 0 }), 0, true, 99);
    }
    /// <summary>Whether the fire burns and the lantern is lit: as long as he stands behind it.</summary>
    /// <summary>He stands behind it and the pot is on. Sounds/Hands.cs asks.</summary>
    internal static bool Open(ProjectGame w) => Is(w, All.Value[0]) is { There: true };
    /// <summary>How far a door stands open because one of them comes out or goes in.</summary>
    public static float Width(ProjectGame w, int house)
    {
        if (house is not (Home or 13 or 25) || Late(w) is < Opens - .01f or > Shuts + .4f) return 0; foreach (var g in All.Value) if (g.House == house && Is(w, g) is { Left: < 2.5f }) return .62f; return 0;
    }

    // ---------------------------------------------------------------- the stall

    private static readonly Vector3 Old = new(.52f, .36f, .24f); private static float Dice(int k) => Maker.Dice(k, 6460);
    private static readonly House Stand = new("noodles-stall", (m, fine, _) =>
    {
        // Two cupboards on feet, a board between them, and four posts that carry a small roof.
        foreach (int s in (int[])[-1, 1])
        {
            m.Box(Looks.Cedar, new(.56f, .80f, .46f), new Vector3(s * .68f, .50f, 0), Old, .010f); m.Box(Looks.Cedar, new(.62f, .045f, .54f), new Vector3(s * .68f, .92f, .01f), Old * 1.35f, .006f); foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .68f + a * .23f, -.10f, b * .18f), new(s * .68f + a * .23f, .12f, b * .18f), .06f, .06f, null, Old * .8f);
            foreach (int b in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .93f, .90f, b * .20f), new(s * .93f, b > 0 ? 1.93f : 1.90f, b * .20f), .050f, .050f, null, Old * 1.1f); m.Timber(Looks.Cedar, new(s * .93f, 1.86f, -.60f), new(s * .93f, 1.86f, .62f), .05f, .06f, null, Old * 1.1f);
        }
        m.Timber(Looks.Hinoki, new(-.42f, .915f, .10f), new(.42f, .915f, .10f), .34f, .034f, Vector3.UnitZ, new(.95f, .78f, .58f), .004f); foreach (float z in (float[])[-.44f, .46f]) m.Timber(Looks.Cedar, new(-1.20f, 1.90f, z), new(1.20f, 1.90f, z), .05f, .05f, null, Old * 1.1f);
        // Boards on both sides of a ridge, no two of one length, and a pole along the top.
        m.Timber(Looks.Cedar, new(-1.24f, 2.14f, 0), new(1.24f, 2.14f, 0), .06f, .07f, null, Old); foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 9; i++) { float x = -1.16f + i * .29f; m.Timber(Looks.Shingle, new(x, 2.185f + .012f * (i % 2), -s * .03f), new(x, 1.895f + .012f * (i % 2), s * (.70f + .05f * Dice(i + s * 9 + 20))), .31f, .020f, Vector3.UnitX, new Vector3(.62f + .30f * Dice(i * 3 + s + 50)), .006f); } m.Bamboo(Looks.Bamboo, new(-1.30f, 2.22f, 0), new(1.30f, 2.22f, 0), .026f);
        // To the street the right one has drawers with rings of iron, and the left one a door for the fire.
        for (int i = 0; i < 3; i++) { m.Box(Looks.Cedar, new(.47f, .215f, .018f), new Vector3(.68f, .24f + i * .245f, .236f), Old * (1.25f + .2f * Dice(i + 80)), .008f); fine.Tube(Looks.Iron, [.. Enumerable.Range(0, 11).Select(k => new Vector3(.68f + Cos(k * Tau / 10) * .030f, .225f + i * .245f + Sin(k * Tau / 10) * .030f, .254f))], _ => .0055f, null, 6); }
        m.Box(Looks.Dark, new(.30f, .20f, .012f), new Vector3(-.68f, .52f, .234f), null, .002f); foreach (int s in (int[])[-1, 1]) { m.Box(Looks.Iron, new(.030f, .25f, .024f), new Vector3(-.68f + s * .165f, .52f, .240f), null, .004f); m.Box(Looks.Iron, new(.36f, .026f, .024f), new Vector3(-.68f, .52f + s * .115f, .240f), null, .004f); }
        // The clay round the hole in which the pot hangs.
        m.Turned(Looks.Stove, new(-.68f, .935f, 0), [new(.205f, 0), new(.235f, .010f), new(.225f, .055f), new(.185f, .065f), new(.170f, .050f)], null, 20, null, .01f);
    }, 2.2f) { Plain = 26 },
        Pot = new("noodles-open", (m, fine, _) =>
        {
            m.Turned(Looks.Iron, new(-.68f, .955f, 0), [new(.150f, 0), new(.178f, .09f), new(.186f, .15f), new(.205f, .155f), new(.205f, .170f), new(.172f, .170f), new(.165f, .125f)], null, 24); m.Sheet(Looks.Water, (u, v) => new(-.68f + Cos(u * Tau) * .168f * v, 1.085f, Sin(u * Tau) * .168f * v), 22, 2, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(3.0f, 2.0f, 1.2f, 1));
            // Two that wait, two stacks that are clean, leeks on a board with the knife, and a tube with sticks.
            foreach (float x in (float[])[-.26f, .02f]) { m.Turned(Looks.Ebony, new(x, .935f, .13f), [new(.034f, 0), new(.036f, .014f), new(.066f, .030f), new(.078f, .074f), new(.073f, .074f), new(.060f, .034f), new(0, .028f)], new(1.5f, .8f, .6f), 20); for (int i = 0; i < 7; i++) fine.Tube(Looks.Linen, [.. Enumerable.Range(0, 9).Select(k => { float a = i * 1.3f + k * .55f, r = .052f * (1 - .07f * i); return new Vector3(x + Cos(a) * r, .935f + .052f + .004f * i + .004f * Sin(k * 2.1f + i), .13f + Sin(a) * r); })], _ => .0042f, new(.70f, .58f, .44f), 5); for (int i = 0; i < 6; i++) m.Turned(Looks.Green, new(x + .024f * Cos(i * 2.4f), .935f + .082f, .13f + .024f * Sin(i * 2.4f)), [new(0, 0), new(.010f, .001f), new(.009f, .008f), new(0, .006f)], new(.8f, 1.3f, .6f), 8); }
            for (int s = 0; s < 2; s++) for (int i = 0; i < 5 - s; i++) m.Turned(Looks.Ebony, new(.56f + s * .19f, .945f + i * .030f, -.06f - .05f * s), [new(.034f, 0), new(.036f, .014f), new(.066f, .030f), new(.078f, .074f), new(.073f, .074f), new(.060f, .034f), new(0, .028f)], new(1.5f, .8f, .6f), 18);
            m.Box(Looks.Hinoki, new(.30f, .020f, .18f), new Vector3(.22f, .945f, -.02f), new(1.1f, .92f, .7f), .004f, .08f); for (int i = 0; i < 3; i++) m.Tube(Looks.Green, [new(.10f, .968f + .004f * i, -.06f + .035f * i), new(.20f, .970f, -.055f + .035f * i), new(.33f, .972f, -.05f + .04f * i)], t => .009f + .004f * t, Vector3.Lerp(new(2.4f, 2.3f, 1.9f), new(.6f, 1.1f, .5f), i * .5f), 8); m.Turned(Looks.Bamboo, new(.86f, .945f, .12f), [new(0, 0), new(.034f, 0), new(.034f, .13f), new(.028f, .13f), new(.028f, .02f)], null, 12); for (int i = 0; i < 11; i++) fine.Tube(Looks.Hinoki, [new(.86f + .012f * Cos(i * 2.4f), .96f, .12f + .012f * Sin(i * 2.4f)), new(.86f + .040f * Cos(i * 2.4f), 1.17f, .12f + .040f * Sin(i * 2.4f))], _ => .0035f, null, 5);
            m.Sheet(Looks.Ember, (u, v) => new(-.80f + .24f * u, .44f + .035f * Sin(u * 19) * v + .05f * v, .242f), 10, 2, Vector3.UnitZ, (u, v) => new(u, v));
        }, 2.2f) { Plain = 16 },
        // Short blue cloth under the eaves in four pieces, and over them run three long white strokes that end in a loop.
        Cloth = new("noodles-cloth", (m, _, _) =>
        {
            Vector3 At(float x, float y, float off) => new(x, 1.885f - y, .485f + .020f * Sin(x * 9) * y * 3 + off); for (int i = 0; i < 4; i++) { float x0 = -1.10f + i * .555f; m.Sheet(Looks.Awning, (u, v) => At(x0 + .535f * u, .30f * v, 0), 8, 5, Vector3.UnitZ, (u, v) => new(u * .5f, v * .3f), (_, _) => new(1.25f, 1.25f, 1.35f, 1)); }
            for (int k = 0; k < 3; k++) m.Sheet(Looks.Linen, (u, v) => At(-.72f + 1.30f * u, .075f + .055f * k + .020f * Sin(u * 9 + k * .6f) + (v - .5f) * .020f * (.4f + Sin(u * PI)), .006f), 34, 1, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(1.25f, 1.25f, 1.25f, 1));
            m.Sheet(Looks.Linen, (u, v) => { float a = u * 5.4f - 1.6f, r = .058f + (v - .5f) * .018f; return At(.70f + Cos(a) * r, .130f + Sin(a) * r, .006f); }, 24, 1, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(1.25f, 1.25f, 1.25f, 1));
        }, 2) { Plain = 30 },
        // Straw over all of it, and two ropes round the straw.
        Mat = new("noodles-mat", (m, _, _) =>
        {
            float Cut(float v) => v < .3f ? -(.33f + .42f * (1 - v / .3f)) : v > .7f ? .33f + .42f * (v - .7f) / .3f : (v - .5f) * 1.65f;
            // Two mats beside each other, and the right one lies with its edge on the left one.
            for (int k = 0; k < 2; k++) { float x0 = k == 0 ? -1.09f : -.06f, up = .012f * k; m.Sheet(Looks.Mat, (u, v) => { float d = Cut(v), over = Max(0, Abs(d) - .33f), x = x0 + 1.15f * u; return new(x + .015f * Sin(v * 9 + k), 1.03f + up + .020f * Sin(x * 3.4f) - over * (1 + .10f * Sin(x * 2.4f + 2 + k)), Sign(d) * (Min(Abs(d), .33f) + up + .05f * over + .03f * Sin(x * 5 + 1) * over * 2)); }, 16, 20, Vector3.UnitY, (u, v) => new(u, Cut(v)), (_, _) => new(1.0f, .92f, .78f, 1), (_, v, n) => Vector3.Dot(n, new(0, .6f, Cut(v) * 3)) < 0 ? -n : n); }
            foreach (float x in (float[])[-.62f, .58f]) m.Tube(Looks.Rope, [new(x, .40f, .36f), new(x, .80f, .375f), new(x, 1.055f, .30f), new(x + .01f, 1.068f, 0), new(x, 1.055f, -.30f), new(x, .80f, -.375f), new(x, .40f, -.36f)], _ => .014f, null, 7); m.Stone(Looks.Pebble, new(.02f, 1.055f, .05f), new(.17f, .08f, .13f), .4f, .5f, new(.8f), 12);
        }, 2.2f) { Plain = 20 },
        Lit = new("noodles-lantern", (m, _, _) => { Dress.Lantern(m, default, .17f, Looks.Lit, .14f); Strokes_(m, .176f); }, 1), Dull = new("noodles-lantern-out", (m, _, _) => { Dress.Lantern(m, default, .17f, Looks.Pane, .14f); Strokes_(m, .176f); }, 1),
        Bell = new("noodles-bell", (m, _, _) => { m.Turned(Looks.Iron, default, [new(.040f, -.085f), new(.034f, -.045f), new(.024f, -.010f), new(0, 0)], null, 14); m.Cord(Looks.Hemp, .002f, new Vector3(0, .10f, 0), new Vector3(0, -.12f, 0)); m.Flat(Looks.Sheet, new(-.022f, -.24f, 0), new(.044f, 0, 0), new(0, .12f, 0), Vector3.UnitZ, new(.55f, .72f, 1.25f)); }, .6f) { Plain = 14 },
        // A basket of bamboo on a long handle, in which the noodles go through the hot water.
        Dips = new("noodles-dip", (m, _, _) => { m.Log(Looks.Bamboo, new(0, 0, 0), new(0, -.04f, .40f), .011f, .010f, default, null, .01f, 7); Things.Put(m, new(0, -.15f, .46f), 0, q => Things.Basket(q, .070f, .12f)); }, .6f) { Plain = 12 };
    /// <summary>Three noodles in ink on the paper.</summary>
    private static void Strokes_(Maker m, float r) { for (int k = 0; k < 3; k++) m.Sheet(Looks.Brush, (u, v) => { float a = PI / 2 + (k - 1) * .34f + .10f * Sin(u * 8 + k) + (v - .5f) * .10f, y = .11f - .22f * u; float w = r * Sqrt(Max(.12f, 1 - .84f * Pow(y / .2125f, 2))) + .015f; return new(w * Cos(a), y, w * Sin(a)); }, 12, 1, Vector3.UnitZ, (u, v) => new(u, v)); }

    public static IEnumerable<Action> Parts()
    {
        foreach (var thing in (House[])[Stand, Pot, Cloth, Mat, Lit, Dull, Bell, Dips]) yield return () => { while (thing.Ahead()) { } }; yield return () => _ = All.Value;
        foreach (var part in People.Ahead(("woodman", default, false), ("carter", default, false), ("aunt", default, false))) yield return part;
    }
    public static void Solids(Plan plan) => plan.Box(Middle, new(2.0f, 2.2f, .62f), Atan2(Where.Value.Out.X, Where.Value.Out.Z), new(1, 1, 1, 0));

    // ---------------------------------------------------------------- the picture

    private static float S(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Where the basket is: down in the water, and up, where it is shaken twice. The handle goes from his right hand over the pot, which is on his right.</summary>
    private static (Vector3 End, Vector3 Way) Dip(float t) { t = t / 7 % 1; float up = S(.55f, .66f, t) * (1 - S(.90f, 1, t)), shake = .035f * Sin(Math.Clamp((t - .70f) / .14f, 0, 1) * Tau * 2); return (new(-.34f, 1.10f + .13f * up + shake, .30f), Vector3.Normalize(new(-.62f, -.10f + .10f * up, .78f))); }
    private static Action<Stance> Cooks(float t) => s =>
    {
        var (end, way) = Dip(t); s.Bend("spine", -.12f, .10f).Bend("neck", -.10f, .16f).Hold(false, end, way, new(.2f, -.5f, .85f), 1, new(-.9f, -.5f, -.2f)).Arm(true, new(.20f, .98f, .30f), new(-.2f, -.1f, .95f), new(0, -1, .1f), .15f, new(.9f, -.4f, -.2f));
    };
    private static ParticleEmitter? _steam;

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Middle + new Vector3(0, 1, 0), 3, 190) && Late(w) is < 20.4f or > 24.8f) return; float t = canvas.Time, far = Vector3.Distance(canvas.Eye, Middle), glow = Homestead.Glow(canvas); var place = Where.Value.Place; bool open = Open(w);
        if (canvas.Sees(Middle + new Vector3(0, 1, 0), 3, 190))
        {
            Stand.Draw(canvas, place); (open ? Pot : Mat).Draw(canvas, place); if (open) Cloth.Draw(canvas, place, moves: true);
            var hangs = new Vector3(1.13f, 1.56f, .52f); var sways = Matrix4x4.CreateTranslation(0, -.30f, 0) * Matrix4x4.CreateRotationZ(.05f * Sin(t * 1.2f)) * Matrix4x4.CreateTranslation(0, .30f, 0) * Matrix4x4.CreateTranslation(hangs) * place; (open ? Lit : Dull).Draw(canvas, sways, RenderPass.Color, true, 0, open ? glow * .95f : .7f);
            if (far < 40) Bell.Draw(canvas, Matrix4x4.CreateRotationX(.10f * Sin(t * 1.7f)) * Matrix4x4.CreateTranslation(-1.12f, 1.80f, .52f) * place, moves: true);
            if (open)
            {
                float flicker = 1 + .05f * Sin(t * 7.3f) + .03f * Sin(t * 17.1f); canvas.Lights.Add(LocalLight.Point(P(1.05f, 1.34f, .62f), new Vector3(1, .58f, .26f) * .60f * flicker, 10, false) with { Scatter = .16f, Falloff = 1.3f }); canvas.Lights.Add(LocalLight.Point(P(-.50f, 1.42f, .05f), new Vector3(1, .52f, .22f) * .24f * flicker, 4.5f, false) with { Falloff = 1.3f });
                if (far < 60) { _steam ??= new(EffectLibrary.Smoke(.20f, .20f).Layers[0].Effect, 97, P(-.68f, 1.15f, 0), 0); _steam.Advance(t); _steam.Draw(canvas.Scene); }
            }
        }
        foreach (var g in All.Value)
        {
            if (Is(w, g, canvas.Blend) is not { } now || !canvas.Sees(now.At, 2, 120)) continue; bool cook = g.House == Home; var (says, since) = cook ? Lips(w) : (null, 0); bool near = Vector3.Distance(canvas.Eye, now.At) < 3.2f;
            if (!now.There) { People.Draw(canvas, new(g.Id, now.At, now.Ahead, null, Speed: now.Pace, Idles: false)); continue; }
            if (!cook) { People.Draw(canvas, new(g.Id, now.At, now.Ahead, near ? canvas.Eye : null, Does: Work.Eats, Idles: false)); continue; }
            People.Draw(canvas, new(g.Id, now.At, now.Ahead, says != null || near ? canvas.Eye : P(-.62f, 1.1f, 0), Says: says, Since: since, Idles: false, Stance: Cooks(t)));
            if (People.Has("woodman")) { var (end, way) = Dip(t); var body = People.Place(g.Id); Dips.Draw(canvas, Matrix4x4.CreateWorld(end, -way, Vector3.UnitY) * body, moves: true); }
        }
    }

    // ---------------------------------------------------------------- what one does there

    private static readonly string[] Words = ["“By day I carry wood,” says Gosuke. “At night I burn what nobody has bought.”", "“The carter says it is too salty,” says Gosuke. “He has said so since he came, and he always drinks it up.”"];
    /// <summary>What he says about the ape: when it is dead, in the scroll, or still up there.</summary>
    private static string Ape(ProjectGame w) => Answers.How(w, "ape") switch { "killed" => "“For a year I cooked for one, and that was me,” says Gosuke. “Now it is dead, and I need more bowls.”", "bound" => "“They ask me whether paper will hold it,” says Gosuke. “I say: eat, it gets cold.”", _ => "“I put one bowl behind the gate each night,” says Gosuke. “In the morning it is washed.”" };
    private static (string? Text, float Since) Lips(ProjectGame w) => w.VoiceTicks > 0 && (Words.Contains(w.Voice) || w.Voice == Ape(w)) ? (w.Voice, (90 + w.Voice.Length * 4 - w.VoiceTicks) / 60f) : (null, 0);
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null) yield break;
        if (!Open(w)) { yield return new("noodles.mat", P(0, 1.02f, .30f), "Look under the mat", g => { g.Cue("cloth", P(0, 1, .2f), .5f); g.Tell(Marked.Fears(g) ? "A cold pot and a stack of bowls. There is dust on the upper one." : "A clean pot and a stack of bowls. It smells of broth.", 260); }) { Reach = 2.0f }; yield break; }
        if (w.Fact("noodles.full") == "") yield return new("noodles.eat", P(.02f, 1.0f, .18f), $"Eat a bowl of noodles ({Price} mon)", g =>
        {
            bool pays = Tale.Town.Mon(g) >= Price; if (pays) Tale.Town.Pay(g, -Price); g.Facts["noodles.full"] = "1"; g.Hunter.Health = MathF.Min(100, g.Hunter.Health + (pays ? 50 : 30)); g.Cue("cup", P(0, 1, .2f), .7f); g.Cue("gulp", g.Hunter.Eyes, .6f);
            g.Tell(pays ? "Buckwheat, hot broth and leek. You keep both hands round the bowl until it is cold." : "He looks at your purse and fills the bowl half. “The other half when you have been paid,” he says.", 340);
        }) { Reach = 2.2f };
        yield return new("noodles.talk", All.Value[0].In.On(99).At + new Vector3(0, 1.45f, 0), "Talk to the man with the noodles", g => { int n = int.TryParse(g.Fact("said.noodles"), out int k) ? k : 0; g.Facts["said.noodles"] = $"{n + 1}"; string text = n % 3 == 1 ? Ape(g) : Words[n % 3 == 0 ? 0 : 1]; g.Speak(text, 90 + text.Length * 4); }) { Reach = 2.8f };
    }
    /// <summary>By noon one is hungry again. Doors make a sound when one of them goes through.</summary>
    public static void Tick(ProjectGame w)
    {
        if (w.Hour is > 12 and < 20 && w.Fact("noodles.full") != "") w.Facts.Remove("noodles.full"); if (Late(w) is < Opens - .01f or > Shuts + .4f) return;
        foreach (var g in All.Value) if (Is(w, g) is { Left: < 90 } now) { float step = g.Pace / 60; if (now.Left is > 2.4f and < 2.5f && Abs(now.Left - 2.45f) <= step / 2) w.Cue("door", now.At, .5f); }
        if (Open(w) && w.Tick % 420 == 0) w.Cue("eaves-bell", P(-1.12f, 1.8f, .5f), .35f);
    }

    /// <summary>noodles:street, noodles:close, noodles:mat, each after what has become of the ape: noodles:close:bound@21.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        string how = words.FirstOrDefault(x => x is "killed" or "bound" or "settled" or "nobody") ?? "settled"; if (how != "nobody") { w.Facts["hunt.ape"] = how; w.Facts["hunt.wake"] = "none"; w.Facts["hunt.home"] = ""; }
        if (words.Contains("door")) { var (here, door) = (On(40.5f, 1.0f), On(44.7f, -2.7f)); return (here, Math.Atan2(here.X - door.X, here.Z - door.Z)); }
        var at = words.Contains("close") ? On(56.6f, -1.2f) : words.Contains("back") ? On(57.6f, 5.2f) : On(47, -.6f); var to = Middle - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
