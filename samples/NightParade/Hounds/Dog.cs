using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

internal enum Dogs { Away, Heel, Lead, Point, Lost, Warn, Fight, Spring, Hang, Hurt, Sit }

/// <summary>
/// Your dog. On the trail it runs ahead and waits, so nothing on the screen has to point the way. In a fight it circles,
/// and on your call it hangs on a leg. It can be hurt, but it never dies.
/// </summary>
internal sealed class Dog(ProjectGame game)
{
    public Vector3 Feet, Before, Ahead = new(0, 0, -1), AheadBefore;
    public Dogs Mood = Dogs.Away;
    public int Ticks, Rest;
    /// <summary>What it stares at, and what the hunter should look at.</summary>
    public Vector3 Eye;
    public float Gait, Low;
    private float _speed, _pace, _side = 1;
    private bool _waits, _fetches, _wet;
    private int _still, _scent, _shakes;
    /// <summary>Its body, as it is drawn. Nothing in the rules reads it.</summary>
    public DogMotion Motion { get; } = new(3);


    public bool Barking => Mood == Dogs.Fight && Ticks % 150 < 70;
    public bool Ready => Mood == Dogs.Fight && Rest == 0 && game.Rival is { Reachable: true };

    public void Go(Dogs mood) { if (mood != Mood) (Mood, Ticks) = (mood, 0); }
    /// <summary>Run to a point by itself, sit down there and look at <paramref name="face"/>, with a hand on its head or without.</summary>
    public void Visit(Vector3 at, Vector3 face, bool stroked = false) { if (Mood != Dogs.Hurt) { if (_visit == null) Go(Dogs.Sit); (_visit, _host, _stroked) = (at, face, stroked); } }
    public bool Visits => _visit is { } at && Far(at, Feet) < .6f;
    public void Leave() { if (_visit != null) { _visit = null; Go(Dogs.Heel); } }
    private Vector3? _visit; private Vector3 _host; private bool _stroked;
    public void Place(Vector3 at, Dogs mood) { Feet = Before = Ground.On(at); (Mood, Ticks) = (mood, 0); }

    /// <summary>Your whistle: find it, or hold it.</summary>
    public void Call()
    {
        game.Cue("whistle", game.Hunter.Eyes, .8f);
        if (Mood == Dogs.Hurt) { game.Once("Not now. It licks its paw."); return; }
        if (game.Rival != null && Mood == Dogs.Fight)
        {
            if (Ready) Go(Dogs.Spring); else if (Rest > 0) game.Cue("whine", Feet, .5f);
            return;
        }
        if (Mood is Dogs.Heel or Dogs.Point or Dogs.Sit) Go(Dogs.Lead);
        else if (Mood == Dogs.Lost) game.Cue("whine", Feet);
    }

    public void Tick()
    {
        (Before, AheadBefore) = (Feet, Ahead);
        Ticks++;
        if (Rest > 0) Rest--;
        var hunter = game.Hunter;
        var foe = game.Rival;
        float want = 0; Vector3 goal = Feet; Low = Mix(Low, 0, .1f);
        _pace = Mix(_pace, Far(hunter.Feet, hunter.FeetBefore) * 60, .06f);
        _still = _speed < .2f ? _still + 1 : 0;
        switch (Mood)
        {
            case Dogs.Away: return;
            case Dogs.Heel:
                goal = hunter.Feet + Scale(Right(hunter.Ahead), 1.25f) + Scale(hunter.Ahead, 1.5f + MathF.Min(1.6f, _pace * .4f));
                want = Far(goal, Feet) is > .8f and var f ? MathF.Min(8.6f, 1.5f + f * 1.6f) : 0;
                if (want == 0) Eye = game.Hunter.Feet + Scale(hunter.Ahead, 9);
                break;
            case Dogs.Lead:
                // Nose down, some metres ahead, and it waits for slow hunters.
                Low = Mix(Low, 1, .2f);
                var (next, lost) = game.Trail.Scent(Feet, hunter.Feet);
                if (lost) { Go(Dogs.Lost); game.Cue("whine", Feet); break; }
                if (next is not { } sign) { Go(Dogs.Heel); break; }
                // How far it leads along the way. Who runs past it gets overtaken again, and never leads it.
                float ahead = Far(Feet, hunter.Feet), lead = game.Trail.Lead(Feet, hunter.Feet);
                goal = game.Trail.Toward(Feet, sign);
                // Too far ahead it stops, looks back, and after a while it comes to fetch you.
                _waits = lead > (_waits ? 7 : 12) && ahead > 7;
                float left = Far(Feet, sign);
                if (_still > 110 && _waits && ahead > 8) _fetches = true; if (ahead < 4.5f) _fetches = false;
                if (_fetches) { Eye = goal = hunter.Feet; want = MathF.Max(4.6f, _pace + 1.2f); }
                else if (_waits) { Eye = hunter.Feet; want = 0; }
                else
                {
                    // It sweeps from side to side over the trail, and stops for a breath where the scent is strong.
                    if (left > 4 && lead > 3) goal += Scale(Right(Unit(Flat(goal - Feet))), SinCos(Ticks * .055).Sin * 1.5f);
                    if (_scent > 0) _scent--; else if (lead > 6 && left > 5 && Ticks % 190 == 120) _scent = 38;
                    Eye = goal; want = lead < 3.5f ? MathF.Min(8.6f, _pace + 3.4f) : _scent > 0 ? .25f : lead > 9 ? MathF.Max(1.7f, _pace * .8f) : MathF.Max(2.8f, _pace + .5f);
                }
                if (Ticks % 50 == 20 && want > 0) game.Cue("sniff", Feet, .5f);
                if (Far(Feet, sign) < 1.4f) { Go(Dogs.Point); Eye = sign; game.Cue("bark", Feet, .9f); }
                break;
            case Dogs.Point:
                Low = .6f;
                if (Ticks % 170 == 169) game.Cue("bark", Feet, .6f);
                if (game.Trail.Scent(Feet, hunter.Feet).Next is not { } s || Far(s, Feet) > 2.4f) Go(Dogs.Lead);
                break;
            case Dogs.Lost:
                Low = .8f;
                goal = Feet + Scale(Right(Ahead), 2); want = Ticks % 120 < 60 ? 1.1f : 0;
                if (Ticks % 200 == 100) game.Cue("whine", Feet, .7f);
                if (!game.Trail.Scent(Feet, hunter.Feet).Lost) Go(Dogs.Lead);
                // It does not know the way either. Whichever one you choose, it comes along at your side.
                else if (Far(Feet, hunter.Feet) is > 3.5f and var behind) { Eye = goal = hunter.Feet + Scale(Right(hunter.Ahead), 1.3f); want = MathF.Min(8.6f, _pace + (behind - 2.5f) * .8f); }
                break;
            case Dogs.Warn: if (Ticks % 80 == 5) game.Cue("growl", Feet); break;
            // After a pat it stays until you go on, and then it goes back to work by itself.
            case Dogs.Sit when _visit is { } visit: Eye = _host; if (Far(visit, Feet) > .5f) { goal = visit; want = MathF.Min(6.5f, 1.2f + Far(visit, Feet) * 1.4f); Ticks = 0; } break;
            case Dogs.Sit: Eye = hunter.Feet; if (Ticks > 50 && foe == null && game.Chapter is not (Chapter.Judge or Chapter.Clearing) && Far(Feet, hunter.Feet) > 2.6f) Go(game.Chapter == Chapter.Trail ? Dogs.Lead : Dogs.Heel); break;
            case Dogs.Fight:
                if (foe == null) { Go(Dogs.Heel); break; }
                Eye = foe.Feet;
                var off = Unit(Flat(Feet - foe.Feet));
                goal = foe.Feet + Scale(off, 3.6f) + Scale(Right(off), 2 * _side);
                want = 4.2f;
                if (Ticks % 210 == 0) _side = -_side;
                if (Ticks % 150 is 8 or 34 or 60) game.Cue("bark", Feet, 1);
                break;
            case Dogs.Spring:
                if (foe == null) { Go(Dogs.Heel); break; }
                Eye = foe.Feet; goal = foe.Feet; want = 10.5f;
                if (Far(Feet, foe.Feet) < 1.25f)
                {
                    if (foe.Bite()) { Go(Dogs.Hang); game.Cue("snarl", Feet, 1.2f); game.Once("The dog has it by the leg.", 80); } else Go(Dogs.Fight);
                }
                else if (Ticks > 150) Go(Dogs.Fight);
                break;
            case Dogs.Hang:
                if (foe == null) { Go(Dogs.Heel); break; }
                Feet = Ground.On(foe.Feet - Scale(foe.Ahead, .55f) + Scale(Right(foe.Ahead), .5f)); Eye = foe.Feet;
                if (Ticks % 28 == 0) game.Cue("snarl", Feet, .8f);
                if (Ticks % 40 == 20) foe.Gnaw();
                if (!foe.Bitten) Shaken();
                break;
            case Dogs.Hurt:
                goal = hunter.Feet; want = Far(Feet, hunter.Feet) > 4 && foe == null ? 2.2f : 0;
                if (foe != null && Far(Feet, foe.Feet) < 7) { goal = Feet + Scale(Unit(Flat(Feet - foe.Feet)), 3); want = 3; }
                if (Ticks % 160 == 90) game.Cue("whine", Feet, .6f);
                if (Ticks > 420) Go(foe != null ? Dogs.Fight : Dogs.Heel);
                break;
        }
        // Out of the water, it stops and shakes itself, as every dog does beside the one person who is dry.
        if (Feet.Y < 1.25f && MathF.Abs(Feet.Z - Valley.StreamZ) < 6) _wet = true; else if (_wet && MathF.Abs(Feet.Z - Valley.StreamZ) > 5 && Mood is (Dogs.Heel or Dogs.Lead or Dogs.Point)) { _wet = false; _shakes = 92; }
        if (_shakes > 0) { _shakes--; if (foe == null) want = 0; else _shakes = 0; }
        _speed = Mix(_speed, want, .15f);
        var way = Flat(goal - Feet);
        if (Length(way) > .15f && _speed > .1f)
        {
            Ahead = Turn(Ahead, Unit(way), .16f);
            Feet = Ground.Walk(Feet, Scale(Ahead, MathF.Min(_speed / 60, Length(way))), .3f);
            Gait += Far(Feet, Before);
        }
        else if (Far(Eye, Feet) > .3f) Ahead = Turn(Ahead, Unit(Flat(Eye - Feet)), .1f);
        Show();
    }

    /// <summary>A tick in which the world stands still.</summary>
    public void Hold() { (Before, AheadBefore) = (Feet, Ahead); Motion.Hold(); }

    /// <summary>What the body does, for the eye alone.</summary>
    private void Show()
    {
        var hunter = game.Hunter; float near = Far(Feet, hunter.Feet), pace = Far(Feet, Before) * 60; bool stands = pace < .25f;
        Vector3 face = hunter.Eyes, foe = game.Rival?.Feet + new Vector3(0, 1.4f, 0) ?? face; Vector3? watch = null; int since = Ticks;
        string? act = null;
        switch (Mood)
        {
            // It glances up at you now and then, and sits down when you stay.
            case Dogs.Heel: watch = Ticks % 260 < 70 && near < 6 ? face : null; if (stands && _still > 320) (act, since) = ("sit", _still - 320); break;
            case Dogs.Lead: if (_waits && !_fetches) { act = stands ? "wait" : null; watch = face; } else if (pace < 3.7f) act = "track"; break;
            // First it stares at the find, then it asks with its eyes whether you have seen it.
            case Dogs.Point: act = stands ? "point" : "track"; watch = Ticks > 130 && Ticks % 150 < 55 ? face : Eye + new Vector3(0, .15f, 0); break;
            case Dogs.Lost: act = "lost"; break;
            case Dogs.Warn: act = "growl"; watch = Eye + new Vector3(0, 1.2f, 0); break;
            case Dogs.Sit when _visit != null: act = stands ? _stroked ? "petted" : "sit" : null; watch = _host + new Vector3(0, .8f, 0); break;
            case Dogs.Sit: act = near < 2.2f && Ticks < 200 ? "petted" : "sit"; watch = near < 5 ? face : foe; if (act == "sit") since = Math.Max(0, Ticks - 200); break;
            case Dogs.Fight: act = Barking ? "bark" : "growl"; watch = foe; break;
            case Dogs.Spring: act = game.Rival is { } it && Far(Feet, it.Feet) < 2.6f ? "leap" : null; watch = foe; break;
            case Dogs.Hang: act = "hang"; break;
            case Dogs.Hurt: act = stands && Ticks % 260 > 110 ? "lick" : "hurt"; watch = face; break;
        }
        if (_shakes > 0) (act, since, watch) = ("shake", 92 - _shakes, null);
        Motion.Tick(new(Feet, MathF.Atan2(Ahead.X, -Ahead.Z), act, since, watch, near < 3 ? .5f : 0), p => Ground.On(p));
    }

    /// <summary>The beast shakes it off. A god shakes harder.</summary>
    public void Shaken()
    {
        if (Mood != Dogs.Hang) return;
        Feet = Ground.Walk(Feet, Scale(Unit(Flat(Feet - (game.Rival?.Feet ?? Feet + Ahead))), 1.6f), .3f);
        Rest = game.Nature.FearsDog ? 420 : 660;
        Go(Dogs.Fight);
        game.Cue("yelp", Feet, .8f);
    }
}
