using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// The den of the ape, when one comes back. What the map says about it stands there: eight bowls, stacked, beside a cold fire. Or a fire that somebody keeps. Or the big bowl, full again.
/// One thing can be done there, and it is answered behind one's back. Nobody says by whom. Below the sling lies a ninth bowl, a small one, and no line mentions it.
/// Fact "den.after": what the hunter has done ("laid", "fed", "took"), and "answered" in "den.answer" once it has been.
/// </summary>
internal static class DenAfter
{
    private const int Eight = 8; private const float Ring = 1.35f;
    private sealed class Now { public int Away; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    public static void Forget(ProjectGame w) => Games.Remove(w);

    public static Vector3 Fire => Ground.On(ProjectGame.Embers);
    private static string End(ProjectGame w) => w.Chapter != Chapter.Free || w.Fact("hunt.wake") is "" ? "" : w.Fact("hunt.ape");
    private static string Did(ProjectGame w) => w.Fact("den.after");
    private static bool Answered(ProjectGame w) => w.Fact("den.answer") != "";
    private static Vector3 Round(float turn, float far) => Ground.On(ProjectGame.Embers + new Vector3(MathF.Cos(turn) * far, 0, MathF.Sin(turn) * far));
    private static Vector3 Seat(int i) => Round(i * MathF.Tau / Eight + .25f + .10f * (Maker.Dice(i, 2301) - .5f), Ring + .12f * Maker.Dice(i, 2302));
    /// <summary>On the side from which one comes up.</summary>
    internal static Vector3 Pile => Round(2.3f, 1.25f);
    private static Vector3 Big => Round(1.9f, 1.3f);
    private static Vector3 Share => Round(2.75f, 1.65f);

    public static void Tick(ProjectGame w)
    {
        string end = End(w); if (end == "") return; w.Fire = (end is "bound" or "settled") && Far(w.Hunter.Feet, Fire) < 75; if (Did(w) == "" || Answered(w)) return;
        // It is answered while one looks elsewhere, a few steps away.
        var h = w.Hunter; var n = Games.GetValue(w, _ => new()); var to = Flat(Fire - h.Feet); bool sees = Dot(Unit(to), h.Ahead) > .2f; n.Away = Length(to) > 6 && !sees ? n.Away + 1 : 0; if (n.Away < 150) return;
        w.Facts["den.answer"] = "1"; if (Length(to) < 40) w.Cue("cup", Did(w) == "laid" ? Seat(3) : Share, .7f);
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        string end = End(w), did = Did(w); if (end == "" || Far(w.Hunter.Feet, Fire) > 5) yield break; var up = new Vector3(0, .22f, 0);
        void Done(ProjectGame g, string what, string sound, Vector3 at) { g.Facts["den.after"] = what; g.Cue(sound, at, .7f); }
        if (did == "") yield return end switch
        {
            "killed" => new("den.lay", Pile + up, "Set the eight bowls round the fire", g => { Done(g, "laid", "cup", Pile); g.Tell("They are washed.", 170); }) { Reach = 2.6f },
            "bound" => new("den.feed", Fire + up, "Lay a branch on the fire", g => { Done(g, "fed", "wood", Fire); g.Cue("burn", Fire, .5f); }) { Reach = 2.9f },
            _ => new("den.take", Big + up, "Take a handful", g => { Done(g, "took", "cloth", Big); g.Hunter.Health = MathF.Min(100, g.Hunter.Health + 40); g.Tell("Millet, with chestnuts. Still warm.", 190); }) { Reach = 2.6f },
        };
        else if (Answered(w) && did is "laid" or "fed" && Answered(w) && w.Fact("den.ate") == "") yield return new("den.eat", (did == "laid" ? Seat(3) : Share) + up, did == "laid" ? "Take the chestnut out of the bowl" : "Eat what stands there", g => { g.Facts["den.ate"] = "1"; g.Cue("cup", g.Hunter.Eyes, .6f); g.Hunter.Health = 100; g.Tell(did == "laid" ? "Roasted. In each of the eight lies one." : "Millet, and a chestnut on top. It is still warm.", 220); }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- the picture

    private static readonly House Stack = new("den-stack", (m, _, _) => { for (int i = 0; i < Eight; i++) Things.Put(m, new((i < 5 ? -.11f : .12f) + .035f * (Maker.Dice(i, 2303) - .5f), .012f + (i < 5 ? i : i - 5) * .040f, .035f * (Maker.Dice(i, 2304) - .5f)), i, q => Bowl(q, i)); }, .5f) { Casts = 0b0001 };
    private static void Bowl(Maker m, int i) => Things.Bowl(m, Looks.Bowl, .105f, .074f, i % 3 == 1 ? new Vector3(.66f, .40f, .24f) : new Vector3(.58f, .46f, .34f));
    private static readonly House[] Ones = [.. Enumerable.Range(0, 3).Select(i => new House("den-bowl-" + i, (m, _, _) => Things.Put(m, new(0, .012f, 0), i, q => Bowl(q, i)), .3f) { Casts = 0b0001 })];
    private static readonly House Small = new("den-bowl-small", (m, _, _) => Things.Put(m, new(0, .012f, 0), 0, q => Things.Bowl(q, Looks.Bowl, .050f, .036f, new(.92f, .80f, .66f))), .3f);
    private static readonly House Great_ = new("den-bowl-big", (m, _, _) => Things.Bowl(m, Looks.Bowl, .30f, .19f, new(.62f, .46f, .32f)), .6f) { Casts = 0b0001 };
    /// <summary>A heap of millet with chestnuts on it, for a bowl that is one metre wide.</summary>
    private static readonly House Food = new("den-food", (m, _, _) =>
    {
        m.Turned(Looks.Hemp, default, [new(.90f, 0), new(.78f, .16f), new(.48f, .33f), new(.20f, .41f), new(0, .43f)], new(1.25f, .98f, .55f), 22, null, .03f);
        for (int i = 0; i < 6; i++) { float a = i * 2.4f, r = i == 0 ? .05f : .28f + .30f * Maker.Dice(i, 2305); m.Stone(Looks.Fruit, new(MathF.Cos(a) * r, .43f - .33f * r * r - .02f, MathF.Sin(a) * r), new(.24f, .19f, .22f), a, .2f, new(.52f, .22f, .09f), 10); }
    }, .5f);
    private static readonly House Nut = new("den-nut", (m, _, _) => m.Stone(Looks.Fruit, new(0, .030f, 0), new(.046f, .036f, .042f), .4f, .2f, new(.52f, .22f, .09f), 10), .2f);
    public static IEnumerable<Action> Parts() { foreach (var h in (House[])[Stack, .. Ones, Small, Great_, Food, Nut]) yield return () => { while (h.Ahead()) { } }; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        string end = End(w), did = Did(w); if (end == "" || Vector3.Distance(canvas.Eye, Fire) > 45) return; bool answered = Answered(w);
        static Matrix4x4 At(Vector3 p, float turn = 0, float size = 1) => Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(p);
        var small = Ground.On(Hounds.Sling.Mouth + new Vector3(.30f, 0, .22f)); Small.Draw(canvas, At(small, .5f));
        if (end == "killed")
        {
            if (did == "") { Stack.Draw(canvas, At(Pile)); return; }
            for (int i = 0; i < Eight; i++) { var at = At(Seat(i), i * 1.3f); Ones[i % 3].Draw(canvas, at, copy: i); if (answered && !(i == 3 && w.Fact("den.ate") != "")) Nut.Draw(canvas, at, copy: i); } return;
        }
        for (int i = 0; i < Eight; i++) Ones[i % 3].Draw(canvas, At(Seat(i), i * 1.3f), copy: i);
        if (end == "bound") { if (answered) { Ones[1].Draw(canvas, At(Share, 1), copy: 9); if (w.Fact("den.ate") == "") Food.Draw(canvas, At(Share + new Vector3(0, .050f, 0), 1, .084f)); } return; }
        // Whoever has helped themselves finds it empty, and turned over.
        bool over = did == "took" && answered; Great_.Draw(canvas, over ? Matrix4x4.CreateRotationX(MathF.PI) * At(Big + new Vector3(0, .20f, 0)) : At(Big)); if (!over) Food.Draw(canvas, At(Big + new Vector3(0, .125f, 0), 0, .275f));
    }

    /// <summary>denafter:killed, :bound and :settled, with a second word once it has been answered.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string end = words.Length > 1 ? words[1] : "bound"; w.Facts["hunt.ape"] = end; w.Facts["ape.name"] = "Hihi"; foreach (string id in (string[])["hunt.wake", "hunt.home", "hunt.night"]) w.Facts[id] = "none"; w.Facts["hunt.mill"] = "settled"; w.Facts["mill.paid"] = "1";
        if (words.Length > 2) { w.Facts["den.after"] = end switch { "killed" => "laid", "bound" => "fed", _ => "took" }; w.Facts["den.answer"] = "1"; }
        var from = Round(2.25f, 4.2f); var d = Fire - from; return (from, Math.Atan2(-d.X, -d.Z));
    }
}
