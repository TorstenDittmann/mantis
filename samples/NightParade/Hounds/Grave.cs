using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A small grave in the wood above Momiji, with fresh flowers, and trodden grass to one side of it only. The dog lies down there and looks at nobody. There is nothing to do but to sit down beside him, for as long as he likes. Round the board hangs a cord like
/// his, and somebody has folded a paper into it. Whoever takes that has a charm more, and a dog that finds nothing for him any longer, until it hangs there again. At dusk one meets who brings the flowers.
/// Facts: "astray.grave" is sat when one has stayed. "grave.paper" is taken. "grave.head" is the day on which the headman saw you there, and "grave.paid" when his jug is paid for.
/// </summary>
internal sealed class Grave
{
    private static readonly ConditionalWeakTable<ProjectGame, Grave> Games = [];
    public static Grave Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    internal enum Does { Home, Kneels, Turns, Goes }
    public const int Long = 1500;
    public bool Sits => _sat >= 0;
    private bool _laid; private int _sat = -1; private Vector3 _stood; private long _rose = -99999;
    public Does Now { get; private set; } public Vector3 Feet { get; private set; } private Vector3 _before, _ahead; private int _since; private float _gone; private string _says = ""; private int _saysAt;

    /// <summary>He has got up and wants to go on. For a while he does not lie down there again.</summary>
    public static bool Rested(ProjectGame w) => w.Tick - Of(w)._rose is >= 0 and < 5400;
    public static bool Taken(ProjectGame w) => w.Fact("grave.paper") == "taken";
    /// <summary>Whether the headman is up there, and not in front of his house.</summary>
    public static bool Out(ProjectGame w, string id) => id == "tadasuke" && Games.TryGetValue(w, out var n) && n.Now != Does.Home;

    public static Vector3 At => Ground.On(Astray.Grave.To);
    /// <summary>The board looks at whoever comes.</summary>
    private static Vector3 Ahead => Scale(Astray.On(Astray.Grave, Astray.Grave.Length - 2), -1);
    private static Matrix4x4 Its => Matrix4x4.CreateRotationY(MathF.Atan2(Ahead.X, Ahead.Z)) * Matrix4x4.CreateTranslation(At);
    private static Vector3 On(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), Its);
    private static Vector3 Beside => Ground.On(On(-.85f, 0, 1.75f)); private static Vector3 Kneels => Ground.On(On(.55f, 0, 1.15f)); private static Vector3 Jug => Ground.On(On(.98f, 0, .72f));

    /// <summary>He comes by the same way every evening, with sandals, and goes back by it.</summary>
    private static void Trail(ProjectGame w)
    {
        var l = Astray.Grave; var prints = Prints.Of(w); int k = 0;
        for (int way = 0; way < 2; way++) for (float s = 1; s < l.Length - 1.4f; s += .62f, k++) { var on = Scale(Astray.On(l, s), way == 0 ? 1 : -1); var p = Ground.On(Astray.Point(l, s) + Scale(Right(Astray.On(l, s)), (way == 0 ? .34f : -.30f) + .14f * SinCos(s * .5 + way * 2).Sin) + Scale(Right(on), k % 2 == 0 ? -.10f : .10f)); prints.Leave(Prints.Before, Mark.Sandal, p, on, k % 2 == 0, way == 0 ? .50f : .40f, .98f); }
    }

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; var n = Of(w); float far = Far(w.Hunter.Feet, At); if (far > 240) n._laid = false; else if (!n._laid && far < 150) { n._laid = true; Trail(w); }
        n.Rest(w); n.Headman(w, far);
    }

    private void Rest(ProjectGame w)
    {
        if (_sat < 0) return; var h = w.Hunter; if (_sat++ == 0) { h.Seated = true; h.Low = .72f; h.Face(On(-.1f, .35f, .3f)); w.Cue("cloth", Beside, .6f); } h.Feet = h.FeetBefore = Beside; bool ends = _sat >= Long;
        // Nothing happens for a while. That is all there is to it.
        if (_sat is 420 or 980) w.Cue("leaves", On(1.5f, 1, -.6f), .3f); if (_sat == 760) w.Cue("pant", w.Dog.Feet, .25f);
        if (_sat == Long - 90) w.Cue("bell", On(0, .62f, .06f), .30f);
        if (ends) { _rose = w.Tick; w.Facts["astray.grave"] = "sat"; w.Cue("shake", w.Dog.Feet, .6f); }
        if (ends || w.Rival != null || _sat > 50 && h.Wants) { _sat = -1; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = _stood; }
    }

    private const float Comes = 18.05f, Leaves = 19.35f, Pace = 1.15f;
    private static string Today(ProjectGame w) => "d" + Astray.Day(w);
    private void Headman(ProjectGame w, float far)
    {
        _before = Feet; _since++; var h = w.Hunter; bool may = w.Running == null && !Tale.Bride.Waits(w) && !Tale.Quiet.Here(w);
        switch (Now)
        {
            case Does.Home:
                if (may && w.Hour > Comes && w.Hour < Leaves - .1f && w.Fact("grave.head") != Today(w) && far is > 45 and < 230 && Far(h.Feet, Tale.Town.Head) > 60) { (Now, _since, Feet, _before, _ahead, _gone) = (Does.Kneels, 0, Kneels, Kneels, Unit(Flat(At - Kneels)), 0); }
                break;
            case Does.Kneels:
                if (_since % 420 == 60) w.Cue("pour", Jug, .35f);
                // He is not a man who listens to the wood. Whoever comes low and slowly can watch him.
                bool sees = far < (h.Crouched ? 3.4f : Roadside.Speed(w) > 3.4f ? 15 : 8.5f); if (sees) { (Now, _since) = (Does.Turns, 0); w.Cue("cloth", Feet, .5f); w.Facts["grave.head"] = Today(w); break; }
                if (w.Hour is > Leaves or < 12 || !may) (Now, _since) = (Does.Goes, 0); break;
            case Does.Turns:
                _ahead = Turn(_ahead, Unit(Flat(h.Feet - Feet)), .06f); if (_since == 55 && w.VoiceTicks <= 0) { _says = "“They need water,” says the headman. “Somebody has to pay for the jug as well.”"; _saysAt = 0; w.Speak(_says, 330); w.Facts["grave.met"] = "1"; }
                if (_since > 400 || far > 16) (Now, _since) = (Does.Goes, 0); break;
            case Does.Goes:
                _gone += Pace / 60; var l = Astray.Grave; float left = l.Length - 1.5f - _gone; var to = left > 0 ? Astray.Point(l, left) : Roadside.On(l.Road, MathF.Max(12, l.S + left), 1.2f); var way = Flat(to - Feet); if (Length(way) > .02f) { _ahead = Turn(_ahead, Unit(way), .07f); Feet = Ground.On(Feet + Scale(Unit(way), MathF.Min(Length(way), Pace * 1.25f / 60))); }
                if (_since % 34 == 0) w.Cue("step", Feet, .25f); if (Far(h.Feet, Feet) > 95 || l.S + left < 14 || !may) Now = Does.Home; break;
        }
        _saysAt++;
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var h = w.Hunter; if (Far(h.Feet, At) > 4.5f) yield break; var n = Of(w); if (n._sat >= 0) yield break; var dog = w.Dog;
        if (w.Fact("grave.read") == "") yield return new("grave.read", On(0, .80f, .04f), "Read the board", g => { g.Facts["grave.read"] = "1"; g.Tell("She came back by herself every time.", 260); }) { Reach = 2.8f };
        else if (Taken(w)) yield return new("grave.back", On(0, .60f, .06f), "Put the paper back", g => { if (g.Charms > 0) g.Charms--; g.Facts["grave.paper"] = ""; g.Cue("paper", On(0, .6f, .06f), .6f); g.Cue("bell", On(0, .6f, .06f), .2f); }) { Reach = 2.6f };
        else yield return new("grave.paper", On(0, .60f, .06f), "Take the paper out of the cord", g => { g.Charms++; g.Facts["grave.paper"] = "taken"; g.Cue("paper", On(0, .6f, .06f), .6f); g.Cue("whine", g.Dog.Feet, .6f); }) { Reach = 2.4f };
        if ((n.Now == Does.Home || n.Now == Does.Goes && Far(n.Feet, At) > 12) && !Taken(w) && !Rested(w) && Far(dog.Feet, At) < 4) yield return new("grave.sit", Beside + new Vector3(0, .15f, 0), "Sit down beside him", g =>
        {
            var m = Of(g); (m._sat, m._stood) = (0, g.Hunter.Feet);
        }) { Reach = 2.8f };
        if (w.Fact("grave.met") != "" && w.Fact("grave.paid") == "" && n.Now is Does.Home or Does.Goes && Tale.Town.Mon(w) >= 3) yield return new("grave.pay", Jug + new Vector3(0, .12f, 0), "Put three mon under the jug", g => { g.Facts["grave.paid"] = Today(g); Tale.Town.Pay(g, -3); }) { Reach = 2.6f };
    }

    // ---------------------------------------------------------------- for the eye

    private static float Dice(int k, uint row) => Maker.Dice(k, 4401 + row);
    private const string Words = "いつもひとりで帰ってきた";
    private static readonly Look Ink = new("lacquer", default) { Plain = new(new(.022f, .020f, .020f, 1), 0, .8f) }, Red = new("lacquer", default) { Plain = new(new(.42f, .060f, .040f, 1), 0, .75f) }, Brass = new("lacquer", default) { Plain = new(new(.46f, .33f, .12f, 1), .8f, .45f) };
    private static readonly Look Petal = new("washi", new Wear(.04f, 0) { Uneven = .3f, Both = true, Tint = new(1, 1, 1, .1f), Thin = new(.30f, .28f, .20f) }), Leaf = new("washi", new Wear(.1f, 0) { Uneven = .4f, Both = true, Tint = new(.10f, .17f, .055f, .1f), Thin = new(.05f, .10f, .02f) });
    private static readonly Look Moss = new("fieldstone", new Wear(.3f, 0, 1) { Tint = new(.34f, .44f, .18f, .6f) }, .5f, true);
    private static float High(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - At.Y; }

    private static readonly House Set_ = new("dog-grave", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        // A low heap with moss on it, a ring of stones from the stream, no two alike and none heavier than one man carries.
        float Heap(float x, float z) => .14f * MathF.Exp(-(x * x / .32f + (z - .42f) * (z - .42f) / .55f)) * (1 + .15f * Maker.Wave(x * 5, z * 5, 91));
        m.Sheet(Moss, (u, v) => { float a = u * MathF.Tau, r = v * (1 + .10f * Maker.Wave(MathF.Cos(a) * 2, MathF.Sin(a) * 2, 92)), x = MathF.Cos(a) * r * .74f, z = .42f + MathF.Sin(a) * r * .98f; return new(x, High(x, z) + Heap(x, z) - .03f * v * v * v, z); }, 60, 16, Vector3.UnitY, (u, v) => new(MathF.Cos(u * MathF.Tau) * v, MathF.Sin(u * MathF.Tau) * v));
        for (int i = 0; i < 19; i++) { float a = i * MathF.Tau / 19 + .1f * (Dice(i, 1) - .5f), x = MathF.Cos(a) * .72f, z = .42f + MathF.Sin(a) * .95f, s = .085f + .055f * Dice(i, 2); if (z < -.32f && MathF.Abs(x) < .16f) continue; m.Stone(Looks.Field, new(x, High(x, z) + s * .28f, z), new(s * 1.25f, s * .85f, s), a + Dice(i, 3), .35f + .3f * Dice(i, 4), Vector3.Lerp(new(.62f, .60f, .57f), new(.92f, .90f, .86f), Dice(i, 5))); }
        // The board, hewn and planed on one side only, with a small roof against the rain. It has been renewed: the foot of the old one still stands behind it.
        m.Timber(Looks.Hinoki, new(0, -.25f, 0), new(.006f, 1.06f, -.012f), .150f, .026f, Vector3.UnitX, new(.60f, .62f, .64f), .002f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Damp, new(s * .002f, 1.105f, -.01f), new(s * .135f, 1.035f, -.01f), .115f, .014f, Vector3.UnitZ, new(.62f, .55f, .47f), .002f);
        m.Log(Looks.Damp, new(.19f, -.2f, -.16f), new(.23f, .13f, -.19f), .040f, .026f, default, new(.42f, .38f, .34f), .16f, 9);
        var files = Assets.Load(typeof(ProjectGame).Assembly); for (int i = 0; i < Words.Length && !m.Coarse; i++)
        {
            var sign = Solid.Text(Words[i].ToString(), files.Font("board"), .054f, .0008f, centered: true, curveSteps: 1).Mesh;
            fine.Add(Ink, sign, Matrix4x4.CreateRotationX(-.0092f) * Matrix4x4.CreateTranslation(.004f * MathF.Sin(i * 2.3f) + .003f, .975f - i * .0555f, .0142f - .012f * (1.225f - i * .0555f) / 1.31f), dress: false);
        }
        // The cord of a dog, washed out by some years, with its bell. It has been tied so that it does not slip.
        fine.Lash(Red, new(.003f, .262f, 0), Vector3.UnitY, .083f, .0062f, 2); fine.Cord(Red, .0055f, new(.045f, .262f, .024f), new(.058f, .205f, .034f), new(.050f, .150f, .030f)); m.Turned(Brass, new(.010f, .205f, .034f), [new(0, .050f), new(.012f, .046f), new(.021f, .030f), new(.022f, .018f), new(.014f, .003f), new(0, 0)], null, 18);
        // A flat stone before it, with a bowl.
        m.Slab(Looks.Field, new(0, High(0, 1.52f) + .015f, 1.52f), new(.25f, .05f, .17f), .1f, new(.80f, .78f, .74f)); m.Turned(Looks.Clean, new(.02f, High(0, 1.52f) + .045f, 1.50f), [new(0, .006f), new(.040f, 0), new(.045f, .010f), new(.082f, .045f), new(.088f, .058f), new(.080f, .056f), new(.04f, .016f), new(0, .013f)], new(.80f, .80f, .76f), 24);
        m.Sheet(Looks.Water, (u, v) => new(.02f + MathF.Cos(u * MathF.Tau) * v * .078f, High(0, 1.52f) + .096f, 1.50f + MathF.Sin(u * MathF.Tau) * v * .078f), 24, 1, Vector3.UnitY, (u, v) => new(u, v));
        // Two pipes of bamboo, and in them what grows in the gardens of Momiji in autumn: white and yellow, cut this morning.
        foreach (int s in (int[])[-1, 1])
        {
            float x = s * .27f, y = High(x, .02f); m.Bamboo(Looks.Bamboo, new(x, y - .1f, .02f), new(x + s * .012f, y + .24f, .03f), .030f);
            for (int i = 0; i < 6; i++) { float a = i * 2.4f + s; Vector3 foot = new(x + s * .012f, y + .20f, .03f), top = foot + new Vector3(MathF.Cos(a) * (.05f + .05f * Dice(i, 6)), .20f + .13f * Dice(i + s * 9, 7), .03f + MathF.Sin(a) * .07f); var knee = Vector3.Lerp(foot, top, .55f) + new Vector3(0, .03f, 0); fine.Tube(Leaf, [foot, knee, top], _ => .0024f, null, 5);
                Bloom(fine, top, Vector3.Normalize(top - knee + new Vector3(0, .02f, .06f)), .030f + .010f * Dice(i + s * 5, 8), i % 3 == 1, i + s * 40); for (int k = 0; k < 3; k++) { var on = Vector3.Lerp(foot, top, .35f + .2f * k); float b = a + 2 + k * 2.2f; Frond(fine, on, new(MathF.Cos(b), .35f, MathF.Sin(b)), .050f); } }
        }
    }, 1.9f) { Casts = 0b0011, Plain = 12 };
    /// <summary>A chrysanthemum: four rings of narrow petals, the inner ones still closed.</summary>
    private static void Bloom(Maker m, Vector3 at, Vector3 up, float size, bool yellow, int k)
    {
        var x = Vector3.Normalize(Vector3.Cross(up, new(.3f, .1f, .9f))); var z = Vector3.Cross(x, up); for (int ring = 0; ring < 4; ring++) for (int p = 0; p < 15 - ring * 2; p++)
        {
            float a = (p + ring * .5f) * MathF.Tau / (15 - ring * 2) + k, lift = .05f + ring * .42f + .12f * Dice(k * 31 + p + ring * 17, 9), r = size * (1 - .17f * ring); var way = Vector3.Normalize(x * MathF.Cos(a) + z * MathF.Sin(a) + up * lift); var side = Vector3.Normalize(Vector3.Cross(up, way)) * size * .115f; var tint = yellow ? new Vector4(.95f, .66f, .10f, 1) : new Vector4(.93f, .91f, .84f, 1); tint *= .82f + .18f * Dice(k + p * 3 + ring, 10); tint.W = 1;
            var base_ = at + up * ring * size * .06f; m.Quad(Petal, base_ - side * .4f, base_ + way * r * .7f - side, base_ + way * r + up * r * .12f, base_ + way * r * .7f + side, up, tint, default, new(.01f, 0), new(.01f, .01f), new(0, .01f));
        }
    }
    private static void Frond(Maker m, Vector3 at, Vector3 way, float size) { way = Vector3.Normalize(way); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)) * size * .30f; m.Quad(Leaf, at, at + way * size * .55f + side, at + way * size - new Vector3(0, size * .25f, 0), at + way * size * .55f - side, Vector3.UnitY, Vector4.One, default, new(.02f, 0), new(.02f, .02f), new(0, .02f)); }

    private static readonly House Slip_ = new("grave-paper", (m, _, _) => m.Sheet(Looks.Paper, (u, v) => new((u - .5f) * .034f + .006f * v, (v - .5f) * .12f, .0035f * MathF.Sin(u * MathF.PI) + .006f * v), 8, 10, Vector3.UnitZ, (u, v) => new(u * .05f, v * .12f), (_, _) => new(1, .95f, .85f, 1)), .2f),
        Old = Jug_("grave-jug", Looks.Jar, new(.62f, .56f, .50f)), New_ = Jug_("grave-jug-new", Looks.Clean, new(.72f, .82f, .92f));
    private static readonly House Lamp = new("grave-lamp", (m, _, _) => Things.Lamp(m), .4f) { Throws = false };
    private static House Jug_(string name, Look look, Vector3 tint) => new(name, (m, _, _) => m.Turned(look, default, [new(0, .008f), new(.055f, 0), new(.085f, .05f), new(.098f, .12f), new(.080f, .19f), new(.036f, .225f), new(.032f, .262f), new(.043f, .280f), new(.034f, .278f), new(.026f, .22f)], tint, 30), .3f);

    public static IEnumerable<Action> Parts() { yield return () => { while (Set_.Ahead()) { } }; yield return () => { while (Slip_.Ahead()) { } while (Old.Ahead()) { } while (New_.Ahead()) { } while (Lamp.Ahead()) { } }; }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var n = Of(w); if (n.Now != Does.Home && canvas.Sees(n.Feet + new Vector3(0, .8f, 0), 1.2f, 110)) { var feet = canvas.Between(n._before, n.Feet); bool near = n.Now == Does.Turns; People.Draw(canvas, new("tadasuke", feet, n._ahead, near ? canvas.Eye : null, n.Now == Does.Kneels || near && n._since < 45, w.VoiceTicks > 0 && near ? n._says : null, n._saysAt / 60f, Bow: n.Now == Does.Kneels ? .34f : 0, Speed: Far(n._before, n.Feet) * 60, Idles: false)); }
        if (!canvas.Sees(At + new Vector3(0, .5f, 0), 1.6f, 90)) return; Set_.Draw(canvas, Its); if (!Taken(w)) Slip_.Draw(canvas, Matrix4x4.CreateRotationZ(.25f) * Matrix4x4.CreateTranslation(-.052f, .275f, .026f) * Its);
        // He has brought a light with him, and he leaves it here for the night.
        if (n.Now != Does.Home || w.Hour is > Leaves or < 4.8f) { bool stays = n.Now is Does.Home or Does.Goes; var lamp = Ground.On(stays ? On(.62f, 0, .62f) : On(1.02f, 0, 1.42f)); Lamp.Draw(canvas, Matrix4x4.CreateScale(.55f) * Matrix4x4.CreateTranslation(lamp)); float flicker = 1 + .05f * MathF.Sin(canvas.Time * 11) + .03f * MathF.Sin(canvas.Time * 23); canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(0, .24f, 0), new Vector3(1, .56f, .24f) * (stays ? .16f : .05f) * flicker, 8, shadows: Vector3.Distance(lamp, canvas.Eye) < 16)); }
        bool carries = n.Now == Does.Goes; if (!carries) (w.Fact("grave.paid") is { Length: > 0 } day && day != Today(w) ? New_ : Old).Draw(canvas, Matrix4x4.CreateTranslation(Jug));
    }
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words.Contains("dusk")) w.Facts["hunt.ape"] = "settled"; if (words.Contains("met")) { w.Facts["grave.met"] = "1"; w.Facts["mon"] = "20"; } if (words.Contains("sits")) { Astray.Eager = true; w.Facts["seen.ridge"] = "1"; var n = Of(w); (n._sat, n._stood) = (0, Beside); var d = On(-.1f, 0, .3f) - Beside; return (Beside, Math.Atan2(-d.X, -d.Z)); }
        return Astray.Stage(w, Astray.Grave, words);
    }
}
