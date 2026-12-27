using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Coast;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Two sets of prints that leave the road near the marsh, small ones beside large ones, and later only the large ones. Everything stands in the ground: where the small ones ran ahead, where the large ones stopped and then ran too, and how
/// deep they are on the way back. In the mud stands a child's sandal. In Amagaura two people know more, and both say something else.
/// Facts: "astray.child" is "up" when one has the sandal, "child.sandal" is given, kept or cape, "child.asked" and "child.shown" what one has done with it.
/// </summary>
internal static class Lost
{
    private sealed class Now { public bool Laid; public int Pulls; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Vector3 Hole => Ground.On(Astray.Child.To);
    /// <summary>It sticks upright in the near edge of the mud, where one comes from.</summary>
    internal static Vector3 Lies { get { var way = Astray.On(Astray.Child, Astray.Child.Length); return Ground.On(Hole + Scale(way, -.50f) + Scale(Right(way), .10f)); } }
    private static float Turned { get { var way = Astray.On(Astray.Child, Astray.Child.Length); return MathF.Atan2(-way.Z, way.X); } }
    internal static bool Has(ProjectGame w) => w.Fact("astray.child") == "up" && w.Fact("child.sandal") == "";

    // ---------------------------------------------------------------- what the ground says

    /// <summary>Up to here they go side by side, and here the larger one stands still, as parts of the way.</summary>
    private const float Beside = .44f, Stands = .62f;
    private static void Trail(ProjectGame w)
    {
        var l = Astray.Child; var prints = Prints.Of(w); float all = l.Length; int k = 0; void Put(Mark mark, Vector3 at, Vector3 on, float side, float deep, float size) { if (prints.Leave(Prints.Before, mark, Ground.On(at + Scale(Right(on), side + (k % 2 == 0 ? -.10f : .10f) * size)), on, k % 2 == 0, deep, size) is var p) p.Lasts = p.Floods = true; k++; }
        // He goes on steadily. The child hops, goes round something, stays behind and catches up.
        for (float s = 1; s < all * Stands; s += .68f) Put(Mark.Sandal, Astray.Point(l, s), Astray.On(l, s), -.55f, .58f, 1);
        for (float s = 1.2f; s < all * Beside; s += .36f) { float sway = .55f + .38f * SinCos(s * .75).Sin + .25f * SinCos(s * .31 + 1).Sin; var on = Unit(Astray.On(l, s) + Scale(Right(Astray.On(l, s)), .28f * SinCos(s * .75).Cos)); Put(Mark.Sandal, Astray.Point(l, s), on, sway, .44f, .60f); }
        // Something hopped there. A child runs after it, in long steps, in a bow of its own.
        for (float s = all * Beside; s < all - .3f; s += .62f) { float t = (s - all * Beside) / (all * (1 - Beside)); Put(Mark.Sandal, Astray.Point(l, s), Astray.On(l, s), .55f + 2.2f * SinCos(t * 3.1416).Sin - .55f * t, .48f + .4f * t * t, .60f); }
        // He has stood there and called. Then he ran as well.
        var stop = Astray.Point(l, all * Stands); var way = Astray.On(l, all * Stands); foreach (float s in (float[])[0, .02f, .05f]) { Put(Mark.Sandal, stop + Scale(way, s), way, -.55f, .80f, 1); Put(Mark.Sandal, stop + Scale(way, s + .04f), way, -.55f, .80f, 1); }
        for (float s = all * Stands + 1.0f; s < all - .9f; s += 1.12f) Put(Mark.Sandal, Astray.Point(l, s), Astray.On(l, s), -.55f + .4f * (s / all - Stands), .84f, 1.04f);
        // And back, not to the road but home. Short steps, as deep as a man makes them who carries something, and none beside them.
        var at = Hole + Scale(way, -.7f); for (int i = 0; i < 62; i++) { var to = Unit(Flat(Amagaura.In(0, 0, 0) - at)); to = Unit(to + Scale(Right(to), .30f * SinCos(i * .16).Sin)); at = Ground.On(at + Scale(to, .50f)); if (i > 0) Put(Mark.Sandal, at, to, 0, 1, 1.06f); }
    }

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Tick % 20 != 0) return; var n = Games.GetValue(w, _ => new()); float far = Far(w.Hunter.Feet, Hole); if (far > 240) n.Laid = false; else if (!n.Laid && far < 205) { n.Laid = true; Trail(w); }
        // If the one who carried her is not there any more, it is where he used to hang his cape.
        if (w.Fact("child.sandal") == "kept" && Far(w.Hunter.Feet, Tale.Remains.Hung) > 130) w.Facts["child.sandal"] = "cape";
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var h = w.Hunter; var l = Astray.Child;
        if (Far(h.Feet, Hole) < 4 && !Astray.Done(w, "child")) yield return new("child.sandal", Lies + new Vector3(0, .05f, 0), "Pull it out of the mud", g =>
        {
            var n = Games.GetValue(g, _ => new()); g.Cue(n.Pulls == 0 ? "mud-pull" : "mud-yields", Hole, 1); g.Cue("splash", Hole, .25f); if (++n.Pulls < 2) { g.Tell("It holds on. Somebody was pulled out of it upwards.", 230); return; } g.Facts["astray.child"] = "up"; g.Tell("As long as your hand. The strap is new, and tied with a double knot.", 260);
        }) { Reach = 2.6f };
        if (Far(h.Feet, l.To) < l.Length && w.Fact("child.read") == "" && Ground.On(Astray.Point(l, l.Length * Stands) - Scale(Right(Astray.On(l, l.Length * Stands)), .55f)) is var stood && Far(h.Feet, stood) < 3) yield return new("child.read", stood, "Put your foot into the print", g => { g.Facts["child.read"] = "1"; g.Cue("cloth", stood, .3f); g.Tell("He has stood here. After that the steps are twice as long.", 250); }) { Reach = 2.4f };
        if (!Has(w) || Far(h.Feet, Amagaura.In(0, 0, 0)) > 90) yield break;
        var village = Neighbours.Of(w); bool lost = w.Fact("roads.lost") == "genpachi";
        if (village["umi"] is { Settled: true } umi && Far(h.Feet, umi.Feet) < 3.2f && w.VoiceTicks <= 0)
        {
            var face = umi.Feet + new Vector3(0, .62f, 0); if (w.Fact("child.asked") == "") yield return new("child.ask", face, "Ask whose sandal it is", g => { g.Facts["child.asked"] = "1"; g.Speak("“I lost it,” says Umi. “In the sea.” She looks at the hill while she says it.", 330); }) { Reach = 2.9f };
            else yield return new("child.give", face, "Give her the sandal", g => { g.Facts["child.sandal"] = lost ? "kept" : "given"; g.Cue("straw", umi.Feet, .6f); if (lost) g.Tell("She does not put it on.", 220); }) { Reach = 2.9f };
        }
        if (village["genpachi"] is { Settled: true } old && Far(h.Feet, old.Feet) < 3 && w.VoiceTicks <= 0 && w.Fact("child.shown") == "") yield return new("child.show", old.Feet + new Vector3(0, .75f, 0), "Show him the sandal", g => { g.Facts["child.shown"] = "1"; g.Speak("“What?” says Genpachi. “I hear nothing.” You have not said anything.", 330); }) { Reach = 2.8f };
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 4201 + row);
    private static readonly Look Mud = new("clay", default) { Plain = new(new(.165f, .125f, .090f, 1), 0, .22f) }, Wet = new("clay", default) { Plain = new(new(.105f, .078f, .052f, 1), 0, .72f) }, Red = new("lacquer", default) { Plain = new(new(.80f, .045f, .030f, 1), 0, .7f) };
    /// <summary>Where the ground gave way: a bowl of mud, a rim that was pressed up, the place of a knee, and four grooves of fingers.</summary>
    private static readonly House Mire = new("child-mire", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        float Rim(float a) => .46f * (1 + .14f * MathF.Sin(a * 3 + 1) + .08f * MathF.Sin(a * 5 + 2)); float High(float x, float z) => Ground.Height(Hole.X + x, Hole.Z + z) - Hole.Y;
        m.Sheet(Mud, (u, v) => { float a = u * MathF.Tau, r = v * Rim(a) * 1.02f; float x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; return new(x, High(0, 0) + .012f + .010f * MathF.Exp(-(x * x + z * z) / .02f) + .003f * MathF.Sin(r * 60) * MathF.Exp(-r * 4), z); }, 48, 14, Vector3.UnitY, (u, v) => new(u, v));
        m.Sheet(Wet, (u, v) => { float a = u * MathF.Tau, r = Rim(a) * (.94f + v * (.34f + .22f * Maker.Wave(MathF.Cos(a) * 2.3f, MathF.Sin(a) * 2.3f, 63))), lump = MathF.Sin(v * MathF.PI); float x = MathF.Cos(a) * r, z = MathF.Sin(a) * r; return new(x, High(x, z) + (v < .02f ? .004f : -.006f) + lump * .62f * (.020f + .016f * Maker.Wave(x * 6, z * 6, 61) + .016f * Maker.Wave(x * 17, z * 17, 62) + .008f * Maker.Wave(x * 41, z * 41, 64)), z); }, 64, 10, Vector3.UnitY, (u, v) => new(u * 4, v));
        for (int i = 0; i < 4; i++) { float x = -.30f + i * .035f; fine.Tube(Wet, [new(x, High(x, .50f) + .020f, .50f), new(x + .01f, High(x, .62f) + .036f, .62f), new(x + .015f, High(x, .80f) + .020f, .80f)], t => .012f * MathF.Sin(MathF.PI * (.15f + .7f * t)), null, 7, null, i, true); }
        for (int i = 0; i < 40; i++) { float a = MathF.Tau * Dice(i, 1), r = Rim(a) * (1.2f + 1.0f * Dice(i, 2)); float x = MathF.Cos(a) * r, z = MathF.Sin(a) * r, s = .012f + .022f * Dice(i, 3) * Dice(i, 4); m.Stone(Wet, new(x, High(x, z) + s * .25f, z), new(s * 2, s, s * 1.6f), i, .3f, null, 8); }
    }, 1.3f) { Casts = 0b0011, Plain = 12 }, One = new("child-sandal", (m, fine, _) => { Few.Steps(m, fine); Things.Sandal(m, .185f); foreach (int s in (int[])[-1, 1]) fine.Cord(Red, .0062f, new(-.028f, .012f, s * .030f), new(-.035f, .050f, s * .018f), new(-.030f, .062f, 0)); fine.Cord(Red, .0055f, new(-.030f, .062f, 0), new(.004f, .088f, .034f), new(-.018f, .052f, .020f), new(-.030f, .062f, 0), new(-.050f, .086f, -.034f), new(-.058f, .050f, -.014f), new(-.030f, .062f, 0)); foreach (int s in (int[])[-1, 1]) fine.Cord(Red, .0042f, new(-.030f, .062f, 0), new(-.050f, .050f, s * .030f), new(-.062f, .020f, s * .050f)); }, .2f) { Casts = 0b0001 };

    public static IEnumerable<Action> Parts() { yield return () => { while (Mire.Ahead()) { } while (One.Ahead()) { } }; }
    
    private static void Stand(Canvas canvas, Vector3 at, float turn, float lean = 0) => One.Draw(canvas, Matrix4x4.CreateRotationZ(lean) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at));
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (canvas.Sees(Hole, 1.5f, 60)) { Mire.Draw(canvas, Matrix4x4.CreateTranslation(Hole)); if (!Astray.Done(w, "child")) Stand(canvas, Lies + new Vector3(0, .055f + .022f * Games.GetValue(w, _ => new()).Pulls, 0), Turned, .95f); }
        // Beside her on the porch stands one, until it is two.
        string end = w.Fact("child.sandal"); if (end == "cape") { var hung = Tale.Remains.Hung; if (canvas.Sees(hung, 1, 30)) Stand(canvas, Ground.On(hung + new Vector3(.22f, 0, .16f)) + new Vector3(0, .01f, 0), .4f); }
        if (Vector3.Distance(canvas.Eye, Amagaura.In(0, 0, 0)) > 110) return; var umi = Neighbours.Of(w)["umi"]; if (umi is not { Settled: true, At.Sits: true } || !canvas.Sees(umi.Feet, 1, 25)) return;
        var beside = umi.Feet + Scale(Right(umi.Ahead), .36f) + Scale(umi.Ahead, .10f); float turn = MathF.Atan2(-umi.Ahead.Z, umi.Ahead.X); Stand(canvas, beside, turn); if (end is "given") Stand(canvas, beside + Scale(Right(umi.Ahead), .085f), turn + .06f);
    }
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Contains("up")) w.Facts["astray.child"] = "up"; if (words.Contains("umi")) { w.Facts["astray.child"] = "up"; w.Facts["seen.ridge"] = "1"; var at = Isa.Home.On(3.4f, 0, 5.6f); var to = Isa.Home.On(3.25f, 0, 3.35f) - at; return (Ground.On(at), Math.Atan2(-to.X, -to.Z)); } return Astray.Stage(w, Astray.Child, words);
    }
}
