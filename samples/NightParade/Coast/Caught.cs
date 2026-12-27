using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using MantisProject.Yokai;
using static System.MathF;

namespace MantisProject.Coast;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A net in the narrows of the bay that nobody in the village has set. Nine floats lie in a row, and now and then something pulls two of them under. From one's own boat one can take hold of it and haul:
/// pull while the cord is slack, and give way when it pulls back. What comes up is a hand. It has not pulled at the net, the net has held it, for nine years.
/// Whoever cuts the cord is thanked as at a table, with two knocks on the wood, and from then on the net is always full. The man who mends nets on the shore knows the knots.
/// Facts: "net.end" is cut, "net.told" when Genpachi has seen the cord, "net.fish" when it was emptied today.
/// </summary>
internal sealed class Caught
{
    private static readonly ConditionalWeakTable<ProjectGame, Caught> Games = [];
    public static Caught Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    private const int Floats = 9; private const float Gap = 5.5f, Stands = -2.05f;
    private static readonly Vector3 From = new(-156, 0, 751), Along = Exact.Unit(new Vector3(44, 0, 7)); public static readonly Vector3 Middle = From + Along * (Gap * (Floats - 1) / 2) + new Vector3(0, Island.Isle.Sea, 0);
    private static bool Free(ProjectGame w) => w.Fact("net.end") != "";

    // ---------------------------------------------------------------- hauling

    /// <summary>Whether the hands have it, on which side of the boat, how much of it has come in, from 0 to 1, and how hard the other end pulls.</summary>
    internal bool Ripe => _hand > 50; internal Vector3 Knife(ProjectGame w) => Mine.Of(w).To(Rail(.12f)); internal float Tug => _tug; public bool Held { get; private set; } public int Side { get; private set; } = 1; public float In { get; private set; } private float _inWas, _tug, _tugWas, _reach, _reachWas, _ran; private int _turn, _slack = 150, _strain, _still, _hand, _cut, _dips, _source = 3, _wait = 300; private uint _dice;
    private const int Warns = 24, Tugs = 74, Thanks = 420;
    /// <summary>The point of the row of floats that is nearest to a place.</summary>
    /// <summary>The place of the net that lies nearest to the hands.</summary>
    internal static Vector3 Reaches(ProjectGame w)
    {
        // With the boat right above it, it comes up beside the rail, and nobody has to look between their own feet.
        var boat = Mine.Of(w); var stands = boat.To(new(0, 0, Stands)); var at = Near(stands); if (Exact.Far(at, stands) < 1.3f) at = boat.To(new(Vector3.Dot(at - stands, boat.To(Vector3.UnitX) - boat.To(default)) < 0 ? -1.3f : 1.3f, 0, Stands)); return at with { Y = Tides.Level(w) + .1f };
    }
    private static Vector3 Near(Vector3 p) { float t = Math.Clamp(Vector3.Dot(p - From, Along with { Y = 0 }), 2, Gap * (Floats - 1) - 2); return From + Along * t; }
    /// <summary>In the numbers of the boat: where the hands have it, and where it goes into the water.</summary>
    private Vector3 Hands => new(Side * .34f - .06f, 1.44f - .10f * _tug, Stands + .02f); private Vector3 Goes => new(Side * (1.55f + .35f * _tug), .16f, Stands + .10f);

    /// <summary>Whoever looks at the net has it before the breast, and otherwise it hangs beside the body. In the numbers of the boat.</summary>
    private Vector3 Holds(Canvas canvas, in Matrix4x4 boat)
    {
        Matrix4x4.Invert(boat, out var back); Vector3 eye = Vector3.Transform(canvas.Eye, back), looks = Vector3.Normalize(Vector3.TransformNormal(canvas.Front, back)), to = Vector3.Normalize((Goes - eye) with { Y = 0 }), flat = Vector3.Normalize(looks with { Y = 0 }); float facing = Easing.Smooth((Vector3.Dot(flat, to) - .25f) / .5f);
        var up = Vector3.Normalize(Vector3.UnitY - looks * looks.Y); return Vector3.Lerp(Hands, eye + looks * (.36f + .05f * _tug) - up * .23f, facing);
    }
    private void Take(ProjectGame w, Mine boat) { var at = Near(boat.To(new(0, 0, Stands))); Side = Vector3.Dot(at - boat.To(default), boat.To(Vector3.UnitX) - boat.To(default)) > 0 ? 1 : -1; Held = true; if (boat.Rig.Up) boat.Rig.Set(w, false, boat.To(Rig.Cleat)); /* With the sail up the wind takes the boat and the net out to sea. */ In = _inWas = 0; (_turn, _strain, _still, _hand, _cut) = (0, 0, 0, 0, 0); _slack = 170; _ran = 0; w.Cue("rope", at with { Y = Tides.Level(w) }, .6f); w.Cue("wade", at with { Y = Tides.Level(w) }, .3f); w.Once(Free(w) ? "[look] Haul it in" : "[look] Haul it in while it is slack. Give way when it pulls.", 420); }
    private void Loose(ProjectGame w, Mine boat) { if (!Held) return; Held = false; w.Cue("wade", boat.To(Goes), .5f); w.Cue("rope", boat.To(Goes), .4f); (_hand, _cut) = (0, 0); }

    /// <summary>One step of the boat with the net in the hands. It takes the hands away from the oar.</summary>
    internal PlayerCommand Hauls(ProjectGame w, Mine boat, PlayerCommand input)
    {
        (_inWas, _tugWas, _reachWas) = (In, _tug, _reach); if (!Held) { In = MathF.Max(0, In - .02f); _tug *= .9f; _reach = MathF.Max(0, _reach - .05f); return input; }
        if (!boat.Aboard || w.Hunter.Act != Act.Ready) { Loose(w, boat); return input; }
        bool free = Free(w), pulls = (input.Held & PlayerButtons.Interact) != 0 && _still > 14; _still++; _reach = MathF.Min(1, _reach + .05f);
        // Whoever leans on the oar again has let go of it.
        if (_cut == 0) { if (Math.Abs(input.MoveX) + Math.Abs(input.MoveY) > .5) { _ran += .06f; if (_ran > 1) { _ran = 0; Loose(w, boat); return input; } } else _ran = MathF.Max(0, _ran - .1f); }
        // The boat lies beside the row of floats and cannot get away from it.
        var goes = boat.To(Goes); var line = Near(goes); var off = (line - goes) with { Y = 0 }; float far = off.Length(); if (far > 2.2f) off *= 2.2f / far; boat.Tugs(off * .55f, goes);
        float want = 0;
        if (In < 1)
        {
            if (!free) _turn++; int over = _turn - _slack; bool tugs = over > Warns && over <= Warns + Tugs; if (over == 1) { w.Cue("rope", boat.To(Goes), .5f); Dips(w, line); }
            if (over > 0) want = tugs ? 1 : .22f; if (over > Warns + Tugs) { _turn = 0; _strain = 0; _slack = 100 + (int)(90 * SeededNoise.At((int)++_dice, 5, 0, 4470)); }
            if (tugs) { if (over == Warns + 1) w.Cue("splash", boat.To(Goes), .5f); if (pulls) { if (++_strain == 26) { In = MathF.Max(0, In - .34f); _strain = -40; w.Cue("wade", boat.To(Goes), .8f); w.Cue("rope", boat.To(Hands), .9f); w.Tell("It runs through your hands. Give way when it pulls.", 260); } } In = MathF.Max(0, In - .0008f); }
            else if (pulls) { float was = In; In = MathF.Min(1, In + 1f / (free ? 330 : 520)); if ((int)(was * 13) != (int)(In * 13)) { w.Cue("rope", boat.To(Hands), .35f); if ((int)(In * 13) % 3 == 0) w.Cue("wade", boat.To(Goes), .22f); } }
            if (In >= 1) { _hand = 1; _turn = 0; if (free) Full(w, boat); else { w.Cue("wade", boat.To(Goes), .6f); w.Speak("Fingers. The cord has grown into them.", 420); } }
        }
        else { _hand++; if (free && _cut == 0 && _hand > 200) Loose(w, boat); }
        if (_cut > 0)
        {
            _cut++; if (_cut is 190 or 224) w.Cue("knock", boat.To(Rail(0)), .35f); if (_cut == 235) w.Tell("It knocks twice on the wood, as after a meal.", 330); if (_cut == Thanks - 60) w.Cue("wade", boat.To(Goes), .3f);
            if (_cut >= Thanks) Loose(w, boat);
        }
        _tug += (want - _tug) * (want > _tug ? .16f : .07f); if (_tug > .01f) { var down = off.Length() > .01f ? Vector3.Normalize(boat.To(Goes) - boat.To(Goes with { X = 0 })) : default; boat.Tugs(down * (.42f * _tug) - new Vector3(0, .40f * _tug * (pulls ? 1 : .55f), 0), boat.To(new(Side * .72f, .62f, Stands))); }
        return input with { MoveX = 0, MoveY = 0 };
    }
    private void Full(ProjectGame w, Mine boat) { w.Cue("wade", boat.To(Goes), .7f); w.Facts["net.fish"] = "1"; w.Hunter.Health = 100; if (w.Dog.Lent == null) w.Cue("bell", w.Dog.Feet, .14f); w.Tell("Eleven fish, side by side, their heads to the land. The dog gets the first.", 480); }
    private Vector3 Rail(float lifts) { var edge = Boat.Line((HandZ + Boat.Half) / (2 * Boat.Half), 2); return new(Side * edge.X, edge.Y + lifts, HandZ); }
    private const float HandZ = -1.42f;

    /// <summary>Two floats go under, one after the other.</summary>
    private void Dips(ProjectGame w, Vector3 at) { _dips = 1; _source = Math.Clamp((int)Round(Vector3.Dot(at - From, Along) / Gap), 0, Floats - 1); w.Cue("wade", (From + Along * (Gap * _source)) with { Y = Tides.Level(w) }, .25f); }
    internal static void Tick(ProjectGame w)
    {
        float away = Exact.Far(w.Hunter.Feet, Middle); if (away > 260) return; var n = Of(w); if (n._dips > 0 && ++n._dips > 260) n._dips = 0; if (w.Fact("net.fish") != "" && away > 60 && w.Hour is < 4 or > 22) w.Facts.Remove("net.fish");
        if (Free(w) || n.Held) return; if (--n._wait > 0) return; n._wait = 700 + (int)(900 * SeededNoise.At((int)(w.Tick % 100000), 7, 0, 4471)); n.Dips(w, From + Along * (Gap * (1 + 6 * SeededNoise.At((int)(w.Tick % 100000), 8, 0, 4472))));
    }
    /// <summary>How far a float is under, from 0 to 1.</summary>
    private float Under(int i, float time)
    {
        if (_dips == 0) return Held && !(_cut > 0) ? .5f * float.Lerp(_tugWas, _tug, time) * Exp(-Abs(i - _source)) : 0; float t = _dips + time - 14 * Abs(i - _source); if (t < 0) return 0; float Bump(float from, float wide) { float x = (t - from) / wide; return x is > 0 and < 1 ? Pow(Sin(PI * Pow(x, .55f)), 2) : 0; } return (Bump(0, 70) + .8f * Bump(84, 96)) * Exp(-.9f * Abs(i - _source));
    }

    internal static IEnumerable<Handle> Handles(ProjectGame w)
    {
        // The man who mends nets on the shore.
        if (w.Fact("net.end") == "cut" && w.Fact("net.told") == "" && w.Running == null && Neighbours.Of(w)["genpachi"] is { Settled: true } old && Exact.Far(old.Feet, w.Hunter.Feet) < 4) yield return new("net.tell", old.Feet + new Vector3(0, .8f, 0), "Show Genpachi the cord", g => { g.Facts["net.told"] = "1"; g.Friends++; g.Speak("“That is my knot,” says Genpachi, who cannot hear you, and turns the cord over. “My brother always had cold hands.” He lays it aside and looks for the next hole.", 620); }) { Reach = 3 };
        var boat = Mine.Of(w); if (!boat.Here || !boat.Aboard || Exact.Far(w.Hunter.Feet, Middle) > 40) yield break; var n = Of(w);
        if (n.Held)
        {
            if (n._hand > 50 && n._cut == 0 && !Free(w)) { yield return new("net.cut", boat.To(n.Rail(.12f)), "Cut the cord", g => { var m = Of(g); m._cut = 1; g.Facts["net.end"] = "cut"; g.Cue("cut", boat.To(m.Rail(.1f)), .5f); g.Friends++; }) { Reach = 3 }; yield return new("net.drop", boat.To(n.Goes), "Let it down again", g => Of(g).Loose(g, boat)) { Reach = 3 }; }
            yield break;
        }
        var at = Near(boat.To(new(0, 0, Stands))); if (Exact.Far(at, boat.To(new(0, 0, Stands))) > 3.4f || Abs(boat.Speed) > 1.8f || w.Fact("net.fish") != "") yield break;
        yield return new("net.hold", Reaches(w), "Take hold of the net", g => Of(g).Take(g, boat)) { Reach = 4.4f };
    }

    // ---------------------------------------------------------------- the picture

    private static readonly Look Cord = new("rope", new Wear(.4f, 0, 0, .3f) { Uneven = .6f, Tint = new(.40f, .33f, .24f, .5f) }), Gourd = new("hinoki", new Wear(.6f, .6f, .1f, .4f) { Uneven = 1, Tint = new(.95f, .62f, .34f, .6f) }), Rag = new("canvas", new Wear(.6f, 0) { Both = true, Tint = new(.62f, .10f, .05f, .6f) });
    private static readonly Look Scales = new("ash", new Wear(0, 0) { Both = true }) { Plain = new(new(.52f, .56f, .58f, 1), .75f, .26f) };
    /// <summary>A gourd in a harness of cord. The sea has bleached one side of it.</summary>
    private static readonly House Float = new("net-float", (m, fine, _) =>
    {
        m.Turned(Gourd, new(0, -.13f, 0), [new(0, 0), new(.07f, .008f), new(.125f, .06f), new(.140f, .12f), new(.120f, .185f), new(.072f, .235f), new(.062f, .26f), new(.082f, .30f), new(.078f, .345f), new(.035f, .375f), new(.014f, .385f), new(.012f, .43f), new(0, .432f)], null, 26);
        foreach (float y in (float[])[.0f, .108f]) m.Lash(Looks.Rope, new(0, y, 0), Vector3.UnitY, y == 0 ? .141f : .073f, .010f, 3); for (int i = 0; i < 5; i++) { float a = i * Tau / 5; var o = new Vector3(Cos(a), 0, Sin(a)); fine.Tube(Looks.Rope, [o * .078f + new Vector3(0, .105f, 0), o * .136f + new Vector3(0, .055f, 0), o * .149f, o * .128f - new Vector3(0, .085f, 0), new(0, -.14f, 0)], _ => .006f, null, 5); }
    }, .4f) { Plain = 30 };
    private static readonly House Flag = new("net-flag", (m, fine, _) =>
    {
        m.Bamboo(Looks.Bamboo, new(0, -1.1f, 0), new(.10f, 2.35f, .03f), .020f, new(.7f, .64f, .54f)); for (int i = 0; i < 3; i++) m.Log(Looks.Bamboo, new(-.32f, -.02f, (i - 1) * .11f), new(.32f, .0f, (i - 1) * .11f), .050f, .048f, default, new(.6f, .55f, .46f), .02f, 10); foreach (int s in (int[])[-1, 1]) m.Lash(Looks.Rope, new(s * .2f, 0, 0), Vector3.UnitX, .13f, .010f, 4);
        m.Sheet(Rag, (u, v) => new(.09f + .42f * u, 2.28f - .30f * v - .10f * u * u, .03f + .05f * Sin(u * 8 + v)), 14, 6, Vector3.UnitZ, (u, v) => new(u * .6f, v * .4f), null, null, (u, v) => u > .62f + .32f * Maker.Dice((int)(v * 6), 4480));
    }, 1.8f) { Plain = 60 };
    /// <summary>What hangs between two floats, as far down as one can see it.</summary>
    private static readonly House Curtain = new("net-curtain", (m, _, _) => { Mesh(m, 25, 8, (u, v) => new((u - .5f) * Gap + .06f * Sin(v * 5 + u * 9), -.05f - .16f * Sin(PI * u) - 1.75f * v, .14f * Sin(u * 11 + 2) * v + .05f * Sin(v * 6)), .0042f); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(i => { float u = i / 12f; return new Vector3((u - .5f) * Gap, -.04f - .16f * Sin(PI * u), 0); })], _ => .009f, null, 6); }, 3) { Plain = 34 };
    /// <summary>What runs from the hands over the rail into the water, one metre long: a bunch at the hands, and wide where it leaves the sea.</summary>
    private static readonly House Fan = new("net-fan", (m, fine, _) =>
    {
        Vector3 At(float u, float v) { float x = 2 * u - 1, wide = .022f + .50f * Pow(v, 1.5f); return new(x * wide, (.020f + .035f * v) * Sin(u * 14 + 2 * v) - .10f * Sin(PI * v), v); } Mesh(m, 26, 22, At, .0030f);
        // The bunch itself: cords that lie close together.
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .017f * Sqrt(i / 9f); var path = new Vector3[9]; for (int k = 0; k < 9; k++) { float v = k / 8f * .55f - .10f; path[k] = At(.5f + .5f * Sin(a) * .8f, Max(0, v)) + new Vector3(Cos(a + v * 9) * r, Sin(a + v * 9) * r, Min(0, v)); } fine.Tube(Cord, path, _ => .0065f, null, 5); }
    }, .8f) { Plain = 30 };
    /// <summary>What already lies in the boat.</summary>
    private static readonly House Heap = new("net-heap", (m, fine, _) =>
    {
        for (int i = 0; i < 110; i++) { float a = i * 2.4f, r = .30f * Sqrt(i / 110f); var path = new Vector3[34]; for (int k = 0; k < 34; k++) { float t = k * .24f + i; float x = r * Cos(a) + .13f * Sin(t * .9f + i) + .05f * Sin(t * 2.3f), z = 1.35f * (r * Sin(a) + .14f * Cos(t * .8f + i * 2)); path[k] = new(x, Max(.012f, .24f * Exp(-(x * x + z * z * .6f) * 7) * (.35f + .65f * Maker.Dice(i, 4481)) + .02f * Sin(t * 3)), z); } m.Tube(i % 9 == 0 ? Looks.Rope : Cord, path, _ => i % 9 == 0 ? .008f : .0026f, new Vector3(1) * (.7f + .5f * Maker.Dice(i, 4482)), 5); }
    }, .7f) { Plain = 20 };
    /// <summary>A silver fish, as long as a forearm.</summary>
    private static readonly House Fish = new("net-fish", (m, _, _) =>
    {
        var silver = Vector3.One; m.Sheet(Scales, (u, v) => { float a = u * Tau, r = Pow(Sin(PI * Pow(Math.Clamp(v, .001f, .999f), .72f)), .8f); return new(.020f * r * Cos(a), .046f * r * Sin(a) * (1 - .4f * v), .17f - .32f * v); }, 14, 14, Vector3.UnitY, (u, v) => new(u, v * 2), (u, v) => new(silver * (.45f + .55f * (.5f - .5f * Sin(u * Tau))), 1), (u, v, n) => { var o = new Vector3(Cos(u * Tau), Sin(u * Tau), 0); return Vector3.Dot(n, o) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1]) m.Sheet(Scales, (u, v) => new(.002f * s, s * (.006f + .045f * u) * v, -.14f - .07f * u), 3, 3, Vector3.UnitX, (u, v) => new(u, v), (_, _) => new(.5f, .52f, .5f, 1));
    }, .25f) { Plain = 14 };
    /// <summary>The cord that is wound round a wrist, and round the fingers.</summary>
    private static readonly House Wound = new("net-wound", (m, _, _) => { var path = new Vector3[80]; for (int i = 0; i < 80; i++) { float a = i * .62f, t = i / 79f; path[i] = new((.030f + .003f * Sin(a * 3)) * Cos(a), (.022f + .003f * Sin(a * 2)) * Sin(a), -.02f + .085f * t + .008f * Sin(a * .7f)); } m.Tube(Cord, path, _ => .0042f, null, 5); var palm = new Vector3[60]; for (int i = 0; i < 60; i++) { float t = i / 59f, a = i * .6f; palm[i] = new(.050f * Cos(a), .024f * Sin(a), -.045f - .048f * t + .012f * Sin(a * .5f + 1)); } m.Tube(Cord, palm, _ => .0040f, null, 5); m.Tube(Cord, [palm[59], new(.02f, -.10f, -.06f), new(.03f, -.26f, .06f)], _ => .004f, null, 5); for (int i = 0; i < 5; i++) m.Tube(Cord, [path[i * 15], path[i * 15] * 1.6f + new Vector3(0, -.05f, .03f), new(.05f * Sin(i * 2), -.22f, .09f * Cos(i))], _ => .004f, null, 5); }, .2f) { Plain = 12 };
    /// <summary>Cords that cross each other, u from 0 to 1 across and v down.</summary>
    private static void Mesh(Maker m, int across, int down, Func<float, float, Vector3> at, float thick)
    {
        for (int i = -down; i <= across; i++) foreach (int s in (int[])[-1, 1]) { var line = new List<Vector3>(); for (int k = 0; k <= down; k++) { float u = (s > 0 ? i + k : across - i - k) / (float)across; if (u is >= 0 and <= 1) line.Add(at(u, k / (float)down)); } if (line.Count > 1) m.Tube(Cord, line.ToArray(), _ => thick, Vector3.One * (.75f + .4f * Maker.Dice(i + 50, 4483)), 3, null, i + 90, false, .02f); }
    }
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Float, Flag, Curtain, Fan, Heap, Fish, Wound, Rig.Line]) yield return () => { while (house.Ahead()) { } }; }

    private static Vector3 Lies(int i, float time, float sea, float under) => (From + Along * (Gap * i)) with { Y = sea } + new Vector3(.10f * Sin(time * .31f + i), .025f * Sin(time * 1.3f + i * 1.9f) + .01f - .42f * under, .16f * Sin(time * .23f + i * 1.3f));
    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!canvas.Sees(Middle, 28, 420)) return; var n = Of(w); float time = canvas.Time, sea = Tides.Level(w), way = Atan2(-Along.Z, Along.X); var at = new Vector3[Floats]; float eye = Vector3.Distance(canvas.Eye, Middle);
        for (int i = 0; i < Floats; i++)
        {
            float under = n.Under(i, canvas.Blend); at[i] = Lies(i, time, sea, under); if (eye > 260) continue; float lean = .16f * Sin(time * 1.1f + i * 2.1f) + .7f * under; Float.Draw(canvas, Matrix4x4.CreateRotationX(lean) * Matrix4x4.CreateRotationZ(.12f * Sin(time * .9f + i) + 1.1f) * Matrix4x4.CreateRotationY(i * 2.3f) * Matrix4x4.CreateTranslation(at[i]), moves: true, copy: i);
        }
        for (int e = 0; e < 2; e++) { var end = (e == 0 ? From - Along * 1.6f : From + Along * (Gap * (Floats - 1) + 1.6f)) with { Y = sea + .02f * Sin(time * 1.2f + e) }; Flag.Draw(canvas, Matrix4x4.CreateRotationX(.07f * Sin(time * .8f + e)) * Matrix4x4.CreateRotationZ(.08f * Sin(time * 1.05f + e * 2)) * Matrix4x4.CreateRotationY(way + .3f * e) * Matrix4x4.CreateTranslation(end), moves: true, copy: e); }
        if (eye > 90) return;
        for (int i = 0; i + 1 < Floats; i++) { var mid = (at[i] + at[i + 1]) / 2; if (Vector3.Distance(canvas.Eye, mid) > 34) continue; var to = at[i + 1] - at[i]; Curtain.Draw(canvas, Matrix4x4.CreateScale(to.Length() / Gap, 1, 1) * Matrix4x4.CreateRotationZ(Asin(Math.Clamp(to.Y / to.Length(), -1, 1))) * Matrix4x4.CreateRotationY(Atan2(-to.Z, to.X)) * Matrix4x4.CreateTranslation(mid), RenderPass.Color, moves: true, copy: i); }
    }
    /// <summary>What hangs between the hands and the sea, drawn with the boat.</summary>
    internal void Pulled(Canvas canvas, ProjectGame w, in Matrix4x4 boat)
    {
        float held = Easing.Smooth(float.Lerp(_reachWas, _reach, canvas.Blend)), come = float.Lerp(_inWas, In, canvas.Blend); if (held <= 0 && come <= .01f) return; float sea = Tides.Level(w);
        if (come > .02f) Heap.Draw(canvas, Matrix4x4.CreateScale(.55f + .5f * come, .25f + .95f * come, .55f + .5f * come) * Matrix4x4.CreateTranslation(Side * .22f, .235f, Stands + .92f) * boat, moves: true);
        if (held > 0)
        {
            // At the hands it goes to and fro with the pull.
            Vector3 from = Vector3.Lerp(Rail(.05f) with { Z = Stands }, Holds(canvas, boat), held), to = Goes; to.Y -= .25f; var way = to - from; float far = way.Length(); var ends = Matrix4x4.CreateScale(1, 1, far) * Matrix4x4.CreateWorld(from, -way / far, Vector3.UnitY) * boat; Fan.Draw(canvas, ends, moves: true);
        }
        if (_hand > 0 && Free(w) && _cut == 0) for (int i = 0; i < 11; i++) Fish.Draw(canvas, Matrix4x4.CreateRotationZ(PI / 2 + .2f * Sin(i * 3)) * Matrix4x4.CreateRotationY(PI / 2 * -Side + .12f * Sin(i * 5)) * Matrix4x4.CreateTranslation(Side * (.10f + .02f * Sin(i * 4)), .255f + .010f * (i % 2), -.62f + .092f * i) * boat, moves: true, copy: i);
        if (_hand > 0 && (!Free(w) || _cut > 0)) Hand(canvas, boat, sea);
    }
    private Bone[]? _bones; private SkinPose? _pose;
    private static readonly float[] Clenched = [.10f, .10f, .30f, .30f, .95f, 1.05f, .60f, .75f, 1.10f, .60f, 1.05f, .95f, .60f, .80f, 1.05f, .60f, .20f], Opened = [.15f, .0f, .15f, .15f, .16f, .30f, .22f, .22f, .34f, .26f, .30f, .40f, .30f, .38f, .48f, .32f, .35f];
    private void Hand(Canvas canvas, in Matrix4x4 boat, float sea)
    {
        // It hangs in the cords beside the rail. When it is free it lies down on the wood for a moment, open, knocks twice, and goes.
        float t = _hand + canvas.Blend, c = _cut > 0 ? _cut + canvas.Blend : 0, comes = Easing.Smooth(t / 60), opens = Easing.Smooth((c - 25) / 50), lies = Easing.Smooth((c - 50) / 60), goes = Easing.Smooth((c - 285) / 90), time = canvas.Time; float Knock(float at) { float x = (c - at + 12) / 24; return x is > 0 and < 1 ? Sin(PI * x) : 0; }
        float raps = Knock(178) + Knock(212), shakes = (1 - opens) * .012f * Sin(time * 21) * Max(0, Sin(time * 1.7f)); var edge = Boat.Line((HandZ + Boat.Half) / (2 * Boat.Half), 2);
        // For a right arm on the side where X points away from the boat. On the other side the picture is mirrored.
        var hangs = new Vector3(edge.X + .14f + shakes, edge.Y - .02f + .10f * comes, HandZ); var rests = new Vector3(edge.X + .075f, edge.Y + .040f + .055f * raps, HandZ); var wrist = Vector3.Lerp(hangs, rests, lies) - new Vector3(-.10f, .75f, 0) * (1 - comes + goes); var fingers = Vector3.Normalize(Vector3.Lerp(new(-.25f, .95f, .15f), new(-1, .06f - .3f * raps, .05f), lies)); var back = Vector3.Normalize(Vector3.Lerp(new(.9f, .3f, .3f), new(.05f, 1, .1f), lies));
        var curl = new float[Clenched.Length]; for (int i = 0; i < curl.Length; i++) curl[i] = float.Lerp(Clenched[i], i >= 4 && raps > .1f ? Clenched[i] : Opened[i], opens); var turn = Limbs.Facing(fingers, back); var mine = Matrix4x4.CreateScale(Side, 1, 1) * boat; var bones = _bones ??= [.. Drowned.Arm.Bones];
        var under = Vector3.Transform(new Vector3(1.0f, 0, HandZ), mine); float low = sea - under.Y; Drowned.Bend(bones, wrist, turn, new(edge.X + .50f, low - .30f - .5f * goes, HandZ - .16f), curl, 1); (_pose ??= Drowned.Arm.CreatePose(SkinningMode.Gpu)).SetLocal(bones); _pose.AddTo(canvas.Scene, mine, new(40, 1, 0, 0));
        if (opens < .5f) Wound.Draw(canvas, Matrix4x4.CreateFromQuaternion(turn) * Matrix4x4.CreateTranslation(wrist) * mine, moves: true);
    }
    /// <summary>Where the two hands have the bunch, in the numbers of the boat. They take turns.</summary>
    internal (Vector3 Left, Vector3 Right, Vector3 Way)? Grips(Canvas canvas, in Matrix4x4 boat)
    {
        if (!Held || _reach < .2f) return null; var hands = Holds(canvas, boat); var way = Vector3.Normalize(Goes - hands); float come = float.Lerp(_inWas, In, canvas.Blend) * 6.5f, a = come - Floor(come), b = a < .5f ? a + .5f : a - .5f; float Slides(float x) => -.06f + .20f * (x < .75f ? 1 - x / .75f : (x - .75f) * 4); return (hands + way * Slides(a), hands + way * Slides(b), way);
    }

    /// <summary>net:row looks at the floats from the boat, net:haul has it half in, net:hand all of it, net:cut is a moment after the cut, net:fish the next day.</summary>
    internal static (Vector3, double) Stage(ProjectGame w, string[] words)
    {
        var line = From + Along * (Gap * 3.5f); var across = new Vector3(-Along.Z, 0, Along.X); var at = line - across * (words[1] == "row" ? 13 : 1.9f); double heads = words[1] == "row" ? Atan2(across.X + Along.X * .25f, across.Z + Along.Z * .25f) : Atan2(Along.X, Along.Z); if (words[1] != "row") at += Along * 2;
        w.Facts["boat.mine"] = w.Facts["boat.sailed"] = "1"; w.Facts["ladle.end"] = w.Facts["hunt.ladle"] = "settled"; w.Facts["boat.at"] = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{at.X} {at.Z} {heads:0.000}"); w.Facts["boat.shown"] = words[1] == "row" ? "out" : "net:" + words[1]; if (words[1] == "fish") w.Facts["net.end"] = "cut"; if (words[1] == "row") Of(w)._wait = 60; return (at, heads + Math.PI);
    }
    internal void Shown(ProjectGame w, Mine boat, string how) { Take(w, boat); var to = boat.To(how == "fish" ? new(Side * .1f, .3f, -.35f) : how is "hand" or "cut" ? Rail(.1f) : Goes with { Y = .5f }) - w.Hunter.Eyes; w.Hunter.Yaw = w.Hunter.YawBefore = Math.Atan2(-to.X, -to.Z); w.Hunter.Pitch = w.Hunter.PitchBefore = Math.Atan2(to.Y, Exact.Length(to with { Y = 0 })); _still = 60; _reach = _reachWas = 1; In = _inWas = how == "haul" ? .5f : how == "take" ? 0 : .999f; if (how is "hand" or "cut") { In = _inWas = 1; _hand = 60; } if (how == "fish") { In = _inWas = 1; _hand = 1; Full(w, boat); } if (how == "cut") { _cut = 1; w.Facts["net.end"] = "cut"; } }
}
