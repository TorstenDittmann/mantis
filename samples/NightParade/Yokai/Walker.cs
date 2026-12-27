using System.Globalization;
using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

internal enum WalkerMood { None, Behind, Passing, Fled }

/// <summary>
/// Somebody walks behind you on the mill road at night, on wooden sandals. When you stop it stops, half a step late. When you turn round nobody is there, only prints.
/// It does nothing. It would like to pass, and is too polite to ask. Step aside and bow, or say it, and it goes by. Strike at it and it runs, and loses a sandal.
/// </summary>
internal sealed class Walker
{
    // Behind you it takes steps as long as yours, so that each falls between two of your own. Only when you stop does one hear that there is one too many.
    private const int Late = 17; private const float Stride = .58f, Yours = .85f;
    public WalkerMood Mood { get; private set; } public int Ticks { get; private set; }
    public Vector3 Feet, Ahead;
    public readonly record struct Print(Vector3 At, Vector3 Ahead, bool Left);
    /// <summary>Its steps on the road, the oldest first. They stay until it comes again.</summary>
    public readonly List<Print> Prints = [];
    /// <summary>You have stepped off the road and stand still, so there is room.</summary>
    public bool Room { get; private set; }
    /// <summary>For how long nobody has been behind you.</summary>
    public int Quiet { get; private set; } = 9999;
    public bool Here => Mood != WalkerMood.None;

    private readonly List<Vector3> _trail = []; private readonly float[] _pace = new float[Late];
    private float _gap, _walked, _since, _s, _way; private int _tick, _still, _bow, _rest; private bool _left;

    private static readonly Lazy<Vector3[]> Bed = new(() => { var mill = Isle.Of("mill").At; return [.. Isle.Beds.Where(b => Far(b[0], Isle.Of("momiji").At) < 1).MinBy(b => b.Min(p => Far(p, mill)))!]; });
    /// <summary>A point of the road, so many metres from the middle of Momiji.</summary>
    internal static Vector3 At(float s) => At(Bed.Value, s); internal static (float S, float Off) On(Vector3 p) => On(Bed.Value, p);
    /// <summary>The same on any road of the island.</summary>
    internal static Vector3 At(IReadOnlyList<Vector3> b, float s) { for (int i = 0; i + 1 < b.Count; i++) { float l = Far(b[i], b[i + 1]); if (s <= l || i + 2 == b.Count) return Ground.On(Mix(b[i], b[i + 1], Math.Clamp(s / l, 0, 1))); s -= l; } return b[0]; }
    internal static (float S, float Off) On(IReadOnlyList<Vector3> b, Vector3 p)
    {
        float best = 999, at = 0, sum = 0;
        for (int i = 0; i + 1 < b.Count; i++) { var d = Flat(b[i + 1] - b[i]); float l = Length(d), t = Math.Clamp(Dot(Flat(p - b[i]), d) / (l * l), 0, 1), off = Far(p, b[i] + Scale(d, t)); if (off < best) (best, at) = (off, sum + l * t); sum += l; }
        return (at, best);
    }
    /// <summary>Where it walks: out of sight of the town, and before the mill.</summary>
    internal static bool Stretch(float s) => s > 68 && s < On(Isle.Of("mill").At).S - 26;

    public void Reset() { Mood = WalkerMood.None; Ticks = 0; _trail.Clear(); Array.Clear(_pace); (_gap, _walked, _since, _still, _bow, _rest, Room) = (0, 0, 0, 0, 0, 0, false); }

    public void Tick(ProjectGame w)
    {
        var h = w.Hunter; float moved = Far(h.Feet, h.FeetBefore); Teahouse.Word(w); Teahouse.Lives(w);
        // The first night after the pond belongs to the one behind you. The lamp waits for the second.
        if (!Air.Dark(w) && w.Fact("hunt.mill") is "killed" or "bound" or "settled" && w.Fact("mill.night") == "") w.Facts["mill.night"] = "over"; if (moved > 2) { Reset(); return; }
        Quiet = Here ? 0 : Quiet + 1; if (_rest > 0) _rest--; if (Mood == WalkerMood.None && (w.Fact("walker") != "" || !Air.Dark(w) || w.Rival != null || w.Running != null || _rest > 0)) { _walked = 0; return; }
        Ticks++; float late = _pace[_tick % Late]; _pace[_tick++ % Late] = moved; _still = moved < .004f ? _still + 1 : 0;
        if (_trail.Count == 0 || Far(_trail[^1], h.Feet) > .25f) { _trail.Add(h.Feet); if (_trail.Count > 100) _trail.RemoveAt(0); }
        var (s, off) = On(h.Feet); Room = Mood == WalkerMood.Behind && off is > 1.8f and < 7 && _still > 30;
        switch (Mood)
        {
            case WalkerMood.None:
                _walked = Stretch(s) && off < 4 ? _walked + moved : 0; if (_walked > 14 && _trail.Count > 36) { Go(WalkerMood.Behind); Prints.Clear(); _gap = 8.5f; Feet = Back(_gap); Ahead = Unit(Flat(h.Feet - Feet)); }
                break;
            case WalkerMood.Behind:
                // Whoever looks round sees nobody, and hears nobody.
                bool seen = Dot(h.Ahead, Unit(Flat(Feet - h.Feet))) > .45f; _gap += moved; float step = 0, want = MathF.Max(2.6f, 6.5f - Ticks / 1200f);
                if (!seen && late > .004f) step = Math.Clamp(late + (_gap - want) * .004f, 0, .12f); step = MathF.Min(step, MathF.Max(0, _gap - 1.7f)); _gap -= step;
                var to = Back(_gap); if (step > 0 && Far(to, Feet) > .001f) Ahead = Turn(Ahead, Unit(Flat(to - Feet)), .3f); Feet = to; Walked(w, step, Yours);
                if (Scared(w)) { Flee(w); break; }
                if (Room && h.Crouched && _still > 45) After(w);
                if (off > 14 || !Stretch(s) || _gap > 18 || w.Rival != null) { Reset(); _rest = 300; }
                break;
            case WalkerMood.Passing:
                if (Scared(w)) { Flee(w); break; }
                if (_bow == 0 && (s - _s) * _way < .3f) { _bow = 1; Print2(w); }
                if (_bow is > 0 and < 80) { if (++_bow == 40) { w.Speak("“Thank you. Oh, thank you,” says somebody, at the height of your belt.", 210); } break; }
                Along(w, 1.5f / 60, Stride); if (Far(Feet, h.Feet) > 26 || _s < 40) Gone(w, "let", At(74));
                break;
            case WalkerMood.Fled:
                Along(w, 5.2f / 60, 1.15f); if (Ticks > 330) Reset();
                break;
        }
    }

    private void Go(WalkerMood mood) => (Mood, Ticks) = (mood, 0);
    private Vector3 Back(float far) { for (int i = _trail.Count - 1; i > 0; i--) { float l = Far(_trail[i], _trail[i - 1]); if (far <= l) return Ground.On(Mix(_trail[i], _trail[i - 1], far / MathF.Max(l, .001f))); far -= l; } return Ground.On(_trail[0]); }
    private void Walked(ProjectGame w, float step, float stride)
    {
        _since += step; if (_since < stride) return; _since = 0; Set(Feet);
        // Wood on a road of earth and stones. It is a light person, and a careful one.
        // The step that comes after you have stopped is the one that counts.
        Clack(w, Mood == WalkerMood.Fled ? 1 : Mood == WalkerMood.Behind && _still > 3 ? 1.3f : .8f);
    }
    private void Clack(ProjectGame w, float strength) => w.Cue("geta", Feet, strength);
    private void Set(Vector3 at) { _left = !_left; if (Prints.Count < 400) Prints.Add(new(Ground.On(at + Scale(Right(Ahead), _left ? -.10f : .10f)), Ahead, _left)); }
    private void Print2(ProjectGame w) { var h = w.Hunter; Ahead = Unit(Flat(h.Feet - Feet)); Set(Feet); Set(Feet); Clack(w, .9f); }
    private void Along(ProjectGame w, float step, float stride)
    {
        _s += _way * step; var to = At(_s); var next = Feet + Scale(Flat(to - Feet), Math.Min(1, step * 1.6f / MathF.Max(.001f, Far(to, Feet)))); if (Far(next, Feet) > .001f) Ahead = Turn(Ahead, Unit(Flat(next - Feet)), .2f); Feet = Ground.On(next); Walked(w, step, stride);
    }

    /// <summary>What you say when there is room. Bowing says the same.</summary>
    public Handle? Offer(ProjectGame w) => Room ? new("walker", w.Hunter.Eyes + w.Hunter.Sight, "“After you.”", After) : null;
    private void After(ProjectGame w)
    {
        if (Mood != WalkerMood.Behind) return; w.Tell("“After you.”", 110); _s = On(Feet).S; float to = On(w.Hunter.Feet).S; _way = to > _s ? 1 : -1; _bow = 0; Go(WalkerMood.Passing);
    }

    private bool Scared(ProjectGame w) { var h = w.Hunter; return h.JustSwung && Far(h.Feet, Feet) < 4.5f && Dot(h.Ahead, Unit(Flat(Feet - h.Feet))) > .3f || h.Lamp.Burns > h.Lamp.Lasts - 10 && Far(h.Lamp.At, Feet) < 3.5f; }
    private void Flee(ProjectGame w)
    {
        _s = On(Feet).S; _way = On(w.Hunter.Feet).S > _s ? -1 : 1; Go(WalkerMood.Fled); w.Cue("walker-gasp", Feet + new Vector3(0, .9f, 0), .7f); Keep(w, "chased", Feet);
    }
    private void Gone(ProjectGame w, string how, Vector3 at) { Keep(w, how, at); Reset(); }
    private static void Keep(ProjectGame w, string how, Vector3 at) { w.Facts["walker"] = how; w.Facts["walker.at"] = string.Create(CultureInfo.InvariantCulture, $"{at.X:F2},{at.Z:F2}"); }

    /// <summary>What lies on the road ever after: a pair that somebody has put down neatly, or a single one.</summary>
    public static (Vector3 At, bool Pair)? Left(ProjectGame w)
    {
        if (w.Fact("walker.at") is not { Length: > 0 } at) return null; var p = at.Split(','); return (Ground.On(new(float.Parse(p[0], CultureInfo.InvariantCulture), 0, float.Parse(p[1], CultureInfo.InvariantCulture))), w.Fact("walker") == "let");
    }
}

/// <summary>What somebody presses who goes down the mill road and lets it pass ("let"), bows to it ("bow"), strikes at it ("chased") or takes no notice ("").</summary>
internal sealed class WalkerGuide(string how)
{
    public static Vector3 Start => Isle.Of("mill").At + new Vector3(4, 0, 34);
    /// <summary>How long it has been behind you, how many steps it still took when you had stopped, how near it came, and whether it went by.</summary>
    public int Came { get; private set; } public int Late { get; private set; } public float Nearest { get; private set; } = 99; public bool Passed { get; private set; }
    private int _still, _steps, _waited;

    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var walker = w.Walker; var (s, off) = Walker.On(h.Feet); var to = Walker.At(s - 5); var behind = Unit(Flat(walker.Feet - h.Feet)); PlayerButtons held = 0, pressed = 0; double y = s < 50 ? 0 : 1;
        if (walker.Mood == WalkerMood.Behind) { Came++; Nearest = Math.Min(Nearest, Far(walker.Feet, h.Feet)); }
        if (Came == 400) _still = 90; if (_still > 0) { _still--; y = 0; int n = walker.Prints.Count; if (_still == 88) _steps = n; if (_still == 0) Late = n - _steps; }
        if (walker.Mood == WalkerMood.Passing) { y = 0; to = walker.Feet; if (Walker.On(walker.Feet).S < s) Passed = true; }
        else if (how != "" && Came > 700 && w.Fact("walker") == "")
        {
            if (how == "chased") { to = walker.Feet; y = 0; if (Dot(h.Ahead, behind) > .9f && w.Tick % 40 == 0) held = pressed = PlayerButtons.Fire; }
            else if (off < 2.4f && _waited == 0) to = h.Feet + Scale(Right(Unit(Flat(to - h.Feet))), 5);
            else { y = 0; _waited++; to = Walker.At(s); if (how == "bow") held = _waited > 60 ? PlayerButtons.Crouch : 0; else if (walker.Room && w.Offer?.Id == "walker") held = pressed = PlayerButtons.Interact; }
        }
        double turn = Math.IEEERemainder(Math.Atan2(-(to.X - h.Feet.X), -(to.Z - h.Feet.Z)) - h.Yaw, Math.Tau); return new(MoveX: 0, MoveY: y, LookX: -Math.Clamp(turn * .2, -.1, .1), Held: held, Pressed: pressed);
    }
}
