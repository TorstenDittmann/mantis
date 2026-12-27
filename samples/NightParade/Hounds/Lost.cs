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
    /// <summary>The bog behind the hole: that is what she ran out onto. Its level is that of the marsh.</summary>
    internal static readonly Vector3 Bog = new(-117.27f, 1.97f, 511.47f); private static readonly Vector3 Out = new(.880f, 0, .475f), Across = new(-.475f, 0, .880f);
    private static Vector3 In(float side, float up, float far) => Bog + Out * far + Across * side + new Vector3(0, up, 0);
    public static float Dig(float x, float z, float land) { float dx = x - Bog.X, dz = z - Bog.Z, d = dx * dx + dz * dz; return d > 12.25f ? land : land - .24f * MathF.Min(1, 1.6f * (1 - d / 12.25f)); }
    public static bool Bare(Vector3 p) => Far(p, Bog) < 3.5f || Far(p, Astray.Child.To) < 1.1f;
    public static IEnumerable<Pillar> Solids() { yield return new(In(2.1f, 0, 2.5f), .30f, 2.2f, Pillar.Post); }
    /// <summary>Where the pinwheel stands, just out of reach of an arm.</summary>
    private static Vector3 Wheel => In(-.55f, 1.30f, -.35f);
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
        if (far < 16 && w.Tick % 100 == 0 && !Tale.Quiet.Here(w)) w.Cue("paper", Wheel, .10f); if (far < 5 && Astray.Done(w, "child") && Dot(Unit(Flat(Wheel - w.Hunter.Feet)), w.Hunter.Ahead) > .8f) w.Once("The pinwheel stands where she could not reach it either.", 240);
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

    private static readonly Look Water = new("clay", default) { Plain = new(new(.055f, .050f, .040f, 1), 0, .16f) }, Weed = new("washi", new Wear(.1f, 0) { Uneven = .8f, Tint = new(.30f, .42f, .12f, .95f) }), Alder = new("cedar", new Wear(.6f, .3f) { Uneven = 1, Relief = 1.2f, Tint = new(.26f, .24f, .27f, 1) }), Break = new("cedar", new Wear(.2f, .2f) { Uneven = .6f, Tint = new(.86f, .62f, .40f, 1) }), Leaf = new("washi", new Wear(.1f, 0) { Uneven = .4f, Both = true, Tint = new(1, 1, 1, .95f) });
    /// <summary>Black water between reeds, a dead alder that leans over it, and the branch he broke off and laid across the mud to get to her.</summary>
    private static readonly House Reeds = new("child-bog", (m, fine, _) =>
    {
        Few.Steps(m, fine); float High(float x, float z) => Ground.Height(Bog.X + x, Bog.Z + z) - Bog.Y; static Vector3 L(float side, float up, float far) => Out * far + Across * side + new Vector3(0, up, 0);
        m.Sheet(Water, (u, v) => { float a = u * MathF.Tau, r = v * 3.25f; return new(MathF.Cos(a) * r, -.02f, MathF.Sin(a) * r); }, 40, 8, Vector3.UnitY, (u, v) => new(u, v));
        // Where nobody has stirred it the water is green.
        for (int i = 0; i < 15; i++) { float a = i * 2.4f, r = .8f + 2.0f * MathF.Sqrt(Dice(i, 70)), big = .16f + .42f * Dice(i, 71); var at = L(MathF.Sin(a) * r, 0, MathF.Cos(a) * r); if (Length(at - L(-.3f, 0, -1.5f)) < 1.2f) continue; int k = i; m.Sheet(Weed, (u, v) => { float b = u * MathF.Tau, q = v * big * (1 + .22f * MathF.Sin(b * 3 + k) + .12f * MathF.Sin(b * 7 + k)); return at + new Vector3(MathF.Cos(b) * q, -.008f, MathF.Sin(b) * q); }, 22, 3, Vector3.UnitY, (u, v) => new(u * .3f, v * .3f), (u, v) => new(Vector3.Lerp(new(.75f, .85f, .6f), new(1.35f, 1.4f, .8f), v > .6f ? 1 : Dice(k, 72)), 1)); }
        for (int i = 0; i < 230; i++)
        {
            // In clumps, tall at the back, and none where one comes from.
            float c = (i % 13) * .483f * 1.0f - 1.15f + .22f * Dice(i % 13, 73), a = c + .30f * (Dice(i, 74) - .5f), r = 2.55f + .55f * Dice(i % 13, 75) + .55f * (Dice(i, 76) - .5f); if (MathF.Cos(a) < -.55f) continue; var foot = L(MathF.Sin(a) * r, 0, MathF.Cos(a) * r); foot.Y = MathF.Max(-.05f, High(foot.X, foot.Z));
            float tall = (.8f + .9f * Dice(i, 77)) * (MathF.Cos(a) > 0 ? 1.15f : .75f), t = Dice(i, 78) * MathF.Tau; var lean = new Vector3(MathF.Sin(t), 0, MathF.Cos(t)) * (.12f + .22f * Dice(i, 79)); var top = foot + lean * tall + new Vector3(0, tall, 0); var tint = Vector3.Lerp(new(.62f, .85f, .34f), new(1.75f, 1.45f, .75f), Dice(i, 80) > .80f ? .9f : Dice(i, 81) * .30f);
            m.Stalk(Looks.Grey, foot, top, .017f + .012f * Dice(i, 82), tint, lean * .35f); if (i % 9 != 0) continue; var up = Unit(top - foot); fine.Stalk(Looks.Grey, top - up * .1f, top + up * .24f, .008f, tint); fine.Tube(Alder, [top - up * .02f, top + up * .03f, top + up * .13f, top + up * .17f], q => .019f * MathF.Sqrt(MathF.Max(.05f, 1 - MathF.Pow(2 * q - 1, 6))), new(1.5f, .85f, .5f), 8, null, i, true);
        }
        var root = L(2.1f, 0, 2.5f); root.Y = High(root.X, root.Z) - .1f; Vector3[] trunk = [root, root + L(-.12f, .8f, -.10f), root + L(-.42f, 1.75f, -.42f), root + L(-1.05f, 2.75f, -.95f), root + L(-1.95f, 3.45f, -1.55f), root + L(-2.9f, 3.85f, -2.1f)];
        m.Tube(Alder, trunk, t => .26f * (1 - .80f * t) + .20f * MathF.Exp(-t * 16), null, 14, (a, t) => 1 + .10f * MathF.Sin(a * MathF.Tau * 5 + t * 7), 5, true); for (int i = 0; i < 5; i++) { float a = i * 1.26f + .4f; m.Log(Alder, root + new Vector3(0, .28f, 0), root + new Vector3(MathF.Sin(a) * .75f, -.02f, MathF.Cos(a) * .75f), .12f, .03f, new(0, .08f, 0), null, .1f, 7); }
        for (int i = 0; i < 11; i++) { float t = .38f + .056f * i; float at = t * 5; int k = Math.Min(4, (int)at); var from = Vector3.Lerp(trunk[k], trunk[k + 1], at - k); int s = i % 2 * 2 - 1; float l = 1.5f - .9f * t + .5f * Dice(i, 90); var to = from + L(s * l * (.55f + .3f * Dice(i, 91)), l * (.25f + .5f * Dice(i, 92)), -l * .35f); m.Log(Alder, from, to, .055f * (1.25f - t), .012f, new(0, .10f, 0), null, .08f, 6); for (int j = 0; j < 3; j++) { var half = Vector3.Lerp(from, to, .45f + .2f * j); fine.Log(Alder, half, half + L((Dice(i * 3 + j, 93) - .5f) * .9f, .15f + .35f * Dice(i * 3 + j, 94), -.30f * Dice(i * 3 + j, 95)), .012f, .004f, default, null, .05f, 5); } }
        // The scar on the trunk, and what was torn off it.
        var scar = Vector3.Lerp(trunk[1], trunk[2], .6f); m.Stone(Break, scar + L(-.10f, .02f, -.14f), new(.10f, .13f, .10f), 0, .5f, new(1.5f, 1.35f, 1.1f), 10); Vector3 A = L(-.95f, .10f, -3.35f), B = L(-.20f, .06f, -.75f); m.Log(Alder, A, B, .075f, .035f, new(.04f, .05f, 0), null, .12f, 9); m.Stone(Break, A, new(.075f, .075f, .05f), 0, .6f, new(1.6f, 1.4f, 1.1f), 8);
        for (int i = 0; i < 4; i++) m.Log(Break, A, A + L(-.10f + .06f * i, .05f * (i % 3 - 1), -.22f - .10f * Dice(i, 96)), .022f, .004f, default, new(1.7f, 1.45f, 1.1f), .1f, 5); for (int i = 0; i < 6; i++) { var p = Vector3.Lerp(A, B, .35f + .12f * i); m.Log(Alder, p, p + L((i % 2 == 0 ? 1 : -1) * (.35f + .3f * Dice(i, 97)), .04f + .28f * Dice(i, 98), .35f), .022f, .006f, default, null, .1f, 5); }
        // Its stem, pushed into the mud by a small hand that wanted it to stand.
        m.Tube(Looks.Bamboo, [Wheel - Bog - new Vector3(.03f, 1.5f, .05f), Wheel - Bog + new Vector3(.01f, -.5f, 0), Wheel - Bog], _ => .010f, new(1.1f, 1.0f, .7f), 7, null, 1, true);
    }, 4.5f) { Casts = 0b0011 };
    /// <summary>Four corners of red paper folded to the middle.</summary>
    private static readonly House Turns = new("child-wheel", (m, _, _) =>
    {
        for (int k = 0; k < 4; k++) { float q = k * MathF.PI / 2; Vector3 P(float x, float y, float z) => new(x * MathF.Cos(q) - y * MathF.Sin(q), x * MathF.Sin(q) + y * MathF.Cos(q), z); int one = k; m.Sheet(Leaf, (u, v) => { float x = .23f * v, y = .20f * v * (1 - u); return P(x - .10f * u * v, y, .075f * MathF.Sin(MathF.PI * u) * v + .012f); }, 7, 6, Vector3.UnitZ, (u, v) => new(u * .3f, v * .3f), (u, v) => new(one % 2 == 0 ? new Vector3(1.0f, .10f, .07f) : v > .72f ? new Vector3(1.0f, .10f, .07f) : new Vector3(1.0f, .93f, .82f), 1)); }
        m.Stone(Break, new(0, 0, .03f), new(.018f, .018f, .018f), 0, 0, null, 8);
    }, .9f) { Casts = 0b0001 };

    public static IEnumerable<Action> Parts() { yield return () => { while (Mire.Ahead()) { } while (One.Ahead()) { } while (Turns.Ahead()) { } }; yield return () => { while (Reeds.Ahead()) { } }; }
    
    private static void Stand(Canvas canvas, Vector3 at, float turn, float lean = 0) => One.Draw(canvas, Matrix4x4.CreateRotationZ(lean) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at));
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (canvas.Sees(Hole, 1.5f, 60)) { Mire.Draw(canvas, Matrix4x4.CreateTranslation(Hole)); if (!Astray.Done(w, "child")) Stand(canvas, Lies + new Vector3(0, .055f + .022f * Games.GetValue(w, _ => new()).Pulls, 0), Turned, .95f); }
        if (canvas.Sees(Bog, 5, 170))
        {
            // The wind comes in long breaths, and between them it almost stands.
            float t = canvas.Time, spin = t * 3.4f + 2.6f * MathF.Sin(t * .43f) + 1.1f * MathF.Sin(t * 1.13f); Reeds.Draw(canvas, Matrix4x4.CreateTranslation(Bog)); Turns.Draw(canvas, Matrix4x4.CreateScale(1.35f) * Matrix4x4.CreateRotationZ(spin) * Matrix4x4.CreateRotationY(MathF.Atan2(-Out.X, -Out.Z) + .25f) * Matrix4x4.CreateTranslation(Wheel - Out * .02f));
        }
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
