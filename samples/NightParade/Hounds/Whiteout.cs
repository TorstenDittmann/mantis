using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// The third face of the vixen. Behind the wolf shrine a storm comes up, your dog runs into it and is gone. You whistle, and it comes back. It leads well. Then, far away and thin, you hear your
/// dog bark. Three cracks run across the road under the snow, and whoever has learned not to believe her falls into them: this time her prints are the only ones that hold.
/// </summary>
internal sealed class Whiteout
{
    private static readonly ConditionalWeakTable<ProjectGame, Whiteout> Games = [];
    public static Whiteout Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    internal enum Does { Away, Rises, Lost, Comes, Leads, Sits, Gone }
    public Does Now { get; private set; } public string Ends { get; private set; } = ""; public int Falls { get; private set; }
    /// <summary>Whether what looks like your dog is not your dog.</summary>
    public static bool Wears(ProjectGame w) => Games.TryGetValue(w, out var n) && n.Now is Does.Comes or Does.Leads;
    public Vector3 Fox => _fox; public Vector3 Before_ => Ground.On(_fox + Scale(_foxAhead, 1.1f)); public bool Hung => _in > 40; public bool Asks => Now == Does.Sits && _since >= 200; private int _since, _in = -1, _pulls, _thin; private float _s; private Vector3 _at, _back, _fox, _foxAhead; private int _broke = -1; private bool _heard, _warned; private readonly float[] _open = new float[3], _hole = new float[3];
    private readonly FoxMotion _body = new(5); private FoxSight? _sight; private readonly Slips _slips = new(); private FoxAct _act = FoxAct.Sits; private int _acts;

    // ---------------------------------------------------------------- the storm

    private float _blow;
    /// <summary>How much of the storm there is, from 0 to 1.</summary>
    public static float Blows(ProjectGame w) => Games.TryGetValue(w, out var n) ? n._blow : 0;

    // ---------------------------------------------------------------- the cracks

    private const float Begins = 204, Over = 274, Half = 13;
    internal static readonly (float S, float Lean, float Bridge)[] Cracks = [(230, 3.5f, -2.5f), (243, -2.5f, 2.6f), (257, 4, -2.2f)];
    private static readonly Lazy<(Vector3 A, Vector3 Dir, Vector3 Across, float Long, float Bridge)[]> Lines = new(() => [.. Cracks.Select(c =>
    {
        Vector3 a = Flat(Vixen.On(c.S - c.Lean, -Half)), b = Flat(Vixen.On(c.S + c.Lean, Half)), dir = Unit(b - a), across = Right(dir); if (Dot(across, Flat(Vixen.On(c.S + 9) - Vixen.On(c.S))) < 0) across = -across; float t = (c.Bridge + Half) / (2 * Half); return (a, dir, across, Length(b - a), t * Length(b - a));
    })]);
    /// <summary>The way that holds: over each crack where the ice has grown together.</summary>
    public static readonly Lazy<Vector3[]> Way = new(() =>
    {
        var way = new List<Vector3> { Vixen.On(212), Vixen.On(222, -.8f) }; foreach (var l in Lines.Value) { var bridge = l.A + Scale(l.Dir, l.Bridge); way.Add(Ground.On(bridge - Scale(l.Across, 2.4f))); way.Add(Ground.On(bridge + Scale(l.Across, 2.4f))); } way.Add(Vixen.On(266)); way.Add(Vixen.On(Over)); return [.. way];
    });
    private static Vector3 Point(float s) { var way = Way.Value; for (int i = 0; i + 1 < way.Length; i++) { var d = Flat(way[i + 1] - way[i]); float l = Length(d); if (s <= l || i + 2 == way.Length) return Ground.On(way[i] + Scale(d, Math.Clamp(s / l, 0, 1))); s -= l; } return way[^1]; }
    private static readonly Lazy<float> Whole = new(() => { float all = 0; for (int i = 0; i + 1 < Way.Value.Length; i++) all += Length(Flat(Way.Value[i + 1] - Way.Value[i])); return all; });

    /// <summary>Which crack lies under a foot, where along it, and on which side one stands. -1 where the ground holds.</summary>
    private static (int Which, float Along, float Side) Under(Vector3 at)
    {
        for (int i = 0; i < Lines.Value.Length; i++) { var l = Lines.Value[i]; var to = Flat(at) - l.A; float along = Dot(to, l.Dir), side = Dot(to, l.Across); if (MathF.Abs(side) < .62f && along > 0 && along < l.Long && MathF.Abs(along - l.Bridge) > 1.35f) return (i, along, side); } return (-1, 0, 0);
    }
    public static bool Holds(Vector3 at) => Under(at).Which < 0;

    // ---------------------------------------------------------------- the rules

    private static bool Ready(ProjectGame w) => !Tale.Quiet.Here(w) && Snowed.Lies(w, w.Hunter.Feet) && w.Fact("fox.storm") != "" && w.Fact("fox.end") == "" && w.Fact("fox.told") != "" && w.Hour is < 4.5f or > 18.6f && w.Rival == null && w.Running == null && w.Dog.Mood is not (Dogs.Away or Dogs.Hurt or Dogs.Taken);
    private void To(Does now) => (Now, _since) = (now, 0);
    private void Do(FoxAct act) { if (_act != act) (_act, _acts) = (act, 0); }

    public void Tick(ProjectGame w)
    {
        if (w.Tick % 30 == 0 && w.Fact("fox.told") != "" && w.Hour is > 8 and < 17) w.Facts["fox.storm"] = "1";
        _blow = Math.Clamp(_blow + (Now is Does.Away or Does.Sits or Does.Gone ? -1 / 420f : 1 / 480f), 0, 1); _since++; var h = w.Hunter;
        if (Now == Does.Away) { if (w.Tick % 20 == 0 && Ready(w) && Vixen.Along(h.Feet) is > Begins - 6 and < Begins + 12 && Far(h.Feet, Vixen.On(Vixen.Along(h.Feet))) < 9) To(Does.Rises); return; }
        if (Now == Does.Gone) { _slips.Tick(w); return; }
        if (Now != Does.Sits && Vixen.Along(h.Feet) is < Begins - 45 or > Over + 45) { Leave(w); return; }
        if (_in >= 0) Hangs(w); else if (Now is not Does.Rises) Treads(w);
        switch (Now)
        {
            case Does.Rises:
                if (_since == 1) w.Speak("The wind turns. Your dog lifts its head.", 200); if (_since == 170) { w.Cue("growl", w.Dog.Feet, .7f); w.Dog.Visit(Vixen.On(Vixen.Along(h.Feet) + 34, 9), Vixen.On(260)); } if (_since is 240 or 300) w.Cue("bark", w.Dog.Feet, .9f); if (_since is 212 or 330) w.Cue("bell", w.Dog.Feet + new Vector3(0, .5f, 0), .3f);
                if (_since > 250 && Far(w.Dog.Feet, h.Feet) > 13 || _since > 560) { w.Dog.Leave(); w.Dog.Go(Dogs.Away); To(Does.Lost); } break;
            case Does.Lost:
                // It comes when it is called. If nobody calls, it comes all the same.
                if (_since == 240) w.Tell("Your dog is out there. Whistle for it.", 260); if (_since > 1500) Comes(w); break;
            case Does.Comes: if (Far(w.Dog.Feet, h.Feet) < 4 || _since > 420) { To(Does.Leads); w.Cue("whine", w.Dog.Feet, .5f); } break;
            case Does.Leads: Leads(w); break;
            case Does.Sits: Sits(w); break;
        }
    }
    /// <summary>Somebody whistles in the storm. True if this is where it is heard.</summary>
    public static bool Called(ProjectGame w) { if (!Games.TryGetValue(w, out var n) || n.Now is not (Does.Lost or Does.Comes or Does.Leads)) return false; w.Cue("whistle", w.Hunter.Eyes, .8f); if (n.Now == Does.Lost && n._since > 60) n.Comes(w); return true; }
    private void Comes(ProjectGame w)
    {
        var h = w.Hunter; w.Dog.Place(Vixen.On(Vixen.Along(h.Feet) + 13, 2.5f), Dogs.Heel); w.Dog.Visit(h.Feet + Scale(Unit(Flat(w.Dog.Feet - h.Feet)), 1.9f), h.Feet); To(Does.Comes);
        float best = 99; for (float s = 0; s < 30; s += 1) if (Far(Point(s), h.Feet) < best) (best, _s) = (Far(Point(s), h.Feet), s);
    }
    private bool Blade(ProjectGame w, Vector3 at, float reach) { var h = w.Hunter; return h.Act == MantisProject.Blade.Act.Cut && Far(h.Feet, at) < reach && Dot(Unit(at + new Vector3(0, .4f, 0) - h.Eyes), h.Sight) > .75f || h.Bow.Flown.Any(a => Length(a.At - at - new Vector3(0, .4f, 0)) < .8f); }

    private void Leads(ProjectGame w)
    {
        var d = w.Dog; var h = w.Hunter; float far = Far(d.Feet, h.Feet); if (Blade(w, d.Feet, 2.8f)) { w.Facts["fox.end"] = "gone"; Ends = "gone"; Off(w, true); return; }
        // She keeps just inside what you can see, and she waits. A little of the way at a time.
        if (_in < 0 && far < 6.2f && Far(d.Feet, Point(_s)) < 1.6f) _s += 1.9f / 60; d.Visit(Point(_s + 1.2f), far < 3 ? Point(_s + 6) : h.Feet);
        // She has heard how a dog breathes, and does it as one counts: always the same, whether she stands or runs. And nothing rings at her neck.
        if (_since % 96 == 40) w.Cue("pant-storm", d.Feet, .7f);
        // The one that is really yours, a long way back and to the side. It has never learned what a crack is.
        if (!_heard && Vixen.Along(h.Feet) > 236) { _heard = true; _broke = _since; } if (_heard && (_since - _broke) % 260 is 30 or 52 or 74) w.Cue("bark-far", h.Feet + Scale(Unit(Flat(Vixen.On(222, 26) - h.Feet)), 34), 1); if (_heard && (_since - _broke) % 260 == 118) w.Cue("bell-storm", h.Feet + Scale(Unit(Flat(Vixen.On(222, 26) - h.Feet)), 30), .5f);
        if (_s >= Whole.Value - 1 && far < 8) Faces(w);
    }
    private void Faces(ProjectGame w)
    {
        // On the other side the wind lets go. What sits before you is not a dog, and it has stopped to pretend.
        _fox = w.Dog.Feet; _foxAhead = Unit(Flat(w.Hunter.Feet - _fox)); To(Does.Sits); _slips.Start(_fox, _foxAhead, true, true); w.Cue("cloth", _fox, .4f); w.Hush();
        w.Dog.Leave(); w.Dog.Place(Vixen.On(Over - 26, 12), Dogs.Heel); w.Dog.Lies = true; w.Dog.Visit(w.Hunter.Feet + Scale(Right(_foxAhead), .8f), _fox);
    }
    private void Sits(ProjectGame w)
    {
        _slips.Tick(w); _acts++; var h = w.Hunter; float far = Far(h.Feet, _fox); Do(FoxAct.Sits); _foxAhead = Unit(Mix(_foxAhead, Unit(Flat(h.Feet - _fox)), .04f)); _body.Tick(_fox, MathF.Atan2(_foxAhead.X, -_foxAhead.Z), _act, _acts, h.Eyes, 1);
        if (_since == 60) w.Cue("bark", w.Dog.Feet, .9f); if (_since > 90 && Blade(w, _fox, 2.9f)) { End(w, "killed"); return; } if (far > 24 || _since > 60 * 90) End(w, "gone");
    }
    private void End(ProjectGame w, string how)
    {
        Ends = how; w.Facts["fox.end"] = how; if (w.Dog.Lies) { w.Dog.Lies = false; w.Dog.Leave(); } w.Hush();
        if (how == "killed") { w.Bones++; w.Cue("cut", _fox, 1); w.Cue("flesh", _fox, .7f); } else if (how == "bound") { w.Pictures++; w.Cue("bound", _fox, 1); } else if (how == "settled") { w.Friends++; w.Cue("breath", _fox, .5f); }
        w.Speak(how switch { "killed" => "The pelt is white, and so light that you look twice whether you are holding it.", "bound" => "On the page sits a white fox. She has turned her back to you.", "settled" => "She looks at you for as long as one can hold a breath. Then she goes down the road by which you came up, and she does not look back.", _ => "She waits a little longer. Then there is only snow." }, 420);
        To(Does.Gone); if (how is "settled" or "gone") _slips.Start(_fox, how == "settled" ? Flat(Vixen.On(230) - _fox) : Flat(_fox - w.Hunter.Feet)); else _slips.Start(_fox, _foxAhead, false);
    }
    private void Leave(ProjectGame w) { bool mine = Now == Does.Rises; Off(w, false); if (!mine) w.Dog.Place(w.Hunter.Feet - Scale(w.Hunter.Ahead, 14), Dogs.Heel); To(Does.Away); (_heard, _s) = (false, 0); }
    private void Off(ProjectGame w, bool seen) { if (_in >= 0) Out(w); var at = w.Dog.Feet; w.Dog.Lies = false; w.Dog.Leave(); if (!seen) return; To(Does.Gone); w.Cue("whine", at, .6f); _slips.Start(at, Flat(at - w.Hunter.Feet)); w.Dog.Place(Vixen.On(Vixen.Along(w.Hunter.Feet) - 22, 8), Dogs.Heel); }

    // ---------------------------------------------------------------- the fall

    private void Treads(ProjectGame w)
    {
        var h = w.Hunter; var (which, along, side) = Under(h.Feet); if (which < 0) { _thin = 0; if (_open.Any(o => o is > 0 and < 1)) for (int i = 0; i < 3; i++) if (_open[i] > 0) _open[i] = 1; return; }
        if (_thin++ == 0) { w.Cue("cloth", h.Feet, .6f); _back = Scale(Lines.Value[which].Across, side < 0 ? -1 : 1); } if (_thin < 9) return;
        // The road breathes in, and one stands on nothing.
        (_in, _pulls, _hole[which], _open[which]) = (0, 0, along, .4f); Falls++; _at = Ground.On(Lines.Value[which].A + Scale(Lines.Value[which].Dir, along) + Scale(_back, .30f)); h.Seated = true; w.Cue("snow-gives", h.Feet, 1); w.Cue("twig", h.Feet, 1); w.Quake(h.Feet, .7f); _broke = _heard ? _broke : _since; _which = which;
    }
    private int _which; private readonly int[] _fell = new int[3];
    private void Hangs(ProjectGame w)
    {
        var h = w.Hunter; _in++; h.Feet = _at; _open[_which] = MathF.Min(1, .4f + _in / 14f); float hangs = .34f + .14f * _pulls + .02f * MathF.Sin(_in * .07f); h.Low = _in < 16 ? Mix(1.02f, .24f, _in / 16f) : Mix(h.Low, hangs, .08f);
        if (_in == 18) { w.Cue("breath-burst", h.Eyes, 1); w.Quake(h.Feet, .4f); } if (_in == 70 && !_warned) { _warned = true; w.Speak("Below your feet there is nothing. It takes a long time until the snow arrives there.", 260); }
    }
    // Whoever goes straight on again and again finds the far edge with the second try, or they would fall into the same crack for ever.
    private void Pull(ProjectGame w) { _pulls++; w.Cue("cloth", w.Hunter.Eyes, .7f); w.Cue("twig", _at, .4f); if (_pulls < 4) return; if (++_fell[_which] > 1) _back = -_back; Out(w); Pass.Cold.Freeze(w); Snowed.Of(w).Dent(w, w.Hunter.Feet, .8f, .6f); }
    private void Out(ProjectGame w) { var h = w.Hunter; _in = -1; _thin = 0; h.Seated = false; h.Low = 1.02f; h.Feet = h.FeetBefore = Ground.On(_at + Scale(_back, 1.7f)); }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n)) yield break; if (n._in > 40) yield return new("crack.out", w.Hunter.Eyes + Scale(w.Hunter.Sight, .8f), "Pull yourself out", g => Of(g).Pull(g)) { Reach = 2, Fights = true };
        if (n.Now != Does.Sits || n._since < 200) yield break; var f = n._fox;
        // What one says to her is what one has seen. The scroll lies lower than her eyes.
        yield return w.Fact("fox.sling") != "" ? new("fox.truth", f + new Vector3(0, .50f, 0), "“They carried her. She is in Momiji, with the women.”", g => Of(g).End(g, "settled")) { Reach = 5 } : new("fox.none", f + new Vector3(0, .50f, 0), "“I do not know where she is.”", g => Of(g).End(g, "gone")) { Reach = 5 };
        yield return new("fox.bind", Ground.On(f + Scale(n._foxAhead, 1.1f)), "Unroll the scroll in the snow", g => Of(g).End(g, "bound")) { Reach = 3.4f };
    }

    // ---------------------------------------------------------------- the picture

    private static ShaderMaterial Look => field ??= Assets.Load(typeof(Whiteout).Assembly).Surface("hounds_crack").CreateMaterial(new PbrMaterial(Vector4.One, 0, .4f), new MaterialState { Blend = MaterialBlend.Mix });
    private static readonly Lazy<Mesh>[] Sheets = [.. Enumerable.Range(0, 3).Select(i => new Lazy<Mesh>(() =>
    {
        var l = Lines.Value[i]; const int across = 8; int along = (int)(l.Long * 4); var v = new List<Vertex>(); var f = new List<uint>(); var o = Ground.On(l.A + Scale(l.Dir, l.Long / 2));
        for (int k = 0; k <= along; k++) for (int j = 0; j <= across; j++) { float a = l.Long * k / along, b = 1.05f * (2f * j / across - 1); var p = Ground.On(l.A + Scale(l.Dir, a) + Scale(l.Across, b), .045f) - o; v.Add(new(p, Vector3.UnitY, Vector4.One, new(a, b))); }
        for (int k = 0; k < along; k++) for (int j = 0; j < across; j++) { uint q = (uint)(k * (across + 1) + j), r = q + across + 1; f.AddRange([q, r, q + 1, q + 1, r, r + 1, q, q + 1, r, q + 1, r + 1, r]); }
        return new([.. v], [.. f]) { Shading = Look };
    }))];
    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!Games.TryGetValue(w, out var n) || n.Now == Does.Away) return;
        for (int i = 0; i < 3; i++) if (n._open[i] > 0) { var l = Lines.Value[i]; var o = Ground.On(l.A + Scale(l.Dir, l.Long / 2)); if (canvas.Sees(o, 14, 90)) canvas.Scene.Batches.Add(new(Sheets[i].Value, [new(Matrix4x4.CreateTranslation(o), new(n._hole[i], n._open[i], l.Across.X, l.Across.Z))]) { Id = "crack", Passes = RenderPass.Color }); }
        if (n.Now is Does.Gone or Does.Sits) n._slips.Draw(canvas, .7f); if (n.Now == Does.Sits && canvas.Sees(n._fox, 1.2f, 60)) { int first = canvas.Scene.Batches.Count; (n._sight ??= new(n._body)).Draw(canvas.Scene, canvas.Eye, canvas.Blend); Great.Binding.Keep(canvas, w, n, [(n._fox + new Vector3(0, .24f, 0) - n._foxAhead * .12f, .26f), (n._fox + new Vector3(0, .48f, 0) + n._foxAhead * .12f, .17f), (n._fox + new Vector3(n._foxAhead.Z * .36f, .12f, -n._foxAhead.X * .36f), .10f), (n._fox + new Vector3(-n._foxAhead.Z * .36f, .12f, n._foxAhead.X * .36f), .10f)], first); }
    }
}

/// <summary>Somebody in that storm: "believes" walks in the prints before them, "nobody" goes straight along the road, "bark" goes where the dog barks, and at the end each does what the name says: "settled", "bound", "killed", "gone".</summary>
internal sealed class WhiteoutGuide(string how)
{
    public static Vector3 Start => Vixen.On(190);
    public static double Yaw { get { var d = Flat(Vixen.On(204) - Start); return Math.Atan2(-d.X, -d.Z); } }
    public static void Facts(ProjectGame w, string how) { (w.Facts["fox"], w.Facts["fox.first"], w.Facts["fox.day"], w.Facts["fox.told"], w.Facts["fox.storm"], w.Facts["hunt.ape"]) = ("met", "asked", "1", "truth", "1", "settled"); if (how is not "gone") w.Facts["fox.sling"] = "1"; }
    private bool _held; private int _strayed;
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var n = Whiteout.Of(w); float s = Vixen.Along(h.Feet); var to = Vixen.On(s + 6); double y = 0, pitch = -.10; PlayerButtons press = 0; var d = w.Dog.Feet;
        if (n.Now == Whiteout.Does.Away && n.Ends == "") y = 1; if (n.Now == Whiteout.Does.Rises) to = d; if (n.Now == Whiteout.Does.Lost && w.Tick % 90 == 0) press = PlayerButtons.Vault;
        if (n.Now is Whiteout.Does.Comes) to = d; if (n.Now == Whiteout.Does.Leads)
        {
            // Two metres behind her, in her prints.
            to = d; y = Far(d, h.Feet) > 2.4f ? .9 : 0; if (how == "nobody" && n.Falls < 3) { to = Vixen.On(s + 6); y = 1; } if (how == "bark" && s > 240 && _strayed < 900) { _strayed++; to = Vixen.On(222, 14); y = 1; }
        }
        if (n.Now == Whiteout.Does.Sits) { to = n.Fox; y = Far(to, h.Feet) > (how == "killed" ? 1.9f : 2.6f) ? .6 : 0; pitch = how == "bound" ? -1.02 : how == "killed" ? -.45 : -.36; if (how == "killed" && w.Tick % 40 < 6 && Far(to, h.Feet) < 2.4f) press = PlayerButtons.Fire; }
        if (w.Tick % 45 == 0 && w.Offer?.Id is { } id && (id == "crack.out" || id == "fox.bind" && how == "bound" || id is "fox.truth" or "fox.none" && how is not ("bound" or "killed"))) press = PlayerButtons.Interact;
        double turn = Math.IEEERemainder(Math.Atan2(-(to.X - h.Feet.X), -(to.Z - h.Feet.Z)) - h.Yaw, Math.Tau); var given = new PlayerCommand(MoveY: y, LookX: -Math.Clamp(turn * .14, -.1, .1), LookY: Math.Clamp((pitch - h.Pitch) * .1, -.08, .08), Held: press, Pressed: _held ? 0 : press); _held = press != 0; return given;
    }
}
