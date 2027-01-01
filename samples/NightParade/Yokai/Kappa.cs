using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Yokai;

internal enum KappaMood { Lurk, Rise, Stalk, Sumo, Push, Swipe, Reach, Drag, Leap, Bow, Nod, Dry, Crawl, Fetch, Dip, Hurt, Stumble, Bitten, Flood, Under, Kneel, Gone, Dead }

/// <summary>
/// The kappa of the mill pond. Its strength is the water in its head: full, a blade hardly bites and nobody holds it. Whoever bows to it
/// is bowed to, and then it is empty. Blows that shake it spill it too. What it lost it fetches from the pond, so stand in between.
/// Halfway the rule changes: the wheel runs backwards and lifts the pond over its bank. Now there is water everywhere, and the kappa goes under it where no blade finds it.
/// It ends on dry ground, where it dries out by itself, or at the wheel, when somebody rams the wedge in.
/// </summary>
internal sealed partial class Kappa : Foe
{
    public const int Skull = 0, Chest = 1, Belly = 2, Shell = 3, ArmL = 4, ForeL = 5, ArmR = 6, ForeR = 7, ThighL = 8, ShinL = 9, ThighR = 10, ShinR = 11;
    private readonly ProjectGame _w; private readonly SeededRandom _dice;
    public readonly KappaMotion Motion = new();
    public KappaMood Mood { get; private set; }
    public int Ticks { get; private set; }
    /// <summary>All ticks of its life, for the picture.</summary>
    public int Age { get; private set; }
    /// <summary>You cut it while it bowed. It will not forget that.</summary>
    public bool Insulted; public int Bows; public bool Second { get; private set; }
    /// <summary>How far the pond has come over its banks, in metres.</summary>
    public float Risen { get; private set; }
    /// <summary>Somebody has stopped the wheel, and the water goes back.</summary>
    public bool Stopped { get; private set; }
    public void Stop() { if (!Second || Stopped) return; Stopped = true; _w.Cue("kappa-cry", Head, 1); }
    /// <summary>How often somebody has already fallen here beyond the second time, as a measure from 0 to 3. It then winds up longer, hits less hard, and the water takes its time. Nobody says so.</summary>
    public int Mercy;
    /// <summary>Where the water moves while it calls, though it is not there. Rule of the old tales: what calls you by a voice you know from the water is not whom you know.</summary>
    public Vector3? Calls { get; private set; }
    private int _flooded; private bool _called;
    public float Fury = 1; public Vector3? Eyes; public Vector3 Beside; /// <summary>How quickly it goes there while nobody fights, how far it has gone under, and what it does meanwhile.</summary>
    public float Pace = .7f, Sunk; private string? _act; private int _acts; public void Acts(string? act) => (_act, _acts) = (act, Ticks);
    private int _shown, _dives; private float _spell; private int _dried = -9999; private int _wait = 24, _steady, _bowed, _side = 1, _bites, _wet, _jam; private bool _hit; private Vector3 _way; private string _last = "";

    public Kappa(ProjectGame w, int seed) : base(12) { _w = w; _dice = new SeededRandom(seed, 9); Health = 100; }

    public override Vector3 Ink => new(.12f, .44f, .12f); public override bool Here => Mood != KappaMood.Gone;
    public override bool Hostile => Mood is not (KappaMood.Gone or KappaMood.Lurk or KappaMood.Rise or KappaMood.Kneel or KappaMood.Dead);
    public override bool Open => Mood is KappaMood.Dry or KappaMood.Stumble || Mood == KappaMood.Bow && Ticks > 70 || Unguarded > 0;
    public override bool Reachable => Hostile && Mood is not (KappaMood.Drag or KappaMood.Flood or KappaMood.Under);
    public override float Force => .92f * (.55f + .55f * Motion.Full) * Fury * (1 - .20f * Mercy);
    public override Vector3 Head => Motion.Now.Skull + new Vector3(0, .07f, 0);
    public override Vector3 Heart => Motion.Now.Heart;
    public override bool Bitten => Mood == KappaMood.Bitten;
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} water {Motion.Full:F2} far {Far(Feet, _w.Hunter.Feet):F1}";

    public void Go(KappaMood mood) { (Mood, Ticks, _hit, _new, _turned) = (mood, 0, false, false, 0); }
    public void Place(Vector3 at, Vector3 ahead, KappaMood mood) { Feet = Ground.On(at); Ahead = Unit(Flat(ahead)); Go(mood); Stand(); Array.Copy(Body, Before, Body.Length); }

    private float Depth(Vector3 p) => MillPond.Depth(p, Risen);
    private static float Swing(int seed, int tick, int every) => (SeededNoise.Hash(seed, tick / every) % 1000) / 1000f;

    /// <summary>The arm stays up a little longer: before a blow every fourth, third or second tick does not count.</summary>
    private bool Lingers => (Mercy > 0 && Age % (5 - Mercy) == 0 || _new && Age % 4 == 0) && Ticks > 3 && Ticks < Mood switch { KappaMood.Swipe => 17, KappaMood.Reach => 27, KappaMood.Sumo => 96, KappaMood.Leap => 24, _ => 0 };

    /// <summary>No blow comes out of its back. It turns its face to the hunter first, and until then the arm waits.</summary>
    private bool Turns => Ticks == 1 && _turned < 45 && Mood is (KappaMood.Swipe or KappaMood.Reach or KappaMood.Leap or KappaMood.Sumo) && Dot(Ahead, Unit(Flat(_w.Hunter.Feet - Feet))) < .80f;
    private int _turned;

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Age++; bool turns = Turns; if (turns) _turned++; else if (!Lingers) Ticks++; if (_steady > 0) _steady--; if (Mood == KappaMood.Gone) return;
        var h = _w.Hunter; h.Wade(Depth(h.Feet)); if (Visiting) { Visit(); if (Mood == KappaMood.Gone) return; } var to = Flat(h.Feet - Feet); float far = Length(to); var toward = Unit(to); float speed = 0; var way = toward; bool face = true;
        // Manners. A bow has to be answered. The first time it cannot help itself, the second time it is careful, the third time it only watches.
        bool bows = h.Crouched && h.Pitch < -.5 && far < 8 && Dot(h.Ahead, Scale(toward, -1)) > .75f && h.Act == Act.Ready; _bowed = bows ? _bowed + 1 : 0;
        if (_bowed == 26 && !Insulted && !Visiting && (Mood is KappaMood.Stalk or KappaMood.Rise || Mood == KappaMood.Sumo && Ticks < 60)) { Bows++; if (Bows == 1) Go(KappaMood.Bow); else if (Bows == 2) Go(KappaMood.Nod); else _w.Cue("growl", Head, .5f); }
        if (Stopped && Risen > 0) { Risen = Math.Max(0, Risen - MillPond.Flood / 260); if (Mood == KappaMood.Under && Risen < .16f) { Go(KappaMood.Dry); _dried = Age; Motion.Full = .04f; _w.Cue("kappa-whine", Head, 1); } }
        if (Second && !Stopped && (Mood != KappaMood.Flood || Ticks > 90)) Risen = Math.Min(MillPond.Flood, Risen + MillPond.Flood / (200 + 260 * Mercy));
        // Out of the water it dries, faster than it likes.
        if (Second && Depth(Feet) < .02f && Mood is KappaMood.Stalk or KappaMood.Sumo or KappaMood.Fetch) Motion.Full = Math.Max(0, Motion.Full - 1 / 900f);
        switch (Mood)
        {
            case KappaMood.Under:
                // Only the shell shows, like a stone that swims. It goes round you to where you do not look, and comes up there.
                bool ashore = Depth(h.Feet) < .03f; var back_ = Scale(h.Ahead, -1); var spot = h.Feet + Scale(Unit(back_ + Scale(Right(h.Ahead), .7f * _side)), 2.6f); if (ashore) spot = h.Feet + Scale(Unit(Flat(MillPond.Middle - h.Feet)), Math.Max(2.4f, Far(h.Feet, MillPond.Middle) - MillPond.Yard + 2));
                way = Far(spot, Feet) > .5f ? Unit(Flat(spot - Feet)) : toward; if (far < 1.9f) way = Unit(Scale(Right(toward), _side) - Scale(toward, .6f)); speed = Far(spot, Feet) > .5f || far < 1.9f ? 3.7f : 0; if (Depth(Feet + Scale(way, .5f)) < .10f) way = Unit(way + Scale(Unit(Flat(MillPond.Middle - Feet)), 1.5f)); face = false; Ahead = Turn(Ahead, way, .12f); Motion.Full = 1;
                // Once it calls from the other side, with a voice that one knows. Only the dog looks where it really is.
                if (!_called && _flooded > 0 && Age - _flooded > 960 && Ticks is > 30 and < 60 && False(h.Feet) is { } there) { _called = true; Calls = there; _w.Speak("“Here! I am here!” calls the girl's voice, out of the water.", 260); _w.Cue("splash", Calls.Value, 1.2f); }
                if (Calls is { } false_) { if (Ticks % 46 == 0) _w.Cue("splash", false_, .9f); if (Ticks > 250) Calls = null; else { if (Ticks % 22 == 0) _w.Cue("dish", Heart, .2f); } }
                else if (Ticks % 22 == 0) _w.Cue("dish", Heart, .35f);
                if (Calls == null && Ticks > 130 + (int)(_shown % 7 * 14) && far < 4.4f && !ashore || Ticks > 420) { _shown++; _wet = 0; _w.Cue("splash", Feet, 1.2f); if (ashore) { Rest(40); _dives = -420; } else { _last = _dice.Value() is var v && v < .45f ? "reach" : v < .75f ? "leap" : "swipe"; Go(_last switch { "reach" => KappaMood.Reach, "leap" => KappaMood.Leap, _ => KappaMood.Swipe }); _w.Cue("kappa-" + _last, Head, 1); _dives = 0; } }
                break;
            case KappaMood.Lurk: way = Unit(Flat((Eyes ?? h.Feet) - Feet)); break;
            case KappaMood.Rise: way = Unit(Flat((Eyes ?? h.Feet) - Feet)); if (Far(Feet, Beside) > .3f && Beside != default) { speed = Pace; way = Unit(Flat(Beside - Feet)); } break;
            case KappaMood.Stalk:
                // Round you, low, always with the pond at its back.
                if (Motion.Full < .30f) { Go(KappaMood.Fetch); break; }
                if (Second && !Stopped && Risen > .3f && Depth(Feet) > .12f && ++_dives > 70) { Go(KappaMood.Under); _w.Cue("splash", Feet, .7f); break; }
                if (Ticks % 130 == 0 && _dice.Chance(.5f)) _side = -_side;
                float off = 1.7f * Blinks; way = Unit(Scale(Right(toward), .8f * _side) + Scale(toward, far > 3.4f + off ? 1.1f : far < 2.3f + off ? -1 : 0)); speed = far > 6 ? 2.6f : off > 0 && far < 2.3f + off ? 1.7f : 1.25f; face = far < 6;
                if (Blinks < .5f && --_wait <= 0) Choose(far);
                break;
            case KappaMood.Sumo: if (Ticks == 81) { _w.Cue("kappa-fall", Feet, .7f); _w.Quake(Feet, .35f); } if (Ticks == 6) First("push"); if (Ticks > 104) { Go(KappaMood.Push); _way = toward; } break;
            case KappaMood.Push:
                face = false; if (Ticks < 27) { Ahead = Turn(Ahead, toward, .05f); _way = Ahead; } else if (Ticks < 50) { way = _way; speed = 6.6f * (1 - (Ticks - 27) / 30f); if (Ticks == 28) _w.Cue("kappa-breath", Head, 1); }
                if (Ticks > 52 && !_hit) { _hit = true; Motion.Jolt(Scale(_way, .15f)); Go(KappaMood.Stumble); } else if (Ticks > 70) Rest(20);
                break;
            case KappaMood.Swipe: if (Ticks == 3) First("swipe"); if (Ticks is > 14 and < 30 && far > .80f) speed = 4.8f; if (Ticks > 52) { if (Second && far < 2.4f && _last == "swipe") { _last = "again"; Go(_dice.Chance(.5f) ? KappaMood.Swipe : KappaMood.Push); _way = toward; } else Rest(14 + (int)(_dice.Value() * 34)); } break;
            case KappaMood.Reach: if (Ticks == 3) First("reach"); if (Ticks is > 27 and < 42 && far > 1.15f) speed = far > 3 ? 9 : 5.6f; face = Ticks < 32; if (Ticks > 84) Rest(26); break;
            case KappaMood.Drag:
                var back = Unit(Flat(MillPond.Middle - Feet)); bool in_ = Visiting || Far(MillPond.Middle, Feet) < 2; way = back; speed = in_ ? 0 : 2.4f; face = false; if (!in_) Ahead = Turn(Ahead, Scale(back, -1), .1f);
                h.Shove(Flat(Feet + Scale(Ahead, 1.0f) - h.Feet)); if (Depth(h.Feet) > .35f && Ticks % 36 == 0) { h.Bitten(10 - 2 * Mercy, Feet, "kappa-drag"); _w.Cue("splash", h.Feet, 1); } if (Ticks > 330) Release(true);
                if (h.Act != Act.Held) Rest(50);
                break;
            case KappaMood.Leap: if (Ticks == 3) First("leap"); face = Ticks < 24; if (Ticks == 24) _way = Scale(Unit(to), Math.Min(far - .3f, 5.2f) / 27 * 60); if (Ticks is > 25 and <= 52) { way = Unit(_way); speed = Length(_way); } if (Ticks == 53) { _w.Cue("kappa-step", Feet, 1); Motion.Jolt(Scale(Ahead, .07f)); } if (Ticks > 84) Rest(20); break;
            case KappaMood.Bow:
                if (Ticks == 1) _w.Cue("kappa-whine", Head, .5f); if (Ticks > 215) Go(Motion.Full < .12f ? KappaMood.Dry : KappaMood.Stalk); break;
            case KappaMood.Nod: if (Ticks > 110) Rest(20); break;
            case KappaMood.Dry: if (Ticks == 1) _spell = 0; face = false; if (Ticks > (Second ? 150 : 210)) Go(KappaMood.Crawl); break;
            case KappaMood.Crawl:
            case KappaMood.Fetch:
                // To the water, round you if it has to. Dry it crawls.
                if (Depth(Feet) > (Second ? .10f : .22f)) { Go(Second && !Stopped && Risen > .3f ? KappaMood.Under : KappaMood.Dip); break; }
                // Whoever keeps it from the pond for that long has won without a blow: it dries out.
                if (Mood == KappaMood.Crawl && Ticks > 1200) { Health -= .04f; End(); if (Mood != KappaMood.Crawl) break; }
                var pond = Unit(Flat(MillPond.Middle - Feet));
                // What stands in the yard of the mill is six metres wide. It knows the yard, and takes the end that is nearer.
                if (MillHouse.In(Feet) is { X: > -8.4f and < -1.1f, Z: > 1 and < 13.4f } yard) pond = Unit(Flat(MillHouse.On(yard.X < -5.4f ? -9.2f : -.3f, yard.Z < 8.4f ? yard.Z : 8.3f) - Feet));
                way = far < 2.2f && Dot(toward, pond) > .5f ? Unit(pond + Scale(Right(pond), 1.2f * _side)) : pond; if (_jam > 14) way = Unit(Scale(Right(pond), _side) - Scale(pond, .25f)); face = false; Ahead = Turn(Ahead, way, .12f); speed = Mood == KappaMood.Crawl ? .75f : 3.1f;
                if (Mood == KappaMood.Fetch && far < 1.3f && Dot(toward, pond) > .6f && _steady == 0) { _steady = 60; Go(KappaMood.Swipe); }
                break;
            case KappaMood.Dip: face = false; if (Ticks is > 34 and < 72) { Motion.Full = Math.Min(1, Motion.Full + 1 / 38f); if (Ticks == 36) _w.Cue("kappa-fill", Feet, 1); } if (Ticks > 98) { Motion.Full = 1; if (far < 2.2f) { _last = "swipe"; for (int i = 0; i < 5; i++) h.Shove(Scale(toward, .16f)); _w.Cue("splash", Feet, 1); Go(KappaMood.Swipe); } else Rest(8); } break;
            case KappaMood.Hurt: if (Ticks > 30) After(); break;
            case KappaMood.Stumble: face = false; if (Ticks > 58) After(); break;
            case KappaMood.Bitten: if (Ticks > 110) After(); break;
            case KappaMood.Flood:
                float gone = Far(Feet, MillPond.Middle); if (Ticks == 1) _wades = 0; if (gone > 1.2f && ++_wades < 300 /* somebody may stand in its way */) { way = Unit(Flat(MillPond.Middle - Feet)); speed = 5; face = false; Ahead = Turn(Ahead, way, .2f); Ticks = Math.Min(Ticks, 40); }
                if (Ticks == 60) _w.Cue("kappa-cry", Head, .8f); if (Ticks is 121 or 313) _w.Quake(Feet, .7f); if (Ticks > 90) { Motion.Full = 1; }
                if (Ticks > 330) { _flooded = Age; if (Risen > .3f) Go(KappaMood.Under); else Rest(50); }
                break;
            case KappaMood.Kneel: way = toward; if (Motion.Full > .05f) Motion.Full -= .01f; break;
            case KappaMood.Dead: face = false; break;
        }
        if (Mood is not (KappaMood.Bow or KappaMood.Nod or KappaMood.Dip or KappaMood.Dry or KappaMood.Crawl or KappaMood.Kneel or KappaMood.Dead or KappaMood.Flood or KappaMood.Drag or KappaMood.Rise or KappaMood.Lurk or KappaMood.Under) && !Visiting && Motion.Full < .10f) { Go(Age - _dried < 700 ? KappaMood.Crawl : KappaMood.Dry); if (Mood == KappaMood.Dry) _dried = Age; _w.Cue("kappa-whine", Head, 1); }
        if (face && Length(Flat(way)) > .1f) Ahead = Turn(Ahead, far < 6 || Mood is KappaMood.Lurk or KappaMood.Rise ? (Mood is KappaMood.Lurk or KappaMood.Rise ? way : toward) : way, turns ? .17f : .09f);
        if (speed > 0) { var old = Feet; Feet = Ground.Walk(Feet, Scale(way, speed / 60), .28f); if (_jam > 14) _jam += _jam > 70 ? -70 : 1; else _jam = Far(old, Feet) < speed / 60 * .4f ? _jam + 1 : 0; if (_jam == 15 || Far(old, Feet) < .002f && Ticks % 40 == 39) _side = -_side; }
        // Two bodies do not stand in one place. The heavier one stays: full it is a rock, empty it is a child.
        if (Mood != KappaMood.Drag && Far(Feet, h.Feet) is < .8f and var near) { var apart = near > .01f ? Scale(Flat(Feet - h.Feet), 1 / near) : Ahead; float mine = Open ? .7f : .25f; Feet = Ground.Walk(Feet, Scale(apart, (.8f - near) * mine), .28f); h.Shove(Scale(apart, (near - .8f) * (1 - mine))); }
        if (Depth(Feet) > .08f && speed > .5f && ++_wet % 18 == 0) _w.Cue("splash", Feet, .4f);
        Stand(); if (Motion.Trod >= 0) { _w.Cue("kappa-foot", Feet, speed > 2 ? 1 : .6f); if (Motion.Full > .12f && !Open) _w.Cue("dish", Head, .3f + .7f * Motion.Full); }
        if ((Mood is KappaMood.Crawl or KappaMood.Dry) && Ticks % 46 == 8) _w.Cue("kappa-drag", Heart, Mood == KappaMood.Crawl ? 1 : .6f);
    }

    /// <summary>A place in the water that is not where it swims: on the other side of the hunter, or along the bank if he stands on dry ground.</summary>
    private Vector3? False(Vector3 from)
    {
        var away = Unit(Flat(from - Feet)); var pond = Unit(Flat(MillPond.Middle - from)); var side = Scale(Right(pond), Dot(Right(pond), away) > 0 ? 1 : -1);
        foreach (var way in new[] { away, side, Unit(side + pond), Unit(side + Scale(pond, 2.5f)) }) if (from + Scale(way, 4.6f) is var at && Depth(at) > .12f && Far(at, Feet) > 3) return at;
        return null;
    }
    private void Rest(int ticks) { Go(KappaMood.Stalk); _wait = (int)(ticks * (Second ? .7f : 1)); }
    private void After() { if (Health <= 0) Fall(); else Rest(12); }
    /// <summary>
    /// Nobody reads while he fights, so nothing is written there. Instead the first time that each of its blows comes, the arm stays up a third longer, and one sees it.
    /// Whoever falls reads one sentence about the blow that felled him, before it begins again (<see cref="ProjectGame.Fallen"/>).
    /// </summary>
    private void First(string blow) => _new = _w.Facts.TryAdd("mill.met." + blow, "1");
    private bool _new;

    private void Choose(float far)
    {
        // Never the same thing twice in a row, and what fits the distance.
        bool wet = Far(Feet, MillPond.Middle) < MillPond.Wide + (Second ? 14 : 5); string next = far > 6.5f ? "" : far > 3.6f ? _dice.Value() is var f && f < .40f && wet && far < 4.6f ? "reach" : f < .72f ? "leap" : "sumo" : _dice.Value() is var k && k < .30f ? "swipe" : k < .70f && wet ? "reach" : k < .88f ? "sumo" : "leap";
        if (next == _last) next = next == "swipe" ? "sumo" : "swipe"; if (next == "swipe" && far > 3.2f) next = "leap"; if (next == "") { _wait = 20; return; }
        _last = next; Go(next switch { "leap" => KappaMood.Leap, "sumo" => KappaMood.Sumo, "reach" => KappaMood.Reach, _ => KappaMood.Swipe }); _w.Cue("kappa-" + next, Head, 1);
    }

    private (string Act, int Since) Pose() => Mood switch
    {
        KappaMood.Lurk => ("lurk", Ticks), KappaMood.Rise when _act != null => (_act, Ticks - _acts), KappaMood.Rise => (Ticks is > 100 and < 210 ? "nod" : Ticks is > 330 and < 560 ? "mind" : Ticks is > 640 and < 800 ? "scratch" : "stand", Ticks is > 100 and < 210 ? Ticks - 100 : Ticks is > 330 and < 560 ? Ticks - 330 : Ticks > 640 ? Ticks - 640 : Ticks), KappaMood.Stalk when Blinks > .3f => ("shade", Ticks), KappaMood.Stalk => (Far(Feet, _w.Hunter.Feet) > 6 ? "mind" : "stalk", Ticks), KappaMood.Sumo => ("sumo", Ticks), KappaMood.Push => ("push", Ticks), KappaMood.Swipe => ("swipe", Ticks), KappaMood.Reach => ("reach", Ticks),
        KappaMood.Drag => ("reach", 44), KappaMood.Leap => ("leap", Ticks), KappaMood.Bow => ("bow", Ticks), KappaMood.Nod => ("nod", Ticks), KappaMood.Dry => ("dry", Ticks), KappaMood.Crawl => (_spell > 24 ? "shell" : "dry", Ticks), KappaMood.Fetch => ("stalk", Ticks), KappaMood.Dip => ("dip", Ticks), KappaMood.Hurt or KappaMood.Bitten => ("hurt", Math.Min(Ticks, Mood == KappaMood.Bitten ? 14 : 60)),
        KappaMood.Under => ("shell", Ticks), KappaMood.Stumble => ("dry", Ticks), KappaMood.Flood => (Ticks > 40 ? "sumo" : "stalk", Ticks > 40 ? Ticks - 40 : Ticks), KappaMood.Kneel => (Ticks > 200 ? "plead" : "dry", Ticks), _ => ("dead", Ticks)
    };

    private void Stand()
    {
        // In the deep it hangs in the water, and only the eyes and the dish are above it.
        float water = MillPond.Level + Risen, ground = Ground.Floor(Feet); float y = Mood == KappaMood.Lurk ? Math.Max(ground, water - .535f) : Mood == KappaMood.Under ? Math.Max(ground - .05f, water - .30f) : Mood is KappaMood.Rise or KappaMood.Drag or KappaMood.Flood ? Math.Max(ground, water - .40f) : Math.Max(ground, water - .55f);
        if (Mood == KappaMood.Leap && Ticks is > 25 and < 53) { float t = (Ticks - 25) / 28f; y += 4 * t * (1 - t) * .75f; }
        Feet.Y = Ticks == 0 && Age == 0 ? y : Mix(Feet.Y, y, Mood == KappaMood.Leap ? .8f : .12f); if (Sunk > 0) Feet.Y = ground - Sunk; var (act, since) = Pose(); float low = Feet.Y;
        Motion.Tick(Feet, Ahead, act, since, Mood is KappaMood.Dead or KappaMood.Bow or KappaMood.Dip ? null : Eyes ?? _w.Hunter.Eyes, p => Math.Max(Ground.Height(p.X, p.Z), low - .12f));
        ref readonly var j = ref Motion.Now;
        Body[Skull] = new(j.Nape, j.Skull + Scale(j.HeadUp, .08f), .115f); Body[Chest] = new(j.Heart, j.Nape, .115f); Body[Belly] = new(j.Root, j.Waist, .13f); var behind = Cross(j.ChestRight, j.ChestUp); Body[Shell] = new(j.Waist + Scale(behind, .09f), j.Nape + Scale(behind, .10f), .15f);
        Body[ArmL] = new(j.LeftArm.A, j.LeftArm.B, .035f); Body[ForeL] = new(j.LeftArm.B, j.LeftArm.D, .032f); Body[ArmR] = new(j.RightArm.A, j.RightArm.B, .035f); Body[ForeR] = new(j.RightArm.B, j.RightArm.D, .032f);
        Body[ThighL] = new(j.LeftLeg.A, j.LeftLeg.B, .06f); Body[ShinL] = new(j.LeftLeg.B, j.LeftLeg.C, .036f); Body[ThighR] = new(j.RightLeg.A, j.RightLeg.B, .06f); Body[ShinR] = new(j.RightLeg.B, j.RightLeg.C, .036f);
    }

    /// <summary>Ticks until the blow is there.</summary>
    public override Vector3 Striker => Mood is KappaMood.Swipe or KappaMood.Reach ? Body[ForeR].B : Head;
    public override int Soon => _hit ? -1 : Mood switch { KappaMood.Swipe => 24, KappaMood.Push => 34, KappaMood.Reach => 33, KappaMood.Leap => 47, _ => -1 } is >= 0 and var at && Ticks <= at ? at - Ticks : -1;
    public override void Touch()
    {
        var h = _w.Hunter; if (_hit || h.Act is Act.Down or Act.Held) return; var (from, to, damage, parry) = Mood switch { KappaMood.Swipe => (20, 32, 9f, true), KappaMood.Push => (28, 50, 28f, false), KappaMood.Reach => (31, 42, 0f, true), KappaMood.Leap => (44, 56, 16f, false), _ => (0, 0, 0f, false) }; if (Ticks < from || Ticks > to || to == 0) return;
        // The bone ends at the wrist. The hand with its claws is longer than that.
        bool Near(in Bone b, float room, float hand = 0) => Closest(b.A, b.B + Scale(Unit(b.B - b.A), hand), h.Feet + new Vector3(0, .15f, 0), h.Eyes).Distance < b.Radius + room; if (!(Near(Body[ForeR], Mood == KappaMood.Swipe ? .44f : .28f, .22f) || Near(Body[ForeL], .28f, .22f) || Mood is KappaMood.Leap or KappaMood.Push && Near(Body[Chest], Mood == KappaMood.Leap ? .62f : .35f))) return;
        if (Mood == KappaMood.Reach)
        {
            // It takes hold of an ankle. Only the blade in time is quicker than that hand.
            if (h.Guarding || h.Dodging) { if (h.Struck(6, Feet, true, "kappa-reach") is Answer.Parried) { _hit = true; if (Visiting) Reply = true; Staggered(); } return; }
            _hit = true; h.Seized(); Go(KappaMood.Drag); _w.Cue("growl", Head, 1); return;
        }
        var answer = h.Struck(damage, Feet, parry, Mood switch { KappaMood.Push => "kappa-push", KappaMood.Leap => "kappa-leap", _ => "kappa-swipe" }); if (answer == Answer.Miss) return; _hit = true;
        if (answer == Answer.Parried) { if (Visiting) Reply = true; Staggered(); return; }
        if (answer == Answer.Hit) { if (Visiting) Reply = false; _w.Cue("kappa-fall", h.Feet, .6f); if (Mood == KappaMood.Push) for (int i = 0; i < 6; i++) h.Shove(Scale(_way, .16f)); }
    }
    /// <summary>It is a beast of dark water. On land it goes back from a raised lantern and holds a hand before its eyes, and from under the water they shine back.</summary>
    public override Blade.Minds Minds => Visiting || Mood is KappaMood.Under or KappaMood.Kneel or KappaMood.Dead ? Blade.Minds.Stares : Blade.Minds.Shrinks;
    public override void Lit() { if (Mood != KappaMood.Stalk) return; _w.Cue("kappa-whine", Head, .6f); _w.Once("It holds a hand before its eyes. It does not like the light.", 200); }
    private float Blinks => Mood == KappaMood.Stalk ? Blade.Raised.On(_w, this) : 0;
    public override bool Heeds => !Visiting && Soon > 0 && Mood != KappaMood.Leap;
    public override void Startles(Vector3 at) { Ahead = Turn(Ahead, Unit(Flat(at - Feet)), .8f); Go(KappaMood.Stumble); Ticks = 10; }
    private void Staggered() { Motion.Jolt(Scale(Ahead, -.17f)); Go(KappaMood.Stumble); _w.Cue("splash", Head, .7f); }

    private void Release(bool hurt) { var h = _w.Hunter; if (hurt) h.Bitten(12 - 3 * Mercy, Feet, "kappa-drag"); h.Freed(Unit(Flat(h.Feet - Feet))); if (Mood == KappaMood.Drag) Rest(60); }
    public override void Stabbed(int count) { _w.Cue("flesh", Heart, .8f); if (count < 4) return; Release(false); if (Visiting) { Go(KappaMood.Stumble); return; } Health -= 5; Motion.Jolt(Scale(Ahead, -.14f)); Go(KappaMood.Hurt); End(); }

    public override Blade.Coat Wears(int part) => part == Shell ? Blade.Coat.Shell : Blade.Coat.None;
    public override Blade.Drift? Drifts => Blade.Drift.Water; public override float Recoils => .35f;
    private int _wades;
    public override void Anew(int ticks) { if (Open) Ticks = Math.Max(2, Ticks - ticks); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (Visiting) return Nicked(part, force, at); if (Mood is KappaMood.Kneel or KappaMood.Dead or KappaMood.Flood) return 0; if (Mood == KappaMood.Under) { _w.Cue("stone", at, 1); return 0; }
        if (Mood is KappaMood.Lurk or KappaMood.Rise) Rest(10);
        if (Mood == KappaMood.Bow && how == "blade" && !Insulted) { Insulted = true; _w.Cue("kappa-cry", Head, 1); }
        bool open = Open; var push = Unit(Flat(Feet - _w.Hunter.Feet));
        if (part == Shell && !open) { _w.Cue("stone", at, 1); _w.Cue("clash", at, .6f); Motion.Jolt(Scale(push, .05f)); return 0; }
        float full = Motion.Full, cost = force * (open ? .76f : full > .4f ? .27f : Mood is KappaMood.Dip or KappaMood.Crawl ? .25f : .60f) * (part == Skull ? 1.25f : part >= ArmL ? .8f : 1); Hurt[part] += cost; Health -= cost; _w.Cue("flesh", at, open ? 1 : .6f); _w.Cue("cut", at, .8f);
        // Under water nothing runs out. Only a heavy blow stops it before the dish goes under.
        if (Mood != KappaMood.Dip) Motion.Jolt(Scale(push, part == Skull ? .14f : force > 9 ? .08f : .045f));
        if (part is ForeR or ArmR && Mood == KappaMood.Reach && !_hit) { _hit = true; Go(KappaMood.Stumble); Motion.Jolt(Scale(push, .12f)); _w.Cue("kappa-scream", Head, .8f); }
        else if (Mood == KappaMood.Dip && force > 9 && Ticks < 40 || Mood == KappaMood.Fetch || Mood != KappaMood.Dip && _steady == 0 && !open && cost > 3) { _steady = 70; Go(KappaMood.Hurt); }
        // Even empty it does not let itself be butchered. After three good cuts it pulls everything under the shell and crawls.
        if (Mood == KappaMood.Dry && (_spell += cost) > 24) {  Go(KappaMood.Crawl); }
        End(); return cost;
    }
    private void End()
    {
        if (!Second && Health <= 50) { Health = 86 - 10 * Mercy; Second = true; Go(KappaMood.Flood); _w.Cue("kappa-scream", Head, 1); }
        else if (Health <= 0) Fall();
    }
    private void Fall() { Health = 0; Go(KappaMood.Kneel); _w.Cue("kappa-whine", Head, 1); }

    /// <summary>A name on paper. The right one is as good as a bow: whoever is greeted by name has to answer.</summary>
    public override void Named(bool right) { if (Visiting) return; if (right) { Bows = Math.Max(Bows, 1); Go(KappaMood.Bow); } else { Fury += .35f; Motion.Full = 1; Rest(10); _w.Cue("kappa-cry", Head, 1); } }
    public override bool Bite() { if (Visiting || Mood is not (KappaMood.Stalk or KappaMood.Fetch or KappaMood.Crawl) || _bites > 2) return false; _bites++; Go(KappaMood.Bitten); return true; }
    public override void Gnaw() { Health = Math.Max(Second ? 1 : 51, Health - 1.2f); Motion.Jolt(Scale(Right(Ahead), _side * .075f)); }

    public override void Draw(Canvas canvas) { if (!canvas.Sees(Feet, 2, 140)) return; KappaPicture.Of(Motion).Draw(canvas, Motion, Age, Risen, Blade.Raised.Shown(canvas, _w, this) * (Mood == KappaMood.Under ? 1 : .7f), Mood == KappaMood.Under ? MillPond.Level + Risen + .02f : -99); }
}

/// <summary>The picture of one kappa. It follows the ticks by itself, so that a game without a picture never builds it.</summary>
internal sealed class KappaPicture
{
    private static readonly ConditionalWeakTable<KappaMotion, KappaPicture> All = [];
    public static KappaPicture Of(KappaMotion k) => All.GetValue(k, _ => new());
    private readonly KappaShape _shape = new(); private int _age = -1;
    public void Draw(Canvas canvas, KappaMotion motion, int age, float risen, float shines = 0, float floats = -99)
    {
        if (age < _age) _age = age - 1; for (int i = Math.Min(3, age - _age); i > 0; i--) { _shape.Tick(motion.Now); _shape.Pour(motion.Before, motion.Now, p => UnderDam.Within(p) ? MillPond.Level + (UnderDam.Dry(p) ? UnderDam.Floor : 0) : Math.Max(Ground.Height(p.X, p.Z), MillPond.Depth(p, risen) > 0 ? MillPond.Level + risen : -99)); }
        _age = age; _shape.Draw(canvas.Scene, canvas.Eye, motion.Before, motion.Now, canvas.Blend, UnderDam.Within(canvas.Eye) ? .45f : .8f);
        // Under the water there is nothing of it but its back, and two lights that go along beside you.
        if (shines > 0 && floats > -90) { var heart = canvas.Between(motion.Before.Skull, motion.Now.Skull); var aside = Vector3.Normalize(Vector3.Cross(canvas.Eye - heart, Vector3.UnitY)) * .105f; foreach (int s in (int[])[-1, 1]) Blade.Raised.Gleams(canvas, (heart + aside * s) with { Y = floats }, .055f * shines); }
        else if (shines > 0) foreach (var eye in KappaShape.Eyes(motion.Before, motion.Now, canvas.Blend)) if (Vector3.Dot(eye.Way, Vector3.Normalize(canvas.Eye - eye.At)) > .05f) Blade.Raised.Gleams(canvas, eye.At, .027f * shines);
    }
}
