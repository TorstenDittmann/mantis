using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Hounds;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>What the god does. While it <see cref="Regards"/> somebody it is still deciding whether it was meant politely.</summary>
internal enum Rite { Gone, Regards, Bows, Reaches, Takes, Cradles, Opens, Comes, Palm, Sweeps, Bitten, Shakes, Dizzy, Drops, Runs, Straightens, Calls, Kneels, Falls, Rises, Spreads, Clasps }

/// <summary>
/// The god nobody can name. It has eyes for one at a time, and steel does not bite what looks at it. Go low before it, and it is pleased and turns to your dog. Turn your back on it or kick over what was
/// brought to it, and it is insulted and turns to you. Whom it does not look at is free: the dog takes hold, and for three seconds it bleeds. Who keeps it turning makes it dizzy.
/// At half its strength it loses its dignity, runs on all fours and is ashamed, and it calls the dog in your voice.
/// </summary>
internal sealed class Sarugami : Foe
{
    public const int Head_ = 0, Chest = 1, Belly = 2, ArmL = 3, ArmR = 4, LegL = 5, LegR = 6; private const float Size = SaruBones.Size;
    private readonly ProjectGame _w; private readonly SeededRandom _dice;
    public Rite Mood { get; private set; } public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>Whether it looks at the dog, and not at you.</summary>
    public bool Dogward { get; private set; } = true;
    /// <summary>It has gone down on all fours once, and knows that you have seen it.</summary>
    public bool Ashamed { get; private set; }
    /// <summary>For the tests: how often it was insulted, was pleased, was bitten, grew dizzy, took the dog, and how often a blade slid off.</summary>
    public int Insults, Bows, Bites, Dizzies, Taken, Slid, Clasped, Spread, Seen;
    /// <summary>What was brought to it: where it stands, and since when it lies on the ground. Below 0 it stands.</summary>
    internal sealed class Gift(Vector3 at) { public readonly Vector3 At = at; public int Fell = -1; public Vector3 Way; public float Tips; }
    public readonly List<Gift> Gifts = [];
    /// <summary>The dog as it lies in the arm of the god. Its own body is away as long as that lasts.</summary>
    public readonly DogMotion Dog = new(3); public readonly DogSight Sight; public bool Holds => Mood is Rite.Cradles or Rite.Opens or Rite.Takes && Ticks > 24;
    /// <summary>Those who danced for it.</summary>
    public readonly Watchers Troop = new();
    private bool _hit, _own, _told, _looked = true; private int _wait = 120, _back, _low, _bit = -9999, _strikes, _anger, _since; private float _bled; private Vector3 _spot, _way; private readonly List<int> _turns = [];

    public Sarugami(ProjectGame w, int seed) : base(7)
    {
        _w = w; _dice = new SeededRandom(seed, 47); Health = 100; Sight = new(Dog);
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 3; i++) Gifts.Add(new(Ground.On(Shrine.On(s * (2.5f + .5f * (i % 2)), -6.2f - 3.1f * i))));
    }
    public override bool Here => Mood != Rite.Gone;
    public override bool Hostile => Mood is not (Rite.Gone or Rite.Kneels or Rite.Falls or Rite.Rises);
    public override bool Open => Mood is Rite.Bitten or Rite.Dizzy || Unguarded > 0;
    public override bool Reachable => Hostile && !Holds; public override bool Bitten => Mood == Rite.Bitten;
    /// <summary>It has eyes for one only, and steel does not bite what looks at it.</summary>
    public override (string Do, Vector3 At)? Helps => Open ? ("[fire] Cut now, it does not look at you", Heart)
        : Holds && Gifts.Where(g => g.Fell < 0).OrderBy(g => Far(g.At, _w.Hunter.Feet)).FirstOrDefault() is { } gift ? ("[look] It holds your dog. Kick over a basket", gift.At + new Vector3(0, .4f, 0))
        : Dogward ? ("It looks at your dog. Turn your back on it, that insults it", Heart) : Repairs.AtShrine(_w).FirstOrDefault() is { } mirror ? ("[look] Take the cloth off the mirror. It cannot stop looking at itself", mirror.At) : ("[low] Bow to it. Its eyes go to the dog and back, until it is dizzy", Heart);
    public override bool Fills => Mood != Rite.Clasps;
    public override Vector3 Striker => Mood == Rite.Runs ? Head : From(_pose.WristR);
    private Vector3 From(Vector3 p) => Feet + Scale(Right(Ahead), p.X * Size) + new Vector3(0, p.Y * Size, 0) - Scale(Ahead, p.Z * Size);
    public override Vector3 Head => Body[Head_].A; public override Vector3 Heart => Mix(Body[Chest].A, Body[Chest].B, .5f);
    public override float Force => 1 + .18f * Math.Min(_anger, 4);
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} {(Dogward ? "dog" : "you")} insults {Insults} bows {Bows} bites {Bites} dizzy {Dizzies} taken {Taken} slid {Slid} spread {Spread} clasped {Clasped} seen {Seen}{(Ashamed ? " ashamed" : "")}";
    public int SinceBite => Age - _bit;
    public void Go(Rite mood) { (Mood, Ticks, _hit) = (mood, 0, false); }
    public void Place(Vector3 at, Vector3 ahead) { Feet = Ground.On(at); Ahead = Unit(Flat(ahead)); (_from, _faced) = (Feet, Ahead); Go(Rite.Regards); Stand(); Array.Copy(Body, Before, Body.Length); }
    private void Says(string text, int ticks = 170) => _w.Speak(text, ticks);

    // ---------------------------------------------------------------- manners

    /// <summary>Its eyes go from one to the other. Five times in thirteen seconds is more than an old head can bear.</summary>
    private void Turns(bool dogward)
    {
        if (Dogward == dogward) return; Dogward = dogward; _since = Age; _turns.RemoveAll(t => Age - t > 780); _turns.Add(Age); if (_turns.Count < (Repairs.Bare(_w) ? 3 : 5)) return;
        _turns.Clear(); Dizzies++; _bled = 0; Go(Rite.Dizzy); _w.Cue("breath", Head, 1.4f); if (Dizzies == 1) _w.Once("It does not know any more where to look. Now.", 100);
    }
    /// <summary>Your back, or its baskets in the grass.</summary>
    private void Insulted(bool kicked)
    {
        if (!Hostile || Mood is Rite.Bitten or Rite.Dizzy or Rite.Drops or Rite.Opens or Rite.Runs) return; Insults++; _w.Cue("breath", Head, 1.2f);
        // It turns its back on nobody, and your back alone does not make it open its arm.
        if (Mood == Rite.Cradles || Mood == Rite.Takes) { if (kicked && Mood == Rite.Cradles) { Go(Rite.Opens); Says("“That was brought to me.”"); } return; }
        if (_w.Dog.Lent != null) { _w.Dog.Lent = null; _w.Dog.Go(Dogs.Fight); }
        _strikes = 0; if (!Dogward) { _anger++; _wait = Math.Min(_wait, 10); if (Mood == Rite.Regards) Go(Rite.Comes); return; }
        _anger = 0; _wait = 56; if (Insults == 1) Says("“One does not turn away from me.”"); Go(Rite.Comes); Turns(false);
    }
    private void Pleased()
    {
        Bows++; _anger = 0; _w.Cue("cloth", Heart, .7f); if (Bows == 1) Says("“You were taught well.”"); Go(Rite.Bows); Turns(true);
    }
    private void Mind(Hunter h)
    {
        var to = Flat(Feet - h.Feet); float far = Length(to), facing = Dot(Unit(to), h.Ahead);
        // One has to have looked at it before one can turn away from it.
        if (far < 10 && facing < -.25f && _looked) { if (++_back > 20) { (_back, _looked) = (0, false); Insulted(false); } } else { _back = 0; if (facing > .35f) _looked = true; }
        if (far < 9 && facing > .5f && h.Crouched && h.Act == Act.Ready && !h.Guarding) { if (++_low == 26 && !Dogward && Mood is Rite.Regards or Rite.Comes && !Dogward || _low == 26 && Mood == Rite.Palm && Ticks < 20) Pleased(); } else _low = 0;
        // What lies there is set upright again when nobody looks, by somebody small.
        foreach (var g in Gifts) if (g.Fell >= 0 && ++g.Fell > 1700 && Far(g.At, h.Feet) > 3) g.Fell = -1;
        DogsWill(h);
    }
    public bool Kick(Gift g) { if (g.Fell >= 0) return false; g.Fell = 0; g.Way = Unit(Flat(g.At - _w.Hunter.Feet)); _w.Cue("wood", g.At, 1); _w.Cue("thud", g.At, .6f); Insulted(true); return true; }

    /// <summary>The dog needs no order. It waits until those eyes are on you and it stands behind them.</summary>
    private void DogsWill(Hunter h)
    {
        var dog = _w.Dog; if (dog.Mood == Dogs.Away || Dogward || !dog.Ready || Mood is not (Rite.Comes or Rite.Palm or Rite.Sweeps or Rite.Straightens or Rite.Regards or Rite.Clasps) || Age - _since < 70 || Age - _bit < 340) return;
        if (Dot(Unit(Flat(dog.Feet - Feet)), Ahead) < .15f && _dice.Chance(Ashamed ? .025f : .05f)) { _own = true; dog.Go(Dogs.Spring); }
    }
    public override bool Bite()
    {
        bool own = _own; _own = false; if (Holds || Mood is Rite.Takes or Rite.Kneels or Rite.Dizzy) return false;
        // Whoever calls after it has learnt the call, sends the dog into its hand. So does whoever calls while it looks at the dog.
        if (Dogward || Ashamed && !own) { if (Ashamed && !own) _w.Once("It answers to every voice that sounds like yours.", 150); Take(); return false; }
        if (Mood is Rite.Runs or Rite.Drops or Rite.Bitten) return false; if (Mood == Rite.Clasps) LetsGo(false); Bites++; _bled = 0; _bit = Age; Go(Rite.Bitten); if (Bites == 1) _w.Once("It looks at you, and the dog has it. Now cut.", 110); return true;
    }
    public override void Gnaw() => Lose(.8f);
    private void Take() { Taken++; Go(Rite.Takes); _w.Dog.Lent = null; _w.Cue("yelp", _w.Dog.Feet, .7f); if (Taken == 1) Says("“Come. You are cold.”"); }
    private void Free()
    {
        var at = Ground.On(Feet + Scale(Ahead, 1.2f) + Scale(Right(Ahead), -.9f)); _w.Dog.Place(at, Dogs.Fight); _w.Dog.Rest = 100; _w.Cue("bark", at, 1);
    }

    // ---------------------------------------------------------------- what it does

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); (_from, _faced) = (Feet, Ahead); Ticks++; Age++; if (Mood == Rite.Gone) return; var h = _w.Hunter; if (Hostile) Mind(h);
        var dog = _w.Dog; var you = Flat(h.Feet - Feet); float far = Length(you), speed = 0, turn = .045f; var toward = Unit(you); var it = Flat(dog.Feet - Feet); var way = toward; Vector3? face = Dogward && dog.Mood != Dogs.Away ? Unit(it) : toward;
        switch (Mood)
        {
            case Rite.Regards:
                if (Age == 110 && !Favour.None && !Repairs.Bare(_w)) _w.Once("It holds its sleeve before its face when it turns to the altar.", 260);
                if (dog.Mood is Dogs.Away or Dogs.Hurt && Dogward) Turns(false); if (Ticks > (Dogward ? 70 : 150)) Go(Dogward ? Ashamed ? Rite.Calls : Rite.Reaches : Rite.Comes); break;
            // It answers a bow. A god has time.
            case Rite.Bows: face = Ticks < 74 ? toward : Unit(it); if (Ticks > 104) Go(Rite.Regards); break;
            // Slowly, and very gently, as one lifts a cup.
            case Rite.Reaches: Hand(it, 210, ref speed, ref way); break;
            case Rite.Calls:
                // Your own voice, from up there. The dog looks from one to the other, and goes.
                if (Ticks == 30) { _w.Cue("whistle", Head, 1); if (!_told) { _told = true; _w.Once("Somebody calls your dog. It is your voice.", 150); } }
                if (Ticks == 74 && dog.Mood is not (Dogs.Away or Dogs.Hurt)) dog.Lent = () => (Feet + Scale(Ahead, .4f), Ahead); if (Ticks > 74) Hand(it, 200, ref speed, ref way); break;
            case Rite.Takes: if (Ticks == 24) { dog.Go(Dogs.Away); _w.Cue("cloth", Heart, .8f); } if (Ticks > 90) { Go(Rite.Cradles); if (!Gifts.Exists(g => g.Fell < 0)) foreach (var g in Gifts) g.Fell = -1; } break;
            case Rite.Cradles:
                face = toward; turn = .02f; if (Ticks % 190 == 60) _w.Cue("whine", Heart, .8f); if (Ticks % 380 == 200) _w.Cue("bark", Heart, .7f);
                if (Ticks == 480) _w.Once("It holds your dog like a child. Each time it looks at the baskets, the dog barks.", 220); if (Ticks % 1500 == 1100) _w.Tell("Kick over a basket. It cannot bear that.", 220); break;
            case Rite.Opens: if (Ticks == 26) Free(); if (Ticks > 60) { _wait = 30; _strikes = 0; Go(Rite.Comes); Turns(false); } break;
            case Rite.Comes:
                if (_vain > 0) { _vain--; face = Unit(Flat(Repairs.Mirror - Feet)); turn = .08f; break; }
                speed = far > 3.5f ? far > 6 ? 3.4f : 2.5f : 0; if (Raised.On(_w, this) > .5f) { speed *= .4f; _wait = Math.Max(_wait, 24); }
                if (_strikes >= 2 && _anger == 0) { Go(Rite.Regards); Turns(true); break; }
                if (--_wait <= 0 && h.Act is not (Act.Down or Act.Thrown))
                {
                    if (Ashamed && far is > 3 and < 11) { _strikes++; Go(Rite.Runs); } else if (far < 3.9f) { _strikes++; bool holds = _held > 1 && _dice.Chance(Ashamed ? .55f : .45f); _held = holds ? 0 : _held + 1; Go(holds ? Rite.Spreads : _dice.Chance(.5f) ? Rite.Palm : Rite.Sweeps); }
                } break;
            // The hand comes down where you stood when it was highest.
            case Rite.Palm:
                if (Ticks < 46) _spot = h.Feet; else face = null; if (Ticks == 48) _w.Cue("whoosh", Head, 1.1f); if (Ticks == 58) { _w.Cue("slam", _spot, 1.1f); _w.Quake(_spot, .9f); } if (Ticks > 126) Rest(); break;
            // The sleeve goes round at the height of a head. Who goes low feels only the wind.
            case Rite.Sweeps: if (Ticks > 38) face = null; if (Ticks == 40) _w.Cue("cloth", Heart, 1.4f); if (Ticks == 44) _w.Cue("whoosh", Heart, 1); if (Ticks > 104) Rest(); break;
            // It opens both arms as wide as a gate. It means it kindly: it has held nobody for so long. Steel does not turn that away, and it reaches lower than anybody can duck.
            case Rite.Spreads:
                turn = Ticks < Opens ? .06f : 0; if (Ticks == 1) { Spread++; _w.Cue("breath", Head, 1.2f); if (Spread == 1) Says("“Let me hold you.”"); } if (Ticks == 20) _w.Cue("cloth", Heart, 1.3f);
                // Whoever stands between it and the bare mirror shows it whom it holds: nobody.
                if (Ticks == 48 && Repairs.Bare(_w) && Dot(Unit(Flat(Repairs.Mirror - Feet)), Ahead) > .45f) { Seen++; _w.Once("It sees its own arms in the mirror, and lets them sink.", 220); _anger = 0; Go(Rite.Straightens); break; } if (Ticks >= Opens) { face = null; way = Ahead; speed = Ticks < Opens + 12 ? 6.5f : 0; if (Ticks == Opens) _w.Cue("whoosh-big", Heart, 1); }
                if (Ticks > Opens + 84) Rest(); break;
            case Rite.Clasps: face = null; Hugs(h); break;
            case Rite.Bitten: face = null; if (Ticks > 184) { Go(Rite.Shakes); } break;
            case Rite.Shakes: face = null; if (Ticks > 44) { if (!Falls()) { Go(Rite.Regards); Turns(true); } } break;
            case Rite.Dizzy: face = null; if (Ticks > 290 && !Falls()) { _wait = 60; Go(Rite.Regards); } break;
            case Rite.Drops: face = null; if (Ticks == 20) { _w.Cue("slam", Feet, 1); _w.Quake(Feet, .7f); } if (Ticks > 110) { Go(Rite.Straightens); Says("“You did not see that.”"); } break;
            case Rite.Runs:
                if (Ticks < 34) { _way = toward; turn = .12f; } else { face = null; way = _way; speed = Ticks < 78 ? 9.5f : 0; if (Ticks % 13 == 0 && Ticks < 91) _w.Cue("tread", Feet, 1.1f);
                    // On wet ground it cannot stop, and slides on past you with stiff legs.
                    if (Ticks == 78) { _slips = _hit ? 0 : Blade.Slick.At(_w, Feet); if (_slips > .2f) { _w.Cue("slides", Feet, .6f + .5f * _slips); _w.Once("It slides on the wet ground. For a moment its back is open.", 280); } } if (Ticks >= 78 && _slips > .2f) speed = 9.5f * _slips * MathF.Max(0, 1 - (Ticks - 78) / 34f);
                    if (Ticks > 90 + (int)(26 * _slips)) { _slips = 0; Go(Rite.Straightens); } } break;
            // It stands up, pulls its robes straight, and hopes that nobody has looked.
            case Rite.Straightens: face = toward; turn = .02f; if (Ticks == 30) _w.Cue("cloth", Heart, .8f); if (Ticks > 130) { Turns(false); if (Mood == Rite.Straightens) Rest(); } break;
            case Rite.Kneels: face = far < 7 ? toward : null; Feet = Aftermath.Apart(Feet, Ahead, h, 3.7f, 1.9f, .55f, Ticks); break;
            // It falls past you and not onto you, with its face to your side.
            case Rite.Falls:
                if (Ticks == 1) _way = Unit(Scale(toward, .42f) - Scale(Right(toward), .90f)); face = Ticks < 50 ? _way : null; turn = .055f; float along = Math.Clamp(Dot(Flat(h.Feet - Feet), Ahead), 0, 3.0f); var off = Flat(h.Feet - Feet - Scale(Ahead, along)); if (Length(off) is > .01f and < 2.1f) h.Shove(Scale(Unit(off), .035f));
                if (Ticks == 54) { _w.Cue("slam", Heart, .9f); _w.Quake(Feet, .5f); } break;
            case Rite.Rises: face = toward; turn = .02f; Feet = Aftermath.Apart(Feet, Ahead, h, 4.6f, 4.2f, .55f, Ticks); if (Ticks == 20) _w.Cue("cloth", Heart, .8f); break;
        }
        // It is three and a half metres tall. Before it strikes it takes the step back that lets you see its face and its hand.
        if (Mood is Rite.Palm or Rite.Sweeps or Rite.Spreads && Blade.Room.Back(far, 3.3f, (Mood == Rite.Palm ? 46 : Mood == Rite.Sweeps ? 38 : Opens) - Ticks, 2.6f) is > 0 and var goes) { way = Scale(toward, -1); speed = goes; }
        if (Mood is Rite.Palm && Ticks > 84 || Mood == Rite.Sweeps && Ticks > 66) if (Blade.Room.Back(far, 3.0f, 60, 1.3f) is > 0 and var leaves) { way = Scale(toward, -1); speed = leaves; }
        if (face is { } to) Ahead = Turn(Ahead, to, turn); if (speed > 0) Feet = Ground.Walk(Feet, Scale(way, speed / 60 * (speed > 5 ? 1 : h.Snow.Slows(_w, Feet))), .55f); if (Hostile && far < 1.5f && Mood != Rite.Runs) h.Shove(Scale(far > .01f ? toward : Ahead, MathF.Min(.08f, (1.5f - far) * .3f)));
        Stand(); Shape(); Troop.Tick(_w, this);
        if (Holds) Dog.Tick(new(Lap, MathF.Atan2(Ahead.X, -Ahead.Z) + 1.25f, "lie", 400 + Age, Gifts.FirstOrDefault(g => g.Fell < 0)?.At ?? h.Eyes), p => p with { Y = Lap.Y });
    }
    /// <summary>The hand goes to the dog. The dog does not go away, because it has understood before you have.</summary>
    private void Hand(Vector3 it, int long_, ref float speed, ref Vector3 way)
    {
        var dog = _w.Dog; if (dog.Mood is Dogs.Away or Dogs.Hurt) { Go(Rite.Regards); return; } way = Unit(it); float left = Length(it); speed = left > 2.6f ? 2.1f : 0; if (Ticks == 40 && Taken == 0) _w.Once("It looks at your dog. Offend it: turn your back, or kick over the baskets.", 220); if (Ticks > long_ && left < 4.6f) Take();
    }
    private float _slips; private int _held = 1;
    /// <summary>How long its arms stand open, and how often it presses before it is content.</summary>
    public const int Opens = 66, Presses = 5, Press_ = 40;
    private void Hugs(Hunter h)
    {
        // You hang before its face. It rocks you.
        var hangs = Feet + Scale(Ahead, .54f * Size) + new Vector3(0, 1.10f + .05f * Exact.SinCos(Age * .06f).Sin, 0); h.Feet = Ticks < 16 ? Mix(h.Feet, hangs, .25f) : hangs; var to = Head - new Vector3(0, .70f, 0) - h.Eyes; double turns = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau); h.Yaw += turns * .22; h.Pitch += (Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - h.Pitch) * .22;
        if (Ticks == 30 && Clasped == 1) Says("“You are so cold. Stay.”"); if (Ticks > 20 && Ticks % Press_ == 0) { h.Bitten(Ashamed ? 22 : 18, Heart, "clasp"); _w.Cue("embrace-press", Heart, 1); if (h.Act != Act.Held) { Rest(); return; } } if (Ticks > Press_ * Presses + 20) { LetsGo(true); Rest(); }
    }
    private void LetsGo(bool puts) { var h = _w.Hunter; h.Freed(default); h.Feet = Ground.Walk(Feet + Scale(Ahead, 1.35f), default, .3f) with { Y = h.Feet.Y }; h.Throw(Scale(Ahead, puts ? .5f : 1.6f), .1f, 0); _w.Cue("cloth", Heart, 1); }
    /// <summary>Its arms do not open for steel, but a face so close to a blade does draw back.</summary>
    public override void Stabbed(int count) { if (Mood != Rite.Clasps) return; _w.Cue("cloth", Heart, .8f); if (count < 8) return; LetsGo(false); Says("“Even you.”"); Rest(); }
    /// <summary>With the mirror uncovered it looks over to itself after every blow, and whoever stands behind it then has its back.</summary>
    private int _vain;
    private void Rest() { if (Repairs.Bare(_w)) { _vain = 80; _w.Once("It looks past you, into the mirror.", 200); } _wait = (Ashamed ? 80 : 100) + _dice.Next(0, 70) - 12 * Math.Min(_anger, 4); Go(Rite.Comes); }
    /// <summary>It has eyes for one at a time, and a light is held up for it alone. So it looks into the flame and not at the dog, and is not even insulted.</summary>
    public override Minds Minds => Mood is Rite.Regards or Rite.Reaches or Rite.Calls or Rite.Comes ? Minds.Stares : Minds.Nothing;
    public override void Lit()
    {
        if (Dogward) { if (_w.Dog.Lent != null) { _w.Dog.Lent = null; _w.Dog.Go(Dogs.Fight); } (_strikes, _anger, _wait) = (0, 0, 70); Go(Rite.Comes); Turns(false); } _w.Once("It looks into your light, and sees nobody else.", 200);
    }
    private bool Falls() { if (Ashamed || Health > 50) return false; Ashamed = true; _w.Hush(); Go(Rite.Drops); return true; }
    /// <summary>Where the dog lies: in the arm, and before that in the hand that lifts it.</summary>
    public Vector3 Lap { get { float low = Mood == Rite.Takes ? 1 - Easing.Smooth((Ticks - 24) / 56f) : 0; return Feet + new Vector3(0, float.Lerp(1.10f, .34f, low) * Size, 0) + Scale(Ahead, float.Lerp(.42f, .86f, low) * Size) + Scale(Right(Ahead), -.02f * Size); } }

    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => _hit ? -1 : Mood == Rite.Palm && Ticks <= 58 ? 58 - Ticks : Mood == Rite.Sweeps && Ticks <= 47 ? 47 - Ticks : Mood == Rite.Runs && Ticks <= 40 ? 40 - Ticks : Mood == Rite.Spreads && Ticks <= Opens + 4 ? Opens + 4 - Ticks : -1;
    public override string NowComes => Mood switch { Rite.Palm => "slam", Rite.Sweeps => "sleeve", Rite.Runs => "leap", Rite.Spreads => "embrace", _ => "" }; public override bool CanTurn => Mood is not (Rite.Palm or Rite.Runs or Rite.Spreads);
    /// <summary>The palm comes down at the end of its lane, the run goes through all of it.</summary>
    public override Lands? Marks => _hit ? null : Mood switch
    {
        Rite.Palm when Ticks is > 0 and <= 61 => Blade.Lands.Lane(Feet, _spot + Scale(Unit(Flat(_spot - Feet)), 1.05f), 1.05f, 58 - Ticks, 58, Tone.Wind, 3),
        Rite.Runs when Ticks < 78 => Blade.Lands.Lane(Feet, Feet + Scale(Ticks < 34 ? Unit(Flat(_w.Hunter.Feet - Feet)) : _way, 9.5f / 60 * (78 - Math.Max(34, Ticks)) + 1.35f), 1.35f, 40 - Ticks, 40, Tone.Wind, 38),
        Rite.Spreads when Ticks <= Opens + 13 => Blade.Lands.Fan(Feet, Ahead, 2.5f + 6.5f / 60 * Math.Clamp(Opens + 12 - Ticks, 0, 12), .30f, Opens + 3 - Ticks, Opens, Tone.Wind, 10), _ => null
    };
    public override void Touch()
    {
        var h = _w.Hunter; if (_hit || h.Act is Act.Down or Act.Held || h.Flying) return; var to = Flat(h.Feet - Feet); float far = Length(to);
        if (Mood == Rite.Palm && Ticks is >= 58 and <= 61 && Far(h.Feet, _spot) < 1.05f) { _hit = true; h.Struck(22, Feet, false, "slam"); }
        else if (Mood == Rite.Sweeps && Ticks is >= 45 and <= 53 && far < 4.3f && !h.Crouched && Dot(Unit(to), Ahead) > .05f) { var a = h.Struck(17, Feet, true, "sleeve"); if (a == Answer.Miss) return; _hit = true; }
        else if (Mood == Rite.Spreads && Ticks is >= Opens + 3 and <= Opens + 13 && far < 2.5f && Dot(Unit(to), Ahead) > .30f && !h.Dodging) { Clasped++; h.Seated = false; h.Seized(); _w.Cue("embrace", Heart, 1); Go(Rite.Clasps); }
        else if (Mood == Rite.Runs && Ticks is >= 34 and < 80 && far < 1.35f) { if (h.Struck(20, Feet, false, "leap") != Answer.Miss) _hit = true; }
    }

    private const float Most = 13, Reels = 11;
    private float Lose(float cost)
    {
        cost = MathF.Min(cost, (Mood == Rite.Dizzy ? Reels : Ashamed ? Most * 1.25f : Most) - _bled); if (!Ashamed) cost = MathF.Min(cost, Health - 46); if (cost <= 0) return 0; _bled += cost; Health -= cost; if (Health > 0) return cost;
        if (Mood == Rite.Clasps) LetsGo(false); Health = 0; Go(Rite.Kneels); _w.Hush(); _w.Cue("breath", Head, 1.3f); Says("“Say it. Please. Somebody must still know it.”", 260); return cost;
    }
    public override Blade.Coat Wears(int part) => Blade.Coat.Cloth; public override Blade.Drift? Drifts => Blade.Drift.Blossom; public override float Recoils => .9f;
    public override void Topples(Vector3 at) { if (Mood is Rite.Runs or Rite.Drops) return; if (Mood == Rite.Clasps) LetsGo(false); _bled = 0; Go(Rite.Dizzy); Ticks = 150; _w.Cue("breath", Head, 1.4f); }
    public override void Anew(int ticks) { if (Open) (_bled, Ticks) = (0, Math.Max(2, Ticks - ticks)); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Hostile) return 0; if (Open) { float cost = force * .55f * (part is Head_ or Chest ? 1.2f : 1); Hurt[part] += cost; _w.Cue("flesh", at, .7f); return MathF.Max(.1f, Lose(cost)); }
        Slid++; _w.Cue("cloth", at, 1); _w.Cue("block", at, .5f); if (Slid is 3 or 12) _w.Tell(Holds ? "Steel does not open that arm. It looks at the baskets again and again." : "The blade slides off. Steel bites a god only where the dog hangs.", 200); return 0;
    }
    public override void Named(bool right) => Says("“No. That was somebody else.”");

    // ---------------------------------------------------------------- the body

    /// <summary>How far it is down on its hands or its knees, from 0 to 1.</summary>
    public float Low { get; private set; }
    private void Stand()
    {
        Feet.Y = Ground.Floor(Feet); bool four = Mood is Rite.Runs or Rite.Drops && Ticks > 12; Low = Mix(Low, Mood is Rite.Dizzy or Rite.Kneels or Rite.Falls ? 1 : four ? .7f : 0, .10f);
        Vector3 P(float x, float y, float z) => Feet + Scale(Right(Ahead), x * Size) + new Vector3(0, y * Size, 0) + Scale(Ahead, z * Size); float hip = Mix(.90f, .36f, Low), lean = four ? .50f : Mix(.05f, .14f, Low), tall = four ? .16f : .44f;
        Body[Head_] = new(P(0, hip + tall + .20f, lean + .16f), P(0, hip + tall + .26f, lean + .12f), .28f); Body[Chest] = new(P(0, hip + tall * .5f, lean * .6f), P(0, hip + tall, lean), .42f); Body[Belly] = new(P(0, hip, 0), P(0, hip + tall * .5f, lean * .5f), .38f);
        foreach (int s in (int[])[0, 1]) { float x = s == 0 ? -1 : 1; Body[ArmL + s] = new(P(.20f * x, hip + tall * .9f, lean), P(.26f * x, MathF.Max(.1f, hip - .1f), lean + .16f), .20f); Body[LegL + s] = new(P(.11f * x, .04f, Low * .10f), P(.10f * x, hip, 0), .26f); }
    }

    /// <summary>What only the picture knows.</summary>
    private readonly SaruMotion _motion = new(); private readonly Soles _soles = new(Size); private readonly SkinPose?[] _poses = new SkinPose?[3]; private SatoriPose _pose = SaruPose.Stand; private int _posed = -1; private float _gallop;
    private Vector3 Local(Vector3 at) { var o = at - Feet; return new Vector3(Dot(Flat(o), Right(Ahead)), o.Y, -Dot(Flat(o), Ahead)) / Size; }
    private void Shape()
    {
        if (_posed == Age) return; bool cut = _posed < 0; _posed = Age; var h = _w.Hunter; var want = _motion.Want; Array.Clear(want); void Face(string shape, float much) => want[Array.IndexOf(SatoriFace.Shapes, shape)] = Math.Clamp(much, 0, 1);
        float quick = .10f, t = Ticks, breath = MathF.Sin(Age * .03f); var p = SaruPose.Stand; p.Hips.Y += .006f * breath; float went = Far(Feet, _from) * 60; bool steps = true;
        static float S(float x) => Easing.Smooth(x); Vector3 Gaze(Vector3 at, float most = .9f) { var o = Local(at) - (p.Hips + new Vector3(0, .62f, -.10f)); o = Unit(o); return new(Math.Clamp(o.X, -most, most), Math.Clamp(o.Y, -.85f, .4f), -MathF.Max(.35f, MathF.Abs(o.Z))); }
        void Arms(Vector3 left, Vector3 right, Vector3 along, float curl) { p.WristL = left; p.WristR = right; p.AlongL = along; p.AlongR = along with { X = -along.X }; p.PalmL = new(.8f, 0, .5f); p.PalmR = new(-.8f, 0, .5f); p.CurlL = p.CurlR = curl; p.ElbowL = new(-1, -.2f, .5f); p.ElbowR = new(1, -.2f, .5f); }
        void Fours(float run)
        {
            float a = _gallop, l = MathF.Sin(a), r = MathF.Sin(a + 2.2f), back = MathF.Sin(a + 3.6f); p.Hips = new(0, .60f + .05f * back * run, .30f); p.Waist = new(0, .30f + .10f * back * run, -1); p.Spine = new(0, .34f, -1); p.Front = new(0, -.05f, -1); steps = false;
            Arms(new(-.24f, .05f + .20f * MathF.Max(0, MathF.Cos(a)) * run, -.92f - .34f * l * run), new(.24f, .05f + .20f * MathF.Max(0, MathF.Cos(a + 2.2f)) * run, -.92f - .34f * r * run), new(.05f, -.45f, -.9f), .55f); p.PalmL = p.PalmR = new(0, -.8f, .5f); p.KneeL = new(-.6f, .1f, -1); p.KneeR = new(.6f, .1f, -1);
            p.FootL = new(-.16f, .10f * MathF.Max(0, MathF.Cos(a + 3.4f)) * run, .16f - .26f * MathF.Sin(a + 3.4f) * run); p.FootR = new(.16f, .10f * MathF.Max(0, MathF.Cos(a + 3.9f)) * run, .16f - .26f * MathF.Sin(a + 3.9f) * run);
        }
        void Knees() { p.Hips = new(0, .40f, .12f); p.Waist = new(0, 1, -.10f); p.Spine = new(0, 1, -.22f); p.KneeL = new(-.35f, -.6f, -1); p.KneeR = new(.35f, -.6f, -1); p.FootL = new(-.15f, .02f, .50f); p.FootR = new(.15f, .02f, .50f); Arms(new(-.13f, .40f, -.30f), new(.13f, .40f, -.30f), new(.45f, -.35f, -.8f), .20f); p.ElbowL = new(-.55f, -.9f, .35f); p.ElbowR = new(.55f, -.9f, .35f); steps = false; }
        var dog = _w.Dog.Feet + new Vector3(0, .5f, 0); p.Front = Gaze(Dogward && _w.Dog.Mood != Dogs.Away ? dog : h.Eyes); p.Lids = .55f; if (Raised.On(_w, this) is > 0 and var sees) { p.Front = Vector3.Lerp(p.Front, Gaze(h.Lamp.At), sees); p.Lids += .4f * sees; Face("lift", sees); }
        switch (Mood)
        {
            case Rite.Regards: Face("lift", .4f); break;
            case Rite.Bows: float down = S(t / 36) * (1 - S((t - 66) / 36)); p.Waist = Vector3.Lerp(p.Waist, new(0, .75f, -1), down); p.Spine = Vector3.Lerp(p.Spine, new(0, .40f, -1), down); p.Hips += new Vector3(0, -.02f, .13f) * down; p.Front = Vector3.Lerp(p.Front, new(0, -.9f, -.6f), down); p.Lids = .55f - .4f * down; p.WristL.Y -= .10f * down; p.WristR.Y -= .10f * down; Face("smile", .5f); quick = .2f; break;
            case Rite.Reaches or Rite.Calls or Rite.Takes:
                if (Mood == Rite.Calls && t < 74) { p.WristR = new(.10f, 1.40f, -.42f); p.AlongR = new(-.4f, .8f, -.3f); p.PalmR = new(-.2f, 0, 1); p.Mouth = S((t - 20) / 8) * (1 - S((t - 60) / 10)) * .5f; p.Front = p.Front with { Y = .1f }; quick = .14f; break; }
                float go = Mood == Rite.Takes ? 1 - S((t - 24) / 50) : S((t - (Mood == Rite.Calls ? 74 : 0)) / 130); var to = Local(Mood == Rite.Takes && t > 24 ? Lap : dog); float reach = MathF.Min(1, .95f / MathF.Max(.2f, new Vector2(to.X, to.Z).Length())); to = new(to.X * reach, MathF.Max(.12f, to.Y), to.Z * reach);
                p.Waist = Vector3.Lerp(p.Waist, new(0, .55f, -.95f), go); p.Spine = Vector3.Lerp(p.Spine, new(0, .45f, -1), go); p.Hips += new Vector3(0, -.24f, .16f) * go; p.WristR = Vector3.Lerp(new(.16f, .95f, -.34f), to, Mood == Rite.Takes && t <= 24 ? 1 : MathF.Max(go, Mood == Rite.Takes ? .5f : 0)); p.AlongR = new(-.05f, -.45f * go, -1); p.PalmR = new(-.35f, .75f, .2f); p.CurlR = Mood == Rite.Takes ? .6f : .22f; p.WristL = Vector3.Lerp(p.WristL, new(-.26f, .62f, -.20f), go); p.ElbowR = Mood == Rite.Takes ? new(1, -.5f, .1f) : new(1, .2f, .3f);
                if (Mood == Rite.Takes) { p.WristL = Vector3.Lerp(p.WristL, new(-.02f, 1.02f, -.44f), 1 - go); p.AlongL = new(1, .05f, -.25f); p.PalmL = new(0, 1, .2f); } Face("worry", .5f); Face("smile", .4f); p.Tilt = .15f * go; quick = .12f; break;
            case Rite.Cradles or Rite.Opens:
                float rock = MathF.Sin(Age * .035f), open = Mood == Rite.Opens ? S(t / 22) : 0; p.Hips.X += .035f * rock; p.Twist = .10f * rock; p.WristL = Vector3.Lerp(new(.06f, 1.00f, -.46f), new(-.62f, .95f, -.45f), open); p.AlongL = Vector3.Lerp(new(1, .10f, -.15f), new(-.3f, .2f, -1), open); p.PalmL = Vector3.Lerp(new(0, .8f, .55f), new(.6f, .6f, 0), open); p.ElbowL = new(-1, -.4f, .1f); p.WristR = Vector3.Lerp(new(-.02f, 1.20f, -.50f), new(.60f, 1.25f, -.40f), open); p.AlongR = new(-1, -.10f, -.1f); p.PalmR = new(0, -.7f, .7f); p.CurlL = .25f; p.CurlR = .2f;
                bool baskets = Ticks % 380 is > 170 and < 260; p.Front = open > 0 ? Gaze(h.Eyes) : baskets && Gifts.Find(g => g.Fell < 0) is { } g ? Gaze(g.At) : new(-.10f, -.55f, -.8f); p.Lids = open > 0 ? 1 : .4f; Face("smile", open > 0 ? 0 : .6f); Face("brow", open); Face("bare", open * .6f); p.Mouth = .3f * open; quick = open > 0 ? .25f : .07f; break;
            case Rite.Comes: Arms(new(-.34f, .62f, -.12f), new(.34f, .62f, -.12f), new(.05f, -1, -.25f), .35f); p.WristL.Z += _soles.Arms * .16f; p.WristR.Z -= _soles.Arms * .16f; p.Spine = new(0, 1, -.34f); Face("brow", .8f); Face("squint", .4f); break;
            case Rite.Palm:
                float up = S(t / 44), hit = S((t - 47) / 11), back = S((t - 84) / 36); Arms(new(-.40f, .70f, .05f), new(.34f, .62f, -.12f), new(.05f, -1, -.25f), .35f); var spot = Local(_spot); spot *= MathF.Min(1, 1.10f / MathF.Max(.2f, new Vector2(spot.X, spot.Z).Length())); spot.Y = .055f;
                var high = new Vector3(.44f, 1.80f, -.34f); p.WristR = Vector3.Lerp(Vector3.Lerp(p.WristR, high, up), spot + new Vector3(0, 0, .12f), hit); p.WristR = Vector3.Lerp(p.WristR, new(.34f, .62f, -.12f), back); p.AlongR = Vector3.Lerp(Vector3.Lerp(p.AlongR, new(0, 1, -.1f), up), new(0, -.12f, -1), hit); p.PalmR = Vector3.Lerp(new(-.1f, -.1f, -1), new(0, -1, .1f), hit); p.CurlR = .05f; p.ElbowR = new(1, .3f, .2f);
                p.Waist = Vector3.Lerp(new(0, 1, .10f * up), new(0, .62f, -.95f), hit * (1 - back)); p.Spine = Vector3.Lerp(new(.08f * up, 1, .10f * up), new(0, .5f, -1), hit * (1 - back)); p.Hips += new Vector3(0, -.22f, .10f) * hit * (1 - back); p.Twist = .30f * up * (1 - hit); Face("brow", up); Face("bare", hit * (1 - back)); p.Mouth = .4f * hit * (1 - back); p.Lids = 1; quick = Ticks is > 46 and < 62 ? .62f : .17f; break;
            case Rite.Sweeps:
                float draw = S(t / 38), swing = S((t - 41) / 13), home = S((t - 66) / 34); Arms(new(-.36f, .70f, 0), new(.34f, .62f, -.12f), new(.05f, -1, -.25f), .35f); float round = float.Lerp(1.22f, -.85f, swing); var out_ = new Vector3(MathF.Sin(round) * 1.06f, float.Lerp(1.02f, .66f, MathF.Sin(MathF.PI * swing)), -MathF.Cos(round) * 1.06f);
                p.WristR = Vector3.Lerp(Vector3.Lerp(p.WristR, out_, draw), p.WristR, home); p.AlongR = Vector3.Lerp(new(MathF.Sin(round), -.05f, -MathF.Cos(round)), new(-.05f, -1, -.25f), home); p.PalmR = new(-MathF.Cos(round), 0, -MathF.Sin(round)); p.CurlR = .2f; p.Twist = Vector3.Lerp(new(.75f * draw, 0, 0), new(-.70f, 0, 0), swing).X * (1 - home); p.Hips.Y -= .10f * swing * (1 - home); Face("squint", draw); Face("brow", .7f); p.Lids = .9f; quick = Ticks is > 40 and < 58 ? .55f : .16f; break;
            case Rite.Spreads or Rite.Clasps:
                bool held = Mood == Rite.Clasps; float wide = held ? 0 : S(t / 40), shuts = held ? 1 : S((t - Opens) / 9), gives = held ? 0 : S((t - Opens - 44) / 36), press = held ? S(MathF.Max(0, 1 - MathF.Abs(t % Press_ - 2) / 12)) : 0, rocks = held ? MathF.Sin(Age * .06f) : 0; Arms(new(-.34f, .62f, -.12f), new(.34f, .62f, -.12f), new(.05f, -1, -.25f), .35f);
                var gate = new Vector3(-1.02f, 1.18f, -.12f); var clasp = new Vector3(.10f, .84f, -.78f + .06f * press); var l = Vector3.Lerp(Vector3.Lerp(p.WristL, gate, wide), clasp, shuts); var r = Vector3.Lerp(Vector3.Lerp(p.WristR, gate with { X = 1.02f }, wide), new(-.10f, .96f, -.80f + .06f * press), shuts); p.WristL = Vector3.Lerp(l, p.WristL, gives); p.WristR = Vector3.Lerp(r, p.WristR, gives);
                p.AlongL = Vector3.Lerp(new(-.9f, .25f, -.35f), new(.95f, 0, -.3f), shuts); p.AlongR = p.AlongL with { X = -p.AlongL.X }; p.PalmL = Vector3.Lerp(new(.2f, 0, -1), new(.1f, 0, 1), shuts); p.PalmR = p.PalmL with { X = -p.PalmL.X }; p.CurlL = p.CurlR = float.Lerp(.02f, .30f, shuts); p.ElbowL = new(-1, -.25f, .1f); p.ElbowR = new(1, -.25f, .1f);
                p.Hips += new Vector3(.03f * rocks, -.10f * shuts * (1 - gives), 0); p.Spine = new(.04f * rocks, 1, .10f * wide - .20f * shuts * (1 - gives)); p.Tilt = .16f * rocks + .10f * wide; Face("smile", held ? .9f : .8f * wide); Face("worry", .7f * wide + (held ? .5f : 0)); Face("sulk", gives); p.Lids = held ? .62f - .3f * press : .75f; if (held) p.Front = new(.06f * rocks, -.55f, -.85f); p.Mouth = held ? 0 : .15f * wide; quick = held ? .22f : Ticks is >= Opens and < Opens + 14 ? .55f : .15f; break;
            case Rite.Bitten or Rite.Shakes:
                float tug = MathF.Sin(Age * .16f), rip = Mood == Rite.Shakes ? S(t / 16) * (1 - S((t - 28) / 16)) : 0; Arms(new(-.62f, 1.10f + .10f * tug, -.30f), new(.62f, 1.18f - .12f * tug, -.24f), new(.5f, .7f, -.4f), .15f); p.Twist = .34f * tug + .7f * rip; p.Spine = new(.12f * tug, 1, .12f); p.Waist = new(-.08f * tug, 1, .06f); p.Front = new(.75f, -.55f + .15f * tug, -.45f); p.Lids = 1; p.Mouth = .55f; Face("bare", .9f); Face("worry", .7f); quick = .22f; break;
            case Rite.Dizzy: Knees(); float sway = MathF.Sin(Age * .055f), nod = MathF.Cos(Age * .047f); p.Spine += new Vector3(.20f * sway, 0, .12f * nod); p.Front = new(.5f * nod, -.35f + .2f * sway, -.85f); p.Tilt = .30f * sway; p.WristL = new(-.36f, .05f, -.42f); p.WristR = new(.16f, 1.22f, -.40f); p.AlongR = new(-.5f, .8f, .1f); p.PalmR = new(-.2f, 0, 1); p.Lids = .35f + .3f * sway; p.Mouth = .2f; Face("worry", .8f); quick = .13f; break;
            case Rite.Drops: Fours(0); p.Front = new(0, -.8f, -.6f); Face("worry", 1); Face("bare", .5f); p.Lids = .9f; quick = t < 24 ? .24f : .10f; break;
            case Rite.Runs: _gallop += t < 34 ? 0 : MathF.Min(.40f, went * .042f); Fours(t < 34 ? .15f : 1); if (t < 34) { p.Hips.Z += .10f * S(t / 30); p.Hips.Y -= .06f * S(t / 30); } Face("bare", 1); Face("brow", 1); p.Mouth = .7f; p.Lids = 1; quick = .30f; break;
            case Rite.Straightens: float pull = MathF.Sin(t * .11f); p.WristL = new(-.13f, 1.05f + .07f * pull, -.30f); p.WristR = new(.13f, 1.05f - .07f * pull, -.30f); p.AlongL = new(.7f, -.5f, -.1f); p.AlongR = new(-.7f, -.5f, -.1f); p.Front = new(.55f * MathF.Sin(t * .05f), -.45f, -.8f); p.Lids = .5f; Face("sulk", .9f); Face("worry", .5f); quick = .12f; break;
            // First the hands reach for the ground, then nothing holds the rest.
            case Rite.Falls: Knees(); float lies = S((t - 26) / 34); p.Hips = Vector3.Lerp(p.Hips, new(0, .20f, .34f), lies); p.Waist = Vector3.Lerp(p.Waist, new(0, .02f, -1), lies); p.Spine = Vector3.Lerp(p.Spine, new(.10f, -.10f, -1), lies); p.Front = Vector3.Lerp(new(0, -.5f, -1), new(1, .22f, .10f), lies); p.Twist = .55f * lies; p.Tilt = -.25f * lies; p.WristL = Vector3.Lerp(p.WristL, new(-.52f, .05f, -.95f), S(t / 40)); p.WristR = Vector3.Lerp(Vector3.Lerp(p.WristR, new(.40f, .05f, -.60f), S(t / 30)), new(.42f, .06f, .62f), S((t - 24) / 40)); p.ElbowR = Vector3.Lerp(p.ElbowR, new(.5f, .3f, .2f), lies); p.PalmL = p.PalmR = new(0, -1, .1f); p.AlongL = new(-.2f, 0, -1); p.AlongR = Vector3.Lerp(new(.1f, 0, -1), new(.15f, -.05f, 1), S((t - 20) / 30)); p.CurlL = p.CurlR = .30f; p.Lids = .5f - .32f * S((t - 150) / 120); p.Mouth = .15f * lies; quick = .16f; break;
            // It stands up straight, all four metres of it, and it bows first.
            case Rite.Rises: float deep = S((t - 130) / 50) * (1 - S((t - 250) / 50)); p.Waist = Vector3.Lerp(p.Waist, new(0, .60f, -1), deep); p.Spine = Vector3.Lerp(new(0, 1, -.02f), new(0, .25f, -1), deep); p.Hips += new Vector3(0, .02f - .02f * deep, .16f * deep); p.Front = Vector3.Lerp(p.Front, new(0, -1, -.5f), deep); p.Lids = .75f - .6f * deep; Face("smile", .6f); quick = .07f; break;
            case Rite.Kneels: Knees(); p.Front = new(0, -.35f + .2f * S((t - 60) / 120), -1); p.Lids = .5f; Face("worry", .8f); quick = .07f; break;
        }
        // Without the outer robes it is cold and small: it holds what is left together, and one knee gives way at every second step.
        int lost = Toll.Of(_motion.Lost, Health); if (lost > _motion.Lost && Age > 5) _w.Cue("cloth", Heart, 2); _motion.Lost = lost; if (lost > 1 && steps && Mood is Rite.Comes or Rite.Regards) { float drags = MathF.Max(0, _soles.Arms); p.WristL = new(.06f, 1.06f, -.24f); p.AlongL = new(1, .15f, -.1f); p.PalmL = new(0, 0, 1); p.Hips.Y -= .05f + .08f * drags; p.Spine += new Vector3(.10f + .14f * drags, 0, -.16f); }
        _pose = cut ? p : SatoriPose.Mix(_pose, p, quick); var q = _pose; if (steps) { _soles.Step(ref q, Feet, Ahead, cut || !_stood); if (_soles.Down >= 0 && went > .5f) _w.Cue("tread", _soles.At(_soles.Down), .45f); } _stood = steps; _motion.Blown = new Vector3(0, 0, MathF.Min(.0012f, went * .00012f)); _motion.Tick(q, cut);
    }
    private bool _stood = true;
    private Vector3 _from, _faced = new(0, 0, 1);

    public override void Draw(Canvas canvas)
    {
        if (Mood == Rite.Gone) return; var ahead = Vector3.Normalize(Vector3.Lerp(_faced, Ahead, canvas.Blend)); SaruLook.Draw(canvas, _motion, _poses, canvas.Between(_from, Feet), MathF.Atan2(-ahead.X, -ahead.Z), shine: .02f); if (Holds) Sight.Draw(canvas.Scene, canvas.Eye, canvas.Blend, "dog-in-the-arm");
    }
}
