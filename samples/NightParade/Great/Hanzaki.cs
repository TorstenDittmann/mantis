using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Coast;
using static MantisProject.Exact;

namespace MantisProject.Great;

using Choir = MantisProject.Coast.Choir;

/// <summary>What lies under the bell does.</summary>
internal enum Deep { Gone, Rises, Listens, Comes, Seeks, Draws, Snaps, Sings, Gulps, Rolls, Beats, Reels, Shakes, Dives, Waits, Bursts, Drinks, Stops, Falls, Turns, Home }

/// <summary>
/// The giant salamander from under the bell. It is blind. It knows of the world only what water tells it: a step, the drum, and voices.
/// Its neck goes where it wants, and the nine metres behind it follow the way that the neck went.
/// </summary>
internal sealed class Hanzaki : Foe
{
    public const int Skull = 0, Throat = 1, Trunk = 2, Tail = 8; private const float Each = .585f;
    /// <summary>How long it draws back its head, how long the snap lasts, and how long it lies there after it.</summary>
    public const int Draws_ = 40, Quick = 30, Blow = 9, After = 84, Lifts = 40, Rolls_ = 44, Beats_ = 52;
    private readonly ProjectGame _w; private readonly SeededRandom _dice; private readonly TheLid.Now _n;
    public Deep Mood { get; private set; } = Deep.Gone; public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>The bell is on its head.</summary>
    public bool Wears_ { get; private set; } public bool Half { get; private set; } public bool Patient { get; init; }
    /// <summary>What it heard last, how long ago that is, and how loud it was.</summary>
    public Vector3 Sound { get; private set; } public int Since { get; private set; } = 999; public int Deaf;
    /// <summary>The robe that it goes to, or 0.</summary>
    public int Voice { get; private set; } private int _slow, _spare, _rolls, _idle, _dives, _bumped; private bool _met; private Vector3 _roam, _aim, _was, _faced = new(0, 0, 1); private float _side, _open;
    /// <summary>The wave that its tail beats: from where, and how far it has gone. Below 0 there is none.</summary>
    public Vector3 WaveFrom; public float Wave = -1; private bool _waved;
    /// <summary>For the tests.</summary>
    public int Blows, Throats, Swallowed, Heard_, Waves; public Vector3 Lane, LaneFrom;
    private readonly List<(Vector3 At, Vector3 Up)> _trail = []; private readonly List<Vector3> _path = []; private readonly Vector3[] _line = new Vector3[HanzakiBones.Pieces], _ups = new Vector3[HanzakiBones.Pieces]; public readonly HanzakiMotion Motion = new();
    private Vector3 _up = Vector3.UnitY; private int _posed = -1; private readonly Matrix4x4[] _bell = new Matrix4x4[2]; private float _fit = 1;

    private static float Sine(float a) => SinCos(a).Sin; private static float Cosine(float a) => SinCos(a).Cos;

    public Hanzaki(ProjectGame w, TheLid.Now n, int seed) : base(9) { _w = w; _n = n; _dice = new SeededRandom(seed, 77); Health = 100; }
    public override Vector3 Ink => new(.46f, .16f, .34f); public override bool Here => Mood != Deep.Gone; public override bool Hostile => Mood is not (Deep.Gone or Deep.Stops or Deep.Falls or Deep.Turns or Deep.Home); public override bool Open => Mood is Deep.Sings or Deep.Gulps && Ticks > Lifts || Mood == Deep.Reels || Stuck || Unguarded > 0; /// <summary>It has struck the floor and has not yet pulled its head out: the neck is stretched and bare.</summary>
    public bool Stuck => Mood == Deep.Snaps && !Twice && !_met /* its teeth are in the floor, not in you */ && Ticks > Blow + 4 && Ticks < Blow + Lain - 14;
    /// <summary>How long it lies there after a snap. With every cut in the neck there it gets up sooner; a voice lets it forget that.</summary>
    public bool Twice => Half && !_again && !_met && Since < 22 && !Patient;
    public int Lain => Math.Max(40, After - 15 * _wary); private bool _again; private int _wary, _empty; private Vector3 _lead;
    /// <summary>It has no eyes.</summary>
    public override Minds Minds => Hostile ? Minds.Stares : Minds.Nothing; public override void Lit() => _w.Once("It has no eyes for your light. It listens.", 200);
    public override bool Treads => false; public override float Apart => Mood is Deep.Snaps or Deep.Draws ? Blade.Room.Skin : Health < 14 ? .95f : .55f; public override bool Fills => Mood is not (Deep.Dives or Deep.Bursts); public override float Force => Patient ? .7f : 1.4f; public override Vector3 Head => Mix(Body[Skull].A, Body[Skull].B, .5f); public override Vector3 Heart => Mix(Body[Throat].A, Body[Throat].B, .5f);
    public override bool Hard(int part) => part == Skull && Wears_ && !Bare;
    /// <summary>The bell covers its nape and not its neck. Whoever stands beside or behind the mouth of the bell cuts the neck, whoever stands before it strikes bronze.</summary>
    private bool Bare => Open && (Mood is Deep.Sings or Deep.Gulps or Deep.Reels || Dot(Flat(_w.Hunter.Feet - Head), Ahead) < .45f); public override bool Reachable => Mood is not (Deep.Gone or Deep.Waits or Deep.Home);
    /// <summary>The middle of its head on the ground.</summary>
    public Vector3 Nose => Feet + Scale(Ahead, 1.25f);
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} level {_n.Level:F2} voices {_n.Voices} heard {Since} at {Sunken.In(Feet):F1} half {Half} blows {Blows} throats {Throats} swallowed {Swallowed} waves {Waves}";
    public void Go(Deep mood) => (Mood, Ticks, _met) = (mood, 0, false);

    // ---------------------------------------------------------------- where it lies

    /// <summary>How high the ground is, with its steps worn round, so that a belly can lie on it.</summary>
    public static float Bed(Vector3 p) { var l = Sunken.In(p); static float On(float x, float half, float soft) => Easing.Smooth(Math.Clamp((half + soft - MathF.Abs(x)) / (2 * soft), 0, 1)); return Sunken.Middle.Y + Sunken.Terrace * On(l.X, 9.1f, .35f) * On(l.Z, 7.8f, .35f) + (Sunken.Floor - Sunken.Terrace) * On(l.X, 6.9f, .25f) * On(l.Z, 5.9f, .25f); }
    /// <summary>Stretched out behind its neck.</summary>
    public void Place(Vector3 at, Vector3 ahead) { Ahead = Unit(Flat(ahead)); Feet = at with { Y = Bed(at) }; _trail.Clear(); for (int i = 90; i >= 0; i--) { var p = Feet - Scale(Ahead, i * .1f); _trail.Add((p with { Y = Bed(p) }, Vector3.UnitY)); } (_was, _faced) = (Feet, Ahead); Line(true); Shape(true); Array.Copy(Body, Before, Body.Length); }
    /// <summary>In its shaft, head upward, under the edge.</summary>
    public void Below(Vector3 ahead) { Ahead = Unit(Flat(ahead)); _trail.Clear(); var hole = Hole + Scale(Ahead, .50f); for (int i = 100; i >= 0; i--) _trail.Add((hole + new Vector3(0, -3.6f - i * .1f, 0), Scale(Ahead, -1))); Feet = _trail[^1].At; _up = Scale(Ahead, -1); (_was, _faced) = (Feet, Ahead); Line(true); Shape(true); Array.Copy(Body, Before, Body.Length); }
    public static Vector3 Hole => Sunken.On(Sunken.Bell.X, Sunken.Bell.Y, Sunken.Bell.Z);

    private void Trail(Vector3 to, Vector3 up) { Feet = to; if (_trail.Count == 0 || Vector3.Distance(_trail[^1].At, to) > .09f) _trail.Add((to, up)); if (_trail.Count > 260) _trail.RemoveRange(0, 120); }
    /// <summary>Thirteen points along the way that the neck went.</summary>
    private void Line(bool all)
    {
        float need = 0, gone = 0; int k = _trail.Count - 1; Vector3 at = Feet, up = _up; for (int i = 0; i < _line.Length; i++)
        {
            while (k >= 0) { var next = _trail[k]; float l = Length(next.At - at); if (gone + l < need) { gone += l; at = next.At; up = next.Up; k--; continue; } float t = l < 1e-5f ? 0 : (need - gone) / l; _line[i] = Mix(at, next.At, t); _ups[i] = Unit(Mix(up, next.Up, t)); break; } if (k < 0) { _line[i] = at; _ups[i] = up; } need += Each;
        }
        bool lies = MathF.Abs(_line[^1].Y - _line[0].Y) < .8f && MathF.Abs(_line[6].Y - _line[0].Y) < .6f; _soft = all ? lies ? 1 : 0 : Math.Clamp(_soft + (lies ? .02f : -.05f), 0, 1); if (_soft <= 0) return; Span<Vector3> raw = stackalloc Vector3[HanzakiBones.Pieces]; _line.CopyTo(raw);
        // It cuts its corners: nothing as thick as this folds like a rope.
        for (int turn = 0; turn < 5; turn++) { var last = _line[1]; for (int i = 2; i < _line.Length - 1; i++) { var here = _line[i]; _line[i] = Mix(here, Mix(last, _line[i + 1], .5f), .55f); last = here; } }
        // And it is as long as before.
        for (int i = 1; i < _line.Length; i++) { var to = _line[i] - _line[i - 1]; float l = Length(to); if (l > 1e-4f) { var next = _line[i - 1] + Scale(to, Each / l); var by = next - _line[i]; for (int j = i; j < _line.Length; j++) _line[j] += by; } } for (int i = 0; i < _line.Length; i++) { _line[i].Y = MathF.Abs(raw[i].Y - Bed(raw[i])) < .3f ? Bed(_line[i]) : raw[i].Y; _line[i] = Mix(raw[i], _line[i], Easing.Smooth(_soft)); }
    }

    /// <summary>The bell that it threw off lies beside the hole. It feels its way around it.</summary>
    private Vector3 Clear(Vector3 at, float by) { if (Wears_ || !Half) return at; var o = Flat(at - Sunken.On(-2.45f, 0, -.1f)); float d = Length(o); return d < by && d > .01f ? at + Scale(o, MathF.Min(.06f, by - d) / d) : at; }

    /// <summary>It goes on by itself along points in the world, at so many metres in a second. True when it is there.</summary>
    private bool Follows(float speed) { float left = speed / 60; while (_path.Count > 0 && left > 0) { var to = _path[0] - Feet; float l = Length(to); if (l <= left) { Lies(_path[0], to); _path.RemoveAt(0); left -= l; } else { Lies(Feet + Scale(to, left / l), to); left = 0; } } return _path.Count == 0; }
    private void Lies(Vector3 at, Vector3 way) { way = Unit(way); var flat = Flat(way); if (Length(flat) > .25f) Ahead = Turn(Ahead, Unit(flat), .12f); _up = Unit(new Vector3(0, 1.001f - MathF.Abs(way.Y), 0) + Scale(Ahead, -way.Y)); Trail(at, _up); }
    private void Way(params Vector3[] points) { _path.Clear(); var from = Feet; foreach (var p in points) { int n = Math.Max(1, (int)(Length(p - from) / .25f)); for (int i = 1; i <= n; i++) _path.Add(Mix(from, p, i / (float)n)); from = p; } }
    /// <summary>Up out of the shaft and over its edge.</summary>
    private void Climbs(Vector3 ahead) { var a = Unit(Flat(ahead)); var h = Hole; Way(h + Scale(a, .50f) + new Vector3(0, -.55f, 0), h + Scale(a, .62f) + new Vector3(0, -.12f, 0), h + Scale(a, .95f) + new Vector3(0, .10f, 0), h + Scale(a, 1.6f) + new Vector3(0, .02f, 0), h + Scale(a, 3.4f)); }
    /// <summary>Over the edge and down, until nothing more of it is to be seen.</summary>
    private void Sinks() { var h = Hole; var a = Unit(Flat(h - Feet)); if (Far(h, Feet) < .8f) a = Ahead; var over = h - Scale(a, .75f); Way(h - Scale(a, 1.7f), over + new Vector3(0, .05f, 0), h - Scale(a, .55f) + new Vector3(0, -.25f, 0), h - Scale(a, .50f) + new Vector3(0, -.7f, 0), h - Scale(a, .50f) + new Vector3(0, -11, 0)); }

    /// <summary>One step toward a place on the floor. It turns slowly, and round the columns.</summary>
    private void Swims(Vector3 to, float speed, float turn)
    {
        var l = Sunken.In(Feet);
        // Between the bell that it has thrown off and the column beside it there is no way through. It goes round the free side.
        if (Hostile && Half && !Wears_) { var goal = Sunken.In(to); float here = l.Z + .1f, there = goal.Z + .1f; if (here * there < 0 && l.X + (goal.X - l.X) * here / (here - there) < .5f) to = Sunken.On(.95f, 0, -.1f + .7f * MathF.Sign(there)); }
        var way = Unit(Flat(to - Feet)); foreach (int x in (int[])[-6, -2, 2, 6]) foreach (float z in (float[])[-5.1f, 0, 5.1f])
        {
            if (z == 0 && Math.Abs(x) < 6) continue; var c = Sunken.On(x, 0, z); var o = Flat(c - Feet); float before = Dot(o, way), off = Dot(o, Right(way)); if (before > .2f && before < 3.0f && MathF.Abs(off) < 1.45f) way = Unit(way + Scale(Right(way), (off > 0 ? -1 : 1) * .9f * (1 - MathF.Abs(off) / 1.6f) * (1.3f - before / 3)));
        }
        Ahead = Turn(Ahead, way, turn); var next = Feet + Scale(Ahead, speed / 60); foreach (int x in (int[])[-6, -2, 2, 6]) foreach (float z in (float[])[-5.1f, 0, 5.1f]) { if (z == 0 && Math.Abs(x) < 6) continue; var c = Sunken.On(x, 0, z); var o = Flat(next - c); float d = Length(o); if (d < 1.15f && d > .01f) next += Scale(o, (1.15f - d) / d); }
        next = Clear(next, 2.7f);
        l = Sunken.In(next); next = Sunken.On(Math.Clamp(l.X, -7.4f, 7.4f), 0, Math.Clamp(l.Z, -4.2f, 6.3f)); next.Y = Bed(next); _up = Vector3.UnitY; Trail(next, _up); if (Age % 26 == 0) { _w.Cue("wade", Feet, .8f); _n.Sends(Feet + Scale(Right(Ahead), Age % 52 == 0 ? 1.2f : -1.2f), 3.4f, true); }
    }

    // ---------------------------------------------------------------- what the water tells it

    /// <summary>How far one hears you in this water. Whoever stands still is not there, and whoever stands dry is not there either.</summary>
    public float Loud()
    {
        var h = _w.Hunter; float deep = _n.Level - Sunken.In(h.Feet).Y; if (deep < .03f || h.Act is Act.Down) return 0; float loud = h.Noise < .05f ? 0 : h.Noise; if (h.JustSwung) loud = MathF.Max(loud, .5f); if (h.Dodging || h.Act == Act.Thrown) loud = 1;
        // High water carries far. But beside a voice that sings a single step is lost.
        bool hides = false; for (int i = 1; i < Sunken.Voices && !hides; i++) hides = _n.Full[i] > .7f && Far(Seat(i), h.Feet) < 2.4f; return loud * (_n.Level > Sunken.Floor + .45f ? 21 : TheLid.Ebbs(_w) ? 15 : 16) * (hides ? .30f : 1) * (Half ? 1.15f : 1) * (Patient ? .7f : 1);
    }
    public void Hears(Vector3 at, bool sure = false) { if (Deaf > 0 && !sure) return; if (Since > 60) Heard_++; _lead = Since is > 6 and < 45 ? Scale(Flat(at - Sound), MathF.Min(1.4f, 22f / Since)) : default; if (Length(_lead) > 2.2f) _lead = Scale(Unit(_lead), 2.2f); Sound = at; Since = 0; }

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); (_was, _faced) = (Feet, Ahead); if (Mood == Deep.Gone) return; Age++; Ticks++; Since++; if (Deaf > 0) Deaf--; if (_spare > 0) _spare--; if (_rolls > 0) _rolls--; if (_bumped > 0) _bumped--; var h = _w.Hunter; bool high = _n.Level > Sunken.Floor + .45f; float far = Far(h.Feet, Nose), loud = Loud();
        float speed = high ? 3.1f : 1.25f, turn = high ? .042f : .026f; if (Patient) speed *= .85f; float side = 0, open = Wears_ ? .05f : .02f, up = 0, rears = 0, rolls = 0, swims = 0;
        switch (Mood)
        {
            // It comes up under the bell that lies there. When it goes on, the bell goes with it.
            case Deep.Rises: if (Ticks == 1) Climbs(Ahead); if (Ticks > 40 && Follows(1.35f)) { Go(Deep.Listens); break; } if (!Wears_ && !Half && Feet.Y > Hole.Y - .05f) { Wears_ = true; _fit = 0; _w.Cue("sea-bell", Head, 1.1f); _w.Quake(Head, .35f); } up = !Wears_ ? .2f : _fit < 1 ? .1f : .3f; side = .3f * Sine(Ticks * .03f); break;
            case Deep.Listens:
                side = .40f * Sine(Age * .021f); _idle++; if (Ticks % 150 == 40) _w.Cue("lid-breath", Head, .8f); if (Ticks < 24 + _slow) break; _slow = 0; // Four voices are louder than a careful step, and louder than the drum.
                bool sung = _n.Voices >= 4 && _n.Level > Sunken.Floor + .30f && _spare == 0 && (Far(Sound, Nose) > 4.5f || loud < 4) && Nearest() > 0;
                if (Since < 40 && !sung) { _idle = 0; Voice = 0; Go(Deep.Comes); _w.Cue("temple-lift", Head, .7f); break; }
                if (_n.Voices >= 4 && _n.Level > Sunken.Floor + .30f && _spare == 0 && Nearest() is > 0 and var v) { _idle = 0; Voice = v; Go(Deep.Comes); break; } if (_idle > (Patient ? 520 : 330)) { _idle = 0; Go(Deep.Beats); } break;
            case Deep.Comes:
                {
                    if (Voice > 0 && Since < 20 && Far(Sound, Nose) < 3.2f && loud > 5) Voice = 0; if (Voice > 0 && _n.Full[Voice] < .5f) { Voice = 0; Go(Deep.Listens); break; }
                    var to = Voice > 0 ? Seat(Voice) : Sound; float near = Far(to, Nose); Swims(to, speed, turn); open = Voice > 0 || Wears_ ? .03f : .16f; side = Math.Clamp(Dot(Unit(Flat(to - Feet)), Right(Ahead)) * .8f, -.6f, .6f); swims = high ? .7f : 0; if (Ticks % 34 == 10) _w.Cue("temple-lift", Head, .35f);
                    if (Voice > 0 ? near < .95f || Ticks > 420 : near < 2.3f && Dot(Unit(Flat(to - Feet)), Ahead) > .3f) { if (Voice > 0) { if (near < 1.6f) Go(Half ? Deep.Gulps : Deep.Sings); else { _spare = 120; _n.Mute(Voice); Go(Deep.Listens); } } else if (Since < 100) { _aim = Sound; Go(Deep.Draws); _w.Cue("lid-draw", Head, 1.1f); } else Go(Deep.Listens); } else if (Voice == 0 && (Since > 300 || near < .8f)) Go(Deep.Listens); break;
                }
            case Deep.Draws:
                {
                    int most = _again ? 25 : high ? Quick : Draws_; _snaps = most + 4; if (Since < 6 && Ticks < most - 8) _aim = Sound + _lead; // Whoever runs straight on runs into it.
                    Ahead = Turn(Ahead, Unit(Flat(_aim - Feet)), .03f); _up = Vector3.UnitY; Trail(Feet - Scale(Ahead, far < 2.6f ? .032f : .008f), _up); float k = Easing.Smooth(Ticks / (float)most); side = .95f * k * (Dot(Unit(Flat(_aim - Feet)), Right(Ahead)) > 0 ? -1 : 1); up = .22f * k; open = Wears_ ? .05f : .55f * k; if (Ticks >= most) { _empty = 0; Go(Deep.Snaps); _w.Cue("lid-lunge", Head, 1); } break;
                }
            case Deep.Snaps:
                { float k = MathF.Min(1, Ticks / (float)Blow); if (Ticks <= Blow) { var next = Feet + Scale(Ahead, MathF.Min(2.1f, MathF.Max(.2f, Far(_aim, Feet) - 1.1f)) / Blow); next = Clear(next, 2.5f); next.Y = Bed(next); Trail(next, Vector3.UnitY); } side = -.75f * Sine(k * 1.6f) * MathF.Sign(_side == 0 ? 1 : _side) * MathF.Max(0, 1 - Ticks / 30f); open = Wears_ ? 0 : k < 1 ? .95f : .0f; if (Ticks == Blow) { _w.Cue(Wears_ ? "lid-snap-bell" : "lid-snap", Head, 1); _w.Quake(Head, .3f); Drops(Head, 26, 1.0f, 3.4f); } // Without the bell it is quick. Whoever has leapt aside was loud, and it strikes once more, at where they leapt.
                    if (Ticks == Blow + 8 && Twice && Far(Sound, Nose) < 3.6f) { _again = true; _aim = Sound; Go(Deep.Draws); _w.Cue("lid-draw", Head, 1); _w.Once("It has heard where you leapt.", 240); break; } if (Ticks > Lain + Blow) { _again = false; _slow = 30; Go(Deep.Listens); } break; }
            // It lays its head against a voice, and lifts its throat to hear it better.
            case Deep.Sings: rears = Easing.Smooth(MathF.Min(1, Ticks / (float)Lifts)); up = .15f * rears; side = .12f * Sine(Ticks * .05f); if (_n.Full[Voice] < .4f) { _spare = 90; Go(Deep.Listens); break; } if (Startled(loud)) break; if (Ticks > (Patient ? 330 : 240)) { _spare = 260; _n.Mute(Voice); Go(Deep.Listens); } break;
            case Deep.Gulps: rears = Easing.Smooth(MathF.Min(1, Ticks / (float)Lifts)) * .8f; open = Ticks > 20 ? .25f + .75f * Easing.Smooth(MathF.Min(1, (Ticks - 20) / 120f)) : 0; up = .12f; if (_n.Full[Voice] < .4f) { _spare = 90; Go(Deep.Listens); break; } if (Startled(loud)) break; if (Ticks == (Patient ? 250 : 176)) { _n.Swallow(Voice); Swallowed++; Health = MathF.Min(Half ? 58 : 100, Health + 2.5f); _w.Cue("lid-swallows", Head, 1.1f); _w.Once("It swallows the voice, and the robe sinks down.", 260); } if (Ticks > (Patient ? 250 : 176)) open = 0; if (Ticks > (Patient ? 300 : 226)) { _spare = 60; Go(Deep.Listens); } break;
            case Deep.Rolls: { float k = Ticks < Rolls_ ? .30f * Easing.Smooth(Ticks / (float)Rolls_) : 0; int t = Ticks - Rolls_; rolls = t < 0 ? -k * _side_ : t < 34 ? _side_ * 1.5f * Sine(t / 34f * MathF.PI) : 0; if (Ticks == 1) { _side_ = Dot(Flat(h.Feet - Middle), Right(Ahead)) > 0 ? 1 : -1; _w.Cue("lid-breath", Middle, 1.3f); } if (t == 8) { _w.Cue("lid-rolls", Middle, 1); Drops(Middle, 40, 1.6f, 3.8f); } if (t > 44) { _rolls = 210; Go(Deep.Listens); } break; }
            // It hears nobody. It beats the water with its tail, and listens for what the wave runs into.
            case Deep.Beats: if (Ticks == 6) _w.Cue("lid-tail-up", Body[Tail].B, 1); if (Ticks == Beats_) { Wave = 0; Waves++; _waved = false; WaveFrom = Body[Tail].A; _w.Cue("lid-tail", WaveFrom, 1.1f); _w.Quake(WaveFrom, .4f); Drops(WaveFrom, 60, 1.2f, 4.6f); } if (Ticks > Beats_ + 90) { if (Since > 100) { var l = Sunken.In(h.Feet); /* After it has groped in vain it goes somewhere else for a while. */ float knows = MathF.Min(1, .25f * (_empty++ % 7)); _roam = Mix(Sunken.On(-4.4f + 8.8f * _dice.Value(), 0, .6f + 3.4f * _dice.Value()), Sunken.On(l.X, 0, l.Z), knows); Go(Deep.Seeks); } else { Since = 0; Voice = 0; Go(Deep.Comes); } } break;
            // Nothing. So it goes on, and feels its way.
            case Deep.Seeks: Swims(_roam, speed * .8f, turn); side = .5f * Sine(Ticks * .06f); if (Since < 30) { Go(Deep.Comes); break; } // Its lip touches somebody who thought that standing still was enough.
                if (_empty > 2 && h.Act is not (Act.Down or Act.Thrown) && Far(h.Feet, Nose) < 1.25f) { Hears(h.Feet, true); _aim = h.Feet; _lead = default; Go(Deep.Draws); _w.Cue("lid-draw", Head, 1.1f); _w.Once("It has touched you.", 200); break; }
                if (Far(_roam, Nose) < (_empty > 2 ? .5f : 1.4f) || Ticks > 330) Go(Deep.Listens); break;
            case Deep.Reels: up = .55f * MathF.Max(0, 1 - MathF.Abs(Ticks - 40) / 45f); rears = .7f * Easing.Smooth(MathF.Min(1, Ticks / 14f)) * (1 - Easing.Smooth(Math.Clamp((Ticks - 60) / 26f, 0, 1))); side = .5f * Sine(Ticks * .22f) * MathF.Max(0, 1 - Ticks / 80f); open = Wears_ ? .05f : .4f; if (Ticks > (Patient ? 120 : 86)) Go(Deep.Listens); break;
            // Half of it is gone. It shakes off the bell, and goes home, and takes the water with it.
            case Deep.Shakes: side = .85f * Sine(Ticks * .34f) * Easing.Smooth(MathF.Min(1, Ticks / 30f)); up = .4f; rears = .5f * Easing.Smooth(MathF.Min(1, Ticks / 40f)); if (Wears_ && Ticks % 18 == 4) _w.Cue("lid-shakes", Head, 1); if (Wears_ && Ticks == 78) { Wears_ = false; _n.Throws(_bell[0]); _w.Cue("lid-breath", Head, 1.4f); } if (Ticks > 124) { Go(Deep.Dives); Sinks(); _w.Cue("flood", Head, 1); } break;
            case Deep.Dives: _n.Drains = true; swims = 1; if (Ticks == 1 && _path.Count == 0) Sinks(); if (Follows(6.2f)) { _dives++; Go(Deep.Waits); Choose(); if (_dives == 1) _w.Tell("It has taken the water with it. All of it.", 260); } break;
            case Deep.Waits: { _n.Drains = true; int most = Patient ? 400 : 330 - 40 * _dives, left = most - Ticks; if (left is < 150 and > 0 && left % 24 == 0) { _w.Cue("wade", LaneFrom, 1.3f - left / 200f); _n.Creeps = true; Drops(Sunken.On(MathF.Sign(Sunken.In(LaneFrom).X) * 8.6f, Sunken.Terrace, Sunken.In(LaneFrom).Z), 14, .9f, 2.0f + (150 - left) / 60f); } if (left == 110) _w.Cue("lid-breath", LaneFrom, 1.5f); if (left <= 0) Comes_(); break; }
            case Deep.Bursts: { _n.Drains = false; _n.Creeps = false; swims = 1; open = .7f; if (Ticks == 1) _w.Cue("flood", Head, 1.5f); if (Ticks % 4 == 0) { Drops(Nose + new Vector3(0, .3f, 0), 26, 1.2f, 3.2f); } if (Ticks < 30) _w.Quake(Feet, .25f); if (Follows(8.6f)) { Since = 999; Go(Deep.Listens); } break; }
            case Deep.Stops: { open = .22f + .05f * Sine(Ticks * .05f); rears = .45f * Breathes; up = .5f * Breathes; rolls = .35f * Easing.Smooth(MathF.Min(1, Ticks / 90f)); if (Ticks % 200 == 60) _w.Cue("lid-breath", Head, .6f); break; }
            case Deep.Falls: rolls = .35f + 1.6f * Easing.Smooth(MathF.Min(1, Ticks / 110f)); open = .4f * MathF.Max(0, 1 - Ticks / 200f); break;
            // Three times round, like a dog, and then under its lid.
            case Deep.Turns: { int turns = 3; if (Ticks == 1) _w.Cue("lid-breath", Head, .8f); var l = Sunken.In(Feet); var now = Unit(new(l.X, 0, l.Z + .1f)); if (Round < turns) { var before = Unit(new(_l.X, 0, _l.Z + .1f)); _l = l; if (Ticks > 1) Round += (now.X * before.Z - now.Z * before.X) / MathF.Tau; float sin = now.X * .8525f + now.Z * .5227f, cos = now.Z * .8525f - now.X * .5227f; Swims(Sunken.On(3.55f * sin, 0, -.1f + 3.1f * cos), 3.2f, .05f); if (Round >= turns) Sinks(); } else { swims = 1; if (Follows(3.4f)) Go(Deep.Home); } break; }
            case Deep.Home: break;
        }
        // Its mouth never quite closes, and water runs out of it.
        if (Hostile && Mood is not (Deep.Dives or Deep.Waits) && Age % (Motion.Open > .25f ? 4 : 38) == 0) { var lip = Head + Scale(Right(Ahead), (_dice.Value() - .5f) * 1.2f); _n.Drift.Throw(lip - new Vector3(0, .15f, 0), Scale(Ahead, .3f), Motion.Open > .25f ? 3 : 1, .15f, .1f); }
        if (Wave >= 0) Runs();
        _side += (side - _side) * (Mood == Deep.Snaps && Ticks <= Blow ? .5f : .14f); _open += (open - _open) * (Mood == Deep.Snaps ? .45f : .12f); Motion.Side = _side; Motion.Open = _open; Motion.Up += (up - Motion.Up) * .12f; Motion.Rears += (rears - Motion.Rears) * .16f; Motion.Rolls += (rolls - Motion.Rolls) * .3f; Motion.Swims += (swims - Motion.Swims) * .1f;
        Motion.Carries += ((Wears_ ? 1 : 0) - Motion.Carries) * .06f; Line(false); Shape(false); if (Hostile || Mood is Deep.Stops or Deep.Falls or Deep.Turns) Pushes(); if (Age % 5 == 0 && Length(Flat(Feet - _was)) > .008f && _n.Choir is { } water) { water.Splash(Feet, .5f, .16f * MathF.Min(1, Length(Feet - _was) * 24)); water.Splash(_line[6], .5f, .09f); }
    }
    private float _side_ = 1, _soft; public float Round { get; private set; } private Vector3 _l;
    public Vector3 Middle => _line[5];
    private void Drops(Vector3 at, int many, float wide, float high) { if (_n.Level > Sunken.Terrace) at.Y = MathF.Max(at.Y - 1, Sunken.Middle.Y + _n.Level); _n.Drift.Throw(at, Vector3.Zero, many, wide, high); _n.Choir?.Splash(at, wide * .6f, .3f); }
    private Vector3 Seat(int i) { var k = Sunken.Kneels(i).At; return Sunken.On(k.X, Sunken.Floor, k.Z); }
    private int Nearest() { int best = 0; float least = 99; for (int i = 1; i < Sunken.Voices; i++) if (_n.Full[i] > .7f && !_n.Dull(i)) { float d = Far(Seat(i), Nose) + 2.5f * (1 - Dot(Unit(Flat(Seat(i) - Feet)), Ahead)); if (d < least) (best, least) = (i, d); } return best; }
    /// <summary>A loud step close by, and it lets the voice be.</summary>
    private bool Startled(float loud) { if (loud < 4 || Far(_w.Hunter.Feet, Nose) > loud * .55f || Ticks < 12 || _w.Hunter.Act is Act.Cut or Act.Draw or Act.Recover) return false; _spare = 60; Voice = 0; Go(Deep.Comes); return true; }

    private void Runs()
    {
        Wave += 6.4f / 60; var h = _w.Hunter; if (Wave > 17) { Wave = -1; return; } if (_n.Choir is { } water && Age % 3 == 0) for (int i = 0; i < 5; i++) { float a = i * 1.257f + Age * .37f; water.Splash(WaveFrom + new Vector3(Sine(a) * Wave, 0, Cosine(a) * Wave), .45f, .16f); }
        if (_waved || Far(h.Feet, WaveFrom) > Wave) return; _waved = true; if (_n.Level - Sunken.In(h.Feet).Y < .03f) return; if (h.Guarding || h.Crouched || h.Dodging) { _w.Once("The wave goes past you.", 200); if (h.Dodging) Hears(h.Feet); return; }
        // Whoever stands upright has to take a step, and that is what it wanted.
        _shoves = 14; _shove = Scale(Unit(Flat(h.Feet - WaveFrom)), .075f); _w.Cue("wade", h.Feet, 1.2f); Hears(h.Feet + Scale(_shove, 10), true); _w.Once("The wave takes a step with you, and that is what it hears. Kneel or brace.", 320);
    }
    private int _shoves; private Vector3 _shove;

    /// <summary>The drum in the dry hall says along which row it comes. After it has begun to creep nothing changes its mind.</summary>
    public void Called(Vector3 at) { if (_n.Creeps) return; var l = Sunken.In(LaneFrom); float z = Sunken.In(at).Z < 0 ? -2.55f : 2.55f; LaneFrom = Sunken.On(l.X, 0, z); Lane = Sunken.On(Sunken.In(Lane).X, Sunken.Floor, z); }
    /// <summary>For the seat by the drum: how far its throat has lifted.</summary>
    public float Breathes;
    /// <summary>As it lies when somebody comes back who has killed it.</summary>
    /// <summary>What shone in its gills and its eyes when it died, and nothing is left of it.</summary>
    public const float Out = -.54f;
    /// <summary>How bright its gills are. After the last blow they burn down to a glow while it lies there and waits, so that one sees its face. If it dies the rest goes out, once more a little brighter, as embers do.</summary>
    private float Burns(float ticks)
    {
        const float Low = .03f; float angry = Half ? 1 : 0; float Over(float from, float to) => Easing.Smooth((ticks - from) / (to - from));
        if (Mood == Deep.Stops) return Mix(angry, Low, Over(15, 170)); if (Mood is Deep.Turns or Deep.Home) return Low; if (Mood != Deep.Falls) return angry;
        float t = Math.Clamp((ticks - 20) / 200, 0, 1); return Mix(Low, Out, Easing.Smooth(t)) + .30f * MathF.Max(0, SinCos(t * 9).Sin) * t * (1 - t);
    }
    public void Dies() { Mood = Deep.Falls; Place(Sunken.On(3.6f, 0, 2.6f), Sunken.On(1, 0, .25f) - Sunken.On(0, 0, 0)); Motion.Rolls = 1.95f; Motion.Open = .2f; Line(true); Shape(true); }
    /// <summary>From which side it comes back, and along which row of columns.</summary>
    private void Choose() { var l = Sunken.In(_w.Hunter.Feet); float s = _dice.Value() < .5 ? -1 : 1, z = l.Z < -.1f ? -2.55f : 2.55f; LaneFrom = Sunken.On(s * 13.5f, 0, z); Lane = Sunken.On(-s * 5.2f, Sunken.Floor, z); }
    private void Comes_()
    {
        var l = Sunken.In(LaneFrom); var a = Unit(Flat(Lane - LaneFrom)); Ahead = a; _trail.Clear(); for (int i = 95; i >= 0; i--) { var p = LaneFrom - Scale(a, i * .1f); _trail.Add((p with { Y = Sunken.Middle.Y - .9f }, Vector3.UnitY)); } Feet = _trail[^1].At; _was = Feet; _faced = Ahead; _up = Vector3.UnitY; List<Vector3> way = []; for (float x = 13; x > -5.3f; x -= .3f) { var p = Sunken.On(MathF.Sign(l.X) * x, 0, l.Z); p.Y = MathF.Max(Bed(p), Sunken.Middle.Y - .9f + 2.1f * Easing.Smooth(Math.Clamp((13 - x) / 3.4f, 0, 1))); way.Add(p); } Go(Deep.Bursts); _path.Clear(); _path.AddRange(way); Line(true); Shape(true); Array.Copy(Body, Before, Body.Length);
    }

    /// <summary>Nobody stands inside it. It pushes you aside, and feels that.</summary>
    private void Pushes()
    {
        var h = _w.Hunter; if (_shoves > 0) { _shoves--; h.Shove(_shove); } if (h.Dodging || h.Act is Act.Down or Act.Thrown || Mood is Deep.Rises && Ticks < 60) return; /* Once it lies there one steps over the end of it. */ for (int i = 1; i < (Mood is Deep.Stops or Deep.Falls ? 5 : Tail); i++) { var (_, t, _) = Closest(h.Feet, h.Feet + new Vector3(0, 1, 0), Body[i].A, Body[i].B); var c = Mix(Body[i].A, Body[i].B, t); if (MathF.Abs(c.Y - h.Feet.Y) > 1.3f) continue; var o = Flat(h.Feet - c); float d = Length(o), room = Body[i].Radius * .80f + .22f + (Mood is Deep.Stops or Deep.Falls ? Ticks < Aftermath.Staggers || Mood == Deep.Falls ? 1.6f * MathF.Min(1, Ticks / 60f) : .35f : 0); if (d >= room) continue; h.Shove(Scale(d > .02f ? Scale(o, 1 / d) : Right(Ahead), MathF.Min(.06f, room - d))); if (Mood is Deep.Listens or Deep.Seeks or Deep.Comes && _bumped == 0) { _bumped = 90; Hears(h.Feet); } }
        if (Hostile && !h.Dodging) h.Yield(Head);
    }

    private int _snaps;
    /// <summary>It is blind and hears everything. So the drum, the voices and being quiet are what helps, and the throat it lifts to listen.</summary>
    public override (string Do, Vector3 At)? Helps => Mood is Deep.Rises or Deep.Shakes or Deep.Dives ? null
        : Open ? (Voice > 0 ? "[fire] Cut its throat, while it listens" : "[fire] Cut its throat now", Heart)
        : Mood is Deep.Draws or Deep.Snaps ? (Wears_ ? "[step] Step aside, before the bell comes down" : "[guard] Turn its bite away", Head)
        : Mood == Deep.Rolls ? ("[step] Away from its side, it rolls over", Middle)
        : Mood is Deep.Waits or Deep.Bursts ? ("The water comes back, and it with it. Get out of its way", LaneFrom + new Vector3(0, 1, 0))
        : Wave >= 0 && !_waved ? ("[low] Kneel down, until the wave is past", WaveFrom)
        : Voice > 0 ? ("[low] It goes to a voice. Wait there, low, until it lifts its throat", Seat(Voice) + new Vector3(0, .6f, 0))
        : _n.Voices < 4 && _n.Called < .75f ? ("[look] Strike the drum, slowly: the voices draw it away from you", Sunken.On(Sunken.Drum.X, Sunken.Floor + .5f, Sunken.Drum.Z))
        : ("[low] Stay low and still. It is blind, and goes to what it hears", Head);
    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => _met || Ticks == 0 ? -1 : Mood == Deep.Draws && Ticks <= _snaps ? _snaps - Ticks : Mood == Deep.Snaps && Ticks <= 4 ? 4 - Ticks : -1;
    public override string NowComes => Mood == Deep.Rolls ? "hanzaki.roll" : Wears_ ? "hanzaki.bell" : "hanzaki.bite"; /// <summary>No blade turns a bronze bell. Its bare mouth it does.</summary>
    public override bool CanTurn => Mood != Deep.Rolls && !Wears_;
    /// <summary>On the water: how far its jaws come, and how wide it rolls.</summary>
    public override Lands? Marks
    {
        get
        {
            if (_met) return null; float broad = Body[Skull].Radius + .42f; Vector3 On(Vector3 p) => p with { Y = MathF.Max(Sunken.On(0, _n.Level, 0).Y, Ground.Floor(p)) }; int most = Math.Max(1, _snaps - 4);
            if (Mood == Deep.Draws && Ticks > 0) return Blade.Lands.Lane(On(Body[Skull].A), Body[Skull].B + Scale(Ahead, MathF.Min(2.1f, MathF.Max(.2f, Far(_aim, Feet) - 1.1f)) + broad), broad, most + 4 - Ticks, most + 4, Tone.Water, 6);
            if (Mood == Deep.Snaps && Ticks <= Blow + 2) return Blade.Lands.Lane(On(Body[Skull].A), Body[Skull].B + Scale(Ahead, broad), broad, 4 - Ticks, most + 4, Tone.Water, Blow - 2);
            if (Mood == Deep.Rolls && Ticks < Rolls_ + 26) return Blade.Lands.Lane(On(Body[Tail - 1].B), Body[Trunk].A, Body[Trunk].Radius + .55f, Rolls_ + 6 - Ticks, Rolls_ + 6, Tone.Water, 20); return null;
        }
    }
    public override void Touch()
    {
        if (_met) return; var h = _w.Hunter; if (Mood == Deep.Snaps && Ticks is > 2 and <= Blow + 2) { var (_, _, d) = Closest(h.Feet + new Vector3(0, .2f, 0), h.Feet + new Vector3(0, 1.4f, 0), Body[Skull].A, Body[Skull].B); if (d > Body[Skull].Radius + .42f) return; var a = h.Struck(Wears_ ? 17 : 19, Feet, !Wears_, Wears_ ? "hanzaki.bell" : "hanzaki.bite"); if (a == Answer.Miss) return; _met = true; Blows++; if (a == Answer.Parried) { _w.Cue(Wears_ ? "lid-shakes" : "gulp", Head, 1.1f); Go(Deep.Reels); } }
        else if (Mood == Deep.Rolls && Ticks is > Rolls_ + 6 and < Rolls_ + 26) { for (int i = Trunk; i < Tail; i++) { var (_, _, d) = Closest(h.Feet + new Vector3(0, .2f, 0), h.Feet + new Vector3(0, 1.2f, 0), Body[i].A, Body[i].B); if (d > Body[i].Radius + .55f) continue; _met = true; if (h.Struck(12, Body[i].A, false, "hanzaki.roll") == Answer.Miss) return; Blows++; _shoves = 12; _shove = Scale(Unit(Flat(h.Feet - Body[i].A)), .09f); return; } }
        else if (Mood == Deep.Bursts) { var (_, _, d) = Closest(h.Feet + new Vector3(0, .2f, 0), h.Feet + new Vector3(0, 1.2f, 0), Body[Skull].A, Body[Throat].B); if (d > .95f) return; if (h.Act is Act.Down || h.Dodging) return; _met = true; Blows++; var off = Flat(h.Feet - Feet); var out_ = Scale(Right(Ahead), Dot(off, Right(Ahead)) >= 0 ? 1 : -1); h.Throw(Scale(out_, 2.4f) + Scale(Ahead, 1.2f), .45f, 24); _w.Stop(5); }
    }

    // The whole temple floor jumps up, and the rings run out to the pillars.
    public override (Vector3 At, float Wide) RisesFrom => (Heart with { Y = Sunken.Middle.Y + MathF.Max(_n.Level, Sunken.Floor) }, 1.9f);
    public override void AtLast() { Drops(Heart, 150, 2.8f, 5.5f); for (int i = 0; i < 9; i++) { var (sin, cos) = SinCos(i * MathF.Tau / 9); _n.Choir?.Splash(Feet + new Vector3(sin * 1.8f, 0, cos * 1.8f), 1.3f, .30f); } }
    public override Blade.Coat Wears(int part) => part == Skull && Wears_ ? Blade.Coat.Shell : Blade.Coat.None; public override Blade.Drift? Drifts => Blade.Drift.Water; public override float Recoils => .7f;
    public override void Topples(Vector3 at) { if (Mood is Deep.Listens or Deep.Comes or Deep.Seeks or Deep.Draws or Deep.Snaps) { _hits = 0; Go(Deep.Reels); } }
    public override void Anew(int ticks) { if (Open) (_hits, Ticks) = (0, Math.Max(2, Ticks - ticks)); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Hostile) return 0; if (Bare && part <= Trunk) part = Throat; Hurt[part] += force; if (part == Skull && Wears_)
        {
            _w.Cue("lid-rings", at, 1); if (Deaf > 0) return 0; Deaf = 110; _w.Once("The bell rings, and for a moment it hears nothing else.", 280); if (Mood is Deep.Sings) { Voice = 0; _spare = 120; Go(Deep.Listens); } return .2f;
        }
        bool dries = TheLid.Ebbs(_w), open = Open && (part is Throat or Skull); float cost = open ? MathF.Min(force * (Stuck ? .50f : Half ? .95f : 1.02f), Half ? 8 : 9) * (dries ? 1.05f : 1) : part == Throat ? force * (dries ? .45f : .28f) : part == Skull ? force * (dries ? .45f : .35f) : force * (dries ? .14f : .08f); _w.Cue("cut", at, open ? 1 : .6f); if (open) { Throats++; _hits++; if (Stuck) _wary = Math.Min(3, _wary + 1); else if (Mood is Deep.Sings or Deep.Gulps) _wary = 0; } else if (dries) _w.Once("The sea is far out. Its skin has dried, and splits.", 300); else _w.Once("The skin is thick and gives way. Its throat would be another matter.", 300);
        if (Patient) cost *= 1.3f; Health -= cost; if (!Half && Health <= 50) { Health = 50; Half = true; _w.Facts["lid.half"] = "1"; _w.Facts.Remove("lid.left"); Voice = 0; _hits = 0; Go(Deep.Shakes); _w.Stop(4); return cost; } if (Half && _dives == 1 && Health <= 22 && Health > 0) { _hits = 0; Voice = 0; Go(Deep.Dives); Sinks(); _w.Cue("flood", Head, 1); return cost; } if (Health <= 0) { Health = 0; _w.Hush(); Voice = 0; Wave = -1; Go(Deep.Stops); _w.Cue("lid-breath", Head, 1.4f); _w.Stop(6); return cost; }
        Hears(_w.Hunter.Feet, true); if (open && _hits >= (Mood == Deep.Snaps ? 3 : 4)) { _hits = 0; _spare = 90; Voice = 0; Go(Deep.Listens); } else if (!open && Mood is Deep.Listens or Deep.Seeks or Deep.Comes && part >= Trunk && _rolls == 0) Go(Deep.Rolls); return cost;
    }
    private int _hits;
    /// <summary>Whoever comes back finds the wounds that they have made, a little healed.</summary>
    public void Heals(float left) => Health = MathF.Min(Health, left + 10);
    /// <summary>Whoever has fallen in the second half has not lost the first one.</summary>
    public void Halfway() { Half = true; Wears_ = false; Health = MathF.Min(Health, 56); }

    // ---------------------------------------------------------------- the body

    private void Shape(bool cut)
    {
        if (_posed == Age && !cut) return; _posed = Age; Motion.Tick(_line, _ups, Bed, cut); Vector3 At(int bone, float x, float y, float z) { var b = Motion.Now[bone]; return b.Translation + Vector3.Transform(new Vector3(x, y, z) - HanzakiBones.Bind[bone].At, b.Rotation); }
        Body[Skull] = new(At(HanzakiBones.Skull, 0, .42f, -2.95f), At(HanzakiBones.Skull, 0, .40f, Wears_ ? -4.15f : -4.05f), Wears_ ? 1.15f : .50f); Body[Throat] = new(At(0, 0, .30f, -2.7f), At(1, 0, .34f, -1.9f), .62f); for (int i = 0; i < 6; i++) { int b = 1 + i; float z = HanzakiBones.First + b * HanzakiBones.Each; Body[Trunk + i] = new(At(b, 0, HanzakiBones.High(z), z), At(b + 1, 0, HanzakiBones.High(z + .6f), z + .6f), .62f + .14f * Sine(i / 5f * MathF.PI)); } Body[Tail] = new(At(8, 0, .47f, 2.2f), At(12, 0, .40f, 4.5f), .30f);
        _bell[1] = _bell[0]; if (_fit < 1) _fit = MathF.Min(1, _fit + 1 / 34f); _bell[0] = OnHead(Motion.Now); if (_fit < 1) _bell[0] = Between(Choir.Lies(0, 1, .3f), _bell[0], Easing.Smooth(_fit)); if (cut) _bell[1] = _bell[0];
    }
    /// <summary>The bell on its head: its mouth is at the nape, and it goes up and down a little as it breathes.</summary>
    private static Matrix4x4 OnHead(Mantis.Rendering.Bone[] bones) => HanzakiLook.Worn * Matrix4x4.CreateFromQuaternion(bones[HanzakiBones.Skull].Rotation) * Matrix4x4.CreateTranslation(bones[HanzakiBones.Skull].Translation);
    /// <summary>A place between two places, turned the short way.</summary>
    public static Matrix4x4 Between(Matrix4x4 a, Matrix4x4 b, float t) => Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(Quaternion.CreateFromRotationMatrix(a), Quaternion.CreateFromRotationMatrix(b), t)) * Matrix4x4.CreateTranslation(Vector3.Lerp(a.Translation, b.Translation, t));

    public override void Draw(Canvas canvas)
    {
        if (Mood is Deep.Gone or Deep.Waits or Deep.Home) return; HanzakiLook.Draw(canvas, Motion, Matrix4x4.Identity, false, Sunken.Middle.Y + _n.Level, Burns(Ticks + canvas.Blend)); if (Wears_) Sunken.Lid.Draw(canvas, Between(_bell[1], _bell[0], canvas.Blend), moves: true);
        // The little light that there is lies on it, so that one never loses it in the hall.
        var at = Vector3.Lerp(_was, Feet, canvas.Blend) + new Vector3(0, 1.9f, 0); var side = Vector3.Cross(Ahead, Vector3.UnitY); canvas.Lights.Add(LocalLight.Point(at + side * 1.7f + Ahead * 1.2f, new Vector3(.55f, .80f, .85f) * .28f, 6, false) with { Scatter = 0, Falloff = .9f, Specular = .32f }); if (Wears_) canvas.Lights.Add(LocalLight.Point(at + Ahead * 4.2f - side * 1.1f, new Vector3(.62f, .80f, .74f) * .62f, 6, false) with { Scatter = 0, Falloff = .8f, Specular = .32f }); canvas.Lights.Add(LocalLight.Point(_line[5] - side * 1.6f + new Vector3(0, 1.8f, 0), new Vector3(.50f, .85f, .70f) * .34f, 7, false) with { Scatter = 0, Falloff = .8f, Specular = .32f });
    }
}
