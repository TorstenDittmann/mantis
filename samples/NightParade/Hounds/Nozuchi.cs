using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

internal enum Blind { Lies, Listens, Feels, Near, Snaps, Curls, Rolls, Stunned, Uncurls, Rounds, Sleeps, Bound, Dead }

/// <summary>
/// A thick hairy snake without eyes, as Sekien drew it in 1779. Its mouth opens like a funnel, and it listens with it. What the game plays as a sound is what it hears: your steps, a whistle, an arrow in a tree,
/// the bamboo at the spring. The rain comes in waves. While it roars, nobody hears you, and in the lull every step carries. It goes to sounds and not to people, and down a slope it goes as a wheel.
/// </summary>
internal sealed class Nozuchi : Foe
{
    public const int Joints = 13; public const float Long = 4.6f, Thick = .37f, Each = Long / (Joints - 1), Ring = Long / 6.2831853f;
    private static readonly ConditionalWeakTable<ProjectGame, Nozuchi> Games = [];
    public static Nozuchi Of(ProjectGame w) => Games.GetValue(w, g => new(g));
    public static void Forget(ProjectGame w) => Games.Remove(w);

    /// <summary>How a stage begins.</summary>
    public string Shown = ""; private bool _calm;
    /// <summary>Where it has rolled a moment ago, for the mud that flies: one for each tick, and nothing where it did not roll. Rules do not read it.</summary>
    public readonly (Vector3 At, Vector3 Way, float Speed)[] Rolled = new (Vector3, Vector3, float)[Flies]; public const int Flies = 64;
    private readonly List<(Vector3 At, long Tick)> _pressed = [];
    public override (Mark Mark, float Weighs, float Stride)? Steps => Mood == Blind.Rolls ? (Mark.Scuff, 1, .5f) : null;
    private readonly ProjectGame _w; private long _tick = -1; private int _falls = -1;
    public Blind Mood { get; private set; } public int Ticks { get; private set; }
    /// <summary>Its backbone from the lips to the end, and where it was a tick ago.</summary>
    public readonly Vector3[] Spine = new Vector3[Joints], SpineBefore = new Vector3[Joints];
    /// <summary>How far the mouth stands open, how high the front of it stands, how far it is rolled up, and how far it lies on its back, each from 0 to 1.</summary>
    public float Gape, GapeBefore, Rears, Curl, Belly, BellyBefore; public Vector3 Side = new(1, 0, 0), SideBefore = new(1, 0, 0);
    private readonly List<Vector3> _trail = []; private float _crawl, _speed, _phase, _moves; private Vector3 _look = new(0, 0, 1), _to, _heard; private float _sure; private int _spot, _rest, _knocks, _round; private bool _hit, _found; private long _touched = -999;
    public long Heard { get; private set; } = -9999; public float Speed => _speed;

    private Nozuchi(ProjectGame w) : base(8) { _w = w; Reset(); }

    // ---------------------------------------------------------------- the place

    /// <summary>Where the slope ends: a spring with a spout of bamboo, a rock that nobody can move, and the road eighteen metres on.</summary>
    public static readonly Vector3 Middle = Ground.On(new(-704, 0, 570)), Spring = Ground.On(new(-707.6f, 0, 566.6f)), Rock = Ground.On(new(-698.6f, 0, 575.4f)), Tube = Ground.On(new(-714.9f, 0, 551.6f)); public const float Broad = 1.45f;
    private static readonly Vector3[] Spots = [Ground.On(new(-716, 0, 550)), Ground.On(new(-703, 0, 560.5f)), Ground.On(new(-700.5f, 0, 582.5f)), Ground.On(new(-712.5f, 0, 571))];
    /// <summary>The lanes that it has rolled flat.</summary>
    public static readonly Vector3[][] Lanes = [[new(-722, 0, 538), new(-716, 0, 550), new(-708.5f, 0, 562), new(-701, 0, 572.5f)], [new(-706, 0, 541), new(-703.5f, 0, 553), new(-701.5f, 0, 565), new(-700, 0, 572.5f)], [new(-731, 0, 552), new(-721, 0, 560), new(-711.5f, 0, 569.5f), new(-704, 0, 578), new(-697, 0, 588)]];

    /// <summary>From 0 in the lull to 1 while the rain roars. Each wave has a length of its own.</summary>
    public static float Roar(ProjectGame w)
    {
        if (Games.TryGetValue(w, out var here) && here._calm) return 0; const int wave = 1440; long n = w.Tick / wave; float t = w.Tick % wave, loud = 760 + 170 * SeededNoise.At((int)n, 7711); return Smooth(0, 70, t) * (1 - Smooth(loud, loud + 80, t));
        static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    }
    /// <summary>How much of the weather belongs to it, at a point.</summary>
    public static float Over(ProjectGame w, Vector3 at) => Math.Clamp((95 - Far(at, Middle)) / 35, 0, 1);

    /// <summary>For the ear: 1 near the spring, where the rain comes in waves, and 0 far from it.</summary>
    public static float Surge(ProjectGame w) => Over(w, w.Hunter.Feet);

    // ---------------------------------------------------------------- what it hears

    /// <summary>Every sound of the game passes here. Its own voice, and what only you hear in your own ears, it leaves out.</summary>
    public static void Hear(ProjectGame w, string name, Vector3 at, float strength)
    {
        if (!Games.TryGetValue(w, out var n) || Far(at, Middle) > 90 || n._w.Tick - n._tick > 5) return;
        float loud = name switch { "foot" or "wade" or "splash" => 1, "step" or "wood" or "steel" => 1.1f, "whistle" => 2.3f, "string" or "arrow" or "slide" or "stone" or "block" => .8f, "arrow-wood" or "thud" or "parry" or "break" => 1.4f, "whoosh" => .5f, "whoosh-big" => .7f, "nozuchi-knock" => 1.8f, "click" or "paper" or "cloth" or "cup" => .25f, "hurt" => 1, _ => 0 } * strength; if (loud > 0) n.Hears(at, loud, name == "nozuchi-knock"); /* Nothing in the woods whistles like that. */ if (name == "whistle" && n.Heard == w.Tick) n._sure = MathF.Min(1.5f, n._sure + .45f);
    }
    private void Hears(Vector3 at, float loud, bool knock)
    {
        if (Mood is Blind.Dead or Blind.Bound or Blind.Sleeps or Blind.Stunned or Blind.Rolls or Blind.Rounds) return; float reach = loud * Mix(30, 7, Roar(_w)), far = Far(at, Spine[0]); if (far > reach) return;
        float much = 1 - far / reach; if (knock && far < 3.4f) { _knocks++; Heard = -9999; _sure = 0; _look = Unit(Flat(at - Spine[0])); return; } if (_w.Tick - Heard < 40 && much < _sure * .5f) return; _heard = at; Heard = _w.Tick; _sure = MathF.Min(1.5f, _sure + much * .5f + .12f); _look = Unit(Flat(at - Spine[0]));
    }

    // ---------------------------------------------------------------- the rules

    public override Vector3? Lurks => Mood is Blind.Lies or Blind.Listens or Blind.Feels or Blind.Near ? Spine[0] : null;
    public override bool Here => Mood != Blind.Dead; public override bool Hostile => Mood is Blind.Snaps or Blind.Curls or Blind.Rolls or Blind.Uncurls or Blind.Stunned && Far(Spine[0], _w.Hunter.Feet) < 26; public override bool Open => Mood == Blind.Stunned || Unguarded > 0; public override bool Reachable => false; public override Vector3 Head => Spine[0]; public override Vector3 Heart => Spine[5];
    public bool Sure => _sure > .3f; public static bool Done(ProjectGame w) => w.Fact("nozuchi") != "";
    private void Go(Blind mood) { (Mood, Ticks, _hit) = (mood, 0, false); if (mood != Blind.Feels) _side = null; }
    private void Lay(Vector3 head, Vector3 way) { _trail.Clear(); Ahead = Unit(Flat(way)); for (int i = 70; i >= 0; i--) _trail.Add(Ground.On(head - Scale(Ahead, i * .08f))); Feet = _trail[^1]; _look = Ahead; Shape(); Array.Copy(Spine, SpineBefore, Joints); Side = SideBefore = Right(Ahead); }
    private void Reset()
    {
        (Health, _sure, _spot, _rest, _knocks, _found, Gape, Rears, Curl, Belly, _speed, _falls) = (100, 0, 0, 0, 0, false, 0, 0, 0, 0, 0, _w.Falls); _dying = false; Array.Clear(Hurt); Heard = -9999;
        if (_w.Fact("nozuchi") == "heard") { Coil(); Go(Blind.Sleeps); return; } Lay(Spots[0], new(.55f, 0, .83f)); Go(_w.Fact("nozuchi") switch { "bound" => Blind.Bound, "killed" => Blind.Dead, _ => Blind.Lies });
        if (Mood is Blind.Dead or Blind.Bound) Lay(Rock + new Vector3(-2.6f, 0, -1.2f), new(.9f, 0, .4f)); if (Mood == Blind.Dead) Belly = BellyBefore = 1;
    }
    /// <summary>Round the spring, with its mouth where the bamboo knocks.</summary>
    private void Coil() { _trail.Clear(); for (int i = 0; i <= 70; i++) { var (s, c) = SinCos(i * .08 / Round_ + .4); _trail.Add(Ground.On(Spring + new Vector3(c * Round_, 0, s * Round_))); } Ahead = Unit(Flat(_trail[^1] - _trail[^4])); Feet = _trail[^1]; Shape(); Array.Copy(Spine, SpineBefore, Joints); }
    private const float Round_ = 1.45f;

    public static void Step(ProjectGame w)
    {
        var n = Of(w); if (n.Shown != "") { n.Begins(n.Shown); n.Shown = ""; } if (w.Tick < n._tick || w.Tick > n._tick + 30 || w.Falls != n._falls) n.Reset(); n._tick = w.Tick; bool there = !Done(w) || n.Mood == Blind.Bound; if (there && !w.Foes.Contains(n)) w.Foes.Add(n); if (!there) { w.Foes.Remove(n); n.Tick(); }
        n.Dog();
        if (w.Fact("nozuchi.spout") == "runs" && w.Tick % Beat == Knocks) w.Cue("nozuchi-knock", Spring + new Vector3(0, .35f, 0), 1);
    }
    /// <summary>Your dog goes as far as the road. There it lies down flat, and nothing brings it nearer or makes it bark, until it is over.</summary>
    private void Dog()
    {
        var d = _w.Dog; float far = Far(_w.Hunter.Feet, Middle); bool lies = d.Lies && d.Goes is { } at && Far(at, Flattens) < .1f, over = Done(_w);
        if (!lies && !over && far < 23 && d.Mood is Dogs.Heel or Dogs.Sit && d.Goes == null && Far(d.Feet, Flattens) < 60) { d.Lies = true; d.Visit(Flattens, Middle); } else if (lies && (over || far > 32)) { d.Lies = false; d.Leave(); }
    }
    private static readonly Vector3 Flattens = Ground.On(new(-693.4f, 0, 582.2f));
    private void Begins(string how)
    {
        _tick = _w.Tick; _falls = _w.Falls; var h = _w.Hunter.Feet; _calm = how != "near"; if (how == "near") { Lay(h + new Vector3(-1.5f, 0, -1.1f), new(.8f, 0, .6f)); _heard = h; Heard = _w.Tick; Rears = .7f; Gape = 1; Go(Blind.Near); } else if (how == "stunned") { Lay(Rock + new Vector3(-1.4f, 0, -1.4f), new(.75f, 0, .66f)); Go(Blind.Stunned); }
        else { Lay(Spots[0], h - Spots[0]); Feet = Ground.On(Spine[6]); _heard = h; Heard = _w.Tick; Go(Blind.Curls); }
    }
    /// <summary>The bamboo fills, tips over, and falls back on its stone.</summary>
    /// <summary>When a hand last lifted something at the spring. A stone takes its time.</summary>
    public long Lifted = -999;
    public const int Beat = 480, Knocks = 396;
    public static void Leave(ProjectGame w) { if (Games.TryGetValue(w, out var n)) w.Foes.Remove(n); }

    public override void Tick()
    {
        Ticks++; if (_rest > 0) _rest--; Rolled[(int)(_w.Tick % Flies)] = Mood == Blind.Rolls ? (Feet, Ahead, _moves) : default; Presses(); Array.Copy(Spine, SpineBefore, Joints); Array.Copy(Body, Before, Body.Length); (GapeBefore, SideBefore, BellyBefore) = (Gape, Side, Belly);
        var h = _w.Hunter; float roar = Roar(_w), far = Far(h.Feet, Spine[0]); float gape = .12f, rears = 0, curl = 0, belly = 0; _speed = 0; _sure = MathF.Max(0, _sure - .0014f); bool fresh = _w.Tick - Heard < 3;
        if (Far(h.Feet, Middle) > 75 && Mood is not (Blind.Lies or Blind.Dead or Blind.Bound or Blind.Sleeps)) { _w.Foes.Remove(this); Reset(); return; }
        // Whoever walks into it has been found.
        if (Mood is Blind.Listens or Blind.Feels or Blind.Near or Blind.Lies && _w.Tick - _touched > 90) for (int i = 0; i < Joints; i++) if (Far(Spine[i], h.Feet) < Thick + .22f && Length(h.Feet - h.FeetBefore) > .004f) { _touched = _w.Tick; _heard = h.Feet; Heard = _w.Tick; _look = Unit(Flat(h.Feet - Spine[0])); if (i < 5) Go(Blind.Snaps); else { _sure = 1; Go(Blind.Listens); } break; }
        // Nobody stands inside of it.
        if (Mood is Blind.Listens or Blind.Near or Blind.Snaps && far < .9f) { var off = Scale(Unit(Flat(Spine[0] - h.Feet) + new Vector3(0, 0, .001f)), .016f); for (int i = 0; i < _trail.Count; i++) _trail[i] = Ground.On(_trail[i] + off); Feet = _trail[^1]; }
        switch (Mood)
        {
            // A log in the grass, until something makes a sound.
            case Blind.Lies: gape = 0; if (_sure > .16f && Ticks > 30) { Go(Blind.Listens); _w.Cue("nozuchi-open", Spine[0], 1); } break;
            case Blind.Listens:
                gape = 1; rears = 1; _sees(); if (Ticks < 45) break;
                if (_w.Fact("nozuchi.spout") == "runs" && Far(Spine[0], Spring) < 3 && _knocks >= 2) { _round = 0; Go(Blind.Rounds); break; }
                if (_sure > .55f) { Chooses(far); break; }
                // It goes on while it cannot hear anything itself. Once the bamboo knocks it goes nowhere else, and there it waits for the next knock.
                bool knocks = _w.Fact("nozuchi.spout") == "runs"; if (knocks && Far(Spine[0], Spring) < 3) break; if (knocks && Ticks > 200) { _to = Spring; Go(Blind.Feels); break; }
                if (roar > .7f && Ticks > 200 || Ticks > 900) { if (_w.Tick - Heard < 1000) { _to = _heard; Go(Blind.Feels); break; } _spot = (_spot + 1 + (int)(_w.Tick / 97 % 2)) % Spots.Length; _to = Spots[_spot]; Go(Blind.Feels); }
                break;
            case Blind.Feels:
                gape = .45f; rears = .18f; if (_side == null && fresh && _sure > .45f && Far(_heard, Spine[0]) > 7 && _rest == 0 && Ticks > 40) { Chooses(far); break; } if (fresh && _side == null) _to = _heard;
                float left = Far(_to, Spine[0]); if (Far(_to, Spring) < .3f && left < 2.7f && _side == null) { Go(Blind.Listens); break; } if (_side is { } side)
                {
                    _to = side; left = Far(side, Spine[0]); if (Ticks % 24 == 0) _w.Cue("nozuchi-crawl", Spine[4], 1);
                    if (left < 1.3f || Ticks > 540) { _side = null; if (_w.Tick - Heard > 900) { Go(Blind.Listens); break; } Feet = Ground.On(Spine[6]); Ahead = Unit(Flat(Spine[0] - Spine[Joints - 1])); Go(Blind.Curls); break; } Crawls(side, 3.1f, far, h.Feet, .06f); break;
                }
                if (left < 1.45f || Ticks > 1500) { Go(_w.Tick - Heard < 1200 && Far(_to, _heard) < .1f ? Blind.Near : Blind.Listens); break; }
                Crawls(_to, 1.75f, far, h.Feet); break;
            // It stands before the place where the last sound was, and waits for the next one.
            case Blind.Near:
                gape = 1; rears = .72f; if (Ticks == 20) _w.Cue("nozuchi-sniff", Spine[0], 1); if (far < 2.6f) _look = Turn(_look, Unit(Flat(h.Feet - Spine[0])), .02f);
                if (fresh && Ticks > 6) { if (Far(_heard, Spine[0]) < 2.7f) { Go(Blind.Snaps); _w.Cue("nozuchi-roar", Spine[0], 1); } else Chooses(far); break; }
                if (_knocks >= 2 && _w.Fact("nozuchi.spout") == "runs") { _round = 0; Go(Blind.Rounds); break; }
                if (Ticks > 190) { _sure = 0; _rest = 60; var away = Unit(Flat(Spine[0] - h.Feet)); _spot = Enumerable.Range(0, Spots.Length).MaxBy(i => Dot(Unit(Flat(Spots[i] - Spine[0])), away) * 6 + (i == _spot ? -9 : 0)); _to = Spots[_spot]; Heard = -9999; Go(Blind.Feels); }
                break;
            case Blind.Snaps:
                gape = Ticks < Draws + 17 ? 1 : .15f; rears = Ticks < Draws + 14 ? .8f : .35f; if (Ticks < Draws) Ahead = Turn(Ahead, _look, .03f); if (Ticks == 1) _w.Cue("nozuchi-open", Spine[0], 1.2f); if (Ticks is > Draws + 15 and < Draws + 25) { _speed = Learnt ? 8.4f : 6.6f; Ahead = Turn(Ahead, _look, .12f); if (far > .95f) Moves(Scale(Ahead, _speed / 60)); } // Whoever makes a sound while it shuts its mouth gets the second one, once it has learnt.
                if (Learnt && !_twice && Ticks > Draws + 46 && _w.Tick - Heard < 24 && Far(_heard, Spine[0]) < 3.4f) { Go(Blind.Snaps); _twice = true; _w.Cue("nozuchi-roar", Spine[0], .8f); break; } if (Ticks > Draws + 62) { _sure = .2f; _twice = false; Go(Blind.Listens); }
                break;
            // It takes its own end into its mouth. Until then one can still get out of the line.
            case Blind.Curls:
                gape = .3f; curl = Ticks / 44f; if (Ticks < 30) Ahead = Turn(Ahead, Unit(Flat(_heard - Feet)), .16f); if (Ticks == 1) _w.Cue("nozuchi-curl", Feet, 1); if (Ticks >= 44) { Go(Blind.Rolls); _moves = 2.6f; _phase = 0; _w.Cue("nozuchi-roll", Feet, 1); } break;
            case Blind.Rolls: gape = .3f; curl = 1; Rolls(); break;
            case Blind.Uncurls: curl = 1 - Ticks / 32f; gape = .4f; if (Ticks >= 32) { Lay(Feet + Scale(Ahead, Long / 2), Ahead); _rest = Learnt ? 70 : 200; _sure = MathF.Min(_sure, .3f); Go(Blind.Listens); } break;
            case Blind.Stunned: curl = MathF.Max(.16f, .8f - Ticks / 26f); belly = MathF.Min(1, Ticks / 20f); gape = .6f; if (Ticks % 70 == 10) _w.Cue("nozuchi-moan", Spine[0], .8f); if (Ticks > Lies_) { belly = 0; Lay(Feet + Scale(Ahead, Long / 2), Ahead); _rest = Learnt ? 70 : 200; Go(Blind.Listens); } break;
            // Once around, and then it lies there.
            case Blind.Rounds:
                gape = .4f; var (rs, rc) = SinCos(_round * .5 + .4); var next = Ground.On(Spring + new Vector3((float)rc * Round_, 0, (float)rs * Round_)); if (Far(next, Spine[0]) < .55f) _round++; Crawls(next, 1.2f, 99, h.Feet, .07f); if (_round > 16) { Go(Blind.Sleeps); _w.Facts["nozuchi"] = "heard"; _w.Hush(); } break;
            case Blind.Sleeps: gape = _w.Tick % Beat is > Knocks and < Knocks + 70 ? .30f : .06f; if (_w.Tick % 260 == 40) _w.Cue("nozuchi-sleep", Spine[0], .7f); break;
            case Blind.Bound: gape = 0; break; case Blind.Dead: belly = 1; if (_dying) gape = Falls(); else (gape, curl) = (.5f, .12f); break;
        }
        void _sees() { Ahead = Turn(Ahead, _look, .012f); if (_w.Tick - Heard > 200) _look = Turn(_look, Unit(Ahead + Scale(Right(Ahead), 1.3f * SinCos(_w.Tick * .016).Sin)), .02f); }
        Gape += (gape - Gape) * (gape > Gape ? .12f : Mood == Blind.Snaps ? .45f : .08f); Rears = _dying ? _head : Rears + (rears - Rears) * .07f; Curl = curl; Belly += (belly - Belly) * .2f; if (Mood is not (Blind.Sleeps or Blind.Dead or Blind.Bound) || Ticks < 3) Shape(); else if (Mood == Blind.Dead) Shape();
    }

    // ---- How it dies. It is as heavy as a tree: the head stands up once more and falls, and behind it one piece after the other turns over. The tail comes last.

    private bool _dying; private float _head, _reared; private readonly Vector3[] _lay = new Vector3[Joints]; private const int Up_ = 30, Down_ = 44, Over_ = 70, Whips = 128, Strikes = 140;
    private static float Soft(float from, float to, float at) { float t = Math.Clamp((at - from) / (to - from), 0, 1); return t * t * (3 - 2 * t); }
    /// <summary>How far one of its pieces lies on its back.</summary>
    public float Turned(int joint, float blend) { if (!_dying) return float.Lerp(BellyBefore, Belly, blend); float t = Ticks - 1 + blend, from = Down_ - 6 + joint * (Over_ - 14) / (Joints - 1f), over = Math.Clamp((t - from) / 16, 0, 1); return MathF.Max(_onBack * (1 - Soft(0, 24, t)), over * over * (1 + .12f * (1 - over))); }
    private float _onBack;
    /// <summary>Where a piece of it comes down: at which tick, which joint, and how hard.</summary>
    private static readonly (int At, int Joint, float Hard)[] Lands_ = [(Down_, 1, .9f), (Down_ + 26, 5, .55f), (Down_ + 50, 9, .4f), (Strikes, Joints - 1, .6f)];
    /// <summary>The same for the picture: how long ago it was. Earth flies up there, see <see cref="Blade.Paint.Fling"/>.</summary>
    public IEnumerable<(Vector3 At, float Age, float Wide, int Which)> Struck(float blend) { if (_dying && Ticks < 240) for (int i = 0; i < Lands_.Length; i++) if (Ticks - 1 + blend - Lands_[i].At is >= 0 and var age) yield return (Ground.On(Spine[Lands_[i].Joint]), age, .9f + 1.0f * Lands_[i].Hard, i); }
    private float Falls()
    {
        foreach (var (at, joint, hard) in Lands_) if (Ticks == at) _w.Quake(Spine[joint], hard);
        float t = Ticks, fall = Math.Clamp((t - Up_) / (Down_ - Up_), 0, 1); _head = t < Up_ ? Mix(_reared, 1.25f, Soft(0, Up_ - 4, t)) : 1.25f * (1 - fall * fall);
        if (Ticks == Down_) { _w.Cue("thud", Spine[0], 1.5f); _w.Cue("leaves", Spine[0], .8f); } if (Ticks == Down_ + 26) _w.Cue("thud", Spine[5], 1.1f); if (Ticks == Down_ + 50) _w.Cue("thud", Spine[9], .9f); if (Ticks == Strikes) { _w.Cue("thud", Spine[Joints - 1], 1.3f); _w.Cue("leaves", Spine[Joints - 1], .7f); }
        return t < Down_ ? 1 : .5f;
    }
    /// <summary>From where it lay when it was struck, and at the end the tail once up and down.</summary>
    private void Dying()
    {
        float t = Ticks, from = Soft(0, 24, t), tail = t < Strikes - 7 ? Soft(Whips - 26, Strikes - 7, t) : 1 - Math.Clamp((t - Strikes + 7) / 7, 0, 1) * Math.Clamp((t - Strikes + 7) / 7, 0, 1);
        for (int i = 0; i < Joints; i++) { if (from < 1) Spine[i] = Mix(_lay[i], Spine[i], from); if (i > 7) { float share = (i - 7f) / (Joints - 8); Spine[i].Y += tail * share * share * 1.15f; } }
    }

    /// <summary>Down a slope and far away it comes as a wheel. Uphill or close by it crawls.</summary>
    private void Chooses(float far)
    {
        var to = _heard; float off = Far(to, Spine[5]), rise = Ground.Height(to.X, to.Z) - Ground.Height(Spine[5].X, Spine[5].Z); _to = to;
        if (Learnt && off > 3.5f && Shields(Spine[5], to) && Round(to) is { } side) { (_side, _to) = (side, side); _w.Cue("nozuchi-sniff", Spine[0], 1.1f); Go(Blind.Feels); return; }
        // With its brow at the stone it has no way to get up speed: it crawls back first.
        if (Far(Spine[5], Rock) < Broad + 2.2f && Shields(Spine[5], to)) { if (Round(to) is { } back) (_side, _to) = (back, back); Go(Blind.Feels); return; }
        if (off > (Learnt ? 5.5f : 7) && _rest == 0 && rise < .04f * off) { Feet = Ground.On(Spine[6]); Ahead = Unit(Flat(Spine[0] - Spine[Joints - 1])); Go(Blind.Curls); } else Go(Blind.Feels);
    }
    /// <summary>After half of it, it has learnt what stands in its way. A sound from behind the rock no longer draws it against the stone: it crawls round, loudly, until nothing lies between, and rolls from there. Whoever listens has gone round the rock as well by then.</summary>
    public bool Learnt => Health <= 58 && _w.Fact("nozuchi") == ""; /// <summary>For how many ticks it lies on its back.</summary>
    private int Lies_ => Learnt ? 230 : 330; private Vector3? _side; private bool _twice;
    internal static bool Shields(Vector3 from, Vector3 to) { var way = Flat(to - from); float l = Length(way); if (l < .1f) return false; float t = Math.Clamp(Dot(Flat(Rock - from), way) / (l * l), 0, 1); return Far(from + Scale(way, t), Rock) < Broad + 1.1f; }
    private Vector3? Round(Vector3 to)
    {
        Vector3? best = null; float least = 26; for (int i = 0; i < 16; i++)
        {
            var (s, c) = SinCos(i * .3927); var p = Ground.On(to + new Vector3((float)c * 9.5f, 0, (float)s * 9.5f)); if (Shields(p, to) || Far(p, Rock) < 3.4f || Ground.Height(to.X, to.Z) - p.Y > .3f || Ground.Around(p).Any(q => Far(q.Foot, p) < q.Radius + .8f)) continue;
            float way = Far(p, Spine[0]) + (Shields(Spine[0], p) ? 5 : 0); if (way < least) (best, least) = (p, way);
        }
        return best;
    }
    private void Crawls(Vector3 to, float pace, float far, Vector3 you, float turns = .035f)
    {
        var way = Unit(Flat(to - Spine[0])); // It feels past what stands there and is silent.
        if (far < 1.7f && _w.Tick - Heard > 25) { var off = Unit(Flat(Spine[0] - you)); way = Unit(way + Scale(off, (1.7f - far) * 2.4f)); }
        Ahead = Turn(Ahead, way, turns); _look = Turn(_look, Ahead, .06f); _speed = pace * (.75f + .45f * SinCos(_crawl * 2).Sin); Moves(Scale(Ahead, _speed / 60)); if (Ticks % 46 == 0) _w.Cue("nozuchi-crawl", Spine[4], .6f);
    }
    private void Moves(Vector3 by)
    {
        // Trees and the rock are in its way as in everybody's.
        Feet = Ground.On(Ground.Walk(Feet, by, Thick)); _crawl += Length(by) * 3.2f; if (Far(Feet, _trail[^1]) > .08f) { _trail.Add(Feet); if (_trail.Count > 120) _trail.RemoveAt(0); }
    }
    /// <summary>Behind it the grass lies flat for a quarter of a minute.</summary>
    private void Presses()
    {
        if (Mood == Blind.Rolls && (_pressed.Count == 0 || Far(_pressed[^1].At, Feet) > .75f)) _pressed.Add((Feet, _w.Tick)); if (_pressed.Count == 0) return;
        if (_pressed.Count > 28 || _w.Tick - _pressed[0].Tick > 900) _pressed.RemoveAt(0); var y = Yielding.Of(_w); foreach (var (at, _) in _pressed) y.Touch(at, .80f, 1.3f);
    }
    private void Rolls()
    {
        // Downhill it gets faster, uphill slower, and nothing in the world turns it round.
        float here = Ground.Height(Feet.X, Feet.Z), next = Ground.Height(Feet.X + Ahead.X, Feet.Z + Ahead.Z), wet = Blade.Slick.At(_w, Feet); _moves = Math.Clamp(_moves + ((here - next) * 6.5f + (Ticks < 30 ? 5 : -.9f + .5f * wet)) / 60, 0, 9.2f); _speed = _moves;
        var was = Feet; var to = Ground.On(Feet + Scale(Ahead, _moves / 60)); _phase += _moves / 60 / (Ring + Thick); if (Ticks % 22 == 0) _w.Cue("nozuchi-roll", Feet, MathF.Min(1.2f, _moves / 7)); _w.Quake(Feet, _moves * .035f);
        bool rock = Far(to, Rock) < Broad + .75f && Dot(Flat(Rock - to), Ahead) > 0; float least = 0; if (!rock) foreach (var p in Ground.Around(to)) if (p.Radius > .13f && Far(to, p.Foot) < p.Radius + .45f && Dot(Flat(p.Foot - to), Ahead) > 0) least = MathF.Max(least, p.Radius);
        if (rock || least > 0) { _w.Cue("nozuchi-crash", Feet, _moves / 6); _w.Quake(Feet, .8f); if (_moves > (rock ? 3.2f : 4.2f)) { Health -= rock ? 16 : 6; Go(Blind.Stunned); if (!rock) Ticks = Lies_ - 180; if (Health <= 0) Dies(); } else Go(Blind.Uncurls); return; }
        Feet = to; if (_moves < 1.3f && Ticks > 40 || Ticks > 420 || Ticks > 60 && Far(Feet, _heard) > 9 && Dot(Unit(Flat(_heard - Feet)), Ahead) < 0 && _moves < 4.5f) Go(Blind.Uncurls);
    }

    /// <summary>For how long it rears with an open mouth before it snaps. Whoever stood beside its body needs that long to look at its head.</summary>
    private const int Draws = 16;
    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => Mood == Blind.Snaps && !_hit && Ticks <= Draws + 20 ? Draws + 20 - Ticks : -1;
    public override void Touch()
    {
        var h = _w.Hunter; if (_hit) return;
        if (Mood == Blind.Rolls)
        {
            var off = Flat(h.Feet - Feet); if (Length(off) > 1.25f || Math.Abs(Dot(off, Right(Ahead))) > Thick + .30f || h.Feet.Y > Feet.Y + 2) return; if (h.Struck(MathF.Min(56, 22 + _moves * 4.4f), Feet, false, "nozuchi-wheel") is var met && met == Answer.Miss) return; _hit = true; if (met != Answer.Hit) { _sure = 0; Go(Blind.Stunned); return; } if (!h.Flying) h.Throw(Scale(Ahead, 2.6f), .4f, 0);
        }
        else if (Mood == Blind.Snaps && Ticks is > Draws + 16 and < Draws + 27 && Far(h.Feet, Spine[0]) < 1.25f && Dot(Unit(Flat(h.Feet - Spine[1])), Ahead) > .35f)
        {
            var answer = h.Struck(19, Spine[0], true, "nozuchi-bite"); if (answer == Answer.Miss) return; _hit = true; if (answer == Answer.Parried) { _sure = 0; Go(Blind.Stunned); Ticks = Lies_ - 120; Feet = Ground.On(Spine[6]); }
        }
    }
    public override bool Hard(int part) => Mood != Blind.Stunned;
    public override Blade.Coat Wears(int part) => Mood == Blind.Stunned ? Blade.Coat.None : Blade.Coat.Shell; public override bool Scars(int part) => part > 1 || Gape < .25f; public override Blade.Drift? Drifts => Blade.Drift.Bamboo; public override float Recoils => .8f;
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (Mood is Blind.Dead or Blind.Bound or Blind.Sleeps) return 0; float cost = force * (Mood == Blind.Stunned ? 1.1f : .22f); Health -= cost; Hurt[part] += cost; if (Health <= 0) { Dies(); return cost; }
        if (Mood is Blind.Stunned or Blind.Rolls or Blind.Curls) return cost; _w.Cue("nozuchi-roar", Spine[0], .8f); if (how == "arrow") { _sure = 1; return cost; } _heard = _w.Hunter.Feet; Heard = _w.Tick; _look = Unit(Flat(_heard - Spine[0])); if (Far(_heard, Spine[0]) < 2.8f && Mood != Blind.Snaps) Go(Blind.Snaps); else _sure = 1; return cost;
    }
    private void Dies() { bool curled = Mood is Blind.Stunned or Blind.Rolls or Blind.Curls or Blind.Uncurls; Array.Copy(Spine, _lay, Joints); if (curled) { Lay(Feet + Scale(Ahead, Long / 2), Ahead); Array.Copy(_lay, Spine, Joints); Array.Copy(_lay, SpineBefore, Joints); } (_dying, _reared, _head, _onBack) = (true, Rears, Rears, Belly); _look = Ahead; Go(Blind.Dead); _w.Facts["nozuchi"] = "killed"; _w.Cue("nozuchi-moan", Spine[0], 1.2f); _w.Hush(); }
    /// <summary>The paper lies on its brow.</summary>
    public void Bind() { Go(Blind.Bound); _w.Facts["nozuchi"] = "bound"; _w.Cue("nozuchi-sleep", Spine[0], 1); _w.Hush(); }
    /// <summary>One can reach its brow, and it does not know who is there.</summary>
    public bool Brow => Mood is Blind.Listens or Blind.Near or Blind.Stunned or Blind.Lies && Far(_w.Hunter.Feet, Spine[0]) < 2.1f;

    // ---------------------------------------------------------------- its shape

    private Vector3 Along(float back) { int i = _trail.Count - 1; while (i > 0) { float d = Far(_trail[i], _trail[i - 1]); if (back <= d || i == 1) return Mix(_trail[i], _trail[i - 1], d < 1e-4f ? 0 : MathF.Min(1, back / d)); back -= d; i--; } return _trail[0]; }
    private void Shape()
    {
        var up = new Vector3(0, 1, 0); float hump = Math.Clamp(_speed, 0, 1.5f) * .075f;
        for (int i = 0; i < Joints; i++) { var p = Along(i * Each + MathF.Max(0, Rears) * .55f); float thin = i > 9 ? (i - 9) * .055f : 0; Spine[i] = Ground.On(p, Thick * .86f - thin + hump * (1 + SinCos(_crawl * 2 + i * 1.05).Sin)); }
        if (Rears > .01f)
        {
            // The front of it stands up like a neck, and the mouth looks to where the sound was.
            var from = Unit(Flat(Spine[3] - Spine[5])); Span<Vector3> high = stackalloc Vector3[5]; high[4] = Spine[4]; ReadOnlySpan<float> lift = [.05f, .62f, 1.05f, .72f];
            for (int i = 3; i >= 0; i--) { var way = Unit(Mix(from, _look, (4 - i) / 4f)); var (s, c) = SinCos(lift[i] * MathF.Min(1, Rears * 1.1f)); high[i] = high[i + 1] + Scale(Scale(way, (float)c) + Scale(up, (float)s), Each); } for (int i = 0; i < 4; i++) Spine[i] = Mix(Spine[i], high[i], MathF.Min(1, Rears * 1.5f));
        }
        if (Curl > 0)
        {
            Span<Vector2> flat = stackalloc Vector2[Joints]; int mid = 6; float bend = 6.2831853f / Joints * Math.Clamp(Curl, 0, 1); flat[mid] = default; for (int k = 1; k <= mid; k++) { var (s, c) = SinCos((k - .5) * bend); flat[mid - k] = flat[mid - k + 1] + new Vector2((float)c, (float)s) * Each; flat[mid + k] = flat[mid + k - 1] + new Vector2(-(float)c, (float)s) * Each; }
            float ring = Long / (Joints - 1) * Joints / 6.2831853f, blend = Math.Clamp(Curl * 3.2f, 0, 1); var (ps, pc) = SinCos(_phase); bool turns = Mood == Blind.Rolls || Mood == Blind.Uncurls;
            for (int i = 0; i < Joints; i++) { var q = flat[i]; if (turns && Mood == Blind.Rolls) { q -= new Vector2(0, ring); q = new(q.X * (float)pc + q.Y * (float)ps, -q.X * (float)ps + q.Y * (float)pc); q += new Vector2(0, ring); } float loose = MathF.Min(1, Curl) * MathF.Min(1, .4f + _moves / 9); q.X *= 1 + .07f * loose; q.Y *= 1 - (.09f + .05f * SinCos(_phase * 2 + .7).Sin) * loose; q *= 1 + .05f * loose * SinCos(i * 1.9).Sin; q.Y -= Thick * .34f * loose * MathF.Max(0, 1 - q.Y / .55f); var p = Feet + Scale(Ahead, q.X); p.Y = Mix(Ground.Height(p.X, p.Z), Feet.Y, Curl) + Thick * .92f + q.Y; if (Mood == Blind.Stunned) p += Scale(Right(Ahead), .10f * SinCos(Ticks * .16 + i * .9).Sin); Spine[i] = Mix(Spine[i], p, Mood is Blind.Curls ? blend : 1); }
        }
        if (_dying) Dying();
        Side = Right(Curl > .02f ? Ahead : Unit(Flat(Spine[2] - Spine[8]) + Scale(Ahead, .001f)));
        for (int b = 0; b < Body.Length; b++) Body[b] = new(Spine[Math.Min(Joints - 1, (int)(b * 1.5f))], Spine[Math.Min(Joints - 1, (int)((b + 1) * 1.5f))], Thick * (b == 7 ? .55f : .92f));
    }
}
