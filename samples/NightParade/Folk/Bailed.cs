using System.Numerics;
using Mantis.Rendering;
using MantisProject.Coast;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Folk;

/// <summary>
/// What Amagaura shows of those who ask for a ladle. While they knock no hut has one: beside every door is a board with a nail and a cut end of cord, the flags of the catch are tied to their masts, and all boats lie in the shed.
/// When they were given what they asked for, a ladle hangs beside every door, the flags are open, six boats are out by day, and Sango and Umi bail a boat of sand. Where they were bound the boats only go out while it is dry.
/// Where they were killed the mats of the seats that were kept for them have been burned on the beach, no boat goes out, and nobody plays.
/// </summary>
internal static class Bailed
{
    private const string Hunt = "ladle";
    public static bool Fears(ProjectGame w) => Tale.Givers.Fears(w, "amagaura") == Hunt;
    private static bool Free(ProjectGame w) => Lane.Free(w) && w.Running == null && !Tale.Quiet.Here(w);
    /// <summary>Whether anybody rows out at all these days.</summary>
    internal static bool Rows(ProjectGame w) => Lane.Free(w) && !Tale.Quiet.Here(w) && Lend.Six_(w) && Answers.How(w, Hunt) is "settled" or "bound";
    /// <summary>How many metres from the shed a boat is on its way. They leave one after the other in the morning, and are back before it is dark. What is bound comes with the rain: the harder it falls, the nearer they are.</summary>
    private static (float Gone, bool Home) Way(ProjectGame w, int i)
    {
        float full = Along(i, 99).Long, out_ = (w.Hour - 7.1f - .09f * i) * Pace, back = (16.95f + .08f * i - w.Hour) * Pace, gone = Math.Clamp(MathF.Min(out_, back), 0, full); if (Answers.How(w, Hunt) == "bound") { float dry = full * Math.Clamp((.30f - Skies.Air.Over(w, Bay.Village).Rain) / .22f, 0, 1); if (dry < gone) return (dry, true); } return (gone, back < out_);
    }
    /// <summary>Whether the boat of this place in the shed is out.</summary>
    public static bool Out(ProjectGame w, int bay) => Rows(w) && Way(w, bay).Gone > 0;
    /// <summary>Whether the children have the beach to themselves and play. It is a game since nobody has to do it any more.</summary>
    public static bool Plays(ProjectGame w) => Answers.How(w, Hunt) == "settled" && Free(w) && w.Hour is > 12 and < 16.2f && Skies.Air.Over(w, Bay.Village).Rain < .55f;

    private static Vector3 Shore(float x, float z) => Ground.On(Amagaura.On(x, 0, z));
    private static readonly Vector2 Sand = new(6.7f, -30.3f); private const float Lies = .95f, Size = 1.5f;
    private static Vector3 InSand(float x, float z) { var (sin, cos) = SinCos(Lies); return Shore(Sand.X + x * cos + z * sin, Sand.Y - x * sin + z * cos); }
    /// <summary>Where the two sit in it: Sango at the stern, Umi before the mast.</summary>
    public static (Vector3 At, Vector3 Toward) Bench(bool older) => older ? (InSand(0, -.95f), InSand(-3, -.5f)) : (InSand(0, .75f), InSand(3, 1.2f));

    // ---------------------------------------------------------------- beside the doors

    private static void Board(Maker m)
    {
        m.Box(Looks.Damp, new(.44f, 1.10f, .045f), new Vector3(0, 0, .02f), new(1.25f, 1.20f, 1.12f), .008f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(-.25f, s * .50f, .05f), new(.25f, s * .50f, .05f), .07f, .035f, Vector3.UnitY, new(.7f), .004f); m.Log(Looks.Iron, new(0, .34f, .03f), new(0, .38f, .15f), .017f, .014f, default, null, 0, 7); m.Slab(Looks.Iron, new(0, .383f, .152f), new(.05f, .05f, .012f), .5f);
        // Where it hung for a hundred years the wood is darker: the ladle itself, as a shadow.
        m.Flat(Looks.Damp, new(-.022f, -.10f, .046f), new(.044f, 0, 0), new(0, .42f, 0), Vector3.UnitZ, new(.42f, .32f, .26f)); m.Sheet(Looks.Damp, (u, v) => new Vector3(Cos(u * Tau) * .125f * v, -.22f + Sin(u * Tau) * .125f * v, .0465f), 16, 2, Vector3.UnitZ, (u, v) => new(u * .3f, v * .1f), (_, _) => new(.42f, .32f, .26f, 1));
    }
    private static readonly House Nail = new("bailed-nail", (m, _, _) =>
    {
        // Red hemp, so that one sees from the way that something was cut off here. The knot is still on the nail.
        Board(m); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 11).Select(i => new Vector3(Cos(i * Tau / 10) * .036f, .368f + Sin(i * Tau / 10) * .036f, .112f))], _ => .013f, new(1.5f, 1.32f, .96f), 6); foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Rope, [new(0, .335f, .115f), new(s * .035f, .25f, .13f), new(s * .05f, .13f + .05f * s, .12f)], _ => .013f, new(1.5f, 1.32f, .96f), 6); for (int k = 0; k < 5; k++) m.Tube(Looks.Rope, [new(s * .05f, .13f + .05f * s, .12f), new(s * .05f + .022f * (k - 2), .06f + .05f * s, .12f + .01f * (k % 2))], t => .005f - .003f * t, new(1.6f, 1.42f, 1.05f), 4); }
    }, 1),
        Whole = new("bailed-ladle", (m, _, _) =>
        {
            Board(m); m.Tube(Looks.Rope, [new(0, .37f, .12f), new(-.018f, .33f, .12f), new(0, .30f, .115f), new(.018f, .33f, .12f), new(0, .37f, .12f)], _ => .008f, new(1.4f, 1.2f, .9f), 5); m.Log(Looks.Bamboo, new(0, .32f, .10f), new(0, -.20f, .10f), .020f, .020f, default, new(1.2f, 1.02f, .66f), .01f, 8);
            m.Turned(Looks.Bamboo, new(0, -.30f, .15f), [new(0, 0), new(.105f, .004f), new(.122f, .02f), new(.128f, .17f), new(.112f, .17f), new(.105f, .03f), new(0, .022f)], new(1.25f, 1.05f, .68f), 18);
        }, 1);

    /// <summary>Two canes at the foot of the pier, a rope of straw between them, and paper on it: nobody goes out.</summary>
    private static readonly House Shut = new("bailed-shut", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Log(Looks.Bamboo, new(s * 2.0f, -.6f, 0), new(s * 2.12f, 3.35f, 0), .045f, .032f, new(0, 0, .02f), new(.62f, .68f, .42f), .02f, 9); for (int i = 0; i < 7; i++) m.Stalk(Looks.Green, new(s * 2.11f, 3.1f, 0), new(s * 2.11f + .42f * Cos(i * 2.1f), 3.5f + .16f * (i % 3), .42f * Sin(i * 2.1f)), .045f, new(.6f, .8f, .4f)); }
        Vector3 At(float t) => new(-2.1f + 4.2f * t, 3.0f - 4 * .48f * t * (1 - t), 0); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 19).Select(i => At(i / 18f))], t => .035f + .050f * Sin(t * PI), new(1.35f, 1.18f, .86f), 9);
        for (int i = 0; i < 6; i++) { var p = At((i + .5f) / 6) - new Vector3(0, .05f, 0); for (int k = 0; k < 3; k++) m.Flat(Looks.Sheet, p + new Vector3(k % 2 == 0 ? -.03f : -.14f, -k * .19f, .018f * k), new(.17f, 0, 0), new(0, -.21f, .018f), Vector3.UnitZ, new(1.5f, 1.5f, 1.48f)); }
    }, 3) { Plain = 40 };

    // ---------------------------------------------------------------- the flags

    /// <summary>Cloth that is rolled round its mast and tied: white, without a wind in it.</summary>
    public static readonly House Furled = new("bailed-furled", (m, _, _) =>
    {
        m.Turned(Looks.Sheet, new(.05f, 2.7f, 0), [new(.07f, 0), new(.13f, .25f), new(.105f, .75f), new(.16f, 1.2f), new(.12f, 1.9f), new(.175f, 2.5f), new(.13f, 3.2f), new(.19f, 3.9f), new(.15f, 4.6f), new(.17f, 5.1f), new(.07f, 5.4f)], new(.80f, .79f, .77f), 12, null, .03f);
        foreach (float y in (float[])[3.45f, 4.6f, 5.9f, 7.3f]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 11).Select(i => new Vector3(.05f + Cos(i * Tau / 10) * .15f, y, Sin(i * Tau / 10) * .15f))], _ => .026f, new(.7f, .6f, .48f), 6); m.Sheet(Looks.Sheet, (u, v) => new(.08f + .20f * u, 2.95f - .8f * v, .10f * Sin(v * 4 + u * 3)), 4, 8, Vector3.UnitZ, (u, v) => new(u * .3f, v * .8f), (_, _) => new(.80f, .79f, .77f, 1));
    }, 5) { Casts = 0b0011, Plain = 30 };

    // ---------------------------------------------------------------- the boats

    /// <summary>Where they are, in the numbers of the pier, how each lies, who is in it, and whether they haul or hold her with the pole.</summary>
    private static readonly (float X, float Z, float Turn, string Who, bool Hauls)[] Boats = [(23, 8, 1.9f, "ferryman/tnet", true), (38, 20, 2.6f, "ferryman/snet", false), (12, 29, -.9f, "ferryman/mnet", true), (-22, 10, .7f, "ferryman/tboat", false), (-34, 25, 1.2f, "ferryman/sboat", true), (28, 46, -1.5f, "ferryman/mboat", false)];
    // Metres in one hour of the game. Along the way: out of the shed, over the beach, round the head of the pier if need be, and to its place.
    private const float Pace = 1.15f * 150;
    private static Vector2[] Path(int i) { var (x, z) = (Boats[i].X, Boats[i].Z); float bay = Shed.Middle(i) - 17.5f; return x > 0 ? [new(bay, -35.2f), new(bay, -17), new(-6, 5), new(4, 11), new(x, z)] : [new(bay, -35.2f), new(bay, -17), new(x, z)]; }
    private static (Vector2 At, Vector2 Ahead, float Long) Along(int i, float s)
    {
        var way = Path(i); float all = 0; for (int k = 1; k < way.Length; k++) all += Vector2.Distance(way[k], way[k - 1]); s = Math.Clamp(s, 0, all); int n = 1; while (n < way.Length - 1 && s > Vector2.Distance(way[n], way[n - 1])) { s -= Vector2.Distance(way[n], way[n - 1]); n++; } var d = Vector2.Normalize(way[n] - way[n - 1]); return (way[n - 1] + d * s, d, all);
    }
    /// <summary>The same, with the corners taken wide.</summary>
    private static (Vector2 At, Vector2 Ahead) Smoothly(int i, float s) { var at = Vector2.Zero; for (int k = -2; k <= 2; k++) at += Along(i, s + k * 2.2f).At / 5; var d = Along(i, s + 4).At - Along(i, s - 4).At; return (at, d.Length() > .01f ? Vector2.Normalize(d) : Vector2.UnitY); }
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Turned(float from, float to, float much) => from + IEEERemainder(to - from, Tau) * much;
    private static readonly House Hull = new("bailed-boat", (m, fine, _) =>
    {
        Boat.Build(m, fine, 0);
        // The flag of a good catch on a cane in the stern, and the nets with what is in them.
        m.Log(Looks.Bamboo, new(0, .3f, -2.5f), new(.05f, 5.3f, -2.62f), .042f, .026f, default, new(.95f, .84f, .58f), .01f, 8); Pier.Net(m, .62f, .74f, -.5f, 1.5f, .52f, 1, 310, 1.8f); for (int i = 0; i < 6; i++) m.Turned(Looks.Hinoki, new(.76f + .03f * (i % 2), .60f - .05f * (i % 3), -.4f + .36f * i), [new(0, -.045f), new(.05f, -.03f), new(.05f, .03f), new(0, .045f)], new(1.2f, .45f, .24f), 8);
    }, 3.9f) { Plain = 26 };
    private static House Flag(int kind, Look cloth, Vector3 tint) => new("bailed-flag" + kind, (m, _, _) => m.Sheet(cloth, (u, v) => new(.06f + 2.3f * u, 5.22f - 1.75f * v - .22f * u, .24f * u * Sin(u * 5 + v * 1.3f)), 18, 12, Vector3.UnitZ, (u, v) => new(u * 2.3f, v * 1.75f), (u, v) => new(v is > .40f and < .60f || (u - .5f) * (u - .5f) * 1.5f + (v - .5f) * (v - .5f) < .075f ? new Vector3(2.6f, 2.5f, 2.3f) : tint, 1)), 2);
    private static readonly House[] Flags = [Flag(0, Looks.Persimmon, new(1.2f)), Flag(1, Looks.Indigo, new(1.35f))];
    /// <summary>What stands in the shed as long as a boat is out: two trestles, and a net over them that dries.</summary>
    public static readonly House Trestles = new("bailed-trestle", (m, _, _) =>
    {
        foreach (float z in (float[])[-1.9f, 1.7f]) { foreach (int s in (int[])[-1, 1]) foreach (int f in (int[])[-1, 1]) m.Log(Looks.Damp, new(s * .62f, -.1f, z + f * .30f), new(s * .50f, .78f, z), .042f, .036f, default, new(.85f), .04f, 6); m.Log(Looks.Damp, new(-.74f, .80f, z), new(.74f, .80f, z), .055f, .05f, default, new(.95f), .04f, 7); }
        foreach (int s in (int[])[-1, 1]) m.Bamboo(Looks.Cane, new(s * .42f, .87f, -2.3f), new(s * .42f, .87f, 2.1f), .026f); Pier.Net(m, .42f, .89f, -2.0f, 1.8f, .62f, 1, 330, 1.7f); Pier.Net(m, -.42f, .89f, -1.9f, 1.9f, .55f, -1, 350, 1.7f);
    }, 2.6f) { Plain = 20 };

    /// <summary>Hand over hand, and the weight goes back with each pull.</summary>
    private static Action<Stance> Pulls(float t) => s =>
    {
        float a = t * 2.3f, l = .5f + .5f * Sin(a), r = .5f - .5f * Sin(a); s.Hips(new(0, -.05f, -.05f - .04f * Abs(Cos(a))), .10f * Sin(a), .10f).Bend("spine", .10f * Sin(a), .22f).Bend("chest", .08f * Sin(a), .08f).Bend("neck", 0, .10f);
        s.Arm(true, new(.13f, float.Lerp(.74f, 1.06f, l), float.Lerp(.52f, .22f, l)), new(-.15f, -.5f, .85f), new(-.8f, -.4f, 0), 1, new(1, -.3f, -.4f)).Arm(false, new(-.13f, float.Lerp(.74f, 1.06f, r), float.Lerp(.52f, .22f, r)), new(.15f, -.5f, .85f), new(.8f, -.4f, 0), 1, new(-1, -.3f, -.4f));
    };

    // ---------------------------------------------------------------- the beach

    private static readonly House Heap = new("bailed-sand", (m, _, _) =>
    {
        // The outline of a boat, thrown up with both hands. It follows the beach.
        var o = InSand(0, 0); Vector3 At(float x, float z, float up) => InSand(x, z) + new Vector3(0, up, 0) - o; float Side(float t) => Boat.Line(t, 2).X * .82f;
        foreach (int s in (int[])[-1, 1]) m.Sheet(Coast.Drift.Heaped, (u, v) => { float t = .02f + .97f * u, z = (t - .5f) * 2.9f * Size, x = s * (Side(t) * Size * .62f + (v - .5f) * .52f), up = (.30f + .16f * Pow(Abs(t * 2 - 1), 3)) * Pow(Max(0, Sin(PI * v)), .8f) * (.88f + .12f * Sin(u * 31 + s)); return At(x, z, up - .02f); }, 40, 8, Vector3.UnitY, (u, v) => new(u * 3.4f, v * .7f), (u, v) => new(new Vector3(1.05f) * (.74f + .34f * v), 1));
        m.Sheet(Coast.Drift.Damp, (u, v) => { float t = .06f + .88f * u; return At((v - .5f) * 2 * Side(t) * Size * .56f, (t - .5f) * 2.9f * Size, .025f); }, 20, 6, Vector3.UnitY, (u, v) => new(u * 3, v), (_, _) => new(.85f, .85f, .85f, 1)); m.Sheet(Looks.Water, (u, v) => { float t = .22f + .52f * u; return At((v - .5f) * 2 * Side(t) * Size * .40f * Sqrt(Max(.02f, 1 - (u * 2 - 1) * (u * 2 - 1))), (t - .5f) * 2.9f * Size, .045f); }, 14, 6, Vector3.UnitY, (u, v) => new(u, v));
        // The stern is a bank across.
        m.Sheet(Coast.Drift.Heaped, (u, v) => At((u - .5f) * 2 * (Side(.02f) * Size * .62f + .20f), (-.5f + .02f) * 2.9f * Size + (v - .5f) * .50f, .42f * Pow(Max(0, Sin(PI * v)), .8f) * Pow(Max(0, Sin(PI * (.06f + .88f * u))), .35f) - .02f), 14, 8, Vector3.UnitY, (u, v) => new(u * .9f, v * .7f), (_, v) => new(new Vector3(1.05f) * (.74f + .34f * v), 1));
        // A mast of driftwood with half a sleeve on it.
        var foot = At(0, .15f, -.1f); m.Log(Looks.Damp, foot, foot + new Vector3(.06f, 1.75f, 0), .030f, .020f, new(.03f, 0, .02f), new(1.35f, 1.22f, 1.05f), .05f, 7); for (int i = 0; i < 7; i++) { var p = At((i % 2 * 2 - 1) * Side(.2f + .1f * i) * Size * .62f, (-.30f + .1f * i) * 2.9f * Size, .30f); m.Turned(Looks.Celadon, p, [new(0, 0), new(.055f, .01f), new(.03f, .05f), new(0, .06f)], new(2.0f, 1.85f, 1.7f), 7); }
    }, 2.6f),
        Rag = new("bailed-rag", (m, _, _) => m.Sheet(Looks.Persimmon, (u, v) => new(.06f + .62f * u, 1.62f - .40f * v * (1 - .5f * u) - .08f * u, .07f * u * Sin(u * 6)), 10, 5, Vector3.UnitZ, (u, v) => new(u * .6f, v * .4f), (_, _) => new(1.25f, 1.25f, 1.25f, 1)), 1),
        Burned = new("bailed-burned", (m, _, _) =>
        {
            // Six mats, and the bowls that stood before them. The straw has burned, the edges of cloth less so.
            var o = InSand(0, 0); Vector3 At(float x, float z, float up) => InSand(x, z) + new Vector3(0, up, 0) - o; m.Sheet(Looks.Clay, (u, v) => { float a = u * Tau, r = v * (1.75f + .28f * Sin(a * 3 + 1) + .16f * Sin(a * 7)); return At(Cos(a) * r, Sin(a) * r, .030f + .03f * (1 - v)); }, 44, 8, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * 1.7f, Sin(u * Tau) * v * 1.7f), (_, v) => new(Vector3.Lerp(new(.10f, .10f, .13f), new(.36f, .32f, .30f), Pow(v, 5)), 1));
            for (int i = 0; i < 6; i++) { float a = i * 1.07f + .4f, r = .35f + .55f * Maker.Dice(i, 6310); var at = Matrix4x4.CreateRotationZ(.10f * (Maker.Dice(i, 6311) - .5f)) * Matrix4x4.CreateRotationY(a * 2.3f) * Matrix4x4.CreateTranslation(At(Cos(a) * r, Sin(a) * r, .10f + .045f * i)); m.Box(Looks.Straw, new(.80f - .22f * Maker.Dice(i, 6312), .035f, .74f), at, new Vector3(.16f, .15f, .17f) * (1 + .8f * Maker.Dice(i, 6313)), .008f); m.Box(Looks.Hemp, new(.07f, .042f, .72f), Matrix4x4.CreateTranslation(.33f, .004f, 0) * at, i % 2 == 0 ? new(.24f, .30f, .48f) : new(.12f, .13f, .18f), .006f); }
            for (int i = 0; i < 9; i++) { float a = i * 2.1f; m.Log(Looks.Coal, At(Cos(a) * .3f, Sin(a) * .3f, .10f), At(Cos(a) * (1.0f + .06f * i), Sin(a) * (1.0f + .06f * i), .10f + .03f * (i % 4)), .055f, .022f, default, new(.7f), .10f, 7); } for (int i = 0; i < 6; i++) { float a = i * 1.05f + .2f; m.Turned(Looks.Red, At(Cos(a) * 1.45f, Sin(a) * 1.45f, .05f), [new(0, 0), new(.045f, 0), new(.095f, .07f), new(.085f, .07f), new(0, .02f)], new(.42f, .34f, .34f), 12); }
        }, 2.2f);

    public static IEnumerable<Action> Parts()
    {
        foreach (var thing in (House[])[Nail, Whole, Mat, Shut, Furled, Hull, .. Flags, Trestles, Heap, Rag, Burned]) yield return () => { while (thing.Ahead()) { } };
        foreach (var part in People.Ahead(("ferryman", default, false), ("ferryman", default, true))) yield return part;
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Tale.Quiet.Here(w) || w.Fact("parade.end") != "" || !canvas.Sees(Amagaura.On(0, 0, -20), 110, 330)) return; string how = Answers.How(w, Hunt); float t = canvas.Time; bool fears = Fears(w); if (how == "" && !fears) return;
        foreach (var door in Homes.Harbour.Doors) if (canvas.Sees(door.Translation, 1, 60)) (how == "settled" ? Whole : Nail).Draw(canvas, door, copy: (int)door.M41);
        if (fears && Shore(0, -31.2f) is var gate && canvas.Sees(gate, 4, 160)) Shut.Draw(canvas, Matrix4x4.CreateRotationZ(.008f * Sin(t * 1.3f)) * Matrix4x4.CreateRotationY(Amagaura.Turn) * Matrix4x4.CreateTranslation(gate), moves: true);
        var o = InSand(0, 0); if (how == "killed" && canvas.Sees(o, 3, 120)) Burned.Draw(canvas, Matrix4x4.CreateTranslation(o));
        if (how == "settled" && canvas.Sees(o, 3, 120)) { Heap.Draw(canvas, Matrix4x4.CreateTranslation(o)); Rag.Draw(canvas, Matrix4x4.CreateRotationY(2.2f + .3f * Sin(t * 1.7f)) * Matrix4x4.CreateTranslation(InSand(0, .15f) + new Vector3(.05f, 0, 0)), moves: true); }
        if (!Rows(w)) return; if (w.Hour is > Mats and < 21.4f) Evening(canvas, w, t); Homeward(canvas, w); float sea = Tides.Level(w.Hour);
        for (int i = 0; i < Boats.Length; i++)
        {
            var (x, z, rests, who, hauls) = Boats[i]; var (gone, home) = Way(w, i); if (gone <= 0) continue; float full = Along(i, 99).Long; var (on, ahead_) = Smoothly(i, gone); var at = Amagaura.On(on.X, 0, on.Y); float ground = Ground.Height(at.X, at.Z) + .13f, floats = sea - .10f + .025f * Sin(t * .9f + i * 1.7f); bool land = ground > floats - .04f; at.Y = MathF.Max(ground, floats); if (!canvas.Sees(at, 5, 330)) continue;
            // Over the beach they are pulled with the bow to the sea. Where they fish they lie as the water wants.
            float leads = Atan2(ahead_.X, ahead_.Y), turn = Turned(home ? Turned(leads + PI, 0, Smooth(24, 16, gone)) : leads, rests, Smooth(full - 9, full - 1, gone)), rolls = land ? 0 : 1; bool there = gone > full - 1.5f; var before = Amagaura.On(Sin(turn), 0, Cos(turn)) - Amagaura.On(0, 0, 0);
            float slope = land ? Atan2(Ground.Height(at.X - before.X * 1.6f, at.Z - before.Z * 1.6f) - Ground.Height(at.X + before.X * 1.6f, at.Z + before.Z * 1.6f), 3.2f) * Smooth(floats - .04f, floats + .15f, ground) : 0;
            var place = Matrix4x4.CreateRotationZ(.030f * rolls * Sin(t * .7f + i * 2.1f)) * Matrix4x4.CreateRotationX(slope + .012f * rolls * Sin(t * .53f + i)) * Matrix4x4.CreateRotationY(Amagaura.Turn + turn + .05f * rolls * Sin(t * .19f + i)) * Matrix4x4.CreateTranslation(at); Hull.Draw(canvas, place, moves: true, copy: i); Flags[i % 2].Draw(canvas, Matrix4x4.CreateRotationY(-turn + 2.3f + .3f * Sin(t * .9f + i)) * Matrix4x4.CreateTranslation(.05f, 0, -2.6f) * place, moves: true, copy: i);
            bool pulls = hauls && there; var feet = Vector3.Transform(new Vector3(pulls ? .12f : land ? 1.15f : 0, Boards, pulls ? .5f : land ? .6f : -1.3f), place); if (land) feet = Ground.On(feet); if (!canvas.Sees(feet, 2, 120)) continue; var ahead = Vector3.Normalize(Vector3.TransformNormal(pulls ? Vector3.UnitX : land && home ? -Vector3.UnitZ : Vector3.UnitZ, place) with { Y = 0 });
            People.Draw(canvas, new(who, feet, ahead, null, Speed: land ? 1.15f : 0, Lean: land ? .2f : 0, Does: pulls || land ? Work.None : Work.Poles, Idles: false, Stance: pulls ? Pulls(t + i * 1.3f) : null));
        }
    }
    /// <summary>In the evening those who were out sit before their huts, two at each of three, and mend by the light of a lamp on the ground what the day has torn.</summary>
    private static void Evening(Canvas canvas, ProjectGame w, float t)
    {
        bool rains = Skies.Air.Over(w, Bay.Village).Rain > .2f; float glow = Homestead.Glow(canvas);
        // The mats stay where they are for a while.
        if (GoneIn(w) && canvas.Sees(Seat_(0), 4, 130)) for (int k = 0; k < 2; k++) { var (feet, to) = Faces(k); Mat.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(to.X, to.Z)) * Matrix4x4.CreateTranslation(feet), copy: k); }
        for (int i = 0; i < 3; i++)
        {
            var yard = Homes.Harbour.Yard(i + 2); var lamp = Ground.On(Vector3.Transform(new Vector3(0, 0, .55f), yard)); if (i != Theirs && rains || w.Hour < (i == Theirs ? Mats : 17.45f) || (i == Theirs ? GoneIn(w) : w.Hour > Sits_ + .35f * i) && !(i == Theirs && Goes(w, 1) is { Which: 2 } carries && carries.Gone < Flat_(carries.Way.Path[1] - carries.Way.Path[0])) || !canvas.Sees(lamp, 6, 130)) continue; float flicker = 1 + .06f * Sin(t * 6.1f + i * 2) + .03f * Sin(t * 14.3f + i);
            Shed.Paper.Draw(canvas, Matrix4x4.CreateTranslation(lamp + new Vector3(0, .17f, 0)), RenderPass.Color, copy: 40 + i, light: glow * flicker); canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .42f, 0), new Vector3(1, .56f, .24f) * .42f * flicker, 7.5f, false) with { Scatter = .14f, Falloff = 1.3f });
            for (int k = 0; k < 2; k++) { int s = k * 2 - 1; var feet = Ground.On(Vector3.Transform(new Vector3(s * 1.0f, 0, -.1f), yard)); var to = Vector3.Normalize((lamp - feet) with { Y = 0 }); if (i != Theirs || !GoneIn(w)) Mat.Draw(canvas, Matrix4x4.CreateRotationY(Atan2(to.X, to.Z)) * Matrix4x4.CreateTranslation(feet), copy: i * 2 + k); if (i == Theirs && (Goes(w, k) != null || w.Hour < Mats + .1f && w.Hour < 16.95f + .08f * k + Ways.Value[k].Back.Long / Seconds)) continue; People.Draw(canvas, new(Boats[i * 2 + k].Who + "/home", feet, to, k == 0 ? null : Ground.On(Vector3.Transform(new Vector3(-1.0f, 0, -.1f), yard)) + new Vector3(0, .8f, 0), true, Does: k == 0 ? Work.Mends : Work.None, Hears: k == 1)); }
        }
    }
    // ---------------------------------------------------------------- between the boats and the house

    // The two of the hut that one can enter (Homes/Menders.cs) walk each way of their day: before sunrise from the hearth to the shed, in the evening from there to the mats before the door, and when the lamp goes in, in with it.
    private const float Sits_ = 20.6f, Mats = 17.36f, Seconds = 150; private const int Theirs = 0;
    private readonly record struct Walk_(Vector3[] Path, float Door, float Long);
    private static Walk_ Laid(params Vector3[] path) { float all = 0, door = -99; var step = Menders.Step; for (int i = 1; i < path.Length; i++) { all += Flat_(path[i] - path[i - 1]); if (Flat_(path[i] - step) < .05f) door = all; } return new(path, door, all); }
    private static float Flat_(Vector3 v) => Sqrt(v.X * v.X + v.Z * v.Z);
    private static Vector3 Seat_(int k) => Ground.On(Vector3.Transform(new Vector3((k * 2 - 1) * 1.0f, 0, -.1f), Homes.Harbour.Yard(Theirs + 2)));
    private static (Vector3 Feet, Vector3 To) Faces(int k) { var feet = Seat_(k); return (feet, Vector3.Normalize((Ground.On(Vector3.Transform(new Vector3(0, 0, .55f), Homes.Harbour.Yard(Theirs + 2))) - feet) with { Y = 0 })); }
    private static readonly Lazy<(Walk_ Out, Walk_ Back, Walk_ In)[]> Ways = new(() => [.. Enumerable.Range(0, 2).Select(k =>
    {
        Vector3 In(float x, float z) => Menders.Home.On(x, 0, z); var mat = Seat_(k); var lamp = Ground.On(Vector3.Transform(new Vector3(.55f, 0, .75f), Homes.Harbour.Yard(Theirs + 2))); var boat = Shore(Shed.Middle(k) - 17.5f + 1.15f, -34.6f); Vector3[] shed = [Shore(-27.2f, -40.2f), Shore(-26.9f, -31.4f), Shore(Shed.Middle(k) - 17.5f + 1.15f, -31.4f), boat];
        Vector3[] room = [Menders.Step, In(-1.5f, 1.1f), k == 0 ? In(-.55f, -.45f) : In(.8f, 1.02f), Menders.Seat(k).At]; var foot = In(-1.5f, 4.3f);
        return (Laid([.. room.Reverse(), foot, .. shed]), Laid([.. shed.Reverse(), mat]), Laid(k == 0 ? [mat, foot, .. room] : [mat, lamp, foot, .. room]));
    })]);
    /// <summary>Which of its ways one of them is on, and how many metres along it. None while they sit, or while they are out.</summary>
    private static (Walk_ Way, int Which, float Gone, float Pace)? Goes(ProjectGame w, int k, float blend = 0)
    {
        float hour = w.Hour; if (hour is not (> 6.5f and < 7.3f or > 16.9f and < 20.8f) || !Rows(w) || hour < Mats && Answers.How(w, Hunt) == "bound" && Skies.Air.Over(w, Bay.Village).Rain > .2f) return null; var (out_, back, in_) = Ways.Value[k]; float b = blend / 60;
        if (hour < 12) { const float pace = 1.15f; float s = out_.Long - ((7.1f + .09f * k - hour) * Seconds - b) * pace; return s > 0 && s < out_.Long + .02f ? (out_, 0, s, pace) : null; }
        const float home = 1.0f; float came = ((hour - 16.95f - .08f * k) * Seconds + b) * home; if (came < back.Long + .02f) return came > 0 ? (back, 1, came, home) : null; float since = MathF.Max((hour - Sits_) * Seconds, Drops.TryGetValue(w, out var drops) && drops.Wet >= 0 ? MathF.Min((w.Tick - drops.Wet) / 60f, (came - back.Long) / home) : -1); if (since < 0) return null;
        { const float pace = .85f; float s = (since + b - (k == 0 ? 1.1f : 2.4f)) * pace; return s < in_.Long ? (in_, 2, Max(0, s), s > 0 ? pace : 0) : null; }
    }
    // When it begins to rain in the evening they go in early, and stay in. Whoever comes only then finds them inside.
    private sealed class Drop { public long Wet = -1, At = -1; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProjectGame, Drop> Drops = new();
    /// <summary>Whether they have got up in the evening to go in.</summary>
    internal static bool GoneIn(ProjectGame w) => w.Hour > Sits_ || w.Hour > Mats && Drops.TryGetValue(w, out var drops) && drops.Wet >= 0;
    public static void Forget(ProjectGame w) => Drops.Remove(w);
    /// <summary>Whether somebody is on the way just now, so that nobody else draws them.</summary>
    internal static bool Walks(ProjectGame w, int who) => Goes(w, who) != null;
    private static (Vector3 At, Vector3 Ahead) On(Vector3[] path, float s) { int k = 1; while (k < path.Length - 1 && s > Flat_(path[k] - path[k - 1])) { s -= Flat_(path[k] - path[k - 1]); k++; } var d = path[k] - path[k - 1]; return (Vector3.Lerp(path[k - 1], path[k], Math.Clamp(s / Flat_(d), 0, 1)), Vector3.Normalize(d with { Y = 0 })); }
    private static void Homeward(Canvas canvas, ProjectGame w)
    {
        for (int k = 0; k < 2; k++)
        {
            if (Goes(w, k, canvas.Blend) is not { } goes) continue; var (at, ahead) = On(goes.Way.Path, goes.Gone); if (!canvas.Sees(at, 2, 130)) continue; var (on, _) = On(goes.Way.Path, Max(0, goes.Gone - .30f)); var (to, _) = On(goes.Way.Path, Min(goes.Way.Long, goes.Gone + .30f)); var turned = (to - on) with { Y = 0 }; if (turned.Length() > .05f) ahead = Vector3.Normalize(turned); at.Y = Menders.Level(at);
            bool lamp = k == 1 && (goes.Which == 0 || goes.Which == 2 && goes.Gone > Flat_(goes.Way.Path[1] - goes.Way.Path[0])); float takes = k == 1 && goes.Which == 2 ? MathF.Exp(-4 * MathF.Pow(goes.Gone - Flat_(goes.Way.Path[1] - goes.Way.Path[0]), 2)) : 0;
            People.Draw(canvas, new(Boats[Theirs * 2 + k].Who + "/home", at, ahead, null, Speed: goes.Pace, Bow: .45f * takes, Idles: false, Stance: !lamp && takes < .05f ? null : b => b.Arm(false, Vector3.Lerp(new(-.24f, .99f, .26f), new(-.20f, .48f, .42f), takes), new(.1f, -.45f, .9f), new(.9f, 0, .2f), .7f, new(-.9f, -.5f, -.3f))));
            // The same lamp that stood between them.
            if (!lamp || !People.Has(Boats[Theirs * 2 + k].Who)) continue; float t = canvas.Time, flicker = 1 + .06f * Sin(t * 6.1f) + .03f * Sin(t * 14.3f), glow = Homestead.Glow(canvas) * flicker; var hangs = People.Tools(Boats[Theirs * 2 + k].Who + "/home").Right.Translation - new Vector3(0, .19f, 0);
            Shed.Paper.Draw(canvas, Matrix4x4.CreateRotationX(.10f * Sin(t * 5.2f)) * Matrix4x4.CreateRotationY(Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation(hangs), RenderPass.Color, moves: true, copy: 40, light: glow); canvas.Lights.Add(LocalLight.Point(hangs, new Vector3(1, .56f, .24f) * .42f * flicker, 7.5f, false) with { Scatter = .14f, Falloff = 1.3f });
        }
    }
    /// <summary>The door opens before whoever comes, and is shut behind the last.</summary>
    public static void Tick(ProjectGame w)
    {
        var drops = Drops.GetValue(w, _ => new()); if (w.Hour is < Mats or > 21) drops.Wet = -1; else if (drops.Wet < 0 && Skies.Air.Over(w, Bay.Village).Rain > .2f) drops.Wet = drops.At == w.Tick - 1 ? w.Tick : w.Tick - 9000; drops.At = w.Tick;
        if (w.Hour is not (> 6.5f and < 7.3f or > Mats and < 20.8f) || Exact.Far(w.Hunter.Feet, Menders.Home.At) > 40) return; bool near = false, shuts = false;
        for (int k = 0; k < 2; k++) if (Goes(w, k) is { } goes && goes.Way.Door > 0) { float left = goes.Way.Door - goes.Gone; near |= left < (k == 1 && goes.Which == 2 ? 3.6f : 1.5f) && left > -.9f; shuts |= left <= -.9f && left > -.95f; }
        if (near) Menders.Slide(w, true); else if (shuts && Exact.Far(w.Hunter.Feet, Menders.Step) > 1.3f) Menders.Slide(w, false);
    }

    private static readonly House Mat = new("bailed-mat", (m, _, _) => m.Box(Looks.Straw, new(.95f, .03f, .90f), new Vector3(0, .015f, .05f), new(.95f, .86f, .70f), .008f), .7f);
    private const float Boards = .235f;

    /// <summary>bailed, bailed:killed, bailed:bound and bailed:settled: from the way between the huts and the pier.</summary>
    public static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        if (words.Length > 1 && words[1] is "killed" or "bound" or "settled") { w.Facts["hunt.ladle"] = words[1]; w.Facts["ladle.shed"] = "1"; w.Facts["coast.seat"] = "1"; } var at = Shore(.8f, -43.5f); var to = Shore(6.5f, -20) - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
