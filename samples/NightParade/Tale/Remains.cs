using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Coast;
using MantisProject.Homes;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// What is left of the man who walked alone. Nobody announces it: one finds it by looking. Tokuji's cape still stands before the shut gate as he wore it, with his parcel and a cup. One can tear it from the ice at once, or
/// thaw it with bare hands, which are cold afterwards. Whoever hangs it up over his place in the bath makes the village count him. Genpachi's cape hangs in the place that is swept for a sixth boat, and drips.
/// Facts: "left.lies" is "1" once it is there, "left.cape" is torn, whole or hung, "left.how" how one got it, "left.tea" that one has seen the cup, "left.toyo" that she has seen the cape, "coast.wax" that one has his two plugs of wax, "left.bowl" that the bowl is empty.
/// Nobody ever says that he is dead, and nobody says that it was somebody's fault.
/// </summary>
internal static class Remains
{
    private sealed class Now { public float Thaw, Before; public bool Kneels, Bows; public int Wait, Drop; public string Text = ""; public long Said = -99999; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());

    // ---------------------------------------------------------------- the places

    /// <summary>On the road before the gate, where one is told to go round. He looked at the gate.</summary>
    internal static Vector3 Stood => Before(.75f, 5.3f);
    private static Vector3 Before(float x, float z) => ShutGate.On(x, z, MathF.Max(0, ShutGate.Lies(x, z)) - .012f);
    private static Vector3 Toward => Unit(Flat(ShutGate.On(.4f, 0) - ShutGate.On(.75f, 5.3f)));
    private static Matrix4x4 Facing(Vector3 way, Vector3 at) => Matrix4x4.CreateRotationY(MathF.Atan2(way.X, way.Z)) * Matrix4x4.CreateTranslation(at);
    private static Vector3 Off(float right, float ahead, float up = 0) => Ground.On(Stood + Scale(Right(Toward), right) + Scale(Toward, ahead), up);
    private static Vector3 Cup => Before(.86f, 4.62f) + new Vector3(0, .004f, 0); private static Vector3 Parcel => Before(1.36f, 5.16f);
    /// <summary>The post in the shed on which the other cape hangs, and the bowl under it.</summary>
    internal static Vector3 Hung => Amagaura.In(.17f, 0, 0); private static Vector3 Bowl => Ground.On(Amagaura.In(.44f, 0, .04f));

    /// <summary>Which of the two never arrived, if somebody could already have found out.</summary>
    internal static string Who(ProjectGame w) => w.Fact("left.lies") == "" ? "" : w.Fact("roads.lost");
    /// <summary>His cape has come to where he used to sit, and the village has to count him.</summary>
    internal static bool Counted(ProjectGame w) => w.Fact("left.cape") == "hung";
    /// <summary>Genpachi mends his nets in Amagaura only when he is at home.</summary>
    internal static bool Away(ProjectGame w) => w.Fact("roads.lost") == "genpachi" || Parting.Walks(w, "genpachi");

    // ---------------------------------------------------------------- what happens

    public static void Tick(ProjectGame w)
    {
        string lost = w.Fact("roads.lost"); if (lost == "" || w.Chapter != Chapter.Free) return; var h = w.Hunter; var n = Of(w); var place = lost == "tokuji" ? Stood : Hung; float far = Far(h.Feet, place);
        // It is there when nobody was near, and not before he can have been.
        if (w.Fact("left.lies") == "") { if (far > 120 && w.Running is not Parting && !Parting.Walks(w, lost)) w.Facts["left.lies"] = "1"; return; }
        if (lost == "tokuji") { Thaws(w, n, far); Sees(w, n); if (w.Fact("left.cape") == "") Sits(w, n, far, Off(.35f, 1.55f), Stood); return; }
        Sits(w, n, far, Amagaura.In(1.6f, 0, 4.6f), Bowl);
        if (far > 45) w.Facts.Remove("left.bowl"); else if (far < 22 && ++n.Drop % 97 == 0) w.Cue("drip", Bowl, .5f);
    }

    /// <summary>The dog sits down before it, and does not come nearer.</summary>
    private static void Sits(ProjectGame w, Now n, float far, Vector3 at, Vector3 face)
    {
        if (!n.Bows && far < 5.5f && w.Dog.Goes == null && w.Dog.Lent == null && w.Rival == null && w.Dog.Mood != Dogs.Away) { n.Bows = true; w.Dog.Visit(at, face); w.Cue("whine", w.Dog.Feet, .5f); }
        else if (n.Bows && (far > 8 || w.Rival != null)) { n.Bows = false; w.Dog.Leave(); }
    }

    private const float Long = 6.5f * 60;
    private static void Thaws(ProjectGame w, Now n, float far)
    {
        n.Before = n.Thaw; if (!n.Kneels || w.Fact("left.cape") != "") return; if (far > 1.9f || w.Rival != null) { n.Kneels = false; return; }
        n.Thaw += 1 / Long; Cold.Add(w, 1.05f / Long); if (++n.Wait % 95 == 20) w.Cue("ice-crack", Off(0, .1f, .1f), .35f); if (n.Thaw < 1) return;
        n.Kneels = false; Take(w, "whole"); w.Cue("cloth", Stood, .6f); w.Tell("It comes away whole. There is no snow under it.", 260);
    }
    private static void Take(ProjectGame w, string how) { w.Facts["left.cape"] = w.Facts["left.how"] = how; if (Of(w).Bows) { Of(w).Bows = false; w.Dog.Leave(); } }

    /// <summary>Toyo sees it when she sits below it, and not when somebody else is talking.</summary>
    private static void Sees(ProjectGame w, Now n)
    {
        if (!Counted(w) || w.Fact("left.toyo") != "" || !Bathers.Here(w) || w.VoiceTicks > 0 || w.Running != null && !Evening.Quiet(w) || Far(w.Hunter.Feet, Bathers.Peg) > 9) return; if (++n.Wait < 100) return;
        n.Wait = 0; w.Facts["left.toyo"] = "1"; n.Text = w.Fact("left.how") == "whole" ? "“Leave it there,” says Toyo. “He will want it when he gets out.”" : "“He will be cold in that,” says Toyo."; n.Said = w.Tick; w.Speak(n.Text, 300);
    }
    internal static (string Text, float Since)? Lips(ProjectGame w, string id) => id == "toyo" && Games.TryGetValue(w, out var n) && w.VoiceTicks > 0 && w.Voice == n.Text ? (n.Text, (w.Tick - n.Said) / 60f) : null;
    internal static Vector3? Voice(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text ? Bathers.Mouth("toyo") + new Vector3(0, .1f, 0) : null;

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        string lost = Who(w); if (lost == "") yield break; var feet = w.Hunter.Feet; string cape = w.Fact("left.cape");
        if (lost == "tokuji")
        {
            if (Far(feet, Stood) < 6)
            {
                yield return new("left.cup", Cup + new Vector3(0, .05f, 0), "Look closely", g => { g.Facts["left.tea"] = "1"; g.Tell("Ice, up to the edge. It is brown.", 240); }) { Reach = 2.3f };
                if (cape == "" && !Of(w).Kneels)
                {
                    yield return new("left.pull", Off(0, 0, .78f), "Pull his cape loose", g => { Take(g, "torn"); g.Cue("straw", Stood, 1); g.Cue("ice-chip", Stood, .7f); }) { Reach = 2.4f };
                    yield return new("left.thaw", Off(0, 0, .12f), "Put your hands on the ice", g => { Of(g).Kneels = true; Of(g).Wait = 0; g.Cue("ice-touch", Stood, .6f); }) { Reach = 2.6f };
                }
            }
            if (cape is "torn" or "whole" && Far(feet, Bathers.Peg) < 5) yield return new("left.hang", Bathers.Peg, "Hang up his cape", g => { g.Facts["left.cape"] = "hung"; Of(g).Wait = 0; g.Cue("cloth", Bathers.Peg, .6f); }) { Reach = 3.4f };
            yield break;
        }
        if (Far(feet, Hung) > 6) yield break;
        yield return w.Fact("coast.wax") == "" ? new("left.wax", Hung + new Vector3(0, 1.15f, 0), "Reach into his cape", g => { g.Facts["coast.wax"] = "1"; g.Cue("straw", Hung, .4f); g.Tell("Two plugs of wax, as big as the end of a finger. They are worn smooth.", 300); }) { Reach = 2.5f }
            : new("left.wax", Hung + new Vector3(0, 1.15f, 0), "Put the wax back", g => { g.Facts.Remove("coast.wax"); g.Cue("straw", Hung, .4f); }) { Reach = 2.5f };
        if (w.Fact("left.bowl") == "") yield return new("left.bowl", Bowl + new Vector3(0, .06f, 0), "Pour out the bowl", g => { g.Facts["left.bowl"] = "1"; g.Cue("splash", Bowl, .5f); }) { Reach = 2.4f };
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>His cape without him, frozen as he wore it. It kneels, one shoulder lower than the other, and the rim has frozen to the road. When it was torn the rim stays there. Ahead is Z.</summary>
    private static Vector3 Shell(float a, float down, float off = 0)
    {
        // From the neck over the shoulders and down: narrow, sloping, then wide over the arms that were folded in his lap, and out again on the ground.
        float slope = Math.Clamp(down / .34f, 0, 1), low = Math.Clamp((down - .34f) / .62f, 0, 1), side = MathF.Sin(a), front = MathF.Cos(a), wide = float.Lerp(.050f, .268f, MathF.Pow(slope, 1.25f)) - .030f * MathF.Sin(MathF.Min(1, low * 1.1f) * MathF.PI) + .055f * low * low * low + off, y = .98f - .30f * MathF.Pow(slope, 1.25f) - .68f * low - MathF.Max(0, down - .96f);
        float lean = MathF.Max(0, y) * MathF.Max(0, y); return new(side * wide * 1.24f + .11f * lean, y - .135f * side * slope * MathF.Max(0, y), front * wide * .95f + .27f * lean);
    }
    private static float Opens(float a) => MathF.Abs(MathF.IEEERemainder(a, MathF.Tau));
    private static readonly House Stiff = new("left-cape", (m, fine, _) =>
    {
        // The dark inside, so that one looks into it and not through it.
        m.Sheet(Looks.Smoked, (u, v) => Shell(.24f + u * (MathF.Tau - .48f), .02f + .92f * v, -.022f), 40, 12, Vector3.UnitY, (u, v) => new(v, u * 2), (_, _) => new(.10f, .085f, .06f, 1)); m.Sheet(Looks.Smoked, (u, v) => Shell(.24f + (1 - u) * (MathF.Tau - .48f), .02f + .92f * v, -.026f), 40, 12, Vector3.UnitY, (u, v) => new(v, u * 2), (_, _) => new(.05f, .04f, .03f, 1));
        // Straw in broad locks, tier over tier as it was tied, each with a ridge and a torn point. Snow lies where it can lie, on the shoulders and on the back, and the ends stand in rime.
        int k = 0; for (int layer = 5; layer >= 0; layer--)
        {
            float from = .015f + .142f * layer; int many = 17 + 4 * layer;
            for (int i = 0; i < many; i++, k++)
            {
                float a = (i + .5f * (layer % 2) + .35f * Maker.Dice(k, 3140)) / many * MathF.Tau; if (Opens(a) < .24f + .08f * Maker.Dice(k, 3141)) continue;
                float start = from + .02f * Maker.Dice(k, 3142), long_ = MathF.Min(.99f - start, .25f + .10f * Maker.Dice(k, 3143)), half = MathF.Tau / many * (.62f + .25f * Maker.Dice(k, 3144)), slip = .14f * (Maker.Dice(k, 3145) - .5f), off = .008f + .004f * (5 - layer) + .006f * Maker.Dice(k, 3146), loose = .035f * MathF.Pow(Maker.Dice(k, 3147), 3);
                float white = Math.Clamp((.30f - start) * 4f, 0, 1) * (Maker.Dice(k, 3148) < .45f - .3f * MathF.Cos(a) ? .85f : .12f); bool rime = start + long_ > .86f; var straw = new Vector3(.95f, .72f, .40f) * (.62f + .75f * Maker.Dice(k, 3149));
                m.Sheet(Looks.Straw, (u, v) => { float x = (u - .5f) * 2; return Shell(a + slip * v + x * half * (.72f + .5f * v) * (1 - v * v * v * v), start + long_ * v * (1 - .16f * x * x), off + .014f * (1 - MathF.Abs(x)) + loose * v * v); }, 2, 4, Vector3.UnitY, (u, v) => new(v * .3f, u * .12f + k * .13f),
                    (u, v) => new(Vector3.Lerp(straw * (.78f + .3f * (1 - v)), new(2.3f, 2.6f, 3.0f), v < .6f ? white : rime && v > .8f ? .6f : white * .3f), 1));
            }
        }
        // The cord that he tied under his chin is still tied.
        m.Cord(Looks.Rope, .0065f, Shell(-.30f, .03f, .02f), Shell(0, .055f, .035f), Shell(.30f, .03f, .02f)); foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Rope, .005f, Shell(0, .055f, .037f), Shell(s * .10f, .14f, .05f), Shell(s * .13f, .22f, .045f));
        for (int i = 0; i < 30; i++) { float a = (i + .6f * Maker.Dice(i, 3103)) / 30 * MathF.Tau, long_ = .05f + .11f * Maker.Dice(i, 3104), row = .32f + .135f * (i % 3); if (Opens(a) < .35f) continue; var p = Shell(a, row, .034f); fine.Tube(Snow.Ice, [p, p - new Vector3(0, long_ * .6f, 0), p - new Vector3(0, long_, 0)], t => .0055f * (1.02f - t), new(.4f, 1, 1), 6); }
    }, 1) { Plain = 7 };
    private static readonly House Rim = new("left-rim", (m, fine, _) =>
    {
        for (int i = 0; i < 46; i++) { float a = i / 46f * MathF.Tau, r = 1 + .06f * (Maker.Dice(i, 3110) - .5f); var p = new Vector3(MathF.Sin(a) * .335f * r, .012f, MathF.Cos(a) * .255f * r); m.Stone(Snow.Ice, p, new(.075f, .035f + .03f * Maker.Dice(i, 3111), .06f), a, .5f, new(.5f, 1, 1), 8); }
    }, .6f);
    private static readonly House Stubs = new("left-stubs", (_, fine, _) =>
    {
        for (int i = 0; i < 260; i++) { float a = Maker.Dice(i, 3120) * MathF.Tau, r = .9f + .2f * Maker.Dice(i, 3121); var p = new Vector3(MathF.Sin(a) * .335f * r, 0, MathF.Cos(a) * .255f * r); fine.Stalk(Looks.Straw, p, p + new Vector3(.05f * (Maker.Dice(i, 3122) - .5f), .05f + .13f * MathF.Pow(Maker.Dice(i, 3123), 2), .05f * (Maker.Dice(i, 3124) - .5f)), .0032f, new Vector3(1.2f, 1.1f, .85f) * (.6f + .6f * Maker.Dice(i, 3125))); }
    }, .6f);
    private static readonly House Tea = new("left-cup", (m, _, _) =>
    {
        m.Turned(Looks.Clay, default, [new(.026f, 0), new(.036f, .012f), new(.040f, .045f), new(.041f, .062f), new(.037f, .062f), new(.036f, .058f)], new(.62f, .60f, .56f), 26); // What froze in it is tea. No snow lies on it: somebody could have wiped it off.
        m.Sheet(new("ash", default) { Plain = new(new(.13f, .052f, .016f, 1), 0, .28f) }, (u, v) => new(.0378f * (1 - v) * MathF.Sin(u * MathF.Tau), .0608f + .0035f * MathF.Sin(v * MathF.PI / 2), .0378f * (1 - v) * MathF.Cos(u * MathF.Tau)), 28, 5, Vector3.UnitY, (u, v) => new(u, v), null, (u, v, n) => Unit(new Vector3(MathF.Sin(u * MathF.Tau), .55f, MathF.Cos(u * MathF.Tau))));
    }, .2f);
    /// <summary>On a peg, wet: the whole one, and the one whose rim stayed in the ice.</summary>
    private static readonly House Peg = new("left-hung", (m, _, _) => Hangs(m, 4, .34f), 1), Bare = new("left-hung-torn", (m, _, _) => Hangs(m, 2, .22f), 1);
    internal static House[] Shown => [Stiff, Peg, Bare];
    private static void Hangs(Maker m, int layers, float falls)
    {
        for (int layer = layers - 1, k = 0; layer >= 0; layer--) for (int i = 0; i < 9 + 2 * layer; i++, k++)
        {
            float t = (i + .5f + .4f * (Maker.Dice(k, 3130) - .5f)) / (9 + 2 * layer), a = (t - .5f) * 2.2f, wide = .15f + .09f * layer, half = 2.1f / (9 + 2 * layer), long_ = falls * (.75f + .6f * Maker.Dice(k, 3132)), top = .94f - layer * .19f, o = .012f * (layers - layer); var tone = new Vector3(.60f, .47f, .27f) * (.55f + .7f * Maker.Dice(k, 3135));
            m.Sheet(Looks.Straw, (u, v) => { float x = (u - .5f) * 2, b = a + x * half * (.7f + .5f * v) * (1 - v * v * v * v), w = wide + .10f * v; return new(MathF.Sin(b) * w, top - long_ * v * (1 - .16f * x * x), .05f + MathF.Cos(b) * .10f + o + .014f * (1 - MathF.Abs(x)) + .02f * v); }, 2, 4, Vector3.UnitZ, (u, v) => new(v * .3f, u * .12f + k * .13f), (_, v) => new(tone * (1.05f - .3f * v), 1));
        }
        m.Cord(Looks.Rope, .009f, new Vector3(-.15f, .93f, .09f), new Vector3(0, .98f, .12f), new Vector3(.15f, .93f, .09f)); m.Cord(Looks.Rope, .007f, new Vector3(-.03f, .97f, .11f), new Vector3(0, 1.08f, .02f), new Vector3(.03f, .97f, .11f));
    }
    private static readonly House Full = new("left-bowl", (m, _, _) => { Things.Bowl(m, Looks.Clay, .085f, .062f); }, .3f), Water = new("left-bowl-water", (m, _, _) => m.Turned(new("ash", default) { Plain = new(new(.012f, .016f, .016f, 1), 0, .04f) }, default, [new(.080f, .0595f), new(.04f, .0600f), new(0, .0601f)], null, 26), .3f);

    /// <summary>For the loading: everything here is made beside the game while one is still on the road.</summary>
    private static bool Ready(float far, params House[] all) { bool late = false; foreach (var h in all) late |= h.Beside(); return !late || far < 60; }

    /// <summary>The cape as it stood there, on its way. Nobody is in it. It goes with the step of the others.</summary>
    internal static void Goes(ProjectGame w, Canvas canvas, Vector3 feet, Vector3 ahead, float went, float looks)
    {
        float step = went / Parade.Pace * 60 / Parade.Beat * MathF.PI; var to = Unit(Flat(canvas.Eye - feet)); var way = looks > .01f ? Unit(Mix(ahead, to, looks * .9f)) : ahead;
        Stiff.Draw(canvas, Matrix4x4.CreateRotationZ(.045f * MathF.Sin(step)) * Matrix4x4.CreateRotationX(.05f) * Facing(way, feet + new Vector3(0, .42f + .025f * MathF.Abs(MathF.Cos(step)), 0)), moves: true);
    }

    internal static void Draw(ProjectGame w, Canvas canvas)
    {
        string lost = Who(w), cape = w.Fact("left.cape"); if (lost == "") return;
        if (lost == "tokuji")
        {
            if (Vector3.Distance(canvas.Eye, Stood) is < 160 and var far && Ready(far, Stiff, Rim, Tea, Stubs) && canvas.Sees(Stood, 1.5f, 120))
            {
                var at = Facing(Toward, Stood); Tea.Draw(canvas, Facing(Toward, Cup)); Rim.Draw(canvas, at); Parting.Box.Draw(canvas, Matrix4x4.CreateRotationY(.4f) * Facing(Toward, Parcel - new Vector3(0, .02f, 0)));
                float thaw = Games.TryGetValue(w, out var n) ? float.Lerp(n.Before, n.Thaw, canvas.Blend) : 0;
                if (cape == "") Stiff.Draw(canvas, Matrix4x4.CreateRotationX(.06f * thaw) * at, moves: thaw > 0); else if (w.Fact("left.how") == "torn") Stubs.Draw(canvas, at);
            }
            if (cape == "hung" && canvas.Sees(Bathers.Peg, 1.2f, 90)) Hang(canvas, w.Fact("left.how") == "torn" ? Bare : Peg, Bathers.Peg - new Vector3(0, .95f, 0), Unit(Flat(BathYard.On(BathYard.Pool.X, BathYard.Pool.Y) - Bathers.Peg)));
            return;
        }
        if (Vector3.Distance(canvas.Eye, Hung) > 160 || !Ready(Vector3.Distance(canvas.Eye, Hung), Peg, Full, Water) || !canvas.Sees(Hung, 1.6f, 120)) return;
        Hang(canvas, Peg, Hung + new Vector3(0, .72f, 0), Unit(Flat(Amagaura.In(3, 0, 0) - Hung))); Full.Draw(canvas, Matrix4x4.CreateTranslation(Bowl)); if (w.Fact("left.bowl") == "") Water.Draw(canvas, Matrix4x4.CreateTranslation(Bowl));
    }
    private static void Hang(Canvas canvas, House what, Vector3 at, Vector3 way) => what.Draw(canvas, Matrix4x4.CreateRotationZ(.012f * MathF.Sin(canvas.Time * .9f)) * Facing(way, at));
}
