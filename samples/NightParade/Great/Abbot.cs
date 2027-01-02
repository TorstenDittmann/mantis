using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>What the abbot does. From <see cref="Rises"/> to <see cref="Stalls"/> he is in the air.</summary>
internal enum Sermon { Gone, Waits, Walks, Pecks, Stuck, Buffets, Crouches, Rises, Circles, Hangs, Dives, Takes, Carries, Lands, Stalls, Crashes, Sprawls, GetsUp, Storm, Gales, Kneels, Falls, Bows }

/// <summary>
/// The abbot of the long wind. Every good blow is a good answer, and a good answer lifts him: he bleeds a little, is delighted, and comes back faster and from higher up. What hurts him is the ground.
/// Whoever steps out of the way of his dive, or stands there with the blade down and says nothing, lets him fall on his face. Whoever turns the wind against him drops him like a sack. Down there he is an old
/// man with two heavy wings, and steel bites. He turns back the fan that was turned last. One can tell him at any time that he is right.
/// </summary>
internal sealed partial class Abbot : Foe
{
    public const int Head_ = 0, Chest = 1, Belly = 2, WingL = 3, WingR = 4, LegL = 5, LegR = 6; private const float Size = TenguBones.Size;
    private readonly ProjectGame _w; private readonly SeededRandom _dice;
    public Sermon Mood { get; private set; } public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>How well he is contradicted, from 0 to 4. At 1 or less he stays on the ground and argues on foot.</summary>
    public int Pride { get; private set; } = 2;
    /// <summary>He has lost half of his strength, and has never enjoyed himself so much.</summary>
    public bool Glad { get; private set; }
    /// <summary>For the tests: how often he was answered, fell because nobody did, was dropped by the wind, had his beak in the ground, and hit you.</summary>
    public int Answers, Missed, Silences, Dropped, Stucks, Hits;
    private int _least => Glad ? 2 : 0; private float _bled, _most = 12; private bool _hit; private int _words, _silent, _last = -1, _back = -1, _pecks, _still; private readonly int[] _fans = new int[3];
    private Vector3 _go, _start, _spot, _dir = new(0, 0, 1), _stood; private float _side = 1; private int _long;
    /// <summary>The line of his dive over the ground, for the leaves. Null while nobody can know it.</summary>
    public (Vector3 From, Vector3 To)? Line => Mood == Sermon.Hangs || Mood == Sermon.Dives ? (Feet, _spot) : null;
    /// <summary>Where he will hang before he comes. One can see it by the way he flies.</summary>
    public Vector3 Goal => _start;

    /// <summary>For whoever has fallen twice. He lies there longer, and hears better what one says to him.</summary>
    public bool Patient { get; init; }
    public Abbot(ProjectGame w, int seed) : base(7) { _w = w; _dice = new SeededRandom(seed, 53); Health = 100; for (int i = 0; i < 3; i++) _fans[i] = LongWind.Tall(w, i); }
    public override bool Here => Mood != Sermon.Gone;
    public override bool Hostile => Mood is not (Sermon.Gone or Sermon.Kneels or Sermon.Falls or Sermon.Bows);
    public override bool Open => Mood is Sermon.Sprawls or Sermon.Stuck or Sermon.Crashes || Spent || Unguarded > 0 && !Flies;
    public bool Flies => Mood is >= Sermon.Rises and <= Sermon.Stalls;
    public override bool Treads => !Flies; public override bool Reachable => Mood is Sermon.Sprawls;
    /// <summary>Every good blow pleases him. What hurts him is the ground.</summary>
    public override (string Do, Vector3 At)? Helps => _asks || Top ? null : Mood == Sermon.Carries ? ("[fire] He has you. Stab, until he lets go", Heart) : Open && Unguarded == 0 ? ("[fire] Run to him and cut, while he lies there", Heart) : Flies && Repairs.AtHall(_w).FirstOrDefault() is { } bell ? ("[look] Pull the tongue up into the bell. Its sound throws him down", bell.At) : Flies ? ("[step] Let him dive, and step aside at the last moment", Heart) : ("[step] Step aside from his beak, and cut while it is stuck", Heart);
    public override bool Fills => true; public override Vector3 Striker => Mood == Sermon.Buffets ? Body[WingR].B : Head; public override Vector3 Head => Body[Head_].A; public override Vector3 Heart => Mix(Body[Chest].A, Body[Chest].B, .5f);
    /// <summary>He has come from up there, where it is dark, and has old eyes. He strikes where he saw you last.</summary>
    public override Minds Minds => !_asks && Mood is Sermon.Walks or Sermon.Pecks or Sermon.Hangs or Sermon.Dives ? Minds.Dazzled : Minds.Nothing; public override void Lit() { if (!_blinded) Says("“Take that away! I want to see who contradicts me!”"); _blinded = true; }
    private bool _blinded, _dazzled; private bool Blind => Raised.On(_w, this) > .5f;
    public override float Force => 1 + .12f * Math.Max(0, Pride - 2);
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} pride {Pride} answers {Answers} missed {Missed} silences {Silences} dropped {Dropped} stuck {Stucks} hits {Hits} taken {Taken} slid {Slid} helped {Helped}{(Top ? " top" : "")}{(Glad ? " glad" : "")}";
    public void Go(Sermon mood) { (Mood, Ticks, _hit) = (mood, 0, false); }
    public void Place(Vector3 at, Vector3 ahead) { Feet = Ground.On(at); Ahead = Unit(Flat(ahead)); (_from, _faced) = (Feet, Ahead); Go(Sermon.Waits); Stand(); Array.Copy(Body, Before, Body.Length); }
    private void Says(string text, int ticks = 170) => _w.Speak(text, ticks);
    private Vector3 Wind => LongWind.Blows(_w);

    // ---------------------------------------------------------------- one question, somewhere else

    private bool _asks, _told;
    /// <summary>He comes out of the dark with one question from his own fight: the beak, that one has to turn away. Whoever does so has answered, he bows and is gone. He takes no harm. Whoever has been struck four times is not asked again: he bows without a word.</summary>
    public void Ask(Vector3 at, Vector3 ahead) { Place(at, ahead); (_asks, Pride, _pecks, _wants) = (true, 1, 0, false); }
    /// <summary>He has had his answer.</summary>
    public bool Heard => _asks && Mood is Sermon.Bows or Sermon.Gone;
    private bool Asks_()
    {
        if (Mood == Sermon.Bows) { if (Ticks == 1 && _told) Says("“Yes,” he says. “That is what I meant.”", 200); if (Ticks > 300) Go(Sermon.Gone); return Mood == Sermon.Gone; }
        bool enough = _told || Hits >= 4; if (enough && (Mood != Sermon.Pecks || Ticks > 40)) { Go(Sermon.Bows); return false; } if (Mood is Sermon.Crouches or Sermon.Buffets or Sermon.Gales or Sermon.Rises) { _pecks = 0; Go(Sermon.Walks); } return false;
    }

    // ---------------------------------------------------------------- the argument

    /// <summary>Steel or a parry has met him well. That is an answer.</summary>
    private void Answered()
    {
        if (Unguarded > 0) return; /* He is busy with somebody else. */ Answers++; _silent = 0; if (Pride < 4) Pride++; _w.Cue("whoosh-big", Heart, .8f);
        if (Answers == 1) Says("“Good! Say that again!”"); else if (Answers == 4) Says("“Yes! No! Go on!”"); else if (Answers == 8 && Missed + Silences + Dropped < 3) _w.Tell("“You are only making him happy,” whispers somebody behind the paper. “Let him talk to nobody.”", 340);
    }
    /// <summary>Whether you have stood where you are for half a second, with the blade down.</summary>
    private bool Silent(Hunter h) => _still > 26 && !h.Guarding && h.Act == Act.Ready;
    private void Mind(Hunter h)
    {
        if (Far(h.Feet, _stood) > .025f || h.Guarding || h.Act != Act.Ready) _still = 0; else _still++; _stood = h.Feet;
        if (_turning.Count > 0) Turning(); else for (int i = 0; i < 3; i++) { int q = LongWind.Tall(_w, i); if (q != _fans[i]) { _fans[i] = q; if (q != 0) _last = i; } }
    }

    /// <summary>One does not walk away from an argument. Beyond the walls the wind turns against whoever tries it.</summary>
    private void Keeps(Hunter h)
    {
        if (_asks || !Hostile || h.Feet.Y > Yard + 3 || h.Act == Act.Held) return; var middle = LongWind.Home.On(0, 0, 3); var off = Flat(middle - h.Feet); float far = Length(off); if (far < 17 || h.Seated) return; h.Shove(Scale(Unit(off), .012f * MathF.Min(6, far - 17))); if (Age - _kept > 1500 && far > 18) { _kept = Age; _w.Cue("whoosh-big", h.Feet, .8f); _w.Tell("The wind does not let you go.", 160); }
    }
    private int _kept = -9999; private bool _wary, _twice, _rung;

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); (_from, _faced, _pitchWas, _rollWas) = (Feet, Ahead, _pitch, _roll); Ticks++; Age++; if (Mood == Sermon.Gone) return; var h = _w.Hunter; Mind(h);
        var you = Flat(h.Feet - Feet); float far = Length(you), speed = 0, turn = .06f; var toward = Unit(you); Vector3? face = toward; float floor = Ground.Floor(Feet); float slow = h.Snow.Slows(_w, Feet);
        Keeps(h); Slips(h); Heights(h); toward = Unit(Flat(h.Feet - Feet)); if (face != null) face = toward;
        if (_asks && Asks_()) return;
        switch (Mood)
        {
            case Sermon.Waits: if (Ticks == 40 && !_asks && !Favour.None && !Repairs.Rings(_w)) _w.Once("He looks at the corner of the roof, where the bell has no tongue.", 260); if (Ticks > 60) Go(Pride > 1 && !Top ? Sermon.Crouches : Sermon.Walks); break;
            // ---- On foot. He walks badly, and he is ashamed of it.
            case Sermon.Walks:
                speed = far > 1.75f ? Top ? 1.3f : 2.0f : 0; if (Ticks > 420 || _pecks >= (Top ? 2 : 3)) { Pride = Math.Max(Pride, 2); _pecks = 0; Go(Sermon.Crouches); break; }
                if (Ticks > 34 && far < 2.2f && h.Act is not (Act.Down or Act.Thrown)) { _pecks++; Go(_pecks == 2 && !_asks ? Top ? Sermon.Gales : Sermon.Buffets : Sermon.Pecks); } break;
            case Sermon.Pecks:
                if (Ticks < (Blind ? 14 : 30)) _spot = h.Feet; else face = null; if (Ticks == 4) _w.Cue("abbot-caw", Head, .5f); if (Ticks == 34) _w.Cue("whoosh", Head, .8f);
                if (Ticks == 42 && !_hit) { _w.Cue(Top ? "wood" : "stone", Under(_spot), .8f); Stucks++; Go(Sermon.Stuck); if (Stucks == 1) Says("“Mmpf.”", 90); break; } if (Ticks > 76) Go(Sermon.Walks); break;
            case Sermon.Stuck: face = null; if (Ticks == 1) _bled = 0; if (Ticks > 84) Go(Sermon.Walks); break;
            // Both wings at once. It does not hurt much, but it moves you.
            case Sermon.Buffets:
                if (Ticks == 30) { _w.Cue("whoosh-big", Heart, 1); _w.Cue("abbot-beat", Heart, 1); } if (Ticks > 28) face = null; if (Ticks is > 31 and < 50 && far < 5 && Dot(toward, Ahead) > .1f) h.Shove(Scale(toward, .07f * (1 - far / 6))); if (Ticks > 82) Go(Sermon.Walks); break;
            case Sermon.Gales: turn = .02f; Gales(h); break;
            // ---- In the air. He never stays up there long, he cannot bear to be alone.
            case Sermon.Crouches: _pecks = 0; if (Unguarded > 20) { Go(Sermon.Walks); break; } /* Without a guard he cannot jump off. */ if (Ticks == 16) { _w.Cue("abbot-beat", Heart, 1.2f); _w.Cue("whoosh", Heart, .7f); } if (Ticks > 20) { if (Repairs.Rings(_w)) _w.Cue("eaves-bell", Repairs.Bell, .7f); _go = Scale(Ahead, -1.2f) + new Vector3(0, 6.2f, 0); Go(Sermon.Rises); } break;
            case Sermon.Rises:
                // He goes back from you as he goes up, and beats three times.
                if (Ticks % 24 == 8) _w.Cue("abbot-beat", Heart, 1); var up = Unit(Scale(toward, -1)); Steer(new Vector3(up.X * 2.6f, Feet.Y - floor < 5 ? 5.6f : 1, up.Z * 2.6f), .05f); if (Ticks > (_twice ? 34 : 58)) Chooses(h); break;
            case Sermon.Circles:
            {
                face = null; var to = _start - Feet; float left = Length(to), fast = 8 + Pride; if (left < 2.2f || Ticks > 190) { Go(Sermon.Hangs); _w.Cue("abbot-caw", Head, 1); break; }
                // Round you and not over your head.
                var out_ = Unit(Flat(Feet - h.Feet)); var tang = Scale(Right(out_), _side); float near = Math.Clamp((9 - left) / 5, 0, 1); var way = Unit(Mix(Unit(tang + Scale(out_, (8.5f - far) * .25f)), Unit(to), near)); Steer(new(way.X * fast, Math.Clamp(to.Y * 1.2f, -4, 4), way.Z * fast), .07f); if (Ticks % 46 == 20) _w.Cue("abbot-beat", Heart, .8f);
                if (_back >= 0 && Ticks > 24) { LongWind.Turn(_w, _back, 0); _w.Cue("whoosh", LongWind.TallAt(_back), 1); _fans[_back] = 0; if (_words++ == 0) Says("“I like it better the other way.”"); _last = _back = -1; }
                break;
            }
            // For less than a second he hangs there, and one can see where he will come from, because the leaves make way.
            case Sermon.Hangs: if (Ticks < 12 || !Blind) _spot = h.Feet; else toward = Unit(Flat(_spot - Feet)); face = toward; turn = .2f; Fans(h, toward); Steer(Scale(Unit(Flat(Feet - h.Feet)), .9f), .12f); if (Ticks == Hang - 8) _w.Cue("abbot-dives", Feet, 1); if (Ticks > Hang) { _start = Feet; _dir = toward; _long = Math.Clamp((int)(Length(h.Feet - Feet) * (4.7f - .30f * Pride) * (With ? .84f : 1)), 26, 62); Go(_wants && !Top && h.Feet.Y < Yard + 3 && (Taken == 0 || _dice.Chance(.6f)) ? Sermon.Takes : Sermon.Dives); } break;
            case Sermon.Takes: face = null; Fetches(h); break;
            case Sermon.Carries: face = null; Carries(h); break;
            case Sermon.Lands: Alights(); turn = .1f; break;
            case Sermon.Dives:
            {
                if (Ticks == 1) _dazzled = Blind; if (Ticks <= 6 && !Blind) { _spot = h.Feet; _dir = Unit(Flat(_spot - _start)); } Ahead = Turn(Ahead, _dir, .2f); face = null; float k = Ticks / (float)_long; var end = Under(_spot + Scale(_dir, 1.4f)) + new Vector3(0, .15f, 0); var next = Bend(_start, Under(_spot - Scale(_dir, 3.2f)) + new Vector3(0, .1f, 0), end, k * (.62f + .38f * k)); _go = Scale(next - Feet, 60); Feet = next;
                // The wind stands against him. For a moment he hangs on it, and then nothing holds him.
                if (k is > .30f and < .75f && Against) { Dropped++; _w.Cue("cloth", Heart, 1.4f); _go = Scale(_go, .25f); if (Dropped == 1) _w.Once("The wind lets him fall.", 90); Pride = Math.Max(_least, Pride - 1); _back = _last; _most = 12; _wary = true; Go(Sermon.Stalls); break; }
                if (k > .45f && !_hit && !With && Silent(h) && _silent < 2 && Length(Flat(Heart - h.Feet)) < 2.6f) { Silences++; _silent++; _hit = true; _most = Top ? 8 : 12; if (Silences == 1) _w.Once("He waited for an answer.", 100); Falls_(); break; }
                if (k >= 1) { if (_hit) { Lifted(); break; }
                    // When he is glad he asks twice in one breath.
                    if (Glad && !_twice && _dice.Chance(.45f)) { _twice = true; _w.Cue("abbot-caw", Head, 1); Lifted(); break; } _twice = false; Missed++; _silent = 0; _most = 11; Falls_(); } break;
            }
            case Sermon.Stalls: face = null; Feet += Scale(_go, 1 / 60f); _go = new(_go.X * .97f, _go.Y - .30f, _go.Z * .97f); if (Feet.Y <= Ground.Floor(Feet) + .05f) { _dir = Ahead; _go = default; Go(Sermon.Crashes); _long = 0; } break;
            // ---- And down.
            case Sermon.Crashes:
                // The bell rings into his words, and he forgets where the ground is.
                face = null; if (Ticks == 1) { _bled = 0; if (_rung = !Top && Repairs.Rings(_w)) { _most *= 1.28f; _w.Cue("eaves-bell", Repairs.Bell, 1); _w.Once("The bell rings, and he does not hear where the ground is.", 200); } _w.Cue("abbot-falls", Feet, 1); _w.Quake(Feet, .45f); } if (!Top && Slides()) { Ticks = Math.Min(Ticks, 20); break; } if (_long > 0) Feet = Ground.Walk(Feet, Scale(_dir, .16f * MathF.Max(0, 1 - Ticks / 34f)), .5f); if (Ticks > 34) Go(Sermon.Sprawls); break;
            case Sermon.Sprawls: face = null; if (Ticks == 70) _w.Cue("breath", Head, .8f); if (Ticks > (_long == 0 ? 236 : Glad ? 180 : 206) + (_rung ? 40 : 0) + (Patient ? 80 : 0)) { if (!Glad && Health <= 52) { Glad = true; Go(Sermon.GetsUp); } else Go(Sermon.GetsUp); } break;
            case Sermon.GetsUp: turn = .03f; if (Ticks == 20) _w.Cue("cloth", Heart, .8f); if (Ticks > 58) { if (Glad && !_stormed) { _stormed = true; _wants = true; Pride = 3; Says("“Nobody has contradicted me like this for three hundred years!”", 260); Go(Sermon.Storm); } else Go(Pride > 1 && !(Top && _flown) ? Sermon.Crouches : Sermon.Walks); _flown = !_flown; } break;
            // He is so glad that all the fans turn at once.
            case Sermon.Storm:
                if (Ticks % 26 == 4) { _w.Cue("abbot-beat", Heart, 1.3f); _w.Cue("whoosh-big", Heart, 1); } if (Ticks == 40) { for (int i = 0; i < 3; i++) LongWind.Turn(_w, i, 0); _last = _back = -1; Array.Clear(_fans); } if (Ticks > 20 && far < 9) h.Shove(Scale(toward, .030f * (1 - far / 10))); if (Ticks > 130) Go(Sermon.Crouches); break;
            case Sermon.Kneels: turn = .03f; face = far < 8 ? toward : null; if (!Top) Feet = Aftermath.Apart(Feet, Ahead, h, 2.8f, 1.6f, .45f, Ticks); break;
            case Sermon.Falls: face = null; if (!Top) Feet = Aftermath.Apart(Feet, Ahead, h, 3.4f, 2.6f, .45f, Ticks); if (Ticks == 40) { _w.Cue("thud", Heart, .8f); _w.Cue("leaves", Heart, 1.2f); } break;
            case Sermon.Bows: turn = .04f; break;
        }
        if (face is { } look) Ahead = Turn(Ahead, look, turn); if (speed > 0) Feet = Ground.Walk(Feet, Scale(Ahead, speed / 60 * slow), .45f); if (Mood == Sermon.Crashes && Feet.Y > Yard + 1.1f) { } else if (!Flies) Feet.Y = Ground.Floor(Feet); else { float over = Roof(Feet); Feet.Y = MathF.Max(Feet.Y, over < Yard + 1.1f ? over : Mood is Sermon.Stalls or Sermon.Dives ? over : Mix(Feet.Y, over + 1.4f, .2f)); }
        Keeps_(); if (Hostile && !Flies && far < .8f && h.Act != Act.Held) h.Shove(Scale(far > .01f ? toward : Ahead, (.8f - far) * .3f)); Tilts(); Stand(); Shape();
    }
    private static float Roof(Vector3 p) => MathF.Max(LongWind.Roof(p.X, p.Z) ?? -99, Ground.Floor(p with { Y = p.Y + 9 })); private static float Yard => LongWind.Home.On(0, 0, 0).Y;
    /// <summary>No roof holds him. He slides down to the yard, his wings after him.</summary>
    private bool Slides()
    {
        float roof = Roof(Feet); if (roof < Yard + 1.1f && Feet.Y < Yard + 1.1f) return false; var in_ = Unit(Flat(LongWind.Home.On(0, 0, 3) - Feet)); Ahead = Turn(Ahead, in_, .04f); _dir = in_; if (Ticks % 9 == 0) _w.Cue("claws-bark", Feet, .7f); Feet += Scale(in_, .075f); Feet.Y = MathF.Max(Roof(Feet), Feet.Y - .17f); _long = Math.Max(_long, 1); return true;
    }
    private const int Hang = 40; private bool _stormed, _flown = true;
    /// <summary>The wind is behind him in his dive, or against him.</summary>
    private bool With => Dot(Wind, _dir) > .5f; private bool Against => Dot(Wind, _dir) < -.5f;
    private void Steer(Vector3 want, float quick) { _go = Mix(_go, want, quick); Feet += Scale(_go, 1 / 60f); if (Length(Flat(_go)) > 3) Ahead = Turn(Ahead, Unit(Flat(_go)), .09f); }
    private void Falls_() { if (!Glad || Pride > 2) Pride = Math.Max(_least, Pride - 1); _long = 1; Go(Sermon.Crashes); }
    private void Lifted() { _go = new(_dir.X * 7, 5, _dir.Z * 7); Go(Sermon.Rises); }
    private static bool Clear_(Vector3 p) { var o = p - LongWind.Home.At; var a = Unit(Flat(LongWind.Home.On(1, 0, 0) - LongWind.Home.On(0, 0, 0))); var b = Unit(Flat(LongWind.Home.On(0, 0, 1) - LongWind.Home.On(0, 0, 0))); return Dot(Flat(o), b) is > -10.5f and < 25 && MathF.Abs(Dot(Flat(o), a)) < 17 && LongWind.Roof(p.X, p.Z) == null; }
    /// <summary>Where he will come from. The better he is contradicted, the more he cares for having the wind behind him.</summary>
    private void Chooses(Hunter h)
    {
        if (Aloft(h.Feet) && h.Act != Act.Held) Top = true;
        if (Top)
        {
            // Up there he comes along the ridge, and he takes the longer way to you.
            for (int i = 0; i < 3; i++) if (LongWind.Tall(_w, i) != 0) { LongWind.Turn(_w, i, 0); _fans[i] = 0; } _last = _back = -1;
            float own = At_(h.Feet), s = MathF.Abs(own) > 1.2f ? -MathF.Sign(own) : _dice.Chance(.5f) ? 1 : -1; _start = h.Feet + Scale(Axis, s * 9.5f); _start.Y = Middle.Y + 4.4f + .3f * Pride; var o_ = Flat(Feet - h.Feet); _side = Dot(Right(Unit(o_)), Scale(Axis, s)) >= 0 ? 1 : -1; _wary = false; Go(Sermon.Circles); return;
        }
        var wind = Wind; var from = !_wary && (_silent >= 2 || _dice.Chance(.25f + .15f * Pride)) ? Scale(wind, -1) : _dice.Chance(.5f) ? Right(wind) : Scale(Right(wind), -1); // Never from over the hall or from behind the walls: there he would hang in the roof or in a tree.
        for (int i = 0; i < 4 && !Clear_(h.Feet + Scale(from, 9.5f)); i++) from = Right(from); _start = (h.Feet + Scale(from, 9.5f)) with { Y = Yard + 5.6f + .5f * Pride };
        var o = Flat(Feet - h.Feet); _side = Dot(Right(Unit(o)), from) >= 0 ? 1 : -1; _wary = false; Go(Sermon.Circles);
    }

    /// <summary>Ticks until the blow is there.</summary>
    /// <summary>The tick of a dive in which his beak is where you stand.</summary>
    private int Arrives => (int)(_long * .83f);
    public override int Soon => _hit ? -1 : Mood == Sermon.Pecks && Ticks <= 35 ? 35 - Ticks : Mood == Sermon.Buffets && Ticks <= 34 ? 34 - Ticks : Mood is Sermon.Dives or Sermon.Takes && Ticks <= Arrives ? Arrives - Ticks : -1;
    /// <summary>A blade turns his beak, and not his open hands.</summary>
    public override bool CanTurn => Mood != Sermon.Takes;
    public override Lands? Marks => _hit ? null : Mood switch
    {
        Sermon.Buffets => Blade.Lands.Fan(Feet, Ahead, 2.9f, .1f, 33 - Ticks, 33, Tone.Wind, 9),
        Sermon.Hangs => Blade.Lands.Lane(Feet, _w.Hunter.Feet + Scale(Unit(Flat(_w.Hunter.Feet - Feet)), 1.4f), 1.15f, Hang + 32 - Ticks, Hang + 32, Tone.Wind), Sermon.Takes when Ticks > 0 => Blade.Lands.Lane(_start, _spot + Scale(_dir, 1.2f), 1.35f, 44 - Ticks, 44, Tone.Wind, 21), Sermon.Dives => Blade.Lands.Lane(_start, _spot + Scale(_dir, 1.4f), 1.15f, (int)(_long * .7f) - Ticks, (int)(_long * .7f) + Hang, Tone.Wind, _long / 3), _ => null
    };
    public override void Touch()
    {
        var h = _w.Hunter; if (_hit || h.Act is Act.Down or Act.Held || h.Flying) return; var to = Flat(h.Feet - Feet); float far = Length(to);
        if (Mood == Sermon.Dives && Ticks > _long / 2 && Length(Flat(Heart - h.Feet)) < 1.15f && Feet.Y - h.Feet.Y < 1.4f)
        {
            if (h.Dodging) return; _hit = true; var a = h.Struck(With ? 26 : 22, Feet - Scale(_dir, 2), true, "dive"); if (a == Answer.Parried && _dazzled) { _w.Once("He did not see the steel, and runs into it.", 160); _most = 11; Falls_(); } else if (a == Answer.Parried) { Answered(); Lifted(); } else if (a != Answer.Miss) { Hits++; if (Hits == 1) Says("“You did not mean that.”"); Lifted(); }
        }
        else if (Mood == Sermon.Pecks && Ticks is >= 35 and <= 39 && Far(h.Feet, _spot) < .75f && far < 2.7f) { var a = h.Struck(12, Feet, true, "peck"); if (a == Answer.Miss) return; _hit = true; if (a == Answer.Parried) { Answered(); _told = true; } else Hits++; }
        else if (Mood == Sermon.Buffets && Ticks is >= 33 and <= 42 && far < 2.9f && Dot(Unit(to), Ahead) > .1f) { var a = h.Struck(9, Feet, true, "wing"); if (a == Answer.Miss) return; _hit = true; if (a == Answer.Parried) Answered(); }
    }

    private float Lose(float cost, float most)
    {
        cost = MathF.Min(cost, most + (Patient ? 6 : 0) - _bled); if (!Glad) cost = MathF.Min(cost, Health - 48); /* Up there he still has somebody in his hands, so it ends on the ground. */ if (Flies) cost = MathF.Min(cost, Health - 1); if (cost <= 0) return 0; _bled += cost; Health -= cost; if (Health > 0) return cost;
        Health = 0; Go(Sermon.Kneels); _w.Hush(); _w.Cue("breath", Head, 1.2f); Says("“And now?” he asks. He really wants to know.", 260); return cost;
    }
    public override Blade.Coat Wears(int part) => Blade.Coat.Feather; public override Blade.Drift? Drifts => Blade.Drift.Maple; public override float Recoils => .7f;
    /// <summary>He had thought of everything that one can answer him, but not of somebody else. It is no answer, so it does not please him.</summary>
    public override bool Airborne => Flies;
    public override void Topples(Vector3 at) { if (Mood is Sermon.Sprawls or Sermon.Crashes or Sermon.Stalls) return; _most = 11; if (Flies) { Pride = Math.Max(_least, Pride - 1); _go = Scale(_go, .25f); Go(Sermon.Stalls); return; } _dir = Unit(Flat(Feet - at)); Falls_(); }
    public override void Anew(int ticks) { if (Open && !Spent) (_bled, Ticks) = (0, Math.Max(2, Ticks - ticks)); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Hostile) return 0; float cost = force * (part is Head_ or Chest ? .60f : part is WingL or WingR ? .35f : .5f); _w.Cue("flesh", at, .7f);
        if (Open || Unguarded > 0) { if (Mood is Sermon.Sprawls or Sermon.Crashes) cost *= Patient ? 2.2f : 1.8f; Hurt[part] += cost; return MathF.Max(.1f, Lose(cost, Mood == Sermon.Stuck ? 3 : Spent ? 5 : _most)); }
        if (_asks) return .1f;
        if (how == "arrow" && Flies && Mood != Sermon.Stalls) { Answered(); return .1f; }
        if (Mood is Sermon.GetsUp or Sermon.Storm or Sermon.Stalls or Sermon.Carries) return .1f;
        // Well said. He bleeds a little, and up he goes.
        Hurt[part] += cost * .2f; _bled = 0; Answered(); float took = Lose(cost * .12f, 2); if (Mood is Sermon.Walks or Sermon.Pecks or Sermon.Buffets or Sermon.Waits && Pride > 1) { _pecks = 0; Go(Sermon.Crouches); } return MathF.Max(.1f, took);
    }
    public override void Named(bool right) => Says("“That is a word. What do you mean by it?”");

    // ---------------------------------------------------------------- the body

    private float _pitch, _roll, _pitchWas, _rollWas;
    /// <summary>How he lies in the air: nose down, and over to the side into which he turns. In radians.</summary>
    private void Tilts()
    {
        float cross = _faced.X * Ahead.Z - _faced.Z * Ahead.X, down = !Flies ? 0 : Mood is Sermon.Rises or Sermon.Carries or Sermon.Lands ? -.45f : Mood is Sermon.Hangs ? -.75f : Mood == Sermon.Stalls ? -.5f - .012f * Ticks : Math.Clamp(-_go.Y / MathF.Max(4, Length(_go)), -.8f, .95f);
        _pitch = Mix(_pitch, down, Flies ? .12f : .22f); _roll = Mix(_roll, Mood == Sermon.Circles ? Math.Clamp(cross * 13, -.75f, .75f) : 0, .08f);
    }
    /// <summary>How flat he lies, from standing to on his face.</summary>
    public float Low { get; private set; }
    private void Stand()
    {
        bool prone = Mood is Sermon.Crashes or Sermon.Sprawls or Sermon.Falls; Low = Mix(Low, Flies ? .85f : prone ? 1 : Mood is Sermon.Kneels or Sermon.Stuck ? .45f : 0, Mood == Sermon.Crashes ? .3f : .12f);
        Vector3 P(float x, float y, float z) => Feet + Scale(Right(Ahead), x * Size) + new Vector3(0, y * Size, 0) + Scale(Ahead, z * Size); float hip = Flies ? .78f : prone ? Mix(.85f, .16f, Low) : Mix(.85f, .40f, Low), tall = .50f * (1 - Low) + .06f, lean = Mix(.16f, .50f, Low);
        Body[Head_] = new(P(0, hip + tall + .16f * (1 - Low), lean + .20f), P(0, hip + tall + .20f * (1 - Low), lean + .12f), .21f); Body[Chest] = new(P(0, hip + tall * .5f, lean * .55f), P(0, hip + tall, lean), .34f); Body[Belly] = new(P(0, hip, -.05f), P(0, hip + tall * .5f, lean * .5f), .32f); bool wide = Flies || prone || Mood is Sermon.Buffets or Sermon.Gales && Ticks > 14 || Mood == Sermon.Pecks && Ticks is > 12 and < 42;
        foreach (int s in (int[])[0, 1]) { float x = s == 0 ? -1 : 1; Body[WingL + s] = wide ? new(P(.14f * x, hip + tall, lean - .1f), Mood == Sermon.Pecks ? P(.72f * x, hip + tall + .85f, lean - .30f) : P(1.15f * x, hip + tall + (prone ? -.02f : .12f), lean - .35f), .14f) : new(P(.18f * x, hip + tall, 0), P(.24f * x, .25f, -.22f), .15f); Body[LegL + s] = Low > .7f ? new(P(.10f * x, hip, -.10f), P(.10f * x, MathF.Max(.05f, hip - .2f), -.60f), .15f) : new(P(.11f * x, .04f, 0), P(.10f * x, hip, 0), .18f); }
    }

    /// <summary>What only the picture knows.</summary>
    private static readonly WingPose Hangs = new() { Open = .52f, Lift = -.42f, Hand = -.55f, Back = .18f, Pitch = .10f, Load = -.3f };
    private readonly TenguMotion _motion = new(); private readonly Soles _soles = new(Size); private SatoriPose _pose = TenguPose.Stand; private WingPose _left, _right; private int _posed = -1; private bool _walked = true; private float _flap;
    private Vector3 _from, _faced = new(0, 0, 1);
    private void Shape()
    {
        if (_posed == Age) return; bool cut = _posed < 0; _posed = Age; var h = _w.Hunter; var want = _motion.Want; Array.Clear(want); void Face(string shape, float much) => want[Array.IndexOf(SatoriFace.Shapes, shape)] = Math.Clamp(much, 0, 1);
        static float S(float x) => Easing.Smooth(x); float t = Ticks, quick = .10f, wing = .12f, went = Far(Feet, _from) * 60, breath = MathF.Sin(Age * .035f); bool steps = true; var p = TenguPose.Stand; WingPose l = WingPose.Folded, r; bool same = true; r = l; float wind = Flies ? .5f : .05f;
        Vector3 Gaze(Vector3 at) { var o = at - Feet; o = new Vector3(Dot(Flat(o), Right(Ahead)), o.Y, -Dot(Flat(o), Ahead)) / Size - (p.Hips + new Vector3(0, .6f, -.2f)); o = Unit(o); return new(Math.Clamp(o.X, -.8f, .8f), Math.Clamp(o.Y, -.85f, .4f), -MathF.Max(.35f, MathF.Abs(o.Z))); }
        // One beat: slowly up with half open wings, hard down with whole ones.
        WingPose Beat(float rate, float deep) { _flap += rate; float a = MathF.Sin(_flap), b = MathF.Cos(_flap); return new() { Open = .86f + .14f * -MathF.Min(0, b) - .22f * MathF.Max(0, b), Lift = .25f + deep * a, Hand = .10f - .45f * deep * b, Pitch = .10f - .22f * b, Back = .05f + .16f * MathF.Max(0, b), Load = .45f - .55f * b }; }
        p.Hips.Y += .006f * breath;
        switch (Mood)
        {
            case Sermon.Waits: p = SatoriPose.Mix(TenguPose.Lean, p, S((t - 14) / 40)); l = WingPose.Folded with { Open = .1f }; break;
            // Every step is too long, and the wings help.
            case Sermon.Walks: p.Spine = new(.05f * _soles.Arms, 1, -.55f); p.Hips.X += .035f * _soles.Arms; p.Tilt = .16f * _soles.Arms; l = WingPose.Folded with { Open = .16f + .08f * _soles.Arms, Lift = .05f }; r = WingPose.Folded with { Open = .16f - .08f * _soles.Arms, Lift = .05f }; same = false; p.WristL = new(-.22f, .72f, -.02f); p.WristR = new(.22f, .72f, -.02f); p.AlongL = new(-.1f, -.8f, -.5f); p.AlongR = new(.1f, -.8f, -.5f); break;
            case Sermon.Pecks or Sermon.Stuck:
                float back = Mood == Sermon.Pecks ? S(t / 28) : 0, hit = Mood == Sermon.Stuck ? 1 : S((t - 32) / 6); p.Waist = Vector3.Lerp(new(0, 1, .16f * back), new(0, .06f, -1), hit); p.Spine = Vector3.Lerp(new(0, 1, -.42f + .55f * back), new(0, -.62f, -1), hit); p.Hips += new Vector3(0, -.27f * hit, .22f * hit - .05f * back); p.Front = Vector3.Lerp(new(0, .10f, -1), new(0, -1.2f, -.55f), hit); p.Mouth = Mood == Sermon.Pecks ? .7f * back * (1 - hit) : 0; p.Lids = 1; quick = hit > 0 ? .55f : .22f;
                // From the front one cannot see how far a head draws back. So everything about him goes up and apart first: the head to one side, the hands, and both wings above it.
                float up = back * (1 - hit); p.Hips += new Vector3(.05f, .05f, 0) * up; p.Spine.X += .24f * up; p.Tilt -= .42f * up; p.Front.Y += .35f * up; p.WristL = Vector3.Lerp(p.WristL, new(-.56f, 1.06f, -.16f), up); p.WristR = Vector3.Lerp(p.WristR, new(.60f, 1.24f, -.12f), up); p.AlongL = Vector3.Lerp(p.AlongL, new(-.7f, .5f, -.4f), up); p.AlongR = Vector3.Lerp(p.AlongR, new(.6f, .7f, -.4f), up); p.PalmL = Vector3.Lerp(p.PalmL, new(0, .3f, -1), up); p.PalmR = Vector3.Lerp(p.PalmR, new(0, .3f, -1), up); p.CurlL = p.CurlR = Mix(p.CurlL, .05f, up); if (back > 0) wing = .24f;
                l = WingPose.Folded with { Open = .80f * back - .15f * hit, Lift = 1.05f * back - .80f * hit, Hand = .25f * up }; if (Mood == Sermon.Stuck) { float tug = MathF.Sin(t * .22f) * (t < 60 ? 1 : 0); p.Hips += new Vector3(.02f * tug, .03f * MathF.Abs(tug), .05f * MathF.Abs(tug)); p.WristL = new(-.22f, .28f, -.40f); p.WristR = new(.22f, .28f, -.40f); p.AlongL = p.AlongR = new(0, -.7f, -.7f); l = WingPose.Folded with { Open = .5f, Lift = .5f + .25f * MathF.Sin(t * .35f) }; wing = .3f; Face("worry", .8f); } break;
            case Sermon.Buffets: float wide = S(t / 28), clap = S((t - 29) / 8), home = S((t - 52) / 28); p.Spine = new(0, 1, -.30f + .30f * wide - .55f * clap * (1 - home)); p.Mouth = .5f * wide * (1 - home); l = WingPose.Mix(WingPose.Folded with { Open = wide, Lift = .85f * wide, Hand = .3f * wide, Load = .3f }, new() { Open = 1, Lift = -.25f, Hand = .25f, Back = -.95f, Pitch = .5f, Load = 1 }, clap); l = WingPose.Mix(l, WingPose.Folded, home); wing = clap is > 0 and < 1 ? .6f : .2f; quick = .2f; break;
            case Sermon.Crouches: float sink = S(t / 14); p.Hips.Y -= .20f * sink; p.Spine = new(0, 1, -.85f); l = WingPose.Folded with { Open = sink, Lift = .95f * sink, Hand = .2f * sink }; _flap = MathF.PI / 2; wing = .25f; quick = .2f; break;
            case Sermon.Rises: p = TenguPose.Fly; p.Hips = new(0, .84f, .06f); p.Waist = new(0, 1, -.5f); p.Spine = new(0, 1, -.7f); p.FootL = new(-.10f, .10f, .34f); p.FootR = new(.10f, .04f, .22f); p.Front = Gaze(h.Eyes); l = Beat(.27f, .85f); wing = .5f; quick = .14f; steps = false; break;
            case Sermon.Circles: p = TenguPose.Fly; p.Front = new(Math.Clamp(Gaze(h.Eyes).X, -.7f, .7f), -.25f, -1); bool glide = t % 46 > 26; l = glide ? WingPose.Glide with { Lift = .12f + .03f * breath } : Beat(.24f, .5f); if (glide) _flap = MathF.PI / 2; wing = .3f; steps = false; break;
            case Sermon.Hangs: p = TenguPose.Fly; p.Hips = new(0, .84f, .02f); p.Waist = new(0, 1, -.3f); p.Spine = new(0, 1, -.6f); p.FootL = new(-.12f, .20f, -.12f); p.FootR = new(.12f, .14f, -.16f); p.Front = Gaze(h.Eyes); p.Mouth = .8f * S((t - 6) / 8); p.Lids = 1; l = t < Hang - 12 ? Beat(.30f, .55f) : WingPose.Folded with { Open = .8f, Lift = 1.05f, Hand = .3f }; wing = .4f; quick = .2f; steps = false; break;
            case Sermon.Dives: p = TenguPose.Fly; float claws = S((t - _long * .55f) / 12); p.FootL = Vector3.Lerp(p.FootL, new(-.14f, .30f, -.42f), claws); p.FootR = Vector3.Lerp(p.FootR, new(.14f, .26f, -.46f), claws); p.Lids = 1; Face("bare", .6f); l = WingPose.Mix(new() { Open = .52f, Lift = .30f, Back = .75f, Pitch = .1f, Load = .2f }, WingPose.Glide with { Lift = .55f, Load = 1, Pitch = -.3f }, claws); wing = .25f; quick = .22f; steps = false; break;
            // The wings are blown over his head like an umbrella.
            case Sermon.Stalls: p = TenguPose.Fly; p.Hips = new(0, .80f, .05f); p.Waist = new(0, 1, .3f); p.Spine = new(0, 1, .1f); p.FootL = new(-.24f, .20f, -.45f); p.FootR = new(.22f, .35f, -.40f); p.WristL = new(-.60f, 1.35f, -.30f); p.WristR = new(.58f, 1.50f, -.20f); p.AlongL = new(-.6f, .7f, -.2f); p.AlongR = new(.6f, .7f, -.2f); p.CurlL = p.CurlR = 0; p.Lids = 1; p.Mouth = 1; Face("worry", 1); l = new() { Open = .85f, Lift = 1.25f, Hand = -.5f, Pitch = -.9f, Back = .1f, Load = -1 }; wing = .35f; quick = .3f; wind = 2; steps = false; break;
            case Sermon.Crashes or Sermon.Sprawls or Sermon.Falls:
                float tries = Mood == Sermon.Sprawls ? S((t - 110) / 30) : 0, wag = MathF.Sin(t * .13f); p = Flat_(); if (Mood == Sermon.Sprawls) { p.Front = new(.75f, .35f, -.6f); p.Spine.Y += .30f * tries; p.WristL = Vector3.Lerp(p.WristL, new(-.30f, .05f, -.62f), tries); p.WristR = Vector3.Lerp(p.WristR, new(.30f, .05f, -.58f), tries); p.Tilt = -.2f; Face("worry", .7f); } p.Lids = Mood == Sermon.Falls ? .1f * (1 - S((t - 60) / 60)) : 1; p.Mouth = Mood == Sermon.Crashes ? .8f : .2f;
                l = new() { Open = .80f, Lift = .06f + .05f * wag * tries, Hand = -.10f, Back = .15f, Pitch = .05f, Load = -.2f }; r = new() { Open = .55f, Lift = .22f - .05f * wag * tries, Hand = .35f, Back = .45f, Pitch = -.10f, Load = 0 }; same = false; steps = false; quick = Mood == Sermon.Crashes ? .34f : .09f; wing = Mood == Sermon.Crashes ? .3f : .08f; wind = 0; break;
            case Sermon.GetsUp: float rise = S(t / 46); p = SatoriPose.Mix(TenguPose.Sit, TenguPose.Stand, rise); l = WingPose.Mix(new() { Open = .6f, Lift = .25f }, WingPose.Folded, S((t - 14) / 40)); if (t > 30) l.Lift += .10f * MathF.Sin(t * .9f) * (1 - S((t - 44) / 14)); wing = .2f; quick = .12f; Face("sulk", .7f); break;
            case Sermon.Takes: goto case Sermon.Dives;
            // You hang from both his hands, and his wings beat slowly and hard.
            case Sermon.Carries: p = TenguPose.Fly; p.Hips = new(0, .84f, .04f); p.Waist = new(0, 1, -.4f); p.Spine = new(0, 1, -.6f); p.WristL = new(-.10f, .92f, -.50f); p.WristR = new(.10f, .92f, -.50f); p.AlongL = p.AlongR = new(0, -.4f, -1); p.CurlL = p.CurlR = .9f; p.Front = new(0, -.35f, -1); p.Lids = 1; Face("smile", 1); l = Beat(.27f, .95f); wing = .5f; quick = .2f; steps = false; break;
            case Sermon.Lands: p = TenguPose.Fly; p.Front = Gaze(h.Eyes); float down = S((t - 26) / 24); p.FootL = Vector3.Lerp(p.FootL, new(-.12f, .10f, -.10f), down); p.FootR = Vector3.Lerp(p.FootR, new(.12f, .08f, -.06f), down); l = WingPose.Mix(Beat(.27f, .6f), new() { Open = 1, Lift = .62f, Hand = .2f, Pitch = -.35f, Load = 1 }, down); wing = .4f; steps = false; break;
            // Both wings wide against the wind, one a little higher than the other.
            case Sermon.Gales: float opens = S(t / 34) * (1 - S((t - 104) / 26)), shiver = opens * MathF.Sin(t * .8f); p.Hips.Y -= .10f * opens; p.Spine = new(0, 1, -.35f - .35f * S((t - 104) / 30)); p.Front = Gaze(h.Eyes); p.Mouth = t > 104 ? .6f : .25f; p.WristL = Vector3.Lerp(p.WristL, new(-.50f, .95f, -.20f), opens); p.WristR = Vector3.Lerp(p.WristR, new(.50f, .95f, -.20f), opens); l = WingPose.Mix(WingPose.Folded, new() { Open = 1, Lift = .30f + .03f * shiver, Hand = .15f, Pitch = -.35f, Load = Blowing }, opens); r = WingPose.Mix(WingPose.Folded, new() { Open = 1, Lift = .05f - .03f * shiver, Hand = .05f, Pitch = .25f, Load = Blowing }, opens); same = false; wind = 1.6f * Blowing; wing = .2f; break;
            case Sermon.Storm: p.Spine = new(0, 1, .12f); p.Front = new(0, .25f, -1); p.Mouth = .9f; p.Lids = .5f; p.WristL = new(-.52f, 1.10f, -.25f); p.WristR = new(.52f, 1.10f, -.25f); p.AlongL = new(-.7f, .5f, -.4f); p.AlongR = new(.7f, .5f, -.4f); p.PalmL = p.PalmR = new(0, .5f, -1); p.CurlL = p.CurlR = .05f; Face("smile", 1); l = Beat(.24f, .7f); l.Back -= .45f * MathF.Max(0, -MathF.Cos(_flap)); wing = .45f; wind = 1; break;
            // He sits in the leaves like a child that has fallen, his wings beside him.
            case Sermon.Kneels: p = TenguPose.Sit; p.Hips = new(0, .17f, .14f); p.Spine = new(0, 1, -.30f); p.Waist = new(0, 1, -.1f); p.FootL = new(-.18f, .03f, -.52f); p.FootR = new(.20f, .03f, -.44f); p.WristL = new(-.30f, .08f, -.02f); p.WristR = new(.12f, .30f, -.36f); p.AlongL = new(-.3f, -.6f, .4f); p.PalmL = new(0, -1, 0); p.Front = Gaze(h.Eyes); p.Tilt = .30f; p.Lids = .9f; Face("lift", .6f); l = new() { Open = .62f, Lift = -.18f, Hand = .1f, Back = .2f }; r = l with { Open = .5f, Lift = -.10f, Back = .45f }; same = false; quick = .07f; wing = .07f; steps = false; break;
            // “You are right.” He opens his beak, and nothing comes. Then he bows, very low.
            case Sermon.Bows: float mute = S((t - 30) / 20) * (1 - S((t - 110) / 20)), deep = S((t - 170) / 60) * (1 - S((t - 300) / 60)); p.Front = Gaze(h.Eyes); p.Mouth = .75f * mute; p.Lids = 1 - .6f * deep; p.Tilt = .35f * mute; p.Waist = Vector3.Lerp(p.Waist, new(0, .55f, -1), deep); p.Spine = Vector3.Lerp(p.Spine, new(0, .15f, -1), deep); p.Hips += new Vector3(0, -.03f, .15f) * deep; if (deep > .2f) p.Front = Vector3.Lerp(p.Front, new(0, -1, -.6f), deep); Face("lift", mute); Face("smile", S((t - 320) / 50)); l = WingPose.Folded with { Open = .25f * deep }; quick = .1f; break;
        }
        // An arm before the eyes.
        if (Raised.On(_w, this) is > 0 and var dazzled && Mood is Sermon.Walks or Sermon.Hangs) { p.WristL = Vector3.Lerp(p.WristL, new(-.04f, 1.44f, -.52f), dazzled); p.AlongL = new(.8f, .5f, -.2f); p.PalmL = new(0, 0, -1); p.Lids *= 1 - .7f * dazzled; }
        if (same) r = l;
        // First the right wing hangs and drags over the ground, and then both. In the air he forgets it, because he is proud.
        int lost = Toll.Of(_motion.Lost, Health); if (lost > _motion.Lost && Age > 5) _w.Cue("wings", Heart, .8f); _motion.Lost = lost;
        if (lost > 0 && !Flies && Mood is Sermon.Waits or Sermon.Walks or Sermon.Stuck or Sermon.GetsUp or Sermon.Pecks or Sermon.Buffets) { float gives = Mood is Sermon.Pecks or Sermon.Buffets ? .35f : 1, drags = MathF.Max(0, _soles.Arms); r = WingPose.Mix(r, Hangs, gives); if (lost > 1) { l = WingPose.Mix(l, Hangs with { Lift = -.36f }, gives); if (gives == 1) { p.Hips.Y -= .04f + .07f * drags; p.Spine += new Vector3(.08f + .12f * drags, 0, -.15f); } } }
        _pose = cut ? p : SatoriPose.Mix(_pose, p, quick); _left = cut ? l : WingPose.Mix(_left, l, wing); _right = cut ? r : WingPose.Mix(_right, r, wing);
        var q = _pose; if (steps) { _soles.Step(ref q, Feet, Ahead, cut || !_walked); if (_soles.Down >= 0 && went > .4f) _w.Cue("tread", _soles.At(_soles.Down), .3f); } _walked = steps; _motion.Blown = new Vector3(0, 0, MathF.Min(.0022f, went * .00016f)); _motion.Tick(q, _left, _right, wind, cut);
    }
    /// <summary>On his face, his legs behind him and his arms where they happened to be.</summary>
    private static SatoriPose Flat_() => TenguPose.Fly with { Hips = new(0, .17f, .28f), Waist = new(.05f, .06f, -1), Spine = new(0, -.02f, -1), Front = new(.2f, .10f, -1), WristL = new(-.62f, .06f, -.62f), WristR = new(.42f, .06f, -.95f), AlongL = new(-.7f, -.05f, -.6f), AlongR = new(.2f, -.05f, -1), PalmL = new(0, -1, 0), PalmR = new(0, -1, 0), CurlL = .1f, CurlR = .2f, ElbowL = new(-1, .3f, .3f), ElbowR = new(1, .3f, .3f), KneeL = new(-.4f, -.6f, -.4f), KneeR = new(.4f, -.6f, -.4f), FootL = new(-.20f, .06f, 1.05f), FootR = new(.24f, .30f, .96f) };

    public override void Draw(Canvas canvas)
    {
        // Over the ridge the lamps of the yard light him from below, so that one reads his wings against the night.
        if (Top && Flies && YardLamps.Lit(_w.Hour)) { var under = canvas.Between(Before[Chest].A, Body[Chest].A); canvas.Lights.Add(LocalLight.Point(under - new Vector3(0, 3.6f, 0) + Vector3.Normalize(Flat(canvas.Eye - under) + new Vector3(0, .01f, 0)) * 1.6f, new Vector3(1, .62f, .34f) * 6.5f, 11, false) with { Scatter = 0, Falloff = 1.2f }); }
        if (Mood == Sermon.Gone) return; var ahead = Vector3.Normalize(Vector3.Lerp(_faced, Ahead, canvas.Blend)); Moon(canvas, canvas.Between(_from, Feet), Top ? 2.3f : 1.7f); int first = canvas.Scene.Batches.Count; Show(canvas, _motion, canvas.Between(_from, Feet), ahead, float.Lerp(_pitchWas, _pitch, canvas.Blend), float.Lerp(_rollWas, _roll, canvas.Blend));
        // At night the edge of his wings is pale, from behind him wherever one stands. It shines on him alone, or the snow round him would be as bright.
        float night = MantisProject.Skies.Air.Night(_w); if (night < .05f) return; var all = canvas.Scene.Batches; for (int i = first; i < all.Count; i++) all[i] = all[i] with { Layers = all[i].Layers | Edged }; var neck = canvas.Between(_from, Feet) + new Vector3(0, 1.7f * Size, 0); var away = Vector3.Normalize((neck - canvas.Eye) with { Y = 0 } + new Vector3(0, 0, .001f)); var beside = new Vector3(-away.Z, 0, away.X);
        foreach (int s in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(neck + (away * 1.0f + beside * (s * 2.1f) + new Vector3(0, 1.3f, 0)) * Size, new Vector3(.72f, .84f, 1) * (Edge * night * Size * Size), 6.5f * Size) with { Scatter = 0, Specular = .5f, Layers = Edged, ShadowLayers = 0 });
    }
    private const int Edged = 1 << 7; private const float Edge = 14;
    /// <summary>The moon goes with him wherever he is. It stands behind him and above, as seen by whoever looks, so that one never loses a black bird in a black sky. In the hall of ice it is turquoise from behind and violet from the front.</summary>
    public static void Moon(Canvas canvas, Vector3 feet, float much = 1, bool ice = false)
    {
        var middle = feet + new Vector3(0, 1.5f, 0); var from = middle - canvas.Eye; float far = from.Length(); if (far > 60) return; from.Y = 0; from = Vector3.Normalize(from + new Vector3(0, 0, .001f)); var side = Vector3.Cross(from, Vector3.UnitY);
        canvas.Lights.Add(LocalLight.Point(middle + from * 1.9f + new Vector3(0, 2.4f, 0), (ice ? new(.34f, 1.05f, 1.25f) : new Vector3(.50f, .72f, 1)) * .62f * much, 6.5f, false) with { Falloff = 1.2f, Scatter = 0 }); canvas.Lights.Add(LocalLight.Point(middle - from * 2.2f + side * 1.6f + new Vector3(0, 1.1f, 0), (ice ? new(1.05f, .92f, 1.45f) : new Vector3(.66f, .74f, .86f)) * .16f * much * much * .7f, 6, false) with { Falloff = 1.2f, Scatter = 0 });
    }
    /// <summary>He is turned round his middle and not round his feet.</summary>
    public static void Show(Canvas canvas, TenguMotion motion, Vector3 feet, Vector3 ahead, float pitch, float roll)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-ahead.X, -ahead.Z)) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, -pitch) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -roll); var middle = new Vector3(0, .85f * Size, 0); TenguLook.Draw(canvas, motion, feet + middle - Vector3.Transform(middle, turn), turn, shine: .015f);
    }
}
