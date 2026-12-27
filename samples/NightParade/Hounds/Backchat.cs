using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The well that answers. The first time it gives back two words more than one has called, and they are the name of a ship. After that it gives back one word less, and what is left over of a sentence can mean something else than the sentence. It has no words
/// of its own, so the third call decides what it can ask for. Call it up and something climbs. Two hands lie on the rim then, and one can take one and lean back with all one has, or strike, or stand there until they slip.
/// Points are metres from the middle of the well, Z towards the side where knees have worn the moss away.
/// Facts: "well.calls" how often one has called, "well.second" what one asked, "astray.well" how it ended: still, gone, pulled, slipped or struck.
/// </summary>
internal sealed class Backchat
{
    private static readonly ConditionalWeakTable<ProjectGame, Backchat> Games = [];
    private static readonly ConditionalWeakTable<ProjectGame, object> Trails = [];
    public static Backchat Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) { Games.Remove(w); Trails.Remove(w); }

    public const float Level = 5.35f, Rim = .66f, Inner = .60f;
    private static Vector3? _front; public static Vector3 Front => _front ??= Unit(Flat(Astray.Point(Astray.Well, Astray.Well.Length - 5) - Astray.Well.To));
    public static Vector3 Middle => Astray.Well.To with { Y = Level };
    public static Vector3 World(float x, float y, float z) { var f = Front; return Middle + new Vector3(f.Z * x + f.X * z, y, -f.X * x + f.Z * z); }
    public static float Dig(float x, float z, float land) { float dx = x - Astray.Well.To.X, dz = z - Astray.Well.To.Z, d = dx * dx + dz * dz; if (d > 25) return land; float t = Math.Clamp((5 - MathF.Sqrt(d)) / 2.8f, 0, 1); return Mix(land, Level, t * t * (3 - 2 * t)); }
    public static bool Bare(Vector3 p) => Far(p, Astray.Well.To) < 1.25f || Far(p, World(0, 0, 1.2f)) < .7f;
    public static IEnumerable<Pillar> Solids() { yield return new(Middle, .84f, 1.0f, Pillar.Post); yield return new(World(-1.02f, 0, -.35f), .14f, 2.6f, Pillar.Post); }

    internal enum Does { Quiet, Asks, Hears, Climbs, Holds, Pulls, Out, Over }
    public Does Now { get; private set; } = Does.Quiet; private int _since, _heard, _calls; private string _asks = "", _said = "", _text = "", _third = ""; private Action<ProjectGame>? _then;
    /// <summary>How far the hands are up on the rim, from 0 to 1, and where the one is that holds yours.</summary>
    public float Up { get; private set; } public float UpBefore { get; private set; } public Vector3 Hand { get; private set; } public Vector3 HandBefore { get; private set; }
    /// <summary>How the water stands: it trembles when something moves below.</summary>
    internal static Vector3 Edge => World(0, Rim + .05f, Inner + .1f); public float Stirs { get; private set; } public bool Taut { get; private set; }
    private void Do(Does does) { (Now, _since) = (does, 0); }

    /// <summary>What one can call each time, and what comes back.</summary>
    private static readonly (string Call, string Back, string Says)[][] Calls =
    [
        [("“Hello!”", "“Hello,” says the well. “Yachi Maru.”", "hello"), ("“Is anybody there?”", "“Is anybody there,” says the well. “Yachi Maru.”", "anybody"), ("Drop a stone", "", "stone")],
        [("“Who is Yachi Maru?”", "“Who is Yachi,” says the well.", "who"), ("“Are you cold down there?”", "“Are you cold down,” says the well.", "cold"), ("“Stay where you are!”", "“Stay where you,” says the well.", "stay")],
        [("“Come up to me!”", "“Come up to,” says the well.", "up"), ("“I will not help you”", "“I will not help,” says the well.", "not"), ("“Do not let go now!”", "“Do not let go,” says the well.", "hold")],
    ];

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return; float far = Far(w.Hunter.Feet, Middle); if (far > 230) Trails.Remove(w); else if (far < 190 && Trails.TryAdd(w, w.Facts)) Trail(w); if (far > 60) { if (Games.TryGetValue(w, out _)) Games.Remove(w); return; } Of(w).Lives(w, far);
    }
    private void Lives(ProjectGame w, float far)
    {
        var h = w.Hunter; _since++; UpBefore = Up; HandBefore = Hand; Stirs = MathF.Max(0, Stirs - .006f); string end = w.Fact("astray.well");
        if (end == "" && !Tale.Quiet.Here(w) && Now == Does.Quiet && w.Tick % 610 == 90 && far < 16) { w.Cue("drip", World(0, -1, 0), .7f); Stirs = .3f; }
        switch (Now)
        {
            case Does.Asks:
                if (far > 3.4f || w.Rival != null) { _asks = ""; Do(Does.Quiet); break; } if (_said == "") break; var call = Calls[_calls].First(c => c.Says == _said); _asks = ""; Called(w, call.Says, call.Call, call.Back); break;
            case Does.Hears: if (_since == 118) { var then = _then; _then = null; then?.Invoke(w); } break;
            case Does.Climbs:
                // It takes its time. Whoever goes away hears it all the same.
                Stirs = 1; if (_since % 96 == 30) { float near = _since / 480f; w.Cue(_since % 192 == 30 ? "stone-feet" : "wet-drag", World(.2f, -4 + 4 * near, 0), .35f + .5f * near); if (far < 6) h.Shake = MathF.Max(h.Shake, .03f + .06f * near); if (_since == 126) w.Cue("growl", w.Dog.Feet, .8f); }
                if (_since > 460) { Do(Does.Holds); Hand = HandBefore = World(-.17f, Rim, Inner + .10f); w.Cue("wet-drag", World(0, Rim, Inner), .9f); w.Cue("flesh", World(0, Rim, Inner), .4f); h.Shake = MathF.Max(h.Shake, .14f); w.Cue("bark", w.Dog.Feet, .8f); } break;
            case Does.Holds:
                Stirs = .6f; Up = MathF.Min(1, Up + 1 / 26f); if (_since > 60 * 14) Up = MathF.Max(0, 1 - (_since - 840) / 70f); if (_since == 840) w.Cue("wet-drag", World(0, Rim, Inner), .6f); if (_since < 910) break; Ends(w, "slipped"); w.Cue("splash", World(0, -2, 0), 1); Stirs = 1; w.Tell("Eight wet marks on the stone. They dry slowly.", 280); break;
            case Does.Pulls: Pulls(w, h, far); break;
            case Does.Out: if (_since == 70) { w.Tell("A sailor's coat, heavy with sand. In the sleeve is a hand's length of wood with a name burned in: Yachi Maru.", 460); w.Charms++; } if (_since > 80) Do(Does.Over); break;
        }
        if (w.Rival != null && Now is (Does.Holds or Does.Pulls)) { Ends(w, "slipped"); w.Cue("splash", World(0, -2, 0), .8f); }
    }
    private void Ends(ProjectGame w, string how) { w.Facts["astray.well"] = how; w.Facts.Remove("well.held"); Up = UpBefore = 0; Do(how == "pulled" ? Does.Out : Does.Over); }

    private void Called(ProjectGame w, string says, string call, string back)
    {
        _said = ""; var deep = World(0, -3, 0); if (says == "stone") { Do(Does.Hears); w.Cue("stone", World(0, 0, 0), .4f); _then = g => { Stirs = 1; g.Cue("splash", deep, .3f); g.Once("One counts to four before one hears it.", 200); Do(Does.Quiet); }; return; }
        _calls++; w.Facts["well.calls"] = _calls.ToString(); _third = says; if (_calls == 2) w.Facts["well.second"] = says; Do(Does.Hears); w.Cue("breath", w.Hunter.Eyes, .5f); w.Speak(call, 112);
        _then = g =>
        {
            _text = back; g.Speak(back, 220 + back.Length * 3); g.Cue("half-heard", deep, .2f); Stirs = .7f; if (_calls == 1) { Tale.Heard.Tell(g, "wreck", "“… Yachi Maru.”\nA well, after your own voice"); g.Cue("whine", g.Dog.Feet, .5f); }
            if (_calls < 3) { Do(Does.Quiet); return; }
            // What it is left with: an invitation, a refusal that is a plea, or somebody else's courage.
            if (says == "not") { Ends(g, "still"); g.Cue("splash", deep, .35f); } else Do(Does.Climbs);
        };
    }

    /// <summary>It is heavier than a body, and it pulls in waves. The arm goes taut first and creaks: then one stands fast, blade across the chest, and takes ground when it slackens. Whoever only walks backwards wins nothing.</summary>
    private void Pulls(ProjectGame w, Blade.Hunter h, float far)
    {
        int wave = _since % 110; Taut = wave >= 62; Stirs = 1; h.Shake = MathF.Max(h.Shake, Taut ? .10f : .04f); var way = Unit(Flat(Middle - h.Feet)); float strong = !Taut ? .036f : h.Guarding ? .003f : wave < 74 ? .044f : .085f; if (w.Fact("well.held") == "1") strong *= .8f; h.Shove(Scale(way, strong)); Hand = h.Feet + Scale(way, .80f) + new Vector3(0, 1.12f, 0); if (wave == 60) { w.Cue("rope", h.Eyes, .9f); w.Cue("wet-drag", World(0, Rim, Inner), .8f); if (_since < 110) w.Cue("bark", w.Dog.Feet, .6f); }
        if (far > 3.1f) { Ends(w, "pulled"); w.Cue("splash", World(0, -2, 0), .7f); w.Cue("cloth", World(0, Rim, Inner), 1); w.Cue("bark", w.Dog.Feet, .7f); h.Shake = .3f; return; }
        if (_since < 60 * 11 && !(far < 1.32f && _since > 100)) return; h.Health = MathF.Max(1, h.Health - 22); h.Shake = .5f; w.Cue("stone", World(0, Rim, Inner), .8f); w.Cue("splash", World(0, -2, 0), 1); w.Cue("yelp", w.Dog.Feet, .4f); Ends(w, "slipped"); w.Tell("Your shoulder strikes the rim. In your hand is sand.", 260);
    }

    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n._text == text && w.VoiceTicks > 0 ? World(0, -1.5f, 0) : null;
    private static readonly (PlayerButtons Press, string Sign)[] Keys = [(PlayerButtons.Interact, "[look] "), (PlayerButtons.Reload | PlayerButtons.Inventory, "[scroll] "), (PlayerButtons.Use, "[charm] ")];
    public static bool Asks(ProjectGame w) => Games.TryGetValue(w, out var n) && n._asks != "";
    public static (string Do, string Then)[]? Choices(ProjectGame w) => Asks(w) ? [.. Calls[Of(w)._calls].Select((c, i) => (Keys[i].Sign + c.Call, ""))] : null;
    public static bool Hands(ProjectGame w, PlayerCommand input) { if (!Asks(w)) return false; var n = Of(w); if (++n._heard < 25) return false; for (int i = 0; i < 3; i++) if ((input.Pressed & Keys[i].Press) != 0) { n._said = Calls[n._calls][i].Says; return true; } return false; }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || Far(w.Hunter.Feet, Middle) > 6 || !Games.TryGetValue(w, out var n) || Asks(w)) yield break; var rim = World(0, Rim + .05f, Inner + .1f); string end = w.Fact("astray.well");
        if (n.Now == Does.Holds && n._since is > 40 and < 830)
        {
            yield return new("well.take", World(-.17f, Rim + .12f, Inner + .12f), "Take the hand", g => { var t = Of(g); g.Facts["well.held"] = t._third == "hold" ? "1" : ""; t.Up = 1; t.Do(Does.Pulls); g.Cue("flesh", t.Hand, .5f); g.Once("It is cold. When the arm goes taut, stand fast behind the blade.", 170); }) { Reach = 2.6f };
            yield return new("well.strike", World(.22f, Rim + .02f, Inner + .12f), "Strike at the fingers", g => { var t = Of(g); g.Cue("cut", rim, .8f); g.Cue("splash", World(0, -2, 0), 1); g.Hunter.Shake = .2f; t.Ends(g, "struck"); t.Stirs = 1; g.Tell("It falls for a long time. Nothing calls back.", 260); }) { Reach = 2.6f };
        }
        else if (end != "" || Tale.Quiet.Here(w)) { if (n.Now is Does.Quiet or Does.Over) yield return new("well.listen", rim, "Listen", g => { g.Cue("drip", World(0, -2, 0), .8f); Of(g).Stirs = .4f; g.Once("A drop. After a while another one.", 200); }) { Reach = 2.5f }; }
        else if (n.Now == Does.Quiet && n._since > 60) yield return new("well.call", rim, n._calls == 0 ? "Call down" : "Call again", g => { var t = Of(g); (t._asks, t._said, t._heard) = ("call", "", 0); t.Do(Does.Asks); }) { Reach = 2.5f };
    }

    // ---------------------------------------------------------------- what lies on the way

    /// <summary>Bare feet, wet, from the road to the well, and none back.</summary>
    private static void Trail(ProjectGame w) { var l = Astray.Well; var prints = Prints.Of(w); int k = 0; for (float s = 1; s < l.Length - 1.4f; s += .48f, k++) { var on = Astray.On(l, s); var at = Astray.Point(l, s) + Scale(Right(on), (k % 2 == 0 ? -.10f : .10f) + .14f * SinCos(s * .5f).Sin); prints.Leave(Prints.Before, Mark.Bare, Ground.On(at), on, k % 2 == 0, .75f).Lasts = true; } }
    private static float Dice(int k, uint row) => Maker.Dice(k, 7700 + row);
    private static readonly Lazy<Instance[]> Sands = new(() => { var l = Astray.Well; var all = new List<Instance>(); int k = 0; for (float s = 6; s < l.Length - 3; s += 5.5f + 3 * Dice(k, 1), k++) { var on = Astray.On(l, s); var p = Ground.On(Astray.Point(l, s) + Scale(Right(on), .5f * (Dice(k, 2) - .5f))); all.Add(new(Matrix4x4.CreateScale(.8f + .7f * Dice(k, 3)) * Matrix4x4.CreateRotationY(Dice(k, 4) * 6) * Island.Wayside.Tilt(p) * Matrix4x4.CreateTranslation(p), Vector4.One)); } return [.. all]; });

    // ---------------------------------------------------------------- for the eye

    private static readonly Look Stone = new("fieldstone", new Wear(.3f, .5f, .10f) { Uneven = 1, Tint = new(.72f, .72f, .80f, .8f) }, .9f, true), Old = new("cedar", new Wear(.9f, .6f, .30f) { Uneven = 1, Tint = new(.30f, .27f, .31f, 1) }), Dark = new("castiron", default) { Plain = new(new(.012f, .018f, .034f, 1), 0, 1) }, Skin = new("lime", new Wear(.05f, .1f) { Uneven = .5f, Tint = new(.34f, .50f, .56f, .95f) }), Nail = new("lacquer", default) { Plain = new(new(.05f, .06f, .10f, 1), 0, .4f) },
        Coat = new("canvas", new Wear(.2f, .4f) { Both = true, Uneven = .9f, Tint = new(.10f, .17f, .34f, .6f) }), Beach = new("loam", new Wear(.05f, 0) { Uneven = .5f, Tint = new(1.55f, 1.36f, 1.02f, .8f) }), Leaf = new("washi", new Wear(.2f, 0) { Uneven = .5f, Both = true, Tint = new(.13f, .26f, .06f, .8f) }), Shell = new("lime", new Wear(.2f, .1f) { Tint = new(1.05f, .90f, .82f, .8f) });
    private static Vector3 V(float x, float y, float z) => new(x, y, z); private static Vector3 On(float a, float r, float y) => new(MathF.Sin(a) * r, y, MathF.Cos(a) * r);
    private static readonly House Curb = new("well-curb", (m, fine, _) =>
    {
        Few.Steps(m, fine);
        // Four courses of stones as large as a head, green all round, and bare and pale where one kneels.
        for (int row = 0, k = 0; row < 3; row++) for (int i = 0; i < 9; i++, k++)
        {
            float a = (i + .5f * (row % 2) + .22f * (Dice(k, 10) - .5f)) * MathF.Tau / 9, front = MathF.Cos(a); if (row == 2 && i is 4 or 5 && row == 2) continue; bool worn = front > .80f; float high = .25f + .05f * Dice(k, 11); var tone = Vector3.Lerp(V(1.1f, 1.0f, .95f), V(.62f, .62f, .86f), Dice(k, 12)); float moss = worn ? 0 : Math.Clamp(.25f + .8f * Dice(k, 13) + .2f * row, 0, 1);
            tone = Vector3.Lerp(tone * (worn && row == 2 ? 1.35f : 1), V(.62f, 1.10f, .32f), moss * .75f); m.Stone(Stone, On(a, .74f + .02f * Dice(k, 14), .10f + row * .215f - (worn && row == 2 ? .035f : 0)), V(.55f, high, .32f), a, worn ? .25f : .75f, tone, 12); if (moss > .75f && row > 0) m.Stone(Leaf, On(a, .76f, .195f + row * .215f), V(.46f, .13f, .31f), a + .2f, .6f, Vector3.Lerp(V(.85f, .95f, .8f), V(1.15f, 1.1f, .9f), Dice(k, 21)), 12);
        }
        for (int i = 0; i < 2; i++) m.Stone(Stone, On(2.75f + i * .5f, 1.28f + .3f * i, .10f), V(.46f, .28f, .34f), i * 2, .7f, V(.75f, .85f, .72f), 11);
        // Down into the dark: it loses its colour long before it reaches the water.
        m.Sheet(Stone, (u, v) => On(u * MathF.Tau, Inner - .10f * v, .60f - .58f * v), 18, 5, Vector3.UnitY, (u, v) => new(u * 3, v), (_, v) => new(V(.55f, .62f, .85f) * MathF.Pow(1 - v, 1.7f) * .8f, 1), (u, _, _) => -On(u * MathF.Tau, 1, 0)); m.Turned(Dark, V(0, .02f, 0), [new(0, 0), new(.52f, 0), new(.52f, .001f), new(0, .001f)], null, 18);
        // One post still stands, and the beam hangs from it with its end in the ferns. The rope has not held.
        m.Timber(Old, V(-1.02f, -.3f, -.35f), V(-.90f, 2.30f, -.30f), .22f, .19f, Vector3.UnitX, V(1.1f, .95f, .92f), .03f); m.Timber(Old, V(-1.12f, 2.12f, -.34f), V(1.22f, .22f, -.72f), .18f, .15f, Vector3.UnitZ, V(.95f, .92f, .86f), .03f); foreach (var (at, l) in ((Vector3, float)[])[(V(-.91f, 2.33f, -.30f), .15f), (V(-.35f, 1.60f, -.46f), .20f), (V(.55f, .87f, -.60f), .26f)]) m.Stone(Leaf, at, V(l * 1.3f, .07f, .19f), 0, .5f, V(1.5f, 1.45f, 1.0f), 9); m.Lash(Looks.Rope, V(-.93f, 2.0f, -.33f), V(.2f, 1, 0), .12f, .018f, 4); m.Cord(Looks.Rope, .014f, V(-.42f, 1.62f, -.45f), V(-.40f, 1.36f, -.42f), V(-.36f, 1.12f, -.36f), V(-.30f, .98f, -.36f)); for (int i = 0; i < 6; i++) m.Stalk(Looks.Straw, V(-.30f, .99f, -.36f), V(-.30f + .10f * (Dice(i, 15) - .5f), .86f, -.36f + .10f * (Dice(i, 16) - .5f)), .010f, V(1, .85f, .6f));
        Things.Put(m, V(1.22f, .16f, .62f), .7f, q => Things.Tub(q, .17f, .26f), 1.42f);
        // Bare earth with two hollows for two knees.
        m.Sheet(Beach, (u, v) => { float a = u * MathF.Tau, r = v * (1 + .22f * MathF.Sin(a * 3 + 1)), x = MathF.Sin(a) * r * .42f, z = MathF.Cos(a) * r * .30f, dent = MathF.Exp(-(MathF.Pow(MathF.Abs(x) - .16f, 2) * 90 + z * z * 40)); return V(x, .055f - .035f * dent - .05f * MathF.Pow(v, 5), 1.16f + z); }, 26, 8, Vector3.UnitY, (u, v) => new(u, v), (u, v) => { float a = u * MathF.Tau, x = MathF.Sin(a) * v * .42f, z = MathF.Cos(a) * v * .30f; return new(V(.62f, .60f, .42f) * (1 - .45f * MathF.Exp(-(MathF.Pow(MathF.Abs(x) - .16f, 2) * 90 + z * z * 40))), 1); });
        // Ferns, broad and few.
        for (int k = 0; k < 9; k++) { float a = 1.35f + k * .47f, r = 1.10f + .28f * Dice(k, 17); var root = On(a, r, 0); for (int j = 0; j < 7; j++) { float t = a + (j - 3) * .55f + .3f * Dice(k * 9 + j, 18), l = .42f + .28f * Dice(k * 9 + j, 19); Vector3 At(float x) => root + V(MathF.Sin(t) * l * x, l * (1.15f * x - .85f * x * x), MathF.Cos(t) * l * x); var side = V(MathF.Cos(t), 0, -MathF.Sin(t)); var tone = Vector3.Lerp(V(1.5f, 1.25f, .9f), V(.7f, .8f, 1.5f), Dice(k * 9 + j, 20)); fine.Sheet(Leaf, (u, v) => At(v) + side * ((u - .5f) * .24f * MathF.Sin(MathF.PI * MathF.Pow(v * .96f + .02f, .6f)) * (.72f + .28f * MathF.Abs(MathF.Sin(v * 19)))) + V(0, -.04f * MathF.Abs(u - .5f), 0), 2, 9, Vector3.UnitY, (u, v) => new(u * .2f, v), (u, v) => new(tone * (.75f + .5f * v) * (u == .5f ? 1.25f : 1), 1)); } }
    }, 2.6f) { Casts = 0b0011, Plain = 14 };
    /// <summary>A light that has fallen into the well and lies there on the water.</summary>
    private static readonly House Glint = new("well-glint", (m, _, _) => m.Sheet(new Look("ash", default) { Plain = new(new(.20f, .34f, .50f, 1), 0, .4f, new(.10f, .20f, .34f)) }, (u, v) => { float a = -1.1f + 2.2f * v, r = .24f + (u - .5f) * .10f * MathF.Sin(MathF.PI * v); return V(MathF.Sin(a) * r, 0, MathF.Cos(a) * r - .06f); }, 2, 12, Vector3.UnitY, (u, v) => new(u, v)), .4f) { Casts = 0b0011, Joined = 0 };
    /// <summary>A hand that lies over the rim, thumb inside: large, blue and pale, with a cuff that drips.</summary>
    private static void Palm(Maker m, int s, float drop)
    {
        m.Stone(Skin, V(0, .012f, -.025f), V(.185f, .078f, .175f), 0, .18f, V(1, 1.02f, 1.08f), 14); for (int i = 0; i < 4; i++)
        {
            float x = -.064f + i * .043f, l = i is 1 or 2 ? 1.15f : i == (s > 0 ? 3 : 0) ? .82f : 1; var tone = Vector3.One * (.90f + .14f * (i % 2)); m.Tube(Skin, [V(x, .026f, .020f), V(x * 1.06f, .046f, .030f + .070f * l), V(x * 1.10f, .012f, .035f + .128f * l), V(x * 1.10f, -.062f, .030f + .142f * l)], t => .0265f * (1 - .20f * t), tone, 8, null, i, true);
            m.Stone(Skin, V(x * 1.06f, .058f, .030f + .070f * l), V(.050f, .026f, .046f), 0, .2f, V(1.12f, 1.0f, 1.04f), 8); m.Stone(Nail, V(x * 1.10f, -.052f, .052f + .142f * l), V(.030f, .046f, .010f), 0, .2f, null, 8);
        }
        m.Tube(Skin, [V(-s * .070f, .006f, -.045f), V(-s * .125f, .018f, .010f), V(-s * .135f, -.012f, .075f)], t => .031f * (1 - .22f * t), null, 8, null, 9, true); m.Tube(Skin, [V(0, .010f, -.08f), V(0, -.02f * drop, -.16f), V(0, -.15f * drop, -.21f)], t => .050f + .008f * t, V(.80f, .86f, 1), 9, null, 3);
        m.Tube(Coat, drop > 0 ? [V(0, -.03f, -.155f), V(0, -.14f, -.21f), V(0, -.44f, -.23f)] : [V(0, 0, -.13f), V(0, 0, -.19f), V(0, 0, -.26f)], t => .084f + .024f * t, null, 10, (a, t) => 1 + .14f * MathF.Sin(a * MathF.Tau * 4 + t * 3), 5);
    }
    private static readonly House[] Fingers = [new("well-hand-left", (m, _, _) => Palm(m, -1, 1), .5f) { Casts = 0b0011, Joined = 0 }, new("well-hand-right", (m, _, _) => Palm(m, 1, 1), .5f) { Casts = 0b0011, Joined = 0 }, new("well-hand-held", (m, _, _) => Palm(m, -1, 0), .5f) { Casts = 0b0011, Joined = 0 }];
    /// <summary>A sleeve of one metre along Z, for the arm that is pulled.</summary>
    private static readonly House Sleeve = new("well-sleeve", (m, _, _) => m.Tube(Coat, [V(0, 0, 0), V(0, -.02f, .33f), V(0, -.015f, .66f), V(0, 0, 1)], t => .125f - .030f * t, null, 10, (a, t) => 1 + .14f * MathF.Sin(a * MathF.Tau * 4 + t * 6), 5), 1f) { Casts = 0b0011, Joined = 0 };
    /// <summary>The coat, over the rim, as empty as a coat, and the sand that has run out of it.</summary>
    private static readonly House Empty = new("well-coat", (m, _, _) =>
    {
        Vector3 Back(float u, float v) { float x = (u - .5f) * (.62f + .20f * v), over = v * 1.35f, z = Inner - .16f + (over < .56f ? over : .56f + .12f * MathF.Sin((over - .56f) * 2)), y = over < .56f ? Rim + .10f + .03f * MathF.Sin(over * 9) - .06f * over : Rim + .067f - (over - .56f) * .92f; if (y < .045f) { z += (.045f - y) * 1.1f; y = .045f; } return V(x + .03f * MathF.Sin(v * 8), y + .028f * MathF.Sin(u * 17 + v * 4), z + .035f * MathF.Sin(u * 13 + v * 2)); }
        m.Sheet(Coat, Back, 16, 16, Vector3.UnitY, (u, v) => new(u * .7f, v * 1.3f), (u, v) => new(Vector3.One * (.85f + .5f * MathF.Max(0, MathF.Sin(u * 17 + v * 4))), 1)); foreach (int s in (int[])[-1, 1]) m.Tube(Coat, [V(s * .30f, Rim + .07f, Inner + .14f), V(s * .50f, Rim - .04f, Inner + .42f), V(s * .54f, .24f, Inner + .50f), V(s * (s > 0 ? .44f : .64f), .05f, Inner + .62f)], t => .075f + .015f * t, V(1.15f, 1.15f, 1.1f), 9, (a, t) => (1 + .14f * MathF.Sin(a * MathF.Tau * 4 + t * 5)) * (1 - .35f * MathF.Abs(MathF.Sin(a * MathF.Tau)) * t), 7);
        foreach (int s in (int[])[-1, 1]) Heap(m, V(s * (s > 0 ? .42f : .68f), 0, Inner + .80f), .20f, s + 3); m.Timber(Looks.Clean, V(.40f, .10f, Inner + .74f), V(.52f, .105f, Inner + .86f), .055f, .014f, Vector3.UnitY, V(1.1f, .9f, .7f), .002f);
    }, 1.6f);
    private static void Heap(Maker m, Vector3 at, float r, int k) => m.Sheet(Beach, (u, v) => { float a = u * MathF.Tau, o = v * r * (1 + .16f * MathF.Sin(a * 3 + k) + .08f * MathF.Sin(a * 5)); return at + V(MathF.Sin(a) * o, r * .30f * (1 - v * v) - .02f * MathF.Pow(v, 5), MathF.Cos(a) * o); }, 14, 5, Vector3.UnitY, (u, v) => new(u, v), (_, v) => new(Vector3.One * (1.1f - .25f * v), 1));
    private static readonly House Sand = new("well-sand", (m, _, _) => { Heap(m, V(0, .005f, 0), .24f, 1); m.Stone(Shell, V(.07f, .055f, .04f), V(.070f, .026f, .058f), .7f, .1f, null, 9); for (int i = 0; i < 5; i++) m.Stalk(Leaf, V(-.05f, .07f, 0), V(-.05f + .20f * MathF.Sin(i * 1.3f), .03f, .20f * MathF.Cos(i * 1.3f)), .022f, V(.55f, .42f, .30f)); }, .4f) { Casts = 0b0011, Joined = 0 };

    public static IEnumerable<Action> Parts() { yield return () => { while (Curb.Ahead()) { } }; yield return () => { foreach (var h in (House[])[Glint, .. Fingers, Sleeve, Empty, Sand]) while (h.Ahead()) { } _ = Sands.Value; }; }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (Far(canvas.Eye, Middle) < 110) Sand.Many(canvas, [.. Sands.Value.Where(i => Vector3.DistanceSquared(i.Model.Translation, canvas.Eye) < 34 * 34)], "well-way"); if (!canvas.Sees(Middle, 3, 110)) return; Games.TryGetValue(w, out var n);
        var turn = Matrix4x4.CreateRotationY(MathF.Atan2(Front.X, Front.Z)); var place = turn * Matrix4x4.CreateTranslation(Middle); Curb.Draw(canvas, place); if (Vector3.Distance(canvas.Eye, Middle) > 30) return;
        float stirs = n?.Stirs ?? 0, t = canvas.Time; Glint.Draw(canvas, Matrix4x4.CreateScale(1 + .16f * stirs * MathF.Sin(t * 7), 1, 1 + .22f * stirs * MathF.Sin(t * 5.3f + 1)) * Matrix4x4.CreateRotationY(.5f + .10f * MathF.Sin(t * .4f)) * Matrix4x4.CreateTranslation(0, .030f, 0) * place, RenderPass.Color, moves: true);
        if (w.Fact("astray.well") == "pulled") { Empty.Draw(canvas, place); return; } if (n == null || n.Now is not (Does.Holds or Does.Pulls)) return;
        float up = float.Lerp(n.UpBefore, n.Up, canvas.Blend), low = -.34f * (1 - up); var right = Matrix4x4.CreateRotationZ(-.06f) * Matrix4x4.CreateRotationY(-.16f) * Matrix4x4.CreateTranslation(.17f, Rim + .055f + low, Inner + .06f - .10f * (1 - up) + .006f * MathF.Sin(t * 9)) * place; Fingers[1].Draw(canvas, right, moves: true);
        if (n.Now == Does.Holds) { Fingers[0].Draw(canvas, Matrix4x4.CreateRotationZ(.05f) * Matrix4x4.CreateRotationY(.12f) * Matrix4x4.CreateTranslation(-.17f, Rim + .05f + low * MathF.Min(1, 1.2f), Inner + .07f - .10f * (1 - up)) * place, moves: true); return; }
        var hand = canvas.Between(n.HandBefore, n.Hand); var from = World(-.15f, Rim - .02f, Inner - .22f); var on = hand - from; float far = on.Length(); on /= far; var aim = Matrix4x4.CreateRotationX(-MathF.Asin(on.Y)) * Matrix4x4.CreateRotationY(MathF.Atan2(on.X, on.Z)); Sleeve.Draw(canvas, Matrix4x4.CreateScale(1, 1, far - .20f) * aim * Matrix4x4.CreateTranslation(from), moves: true); Fingers[2].Draw(canvas, Matrix4x4.CreateRotationZ(.35f) * aim * Matrix4x4.CreateTranslation(hand), moves: true);
    }

    /// <summary>For looks: "close" before it, "hands" with two of them on the rim, "pull" with one of them in yours, "coat" afterwards.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        Astray.Eager = true; if (!words.Any(x => x is "close" or "hands" or "pull" or "coat" or "third")) return Astray.Stage(w, Astray.Well, words); var n = Of(w); if (words.Contains("third")) n._calls = 2; if (words.Contains("hands")) { n._calls = 3; n.Do(Does.Holds); n.Hand = World(-.17f, Rim, Inner + .10f); } if (words.Contains("pull")) { n._calls = 3; n.Up = 1; n.Hand = n.HandBefore = World(-.1f, 1, 1.2f); n.Do(Does.Pulls); } if (words.Contains("coat")) w.Facts["astray.well"] = "pulled"; var at = Ground.On(World(0, 0, 1.85f)); var to = Middle - at; return (at, Math.Atan2(-to.X, -to.Z));
    }
}
