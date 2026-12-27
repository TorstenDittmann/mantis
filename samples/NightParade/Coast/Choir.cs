using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>
/// The choir of the drowned temple. Twenty-three voices hum below the water, and what lies under the bell sleeps as long as it hears them. Whoever pulls the board lets the water out, and there are only
/// robes. The bell begins to breathe. One place is empty, with a drum before it: who sits down there and strikes whenever the bell lifts sees the robes fill while the water comes back, and is one of them for a while.
/// Or one unties the bell. Then the water stays out for good.
/// Facts: temple ("sung", "awake"), temple.end (killed, bound or settled, at the end of the hunt), temple.heard, temple.read. At "settled" the water comes back.
/// </summary>
internal sealed class Choir
{
    private static readonly ConditionalWeakTable<ProjectGame, Choir> Games = [];
    public static Choir Of(ProjectGame w) => Games.GetValue(w, _ => new());
    internal enum Tide { Full, Falls, Out, Rises }
    private const int Falls = 60 * 36, Stays = 60 * 150, Rises = 60 * 58, Slow = 60 * 19, Strikes = 12, Misses = 4, Songs = 60 * 7; private const float Used = 130, Reach = 420, Late = 100;

    public Tide Now { get; private set; } private int _since; private float _level = Sunken.Full, _levelBefore = Sunken.Full;
    /// <summary>How high the water stands over the bottom of the basin.</summary>
    public float Level => _level;
    /// <summary>How loud they hum, from 0 to 1, and where that comes from.</summary>
    public float Sings { get; private set; } = 1; public static Vector3 Heart => Sunken.On(0, 2.5f, 0);
    /// <summary>For the sound: how loud the choir is (0 to 1), and whether the water pours out (-1), stands (0) or fills (1). It leaves through a gap in the rock.</summary>
    public static float Loud(ProjectGame w) => Games.TryGetValue(w, out var n) && n._here ? n.Sings : End(w) == "awake" ? 0 : 1;
    public static float Flow(ProjectGame w) => !Games.TryGetValue(w, out var n) || !n._here ? 0 : n.Now switch { Tide.Falls => -MathF.Min(1, n._since / 60f) * MathF.Min(1, (Falls - n._since) / 300f), Tide.Rises => n._level > n._levelBefore ? MathF.Min(1, n._since / 60f) : 0, _ => 0 }; public static Vector3 Gap => Sunken.On(5, 0, 29);
    /// <summary>The bell: how far it has lifted in metres, how far it has tipped over (0 to 1), and how far round it is turned.</summary>
    public (float Lift, float Tip, float Turn) Bell, BellBefore;
    /// <summary>How full each robe is, from 0 (it lies there) to 1. The first one is the empty place.</summary>
    public readonly float[] Full = new float[Sunken.Voices]; private readonly float[] _fullBefore = new float[Sunken.Voices];

    private bool _here, _sits; private int _beat, _good, _missed, _song = -1, _struck = 99, _carry = -1, _tips; private float _lid, _lidBefore;
    public int Good => _good; public int Missed => _missed; public bool Sits => _sits; /// <summary>Whether a stroke would count now. It counts a tenth of a second before the bell moves and a fifth of a second after it stands again, since a hand is never quite with the eye.</summary>
    public bool Lifts => _sits && _good < Strikes && _beat >= Period - 96 + Rope - 6 && _beat <= Period + Pardon; private const int Rope = 6, Pardon = 12;
    private bool _lost; private int Period => 190 - 4 * _good;

    private static string End(ProjectGame w) => w.Fact("temple"); internal static bool Awake(ProjectGame w) => End(w) == "awake" && w.Fact("temple.end") != "settled";
    /// <summary>It lifts, holds, and lets go. Between two breaths it is quiet for a long time.</summary>
    private static float Raise(int t, int period) { float u = t - (period - 96); return u < 0 ? 0 : u < 40 ? Easing.Smooth(u / 40) : u < 74 ? 1 : 1 - Easing.Smooth((u - 74) / 22); }

    // What the hunt says while what lay under the bell is awake: how high the water stands, how full each robe is, and whether the bell is away because a head is in it.
    private float _asked; private float[]? _robes; private bool _worn; private long _said = -9;
    /// <summary>For the hunt in this hall. It says in every tick where the water stands and which robes are full. Whoever stops saying it gives the hall back, and the water runs off.</summary>
    public void Steers(ProjectGame w, float level, float[] full, bool worn) => (_asked, _robes, _worn, _said) = (level, full, worn, w.Tick);
    /// <summary>Something moves in the water. And whoever has had enough lets it carry them back to the stair.</summary>
    /// <summary>Waves that run over the water in rings, from <see cref="Runs"/> on as fast as every ripple here: from where, how wide now, and how high the crest is lifted.</summary>
    public readonly List<(Vector3 At, float Wide, float Lift)> Crests = []; public const float Runs = 4.4f;
    public void Splash(Vector3 at, float wide, float deep) { if (_splashes.Count < 60) _splashes.Add((at, wide, deep)); }
    /// <summary>The drum has been struck, so that the stick shows it.</summary>
    public void Beaten() => _struck = 0;
    public void Leaves() { if (_carry < 0) _carry = 0; } private readonly List<(Vector3, float, float)> _splashes = [];
    private bool Steered(ProjectGame w) => w.Tick - _said is >= 0 and < 3;
    /// <summary>It sleeps again: the bell goes back over the hole, and the water comes back by itself.</summary>
    public void Returns() { _said = -9; Go(Tide.Rises); }

    public void Reset() { _said = -9; (Now, _since, _here, _sits, _beat, _good, _missed, _song, _carry, _tips) = (Tide.Full, 0, false, false, 0, 0, 0, -1, -1, 0); (_lid, _lidBefore, Sings) = (0, 0, 1); _level = _levelBefore = Sunken.Full; (Bell, BellBefore) = (default, default); }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; float far = Far(h.Feet, Sunken.Middle); if (w.Chapter != Chapter.Free || far > Used) { if (_here) { if (_sits) h.Seated = false; Reset(); } return; }
        if (!_here) { _here = true; if (Awake(w)) { (Now, _since, _level, Sings, Bell) = (Tide.Out, 0, Sunken.Low, 0, (0, 1, 0)); _levelBefore = _level; BellBefore = Bell; _tips = 90; } Fill(w, true); if (w.Fact("temple.stage") is { Length: > 0 } how) { w.Facts.Remove("temple.stage"); Staged(w, how); } }
        _levelBefore = _level; BellBefore = Bell; Full.CopyTo(_fullBefore.AsSpan()); _lidBefore = _lid; _since++; _struck++;
        if (Awake(w) && Now != Tide.Out) { Go(Tide.Out); if (_tips == 0) (_tips, Bell) = (90, (0, 1, .3f)); if (Steered(w)) _level = _levelBefore = _asked; }
        switch (Now)
        {
            case Tide.Falls:
                _level = Mix(Sunken.Full, Sunken.Low, Easing.Smooth(MathF.Min(1, _since / (float)Falls))); if (_since % 260 == 200 && Sings > .1f) w.Cue("temple-voice", Heart, .9f);
                if (_since >= Falls) { Go(Tide.Out); w.Cue("gulp", Sunken.On(5, 0, 24), 1); if (End(w) == "" && w.Fact("temple.out") == "") { w.Facts["temple.out"] = "1"; w.Tell("Nobody hums any more.", 200); } } break;
            case Tide.Out:
                if (Awake(w)) { _level = Steered(w) ? _asked : _level + Math.Clamp(Sunken.Low - _level, -1 / 60f, 1 / 60f); break; } _level = Sunken.Low;
                // Somebody has thought of those who forget it: the board falls back by itself.
                if (_since == Stays - 240) { w.Cue("wood", Sunken.On(Sunken.Board.X, Sunken.Board.Y, Sunken.Board.Z), 1); w.Tell("Far above you a board falls into its frame.", 260); } if (_since > Stays && !_sits) Go(Tide.Rises); break;
            case Tide.Rises:
                if (_sits) { float to = Mix(Sunken.Low, Sunken.Full, _good / (float)Strikes); _level = MathF.Min(to, _level + (_good >= Strikes ? 1.6f : .95f) / 60); } else _level = MathF.Min(Sunken.Full, _level + (Sunken.Full - Sunken.Low) / Rises);
                if (_level >= Sunken.Full - .001f && !_sits) Go(Tide.Full); break;
        }
        if (_tips > 0 && _tips < 90) { _tips++; float u = _tips / 90f; Bell = (0, Easing.Smooth(u * u), .3f * u); if (_tips == 70) { w.Cue("temple-breath", Heart, 1); w.Cue("sea-bell", Heart, 1); } if (_tips == 90) w.Tell("It has stopped breathing. It listens.", 320); }
        else if (!Awake(w)) { if (Bell.Tip > 0 && _tips != 0) { if (_tips > 90) _tips = 90; _tips--; float u = _tips / 90f; Bell = (0, Easing.Smooth(u), .3f * u); if (_tips == 4) w.Cue("sea-bell", Heart, .8f); } else Breathes(w); }
        Fill(w, false); Sings = Awake(w) ? Mix(Sings, Steered(w) ? _robes!.Sum() / 23 : 0, .04f) : Mix(Sings, Now switch { Tide.Full => 1, Tide.Falls => 1 - MathF.Min(1, _since / (Falls * .8f)), Tide.Out => 0, _ => _sits ? _good / (float)Strikes : Math.Clamp((_level - 3) / 3.5f, 0, 1) }, .02f);
        // Nobody walks through the bell that lies there.
        if (Bell.Tip >= 1 && !(_worn && Steered(w))) { var o = w.Hunter.Feet - Sunken.On(Math.Clamp(Sunken.In(w.Hunter.Feet).X, -2.95f, -1.95f), 0, -.1f); o.Y = 0; float d = Length(o); if (d is < 1.42f and > .01f && w.Hunter.Feet.Y < Sunken.Middle.Y + 4) w.Hunter.Shove(Scale(o, MathF.Min(.08f, 1.42f - d) / d)); }
        if (_sits) Sitting(w); else Wades(w); Carries(w);
    }
    private void Go(Tide to) { Now = to; _since = 0; }

    private void Breathes(ProjectGame w)
    {
        if (_good >= Strikes && _sits) { Bell.Lift = Mix(Bell.Lift, 0, .2f); return; } bool still = Now == Tide.Full || Now == Tide.Falls && _since < Falls * .8f || Now == Tide.Rises && !_sits && _level > 4; int period = _sits ? Period : Slow; _beat++; if (still) { _beat = 0; Bell.Lift = Mix(Bell.Lift, 0, .05f); return; }
        if (!_sits) { if (_beat == 30) w.Cue("temple-breath", Heart, .9f); float u = (_beat - 30) / 60f; Bell.Lift = .05f * (u < 0 ? 0 : u < 10.5f ? Easing.Smooth(MathF.Min(1, u / 2.5f)) : 1 - Easing.Smooth(MathF.Min(1, (u - 10.5f) / 5.5f))); if (_beat >= period) _beat = 0; return; }
        Bell.Lift = (.05f + .045f * _missed) * Raise(_beat, period); if (_beat == period - 96) w.Cue("temple-lift", Heart, 1);
        if (_beat <= period + Pardon) return; _beat = Pardon; _lost = true; w.Cue("sea-bell", Heart, .25f); Miss(w);
    }
    /// <summary>Two robes for each stroke that was in time. While nobody sits they fill and fall with the water.</summary>
    private void Fill(ProjectGame w, bool now)
    {
        bool sung = End(w) == "sung"; for (int i = 0; i < Full.Length; i++)
        {
            float to = i == 0 && !sung ? 0 : Awake(w) ? Steered(w) ? _robes![i] : 0 : _sits ? i <= _good * 2 ? 1 : 0 : Math.Clamp((_level - Sunken.Floor - .2f - .6f * Maker.Dice(i, 1301)) / .9f, 0, 1); Full[i] = now ? to : Full[i] + Math.Clamp(to - Full[i], -1 / 70f, 1 / 70f); if (now) _fullBefore[i] = to;
        }
    }

    // ---------------------------------------------------------------- the empty place

    private void Sit(ProjectGame w)
    {
        var h = w.Hunter; _sits = true; (_beat, _good, _missed, _song) = (0, 0, 0, -1); Go(Tide.Rises); _level = MathF.Min(_level, Sunken.Low); h.Seated = true; h.Low = .92f; h.Feet = h.FeetBefore = Sunken.On(Sunken.Seat.X, Sunken.Floor, Sunken.Seat.Z); h.Yaw = h.YawBefore = -Math.PI / 2; h.Pitch = h.PitchBefore = -.10; w.Cue("cloth", h.Feet, .7f);
        w.Dog.Place(Sunken.On(1.4f, Sunken.Brim, 41), Dogs.Heel); w.Tell("When the bell lifts, strike.", 260);
    }
    private void Rise(ProjectGame w) { _sits = false; w.Hunter.Seated = false; w.Hunter.Low = 1.02f; }
    private void Strike(ProjectGame w)
    {
        bool under = _level > Sunken.Floor + .3f; _struck = 0; w.Cue(under ? "temple-drum-under" : "temple-drum", Sunken.On(Sunken.Drum.X, Sunken.Drum.Y, Sunken.Drum.Z), 1); if (!Lifts) { if (!_lost || _beat > 60) Miss(w); _lost = false; return; } _lost = false;
        _good++; _beat = 0; w.Cue("temple-voice", Heart, .4f + .05f * _good); if (_good == 1) w.Tell("Something kneels down beside you.", 220); if (_good == Strikes) _song = 0;
    }
    private void Miss(ProjectGame w)
    {
        if (_good >= Strikes) return; _missed++; if (_missed < Misses) { if (_missed == 1) w.Tell("Too early or too late. It turns over below the bell.", 220); return; }
        // It does not wake. The water is faster.
        _carry = 0; w.Tell("The rope goes tight. Then the water takes you, all of it at once.", 320); w.Cue("flood", w.Hunter.Eyes, .7f);
    }
    private void Sitting(ProjectGame w)
    {
        var h = w.Hunter; h.FeetBefore = h.Feet; if (_carry >= 0) return; if (h.Wants && _good < Strikes && _struck > 30 && _since > 60) { Rise(w); return; }
        if (_song < 0) return; _song++; if (_song == 150) w.Speak("Nobody turns round. A voice beside you moves a little to one side, and makes room.", 300); if (_song > Songs) { _carry = 0; w.Facts["temple"] = "sung"; }
    }

    // ---------------------------------------------------------------- the water and whoever stands in it

    private void Wades(ProjectGame w)
    {
        var h = w.Hunter; var l = Sunken.In(h.Feet); if (_carry >= 0 || l.X * l.X + l.Z * l.Z > 34 * 34 && !(l.Z > 0 && MathF.Abs(l.X) < 3.4f)) return; float deep = _level - l.Y; if (deep < .02f) return; h.Wade(MathF.Min(deep, 1.2f));
        if (deep > .75f && _level - Sunken.In(h.FeetBefore).Y < deep) { h.Feet = h.FeetBefore; } if (Now == Tide.Rises && deep > 1.35f) { _carry = 0; w.Tell("The water lifts you up. It is not unkind.", 260); }
    }
    /// <summary>The water carries whoever stayed too long up to the first dry step.</summary>
    private void Carries(ProjectGame w)
    {
        if (_carry < 0) { _lid = MathF.Max(0, _lid - 1 / 70f); return; } _carry++; _lid = MathF.Min(1, _carry / 50f); if (_carry < 80) return; bool sung = _song >= 0; _carry = -1; if (_sits) Rise(w); var h = w.Hunter; bool awake = Awake(w); float z = Sunken.StairFoot + ((awake ? 3.2f : Sunken.Full) + .9f) / Sunken.Brim * (Sunken.StairTop - Sunken.StairFoot);
        h.Feet = h.FeetBefore = Ground.On(Sunken.On(.8f, 0, z)); h.Feet = h.FeetBefore = h.Feet with { Y = Ground.Floor(h.Feet + new Vector3(0, .4f, 0)) }; h.Yaw = h.YawBefore = sung ? Math.PI / 2 : -Math.PI / 2; h.Pitch = h.PitchBefore = sung ? -.12 : 0; w.Dog.Place(Sunken.On(-.6f, Sunken.Brim, 38.4f), Dogs.Heel);
        (_good, _missed, _song, _beat) = (0, 0, -1, 0); if (awake) { w.Cue("wade", h.Feet, 1); w.Tell("The water has carried you to the stair. Behind you it goes quiet again.", 300); return; } Go(Tide.Full); _level = _levelBefore = Sunken.Full; Fill(w, true); w.Cue("wade", h.Feet, 1); if (sung) w.Speak("You sit on the stair and are wet to the skin. Your hand still keeps the beat. Below you there are twenty-four.", 460);
    }

    // ---------------------------------------------------------------- what the hands can do

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var n = Of(w); if (!n._here || n._carry >= 0) yield break; Vector3 At(Vector3 p, float up = 0) => Sunken.On(p.X, p.Y + up, p.Z); string end = End(w); bool awake = Awake(w);
        if (n._sits) { if (n._good < Strikes) yield return new("temple.strike", At(Sunken.Drum, .25f), "Strike the drum", g => Of(g).Strike(g)) { Reach = 9 }; yield break; }
        yield return new("temple.word", At(Sunken.Word, .8f), "Read the stone", g => { g.Facts["temple.read"] = "1"; g.Tell("“The water is not our grave. It is the lid.”", 360); }) { Reach = 2.6f };
        yield return new("temple.frame", At(Sunken.Frame, 3.0f), "Look at the empty bell frame", g => g.Tell("The log still hangs there and points at nothing. The beam is worn as wide as a cartwheel.", 360)) { Reach = 3.4f };
        if (!awake && n.Now == Tide.Full) yield return new("temple.pull", At(Sunken.Board, 1.05f), "Turn the beam and lift the board", g => { var c = Of(g); c.Go(Tide.Falls); g.Cue("wood", At(Sunken.Board, .5f), 1); if (g.Fact("temple.pulled") == "") { g.Facts["temple.pulled"] = "1"; g.Tell("Below the water somebody misses a breath.", 260); } }) { Reach = 2.8f };
        if (n.Now is Tide.Full or Tide.Rises && !awake) yield break;
        yield return new("temple.steps", Sunken.On(0, Sunken.Full + .1f, Sunken.StairFoot + 28.5f / Sunken.Steps * (Sunken.StairTop - Sunken.StairFoot)), "Look at the steps", g => g.Tell("The lower thirty are worn hollow, as if by many feet. The upper thirty are as sharp as on their first day.", 420)) { Reach = 2.6f };
        if (n._level > 1) yield break; yield return new("temple.names", At(Sunken.Tablets), "Read the tablets", g => g.Tell(End(g) == "sung" ? "Twenty-four names. The last one is yours. The ink is old." : "Twenty-three names. The last tablet is empty, and its wood is new.", 380)) { Reach = 2.6f };
        if (awake) yield break; for (int i = 1; i < Sunken.Voices; i++) if (Far(w.Hunter.Feet, At(Sunken.Kneels(i).At)) < 1.7f) { int which = i; yield return new("temple.robe-" + i, At(Sunken.Kneels(i).At, .25f), "Look into the robe", g => g.Tell(which % 3 == 0 ? "Nobody. The sleeves are tied together, as one ties them for work." : which % 3 == 1 ? "Nobody. It is wet, and warm on the inside." : "Nobody. There is a knot in the belt for every year. You stop counting.", 340)) { Reach = 1.9f }; }
        var from = w.Hunter.Feet - At(Sunken.Bell); from.Y = 0; var ear = At(Sunken.Bell, 1.1f) + (from.Length() > .1f ? Vector3.Normalize(from) : Vector3.UnitX) * 1.2f; yield return new("temple.listen", ear, "Lay your ear against the bell", g => { g.Facts["temple.heard"] = "1"; g.Tell("Something breathes in. It takes so long that you breathe out three times.", 400); }) { Reach = 2.0f };
        if (end == "" && n.Now == Tide.Out) yield return new("temple.sit", At(Sunken.Seat, .2f), "Sit down in the empty place", g => Of(g).Sit(g)) { Reach = 2.2f }; if (end == "sung") yield return new("temple.own", At(Sunken.Seat, .3f), "Look at your place", g => g.Tell("A robe lies there now. It has your size.", 320)) { Reach = 2.2f };
        if (w.Fact("temple.heard") != "" && n.Now == Tide.Out) yield return new("temple.untie", At(Sunken.Knot, .1f), "Untie the rope of the bell", g => { var c = Of(g); g.Facts["temple"] = "awake"; g.Facts.Remove("temple.end"); c._tips = 1; g.Cue("rope", At(Sunken.Knot), 1); g.Cue("rub", At(Sunken.Knot), 1); }) { Reach = 2.2f };
    }

    // ---------------------------------------------------------------- the picture

    public static float Closed(ProjectGame w, float blend) => Games.TryGetValue(w, out var n) ? Easing.Smooth(Mix(n._lidBefore, n._lid, blend)) : 0;
    public void Draw(Canvas canvas, ProjectGame w)
    {
        float away = Vector3.Distance(canvas.Eye, Sunken.Middle), t = canvas.Time; if (away > Reach) return; bool ready = true; foreach (var piece in Sunken.Pieces) ready &= !piece.Beside(); if (!ready && away > Late || !canvas.Sees(Sunken.On(0, 6, 0), 46, Reach)) return;
        var all = Sunken.All; bool here = _here, awake = here && Awake(w); float level = here ? Mix(_levelBefore, _level, canvas.Blend) : End(w) == "awake" ? Sunken.Low : Sunken.Full; var eye = Sunken.In(canvas.Eye); bool below = eye.Y < level && eye.X * eye.X + eye.Z * eye.Z < 34 * 34;
        Sunken.Way.Draw(canvas, all); Sunken.Rim.Draw(canvas, all); Sunken.Belfry.Draw(canvas, Sunken.Place(Sunken.Frame, .12f)); Sunken.Hall.Draw(canvas, all); Sunken.Roof.Draw(canvas, all); float up = Now switch { Tide.Falls => Easing.Smooth(MathF.Min(1, _since / 50f)), Tide.Out => _since > Stays - 240 ? 0 : 1, _ => 0 }; Sunken.Gate.Draw(canvas, Matrix4x4.CreateTranslation(Sunken.Board + new Vector3(0, .62f * up, 0)) * all, moves: up is > 0 and < 1);
        if (away < 150)
        {
            var bell = (Lift: Mix(BellBefore.Lift, Bell.Lift, canvas.Blend), Tip: Mix(BellBefore.Tip, Bell.Tip, canvas.Blend), Turn: Mix(BellBefore.Turn, Bell.Turn, canvas.Blend)); if (awake && _tips == 0) bell.Tip = 1;
            var lies = Lies(bell.Lift, bell.Tip, bell.Turn);
            if (!(awake && _worn && Steered(w))) Sunken.Lid.Draw(canvas, lies, moves: bell.Lift > .001f || bell.Tip is > 0 and < 1); if (bell.Tip > 0) Sunken.Shaft.Draw(canvas, Sunken.Place(Sunken.Bell)); else Sunken.Ropes[Math.Clamp((int)(bell.Lift / .035f + .5f), 0, 5)].Draw(canvas, Matrix4x4.CreateTranslation(Sunken.Bell) * all);
            if (End(w) == "" || _sits || Steered(w)) { Sunken.Fish.Draw(canvas, Sunken.Place(Sunken.Drum, -.35f)); }
            float hit = _struck < 14 ? 1 - Easing.Smooth((_struck + canvas.Blend) / 14) : 0; if (End(w) == "" || _sits || Steered(w)) Sunken.Stick.Draw(canvas, _sits || hit > 0 ? Matrix4x4.CreateRotationX(-.55f + .50f * hit) * Sunken.Place(Sunken.Drum + new Vector3(.05f, .55f - .23f * hit, -.05f), MathF.PI + .2f) : Sunken.Place(Sunken.Drum + new Vector3(.28f, .03f, .05f), .8f), moves: _sits);
            Robes(canvas, w, t, level, away);
        }
        if (below) Under(canvas, level - eye.Y); if (below || _dim) { canvas.Scene.Lens = below ? new(1, 0, .55f) : null; _dim = below; } Lights(canvas, w, t, level, away, below); Water_(canvas, w, level, away, below);
    }

    /// <summary>Where the bell is. It tips over its edge to the side and comes to lie beside the hole, with its mouth to it.</summary>
    internal static Matrix4x4 Lies(float lift, float tip, float turn) => (tip > 0 ? Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(1.30f, 0, 0) * Matrix4x4.CreateRotationZ(1.62f * tip) * Matrix4x4.CreateTranslation(-1.30f - .35f * tip, .02f * tip, 0) : Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(0, lift, 0)) * Sunken.Place(Sunken.Bell);

    private void Robes(Canvas canvas, ProjectGame w, float t, float level, float away)
    {
        var lists = new List<Instance>?[Robe.Fills]; var voices = new List<Instance>(); bool sung = End(w) == "sung"; for (int i = 0; i < Sunken.Voices; i++)
        {
            if (i == 0 && !sung) continue; float full = _here ? Mix(_fullBefore[i], Full[i], canvas.Blend) : Awake(w) ? 0 : 1; var (at, turn) = Sunken.Kneels(i); int k = Math.Clamp((int)(full * (Robe.Fills - 1) + .5f), 0, Robe.Fills - 1); float size = .96f + .10f * Maker.Dice(i, 1302), water = Easing.Smooth(Math.Clamp((level - Sunken.Floor - .1f) / .8f, 0, 1));
            // With each stroke of the drum all of them bow a little.
            float lean = _sits ? .16f * full * MathF.Max(0, 1 - (_struck + canvas.Blend) / 45f) : 0; var place = Matrix4x4.CreateScale(size * (1 + (1 - full) * (.30f * Maker.Dice(i, 1306) - .20f)), size, size * (1 - (1 - full) * .34f * Maker.Dice(i, 1305))) * Matrix4x4.CreateRotationZ(full * .025f * MathF.Sin(t * .55f + i * .7f)) * Matrix4x4.CreateRotationY(turn + (1 - full) * 1.5f * (Maker.Dice(i, 1303) - .5f)) * Matrix4x4.CreateTranslation(at - new Vector3(MathF.Sin(turn), 0, MathF.Cos(turn)) * ((1 - full) * (i % 2 == 0 ? .10f : -.42f))) * Sunken.All;
            (lists[k] ??= []).Add(new(place, new(water, Maker.Dice(i, 1304), full, lean))); if (full > .8f) voices.Add(new(Matrix4x4.CreateScale(.6f) * Matrix4x4.CreateTranslation(Robe.Light) * place, new(Vector3.One * (full - .8f) * 5 * (.022f + .011f * MathF.Sin(t * 1.1f + i * 1.9f)), 1)));
        }
        Robe.Draw(canvas, lists, away < 40 ? RenderPass.Both : RenderPass.Color); if (voices.Count > 0) Sunken.Voice.Many(canvas, [.. voices], "all");
    }

    private void Lights(Canvas canvas, ProjectGame w, float t, float level, float away, bool below)
    {
        // What burns under the water goes out when the air reaches it.
        float dark = MathF.Max(Easing.Smooth((w.Hour - 17) / 1.6f), Easing.Smooth((6.6f - w.Hour) / 1.4f)), glow = below ? .12f : Homestead.Glow(canvas); float strong = below ? .65f : 1; if (below) dark = 1; var green = new Vector3(.50f, 1, .80f); var lit = new List<Instance>(); if (!Awake(w) || Steered(w) || _tips is > 0 and < 90)
            for (int i = 0; i < Sunken.Lanterns.Length; i++) { var l = Sunken.Lanterns[i] + new Vector3(0, 1.31f, 0); float on = Sunken.Burns(i) ? Easing.Smooth((level - l.Y) / .4f) : 0; if (on <= 0) continue; float flicker = .85f + .15f * MathF.Sin(t * 1.3f + i * 2.1f); lit.Add(new(Matrix4x4.CreateTranslation(l) * Sunken.All, new(Vector3.One * glow * on * flicker * 1.3f, 1))); if (away < 90 && i % 2 == (i / 2) % 2) canvas.Lights.Add(LocalLight.Point(Sunken.On(l.X * .82f, l.Y, l.Z), green * .80f * strong * on * flicker * (.50f + .50f * dark), 8.5f, false) with { Falloff = 1.0f, Specular = Awake(w) ? .03f : .1f, Scatter = below ? .10f : .25f }); }
        if (lit.Count > 0) Sunken.Glow.Many(canvas, [.. lit], "all"); if (Sings > .02f && Awake(w) && Steered(w)) for (int i = 1; i < Sunken.Voices; i += 4) { float on = (Full[i] + Full[Math.Min(i + 2, 23)]) * .5f; if (on > .05f) canvas.Lights.Add(LocalLight.Point(Sunken.Kneels(i).At is var p ? Sunken.On(p.X * .86f, p.Y + .75f, p.Z * .86f) : default, green * .26f * on * (.45f + .55f * dark) * (1 + .12f * MathF.Sin(t * .9f + i)), 5.5f, false) with { Falloff = 1.0f, Specular = .16f, Scatter = .12f }); } if (Sings > .02f && !Awake(w) && level > 2.5f) canvas.Lights.Add(LocalLight.Point(Sunken.On(0, 3.9f, .6f), green * 3.0f * strong * Sings * (.40f + .60f * dark) * (1 + .10f * MathF.Sin(t * .8f)), 19, away < 60) with { Falloff = .7f, Specular = .1f, Scatter = below ? .10f : .35f });
        // From above comes what is left of the sky, pale and cold, and beside the seat stands the hunter's own lantern. Only there things keep their colour.
        if (below && away < 60) { float sky = .35f + .65f * (1 - MathF.Max(Easing.Smooth((w.Hour - 17) / 1.6f), Easing.Smooth((6.6f - w.Hour) / 1.4f))); foreach (int s in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(Sunken.On(s * 7.5f, 6.4f, 7.5f), new Vector3(.62f, .92f, 1.0f) * .55f * sky, 15, false) with { Falloff = .8f, Specular = 0, Scatter = .04f }); }
        if (_sits) canvas.Lights.Add(LocalLight.Point(Sunken.On(.62f, Sunken.Floor + .42f, -4.0f), new Vector3(1, .55f, .24f) * (below ? .75f : .10f) * (1 + .05f * MathF.Sin(t * 7.1f)), 4.2f, false) with { Falloff = 1.2f, Specular = .2f, Scatter = .1f });
        // Without the water there is hardly any light in the hall, and what there is comes down the stair.
        if (Sings <= .02f && away < 60) canvas.Lights.Add(LocalLight.Point(Sunken.On(0, 4.4f, 7.4f), new Vector3(.62f, .84f, 1.0f) * 1.6f, 17, false) with { Falloff = .8f, Specular = .1f, Scatter = 0 });
    }

    private static readonly WaterLook Deep = WaterLook.River with { Absorption = new(.42f, .13f, .20f), Scatter = new(.004f, .012f, .009f), Turbidity = .42f, Foam = 0, Painted = true }, Stirred = Deep with { Absorption = new(1.5f, .75f, .95f), Scatter = new(.009f, .024f, .020f), Turbidity = 1.5f }, Within = Deep with { Absorption = new(.24f, .020f, .045f), Scatter = new(.001f, .020f, .014f), Turbidity = .025f, Caustics = .5f };
    private bool _dim; private Water? _water; private WaterGeometry? _drawn; private long _tick = -1; private Vector3 _legs;
    private static LiveReflection Mirror(float level) { var one = LiveReflection.Floor(Sunken.On(0, level, 0), new(33, .3f, 33), 1, 1024); one.Layers = Shades.Mirrored; one.LodError = 5; (one.Smallest, one.Every) = (8, 2); return one; }
    private readonly LiveReflection?[] _mirrors = new LiveReflection?[2];
    private void Water_(Canvas canvas, ProjectGame w, float level, float away, bool below)
    {
        if (away > 260) return; float at = Sunken.Middle.Y + level; _water ??= new(Sunken.Middle.Y + Sunken.Full, new WaterWaves(new(.6f, .4f), 3, .006f), new WaterBed(new(Sunken.Middle.X - 42, Sunken.Middle.Z - 42), 84, Woods.Heights.At, 257).Basin(new(Sunken.Middle.X + 16, Sunken.Middle.Z + 16), Sunken.Middle.Y + Sunken.Full)) { Ripples = new(192, .16f) { Fade = 1.5f, WaveSpeed = Runs } };
        _drawn ??= new(_water) { Sea = Deep, Rivers = Deep, Distance = 260, Spray = false }; if (_tick < 0 || w.Tick < _tick || w.Tick > _tick + 8) _tick = w.Tick - 1; var h = w.Hunter; bool calm = away > 80 && Now == Tide.Full; if (calm) (_tick, _water.Level) = (w.Tick, at); for (; _tick < w.Tick; _tick++) // From afar nobody sees a ripple.
        {
            _water.Level = at; var focus = Far(h.Feet, Sunken.Middle) < 30 ? h.Feet : Sunken.On(0, 0, 8); _water.Ripples!.Focus = new(focus.X, focus.Z); void Splash(Vector3 p, float r, float deep) => _water.Ripples!.Splash(new(p.X, p.Z), r, deep); float went = Far(h.Feet, _legs); _legs = h.Feet; if (went is > .006f and < .5f && Sunken.Off(h.Feet) < 32 && at > h.Feet.Y + .03f) Splash(h.Feet, .22f, .12f * MathF.Min(1, went * 18)); foreach (var (p, wide, lift) in Crests) { if (wide < .25f || lift < .0004f) continue; int many = Math.Max(8, (int)(wide * 16)); for (int i = (int)(_tick % 2); i < many; i += 2) { float a = i * MathF.Tau / many; Splash(p + new Vector3(MathF.Cos(a) * wide, 0, MathF.Sin(a) * wide), .27f, -lift); } } foreach (var (p, wide, deep) in _splashes) Splash(p, wide, deep); _splashes.Clear();
            // Bubbles come up over the hall, one for each breath of a voice. With the water gone it is the bell that moves what is left.
            if (Sings > .3f && _tick % 23 == 0) Splash(Sunken.On(10 * (Maker.Dice((int)_tick, 1305) - .5f), 0, 11 + 3 * Maker.Dice((int)_tick, 1306)), .16f, .03f * Sings); if (Now is Tide.Falls && _tick % 4 == 0) Splash(Sunken.On(5 + Maker.Dice((int)_tick, 1307), 0, 26), .4f, .10f); _water.Step();
        }
        int which = level > Sunken.Full - .05f ? 0 : level < Sunken.Low + .05f ? 1 : -1; if (which >= 0 && away < 75 && canvas.Scene.LiveReflections.Count == 0) canvas.Scene.LiveReflections.Add(_mirrors[which] ??= Mirror(level)); var look = below ? Within : Awake(w) && Steered(w) ? Stirred : Deep; if (_drawn.Sea != look) _drawn.Sea = _drawn.Rivers = look; _drawn.Append(canvas.Scene, canvas.Blend); canvas.Scene.SortTransparent(canvas.Eye);
    }
    /// <summary>With the eyes below the water one sees as far as a room is long, and everything has its colour.</summary>
    private static void Under(Canvas canvas, float deep)
    {
        // Below the water it is as dark by day as by night, so the picture is exposed for the lamps, and what comes from the sky is brought to the same measure.
        const float stops = 4.4f; var scene = canvas.Scene; float down = MathF.Exp(-.16f * deep), sky = MathF.Pow(2, (scene.HdrExposure ?? 0) - stops) * down; scene.HdrExposure = stops;
        if (scene.Atmosphere is { } air) scene.Atmosphere = air with { Density = .035f, Height = canvas.Eye.Y + 40, Falloff = .001f, Distance = 60, Albedo = new(.42f, .88f, .82f), Ambient = new Vector3(.0011f, .0044f, .0052f) * down, SunIntensity = 0, Mist = null, Clouds = null };
        scene.SunLight *= new Vector3(.15f, .55f, .42f) * sky; if (scene.Environment is { } around) scene.Environment = around with { Intensity = around.Intensity * .55f * sky };
        if (scene.Grading is { } tone) scene.Grading = tone with { Gain = tone.Gain * new Vector3(.86f, .98f, .98f) };
    }

    /// <summary>temple:see from the brim, temple:down on the way with the water running off, temple:out before the bell, temple:sit in the empty place, temple:sing at the end of the song, temple:awake, temple:sung.</summary>
    internal static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        w.Facts["temple.stage"] = words[1]; if (words[1] is "sung" or "awake") w.Facts["temple"] = words[1]; if (words[1] == "out") w.Facts["temple.heard"] = "1"; float run = (Sunken.StairTop - Sunken.StairFoot) / Sunken.Brim;
        return (words[1] switch { "down" => Sunken.On(0, Sunken.Full + 1, Sunken.StairFoot + (Sunken.Full + 1) * run), "out" or "awake" => Sunken.On(0, Sunken.Floor, 4.6f), "sit" or "sing" => Sunken.On(0, Sunken.Floor, Sunken.Seat.Z), _ => Sunken.On(0, Sunken.Brim, 40.5f) }, Math.PI / 2);
    }
    private void Staged(ProjectGame w, string how)
    {
        switch (how) { case "down": Go(Tide.Falls); _since = Falls / 4; break; case "out": Go(Tide.Out); _level = Sunken.Low; Sings = 0; break; case "sit": Go(Tide.Out); _level = Sunken.Low; Sings = 0; Fill(w, true); Sit(w); break; case "sing": Go(Tide.Out); _level = Sunken.Low; Sit(w); _good = Strikes; _level = Sunken.Full - .5f; _song = 0; Sings = 1; Fill(w, true); break; } _levelBefore = _level; if (how is "down" or "out") Fill(w, true);
    }
}
