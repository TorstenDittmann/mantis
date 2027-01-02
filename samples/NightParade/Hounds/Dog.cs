using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

internal enum Dogs { Away, Heel, Lead, Point, Lost, Warn, Fight, Spring, Dart, Hang, Hurt, Sit, Taken, Above, Bars }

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
    /// <summary>It looks at the tree in which the beast sits.</summary>
    public bool Knows { get; private set; }
    private float _hark;
    private float _speed, _pace, _side = 1;
    private bool _waits, _fetches, _wet;
    private int _still, _scent, _shakes, _stays, _leant, _dry; private float _rain;
    /// <summary>How wet its coat is, from 0 to 1. Rain soaks it slowly, and a shake throws half of it off.</summary>
    public float Soaked { get; private set; }
    /// <summary>How long it has been shaking itself, in seconds, or below 0.</summary>
    public float Shakes => _shakes > 0 ? (92 - _shakes) / 60f : -1;
    /// <summary>You stand still and nothing goes on: it comes to your right leg and leans on it.</summary>
    private bool Leans => Mood == Dogs.Heel && _stays > 240 && _leant < 1000 && _visit == null && Lent == null && Rides == null && _amble.Act == null && !_amble.Smells && _eats == 0 && _sings == 0 && !Shoal.Of(game).Hushed && game.Rival == null && Far(Feet, game.Hunter.Feet) < 5;
    /// <summary>Its body, as it is drawn. Nothing in the rules reads it.</summary>
    public DogMotion Motion { get; } = new(3);


    public bool Barking => Mood == Dogs.Fight && Ticks % 150 < 70;
    public bool Ready => Mood == Dogs.Fight && Rest == 0 && _flies == 0 && _lands == 0 && game.Rival is { Reachable: true };

    public void Go(Dogs mood) { if (mood != Mood) (Mood, Ticks) = (mood, 0); }
    /// <summary>On a trail nobody is farther from it than this for long: it lets everything be and comes.</summary>
    private const float Lone = 15;
    public void Place(Vector3 at, Dogs mood) { _flies = _lands = 0; Feet = Before = Ground.On(at); (Mood, Ticks) = (mood, 0); }

    private (Vector3 At, Vector3 Face, bool Stroked)? _visit;
    /// <summary>Whether it lies down and sleeps where it visits.</summary>
    public bool Naps;
    /// <summary>Whether it lies there awake.</summary>
    public bool Lies;
    /// <summary>Whether it has reached whom it went to.</summary>
    public bool Visits => _visit is { } v && Far(Feet, v.At) < .5f;
    /// <summary>It runs to somebody by itself, sits down before them and waits there, until you whistle or <see cref="Leave"/> is called.</summary>
    /// <param name="stroked">A hand lies on its head.</param>
    public void Visit(Vector3 at, Vector3 face, bool stroked = false) { if (_visit == null) Go(Dogs.Sit); _visit = (Ground.On(at), face, stroked); }
    /// <summary>Where it visits, or is on its way to.</summary>
    public Vector3? Goes => _visit?.At;
    /// <summary>It goes with somebody else, as it goes with you. Nobody there any more means that it is out of sight, and gone with them.</summary>
    public Func<(Vector3 Feet, Vector3 Ahead)?>? Lent;
    /// <summary>It sits in something that carries it, and looks at something. Whoever moves that says in each step where it is, before the dog moves.</summary>
    public (Vector3 At, Vector3 Face)? Rides;
    /// <summary>Somebody else says in each step where it goes, what it does there, and what is under its feet: for ground that is not in the land.</summary>
    public (Vector3 At, Vector3 Face, string? Act, Func<Vector3, float> Floor)? Treads;
    private readonly Amble _amble = new(game); internal Astray.Lead? Leads => _amble.Lead;
    /// <summary>The place off the road to which it leads at this moment, for the player of whole games.</summary>
    internal Astray.Lead? Showing => _amble.Lead;
    /// <summary>What it does about something in the wood beside the road, for tests: "point", "track", "wait" or null.</summary>
    internal string? Notices => _amble.Act;
    private readonly Onward _onward = new(game);
    /// <summary>It sits down where it is, lifts its nose, and answers somebody far away.</summary>
    public void Sing(int ticks) { if (Mood == Dogs.Heel && _visit == null && Lent == null) _sings = ticks; } private int _sings;
    /// <summary>It eats what somebody holds out. For a quarter of an hour it comes back to a fight sooner.</summary>
    public void Feed() { (_eats, _fed) = (Meal, 60 * 60 * 15); } private const int Meal = 330; private int _eats, _fed; public bool Eats => _eats > 0;
    /// <summary>How it sits while it visits somebody: "arrives", "tilts", "holds". Null: as a dog sits.</summary>
    public string? Manner { get; set { if (field == value) return; field = value; _mannered = 0; } }
    private int _mannered;
    /// <summary>A contract is over, or left, from which it kept away. It comes up from behind, and does not wait until the game is opened again.</summary>
    public void Returns()
    {
        if (Mood != Dogs.Away || Lent != null || game.Fact("dog.with") != "" || game.Chapter != Chapter.Free) return; var h = game.Hunter; var at = h.Feet; for (int i = 0; i < 12; i++) at = Ground.Walk(at, Scale(h.Ahead, -.3f), .25f);
        Place(at, Dogs.Heel); game.Cue("bark", Feet, .5f);
    }
    public void Leave() { if (_visit == null) return; _visit = null; Manner = null; Go(Dogs.Heel); }

    /// <summary>In a fight: three barks and three more, and then once here and twice there. A dog that never pauses is not heard any more.</summary>
    private static bool Barks(int t) => (t / 150 % 9, t % 150) is (0 or 1 or 6, 8 or 34 or 60) or (3, 21) or (4, 70 or 91) or (8, 45 or 72);

    /// <summary>Your whistle: find it, or hold it.</summary>
    public void Call()
    {
        if (Whiteout.Called(game) || Tale.Parade.Called(game) || Thin.Called(game) || Loot.Called(game)) return;
        game.Cue("whistle", game.Hunter.Eyes, .8f);
        // It hears you up there. From right below it dares to jump.
        if (Mood == Dogs.Taken) { if (Far(Feet, game.Hunter.Feet) < 4.5f && game.Ape.Mood != Great.Mood.Climb) game.Ape.Drops(); else game.Cue("whine", Feet, 1.2f); return; }
        if (Mood == Dogs.Hurt) { game.Once("Not now. It licks its paw."); return; }
        if (game.Rival != null && Mood == Dogs.Fight)
        {
            // While a blow is on its way it does not bite. It runs in where the thing must see it, and the thing looks round.
            if (Ready) { if (game.Rival.Heeds) { if (_drawn != game.Rival) _tricks = 0; (_drawn, _turned) = (game.Rival, 0); Go(Dogs.Dart); } else Go(Dogs.Spring); } else if (Rest > 0) game.Cue("whine", Feet, .5f);
            return;
        }
        if (_visit != null) { Leave(); return; }
        if (Lent != null) { if (Mood != Dogs.Away && Far(Feet, game.Hunter.Feet) < 45) { Lent = null; game.Facts.Remove("dog.with"); Go(Dogs.Heel); game.Cue("bark", Feet, .8f); } return; }
        // Behind the valley there is no scent. It runs ahead to where people are.
        if (_onward.Begin()) return;
        // Outside the valley there is no trail that it could take up. It only says that it is here.
        if (game.Chapter == Chapter.Free) { if (Mood is Dogs.Point or Dogs.Sit) Go(Dogs.Heel); if (Mood == Dogs.Heel) game.Cue("bark", Feet, .6f); return; }
        if (Mood is Dogs.Heel or Dogs.Point or Dogs.Sit) Go(Dogs.Lead);
        else if (Mood == Dogs.Lost) game.Cue("whine", Feet);
    }

    /// <summary>Something that it does not trust, and from how far off it growls at it. Whoever sets it takes it away again. Null for nothing.</summary>
    public (Vector3 At, float Keep)? Shuns; private bool _shy;

    public void Tick()
    {
        if (Shuns != null && _visit == null && Lent == null && Rides == null && Mood is (Dogs.Heel or Dogs.Lead or Dogs.Sit or Dogs.Point or Dogs.Fight)) Go(Dogs.Warn);
        game.Trail.Crows.Tick(game); game.Trail.Hind.Tick(); game.Trail.Lies.Tick(); Shoal.Of(game).Tick(game);
        (Before, AheadBefore) = (Feet, Ahead);
        Ticks++; _onward.Tick();
        if (Rest > 0) Rest--; if (_fed > 0 && --_fed % 3 == 0 && Rest > 0) Rest--; // Who has eaten is sooner on its legs again.
        var hunter = game.Hunter;
        var foe = game.Rival is Nozuchi ? null : game.Rival; // To that one it makes no sound.
        if (foe is { Worries: true, Hostile: true } && Mood is (Dogs.Heel or Dogs.Lead or Dogs.Point or Dogs.Sit) && _visit == null && Lent == null && Rides == null && Treads == null && Shuns == null && Far(foe.Feet, hunter.Feet) < 9) { Go(Dogs.Fight); game.Cue("growl", Feet, .8f); }
        float want = 0; Vector3 goal = Feet; Low = Mix(Low, 0, .1f);
        _pace = Mix(_pace, Far(hunter.Feet, hunter.FeetBefore) * 60, .06f);
        _still = _speed < .2f ? _still + 1 : 0; _stays = Far(hunter.Feet, hunter.FeetBefore) < .002f && !hunter.Seated && !hunter.Crouched ? _stays + 1 : 0; _leant = _stays == 0 ? 0 : Leans ? _leant + 1 : _leant; if (_dry > 0) _dry--;
        if (Ticks % 30 == 0) _rain = Forgot.Holds(game) ? 0 : Skies.Air.Over(game, Feet).Rain; Soaked = Math.Clamp(Soaked + (_rain > .04f ? .0011f * _rain : -.00012f), 0, 1);
        if (Lent != null && Mood != Dogs.Away)
        {
            if (Lent() is { } friend) { goal = friend.Feet + Scale(Right(friend.Ahead), 1.1f) + Scale(friend.Ahead, .9f); want = Far(goal, Feet) is > .7f and var to ? MathF.Min(6.5f, 1.2f + to * 1.3f) : 0; Eye = want == 0 ? hunter.Feet : goal; if (Mood != Dogs.Heel) Go(Dogs.Heel); }
            else { Go(Dogs.Away); return; }
        }
        else switch (Mood)
        {
            case Dogs.Away:
                if (game.Chapter == Chapter.Litter && game.Smell == ProjectGame.Nose.Leaves && game.SmellTicks == Finds) Found();
                return;
            case Dogs.Bars: (goal, want) = Bars(); break;
            case Dogs.Heel:
                (goal, want) = _amble.Tick(Feet, _pace); if (Shoal.Of(game).Hushed) want = 0; if (_eats > 0) { want = 0; if (--_eats % 46 == 12) game.Cue("chew", Feet + Scale(Ahead, .5f), .8f); } if (_sings > 0) { want = 0; if (_sings-- == 190) game.Cue("howl-dog", Feet + new Vector3(0, .6f, 0), 1); }
                if (Great.Dread.Stares(game) is { } dread) { Eye = dread; want = 0; Low = Mix(Low, .7f, .1f); }
                else if (_amble.Act != null) { Eye = _amble.Watch; if (_amble.Lead?.Mood == Moods.Danger) Low = Mix(Low, .6f, .2f); }
                else if (_amble.Smells) { Eye = _amble.Spot; if (want == 0 && _still % 50 == 20) game.Cue("sniff", Feet, .5f); }
                else if (want == 0) Eye = game.Trail.Hind.Here ? game.Trail.Hind.Feet + new Vector3(0, .9f, 0) : game.Walker.Here ? game.Walker.Feet : Yokai.Silk.Of(game).Threads > 0 ? game.Hunter.Feet : game.Beans.Here ? game.Beans.Feet + new Vector3(0, .3f, 0) : game.Mikoshi.Here && Far(game.Mikoshi.Feet, Feet) < 14 ? game.Mikoshi.Feet + new Vector3(0, game.Mikoshi.High * .8f, 0) : game.Hunter.Feet + Scale(hunter.Ahead, 9);
                if (Leans) { goal = Ground.On(hunter.Feet + Scale(Right(hunter.Ahead), .40f) + Scale(hunter.Ahead, .30f)); float off_ = Far(goal, Feet); want = off_ > (_still > 0 ? .30f : .17f) ? MathF.Min(1.6f, .7f + off_) : 0; Eye = want == 0 ? Feet + Scale(hunter.Ahead, 3) : goal; }
                if (want == 0 && _still > 60 && _amble.Act == null && Hearth() is { } fire) Eye = fire;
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
                if (_still > 110 && _waits && ahead > 8 || ahead > Lone) _fetches = true; if (ahead < 4.5f) _fetches = false;
                if (_fetches) { Eye = goal = hunter.Feet; want = ahead > 9 ? MathF.Min(8.6f, _pace + 3.4f) : MathF.Max(4.6f, _pace + 1.2f); }
                else if (_waits) { Eye = hunter.Feet; want = 0; }
                else
                {
                    // It sweeps from side to side over the trail, and stops for a breath where the scent is strong.
                    if (left > 4 && lead > 3) goal += Scale(Right(Unit(Flat(goal - Feet))), SinCos(Ticks * .055).Sin * 1.5f);
                    if (_scent > 0) _scent--; else if (lead > 6 && left > 5 && Ticks % 190 == 120) _scent = 38;
                    Eye = goal; want = lead < 3.5f ? MathF.Min(8.6f, _pace + 3.4f) : _scent > 0 ? .25f : lead > 9 ? MathF.Max(1.7f, _pace * .8f) : MathF.Max(2.8f, _pace + .5f);
                }
                if (Ticks % 50 == 20 && want > 0) game.Cue("sniff", Feet, .5f);
                if (Far(Feet, sign) < 1.4f) { Go(Dogs.Point); Eye = sign; if (sign != Valley.Way[8]) game.Cue("bark", Feet, .9f); }
                break;
            case Dogs.Point:
                Low = .6f;
                if (Ticks % 170 == 169) game.Cue("bark", Feet, .6f);
                if ((game.Trail.Scent(Feet, hunter.Feet).Next ?? game.Trail.Sought?.At) is not { } s || Far(s, Feet) > 2.4f || Far(Feet, hunter.Feet) > Lone) Go(Dogs.Lead);
                break;
            case Dogs.Lost:
                Low = .8f;
                goal = Feet + Scale(Right(Ahead), 2); want = Ticks % 120 < 60 ? 1.1f : 0;
                if (Ticks % 200 == 100) game.Cue("whine", Feet, .7f);
                if (!game.Trail.Scent(Feet, hunter.Feet).Lost) Go(Dogs.Lead);
                else if (game.Trail.Sought is { } sought && Far(Feet, hunter.Feet) < Lone) (goal, want) = Search(sought);
                // It does not know the way either. Whichever one you choose, it comes along at your side.
                else if (Far(Feet, hunter.Feet) is > 3.5f and var behind) { Eye = goal = hunter.Feet + Scale(Right(hunter.Ahead), 1.3f); want = MathF.Min(8.6f, _pace + (behind - 2.5f) * .8f); }
                break;
            case Dogs.Above:
                // It hears through every lie. It needs a moment, then it runs to the right tree and stands up against the trunk.
                if (foe != game.Ape || !game.Ape.Hunts) { Go(Dogs.Heel); break; }
                if (game.Ape.Landed || game.Ape.Mood == Great.Mood.Fall) { Go(Dogs.Fight); break; }
                goal = hunter.Feet + Scale(Right(hunter.Ahead), 1.5f) + Scale(hunter.Ahead, 1.9f); want = Far(goal, Feet) is > 1.6f and var g ? MathF.Min(7, 1.5f + g * 1.5f) : 0;
                // While you walk it hears your steps and not the tree. Whoever stands still is told sooner.
                if (game.Ape.Mood != Great.Mood.Perch) (_hark, Knows) = (0, false);
                else { bool knew = Knows; _hark += Far(hunter.Feet, hunter.FeetBefore) < .01f ? 1 : .4f; Knows = _hark > (game.Ape.Hushed ? 330 : 150); if (Knows)
                    {
                        Eye = game.Ape.Head; if (!knew || !Treed && Ticks % 210 == 0) game.Cue("growl", Feet, .7f);
                        // It stands up beside the trunk as you see it, so that its shape is against the mist and not against the bark.
                        var (foot, thick) = game.Ape.Sits; var you = Unit(Flat(hunter.Feet - foot)); var beside = Right(you); if (!knew) _side = Dot(beside, Feet - foot) < 0 ? -1 : 1;
                        var bark = foot + Scale(Unit(Scale(you, .45f) + Scale(beside, _side)), thick + DogPose.Trunk);
                        // A tree far off in the dark it only points at. It does not leave you alone for that.
                        if (Far(foot, hunter.Feet) < 14) { goal = Treed ? Feet : bark; want = Far(goal, Feet) is > .2f and var run ? MathF.Min(6.4f, .8f + run * 1.8f) : 0; }
                        bool was = Treed; Treed = Far(bark, Feet) < (was ? .9f : .22f) && Far(foot, hunter.Feet) < 14; if (Treed) { Ahead = Turn(Ahead, Unit(Flat(foot - Feet)), .2f); _up = was ? _up + 1 : 0; if (_up % 210 is 6 or 28) game.Cue("bark", Feet, .8f); if (_up % 58 == 40) game.Cue("claws-bark", Feet, .8f); }
                    } }
                if (!Knows) Treed = false;
                break;
            case Dogs.Warn:
                if (Ticks % 80 == 5) game.Cue("growl", Feet, Shuns == null ? 1 : .6f); if (Shuns == null && !_shy && Ticks > 90 && game.Chapter == Chapter.Trail && Far(Feet, hunter.Feet) > 9) { Go(Dogs.Lead); break; } if (Shuns is not { } shun) { if (_shy) { _shy = false; Go(Dogs.Heel); } break; }
                // It goes back as far as it thinks right, on your side, and does not take its eyes off it.
                Eye = shun.At; _shy = true; var from = Flat(Feet - shun.At); if (Length(from) < shun.Keep) { goal = shun.At + Scale(Unit(Unit(from) + Scale(Unit(Flat(hunter.Feet - shun.At)), .6f)), shun.Keep + .7f); want = Length(from) < shun.Keep * .7f ? 5.5f : 2.8f; } else if (Far(Feet, hunter.Feet) > 4.5f && Far(hunter.Feet, shun.At) > shun.Keep) { goal = hunter.Feet; want = 2.4f; } break;
            // After a pat it stays until you go on, and then it goes back to work by itself.
            case Dogs.Sit when _visit is { } v:
                // Where it wants you to come along, it stays turned to the way and looks back over its shoulder.
                Eye = v.Face; if (_onward.Asks) { var on = Unit(Flat(v.At - v.Face)); Eye = v.At + Scale(on, 1.6f) + Scale(Right(on), 6); }
                goal = v.At; want = Far(Feet, v.At) is > .25f and var rest ? MathF.Min(6.5f, 1.2f + rest * 1.4f) : 0; break;
            case Dogs.Sit:
                Eye = hunter.Feet;
                if (foe == null && game.Chapter != Chapter.Judge && _pace < .4f)
                {
                    // It comes to your hand, and when you stay it goes round to your leg and leans on it.
                    float gap = Far(Feet, hunter.Feet);
                    if (Ticks < 230) { goal = hunter.Feet + Scale(gap > .1f ? Unit(Flat(Feet - hunter.Feet)) : hunter.Ahead, .82f); want = gap > 1 ? 1.5f : 0; }
                    else if (Ticks < 560) { goal = hunter.Feet + Scale(Right(hunter.Ahead), .40f) + Scale(hunter.Ahead, .34f); want = Far(goal, Feet) > .17f ? 1.1f : 0; if (want == 0) Eye = Feet + hunter.Ahead; }
                }
                if (Ticks > 50 && foe == null && game.Chapter is not (Chapter.Judge or Chapter.Clearing) && Far(Feet, hunter.Feet) > 2.6f) Go(game.Chapter == Chapter.Trail ? Dogs.Lead : Dogs.Heel); break;
            case Dogs.Fight:
                if (foe == null) { Go(Dogs.Heel); break; }
                // Up in its tree again, it is looked for again.
                if (foe == game.Ape && game.Ape is { Hunts: true, Landed: false, Mood: Great.Mood.Perch }) { (_hark, Knows) = (0, false); Go(Dogs.Above); break; }
                Eye = foe.Feet;
                // Shaken off and still weak, it takes cover behind whoever has learnt to stand against a great blow, and stays there a moment longer than the guard does.
                if (Rest > 0 && hunter.Guarding && Blade.Hands.Has(game, "guard") && Far(Feet, hunter.Feet) < 7) { if (_covered == 0) game.Cue("whine", Feet, .6f); _covered = 80; }
                if (_covered > 0) { _covered--; Low = .7f; goal = hunter.Feet - Scale(hunter.Ahead, 1.15f) + Scale(Right(hunter.Ahead), .25f); want = Far(goal, Feet) is > .25f and var hide ? MathF.Min(8, 1.5f + hide * 2.2f) : 0; if (Ticks % 90 == 30) game.Cue("growl", Feet, .6f); break; }
                var off = Unit(Flat(Feet - foe.Feet));
                goal = foe.Feet + Scale(off, 3.6f) + Scale(Right(off), 2 * _side);
                want = 4.2f;
                if (Ticks % 210 == 0) _side = -_side; if (Poised) { goal = Feet; want = 0; if (game.Rival!.Soon < 26 && game.Fact("dog.shows") != "") Call(); } // For pictures: ape:den@16@dog.shows=1
                if (Barks(Ticks)) game.Cue("bark", Feet, 1);
                break;
            case Dogs.Spring:
                if (foe == null) { Go(Dogs.Heel); break; }
                Eye = foe.Feet; goal = foe.Feet; want = 10.5f;
                if (Far(Feet, foe.Feet) < 1.25f)
                {
                    if (foe.Bite()) { _bit = Flat(Feet - foe.Feet); hunter.Teeth(foe, Feet, true); _tricks = 0; Bites++; Go(Dogs.Hang); game.Cue("snarl", Feet, 1.2f); game.Once("The dog has it by the leg.", 80); } else Go(Dogs.Fight);
                }
                else if (Ticks > 150) Go(Dogs.Fight);
                break;
            case Dogs.Dart:
                if (foe == null || _drawn is not { Here: true } one) { Go(foe == null ? Dogs.Heel : Dogs.Fight); break; } foe = one;
                Eye = foe.Feet; var aside = Unit(Flat(Feet - foe.Feet));
                if (_turned > 0) { goal = foe.Feet + Scale(aside, 3.2f); want = _turned < 26 ? 0 : 4.5f; if (want == 0) _speed = 0; if (++_turned > 50) Go(Dogs.Fight); break; }
                goal = foe.Feet + Scale(aside, 1.1f); want = 11; _speed = MathF.Max(_speed, 5);
                if (Far(Feet, foe.Feet) < 2.3f)
                {
                    // Too late, or once too often: it waits for the dog, and the blow finds it.
                    if (!foe.Heeds || _tricks > 1) { game.Cue("blow", Feet, .7f); _tricks = Math.Max(0, _tricks - 1); Hit(foe); break; }
                    _tricks++; _turned = 1; Turned++; foe.Startles(Feet + new Vector3(0, .4f, 0)); game.Cue("snarl", Feet, 1.2f); game.Cue("bark", Feet, 1.1f); Rest = (_tricks == 1 ? 270 : 390) * (game.Nature.FearsDog ? 2 : 3) / 3;
                }
                else if (Ticks > 60) Go(Dogs.Fight);
                break;
            case Dogs.Hang:
                if (foe == null) { Go(Dogs.Heel); break; }
                Feet = Ground.On(foe.Feet + Heel(foe)); Eye = foe.Feet;
                if (Ticks % 28 == 0) game.Cue("snarl", Feet, .8f);
                if (Ticks % 40 == 20) { foe.Gnaw(); hunter.Teeth(foe, Feet, false); }
                if (!foe.Bitten) Shaken();
                break;
            case Dogs.Taken:
                // The beast has it by the neck, or has left it in the fork of a tree.
                if (game.Ape.Prey is { } held) { var was = Feet; if (Ticks == 1) _from = Feet; float u = MathF.Min(1, Ticks / (float)Leap); Feet = Mix(_from, held, u) + new Vector3(0, 2.4f * u * (1 - u), 0); if (game.Ape.Nest == held) { var out_ = Unit(Flat(Valley.Den - held)); Ahead = Unit(Scale(out_, .30f) + new Vector3(-out_.Z, 0, out_.X)); Feet = Mix(was, held + Scale(out_, .26f) + new Vector3(0, .10f, 0), .16f); } Eye = hunter.Feet; if (Ticks % 140 == 60) game.Cue("whine", Feet, 1); Show(); return; }
                Freed();
                break;
            case Dogs.Hurt:
                goal = hunter.Feet; want = Far(Feet, hunter.Feet) > 4 && foe == null ? 2.2f : 0;
                if (foe != null && Far(Feet, foe.Feet) < 7) { goal = Feet + Scale(Unit(Flat(Feet - foe.Feet)), 3); want = 3; }
                if (Ticks % 160 == 90) game.Cue("whine", Feet, .6f);
                if (Ticks > (game.Fact("astray.grave") == "sat" ? 250 : 420)) Go(foe != null ? Dogs.Fight : Dogs.Heel);
                break;
        }
        if (Rides is { } seat) { if (Mood is Dogs.Sit or Dogs.Heel or Dogs.Lead or Dogs.Point) { Go(Dogs.Sit); Feet = seat.At; Ahead = Turn(Ahead, Unit(Flat(seat.Face - Feet)), .06f); (_speed, _pace, Eye) = (0, 0, seat.Face); Show(); return; } Rides = null; }
        if (Treads is { } led) { Feet = led.At; if (Far(led.At, Before) > .004f) Ahead = Turn(Ahead, Unit(Flat(led.At - Before)), .2f); else if (Far(led.Face, Feet) > .3f) Ahead = Turn(Ahead, Unit(Flat(led.Face - Feet)), .1f); (_speed, Eye) = (0, led.Face); Gait += Far(Feet, Before); Show(); return; }
        if (_flies > 0) { Fly(); return; } if (_lands > 0) { _lands--; want = 0; }
        // Out of the water, it stops and shakes itself, as every dog does beside the one person who is dry.
        if (MathF.Abs(Feet.Z - Valley.Stream(Feet.X)) < 1.6f) _wet = true; else if (_wet && MathF.Abs(Feet.Z - Valley.Stream(Feet.X)) > 5 && Mood is (Dogs.Heel or Dogs.Lead or Dogs.Point)) { _wet = false; Soaked = MathF.Max(Soaked, .8f); _shakes = 93; }
        // After the rain too, and now and then in the middle of it.
        if (_shakes == 0 && Ticks % 60 == 30 && foe == null && Mood is Dogs.Heel or Dogs.Point && _shakes == 0 && (Soaked > .35f && _rain < .04f || Soaked > .85f && _dry == 0)) (_shakes, _dry) = (93, 2400);
        if (_shakes == 93) game.Cue("shake", Feet, .8f); if (_shakes is > 20 and < 80) Soaked *= .985f;
        if (Mood == Dogs.Heel && foe == null) Wants(ref want); else _whim = 0;
        if (_shakes > 0) { _shakes--; if (foe == null) want = 0; else _shakes = 0; }
        _speed = Mix(_speed, want, .15f);
        var way = Flat(goal - Feet);
        if (Length(way) > .15f && _speed > .1f)
        {
            Ahead = Turn(Ahead, Unit(way), .16f);
            Feet = Ground.Walk(Feet, Scale(Ahead, MathF.Min(_speed / 60, Length(way))), .3f);
            Gait += Far(Feet, Before);
        }
        else if (Mood == Dogs.Bars && game.Smell == ProjectGame.Nose.Leaves) Ahead = Turn(Ahead, Scale(_wall, -1), .12f);
        else if (Far(Eye, Feet) > .3f) Ahead = Turn(Ahead, Unit(Flat(Eye - Feet)), .1f);
        Breathes(); Show();
    }

    // ---- What it does for itself
    private int _whim, _idle; private string _does = ""; private static int Whims(string does) => does switch { "sneeze" => 115, "rolls" => 285, _ => 230 };
    /// <summary>In high grass it sneezes, in soft earth it digs, and in fresh snow it lies down on its back. None of it while something goes on, and never twice within minutes.</summary>
    private void Wants(ref float want)
    {
        bool free = _visit == null && Lent == null && Rides == null && Treads == null && _eats == 0 && _sings == 0 && _shakes == 0 && game.Chapter == Chapter.Free && _amble.Act == null; if (!free) { _whim = 0; return; }
        if (_whim > 0) { want = 0; int t = Whims(_does) - _whim--; if (_does == "sneeze" && t is 33 or 90) game.Cue("dog-sneeze", Feet + Scale(Ahead, .4f), 1); if (_does == "dig" && t % 18 == 4) game.Cue("paws", Feet + Scale(Ahead, .4f), .5f); if (_does == "rolls" && t == 25) game.Cue("dog-rolls", Feet, 1); return; }
        if (game.Tick == 100 && game.Fact("dog.shows") is { Length: > 1 } show) { _does = show; _whim = Whims(show); return; } // For pictures: at:-1361,-355,0@12@dog.shows=rolls
        if (_still > 1000 || ++_idle < 5400 || Ticks % 60 != 0 || Far(Feet, game.Hunter.Feet) > 9) return; float dice = Mantis.Core.SeededNoise.At(Ticks, 7, 0, 523); if (dice > (_amble.Smells && _still > 30 ? .6f : .05f)) return;
        bool snow = Skies.Air.Over(game, Feet).White > .6f, inside = Homes.Homestead.All.Any(home => Far(home.At, Feet) < MathF.Max(home.Room.X, home.Room.Z) + 1); if (inside) return;
        _does = snow ? "rolls" : _amble.Smells ? "dig" : _rain < .04f && Island.Slopes.Tussocks(Feet, 0) > .5f ? "sneeze" : ""; if (_does == "") return; (_whim, _idle) = (Whims(_does), 0);
    }
    /// <summary>What flies from under its paws while it digs, in seconds since it began, or below 0.</summary>
    internal float Digs => _whim > 0 && _does == "dig" ? (Whims(_does) - _whim) / 60f : -1;
    /// <summary>The fire of a room in which it stands.</summary>
    private Vector3? Hearth()
    {
        foreach (var home in Homes.Homestead.All) if (home.Hearth is { } at && Far(home.On(at.X, at.Y, at.Z), Feet) < 4.6f) return home.On(at.X, at.Y, at.Z); return null;
    }

    private float _run; private int _breaths, _breath, _ring;
    /// <summary>
    /// On the open road it pants after a run, quickly at first and then slower, never twice at the same distance, and the bell on its collar rings when it stops. Nobody says what that is good for:
    /// whatever only looks like it does neither. See <see cref="Whiteout"/>.
    /// </summary>
    private void Breathes()
    {
        if (_ring > 0) _ring--; if (game.Chapter != Chapter.Free || game.Rival != null || Mood is not (Dogs.Heel or Dogs.Sit) || Whiteout.Wears(game)) { _run = 0; return; }
        bool ran = _run > 90; _run = Math.Clamp(_run + (_speed > 2.6f ? 1 : -.45f), 0, 420); if (_speed > 1.2f) { _breath = Math.Max(_breath, 24); _stood = false; return; }
        if (!_stood && _speed < .3f) { _stood = true; if (ran && _ring == 0 && Goes == null) { game.Cue("bell", Feet + new Vector3(0, .5f, 0), .16f); _ring = 900; } }
        if (_run <= 40 || --_breath > 0) return; game.Cue("pant", Feet, .3f + .3f * _run / 420); _breath = 84 + (int)(95 * Mantis.Core.SeededNoise.At(++_breaths, 3, 0, 97) + 50 * (1 - _run / 420));
    }
    private bool _stood;

    /// <summary>
    /// It smells that something is near, but not where. You choose the way, and it shows what it thinks of it: it runs ahead with its nose down
    /// when you are right, and stays behind and looks at you when you are wrong. Close to it, it finds the place by itself.
    /// </summary>
    private (Vector3 Goal, float Want) Search(Sign sought)
    {
        var hunter = game.Hunter; var to = Flat(sought.At - hunter.Feet); float far = Length(to), mine = Far(Feet, sought.At), behind = Far(Feet, hunter.Feet);
        var walk = Flat(hunter.Feet - hunter.FeetBefore); if (Length(walk) > .006f) _warm = Math.Clamp(_warm + (Dot(Unit(walk), Unit(to)) > .74f ? 1 : -2), 0, 40);
        if (far < 5.5f || mine < 3)
        {
            Eye = sought.At; Low = 1; if (mine < 1.3f) { Go(Dogs.Point); game.Cue("bark", Feet, .8f); } return (sought.At, 3.4f);
        }
        // Whoever has not found it after ten seconds is not left alone with it: the dog has it now, goes there with its nose down and waits on the way.
        if (Ticks > 600) { if (Ticks == 601) game.Cue("bark", Feet, .8f); bool waits = behind > 7; Low = 1; Eye = waits ? hunter.Feet : sought.At; if (!waits && Ticks % 50 == 20) game.Cue("sniff", Feet, .6f); return (sought.At, waits ? 0 : MathF.Max(3.0f, _pace + .6f)); }
        if (_warm > 14) { Low = 1; if (Ticks % 50 == 20) game.Cue("sniff", Feet, .6f); var goal = hunter.Feet + Scale(Unit(to), 3.4f); Eye = goal; return (goal, Far(Feet, goal) > .5f ? _pace + 1.9f : 0); }
        // For a while it circles where the scent ended. Then it waits for you, and does not come unless you really leave.
        if (_pace < .4f && behind < 6) return (Feet + Scale(Right(Ahead), 2), Ticks % 120 < 60 ? 1.1f : 0);
        Eye = hunter.Feet; return behind > 8 ? (hunter.Feet, MathF.Min(8.6f, _pace + 1)) : (Feet, 0);
    }
    // ---- Your first minute with it. It finds you in the litter, and it hears before you do that nothing has gone away.
    private const int Finds = 210, Hears = 620, Growls = 690, Stops = 830; private Vector3 _wall;
    private void Found()
    {
        // It comes to the side on which you look out.
        var a = game.Hunter.Ahead; _wall = MathF.Abs(a.X) > MathF.Abs(a.Z) ? new(MathF.Sign(a.X), 0, 0) : new(0, 0, a.Z < 0 ? -1 : 1);
        Place(Valley.Litter + Scale(_wall, 9.5f) + Scale(Right(_wall), 4), Dogs.Bars); Ahead = Scale(_wall, -1); _speed = 2.5f; game.Cue("twig", Feet, .5f);
    }
    /// <summary>From 0 to 1: how much what it shows matters now. For the eye alone.</summary>
    public float Shows { get; private set; }
    /// <summary>Whether it holds its breath in front of the litter.</summary>
    public bool Holds => Mood == Dogs.Bars && game.Smell == ProjectGame.Nose.Leaves && game.SmellTicks >= Stops;
    private (Vector3 Goal, float Want) Bars()
    {
        int t = game.SmellTicks; var side = Right(_wall); var at = Valley.Litter + Scale(_wall, ProjectGame.Wall + DogPose.Trunk + .03f) + Scale(side, -ProjectGame.GapAt * 1.05f);
        if (game.Smell != ProjectGame.Nose.Leaves)
        {
            // Something falls on the roof, and it is gone, as every dog would be.
            if (game.Smell == ProjectGame.Nose.Above && t == 1) game.Cue("yelp", Feet, 1);
            Eye = Feet + Scale(_wall, 5); if (Far(Feet, Valley.Litter) > 15) Go(Dogs.Away); return (Feet + Scale(Unit(_wall + Scale(side, .7f)), 4), 8);
        }
        if (t < Hears)
        {
            Eye = game.Hunter.Eyes; if (t % 58 == 20) game.Cue("pant", Feet, .5f); if (t is 450 or 580) game.Cue("claws", Feet, .4f); if (Far(Feet, at) < .5f && t is 400 or 520) game.Cue("whine", Feet, .6f);
        }
        else
        {
            // High in the crowns behind you, then over you. It follows it with its nose.
            Eye = Vector3.Lerp(Valley.Litter + Scale(_wall, -9) + Scale(side, 5) + new Vector3(0, 10, 0), Valley.Litter + new Vector3(0, 3.6f, 0), Math.Clamp((t - Hears) / 210f, 0, 1));
            if (t is Growls or Growls + 74) game.Cue("growl", Feet, t == Growls ? .6f : .9f);
        }
        return (at, Far(Feet, at) is > .05f and var far ? MathF.Min(4.6f, .5f + far * 1.7f) : 0);
    }
    private int _warm, _up;
    /// <summary>Whether it stands up against the tree of the beast.</summary>
    public bool Treed { get; private set; }
    /// <summary>Whether it runs ahead because you go the right way, as everybody can see.</summary>
    public bool Warm => Mood == Dogs.Lost && game.Trail.Sought != null && _warm > 14;

    /// <summary>A tick in which the world stands still.</summary>
    public void Hold() { (Before, AheadBefore) = (Feet, Ahead); Motion.Hold(); }

    /// <summary>What it is seen to do, for tests.</summary>
    internal string? Doing { get; private set; }
    /// <summary>What the body does, for the eye alone.</summary>
    private void Show()
    {
        var hunter = game.Hunter; float near = Far(Feet, hunter.Feet), pace = Far(Feet, Before) * 60; bool stands = pace < .25f;
        Vector3 face = hunter.Eyes, foe = game.Rival?.Feet + new Vector3(0, 1.4f, 0) ?? face; Vector3? watch = null; int since = Ticks;
        string? act = null;
        switch (Mood)
        {
            // It glances up at you now and then, and sits down when you stay.
            case Dogs.Heel when Shoal.Of(game).Hushed && _eats == 0 && stands: act = "sit"; since = Math.Min(_still, 330); break;
            case Dogs.Heel when Great.Dread.Stares(game) is { } dread && stands: act = "fear"; watch = Ticks % 260 < 70 && near < 9 ? face : dread; break;
            case Dogs.Heel when _eats > 0 && stands: act = "drink"; since = Meal - _eats; break;
            case Dogs.Heel when _sings > 0: act = stands ? "howl" : null; since = 230 - _sings; break;
            case Dogs.Heel when _amble.Act is { } does: act = _amble.Lead is { } lead ? Astray.Shows(lead.Mood, does, stands) : stands || does == "track" ? does : null; watch = does == "track" ? null : _amble.Watch; break;
            case Dogs.Heel when _whim > 0 && stands: (act, since) = (_does, Whims(_does) - _whim); break;
            case Dogs.Heel when _amble.Smells && stands: act = "track"; break;
            case Dogs.Heel: watch = Ticks % 260 < 70 && near < 6 || near > 4.5f && Ticks % 200 < 75 && Dot(Feet - hunter.Feet, Ahead) > 0 ? face : null;
                if (stands && _still > 90 && Hearth() is { } fire) { (act, since, watch) = ("hearth", _still - 90, null); break; }
                // Who stays long gets a nose under the hand. Then it sits, lies down, and at last it sleeps.
                if (Leans && stands && Far(Feet, hunter.Feet) < .85f) { (act, since, watch) = ("lean", _still, null); break; }
                if (stands && _still > 200) (act, since) = _still < 330 && near < 2 ? ("nudge", _still - 200) : _still < 1100 ? ("sit", _still - 330) : _still < 2400 ? ("lie", _still - 1100) : ("sleep", _still - 2400);
                if (_still > 1500) watch = null; break;
            case Dogs.Lead: if (_waits && !_fetches) { act = stands ? "wait" : null; watch = face; } else if (pace < 3.7f) act = "track"; break;
            // First it stares at the find, then it asks with its eyes whether you have seen it.
            case Dogs.Point: act = stands ? "point" : "track"; watch = Ticks > 130 && Ticks % 150 < 55 ? face : Eye + new Vector3(0, .15f, 0); break;
            case Dogs.Lost when game.Trail.Sought != null && _pace > .4f: act = _warm > 14 ? pace < 3.7f ? "track" : null : stands ? "wait" : null; watch = _warm > 14 ? null : face; break;
            case Dogs.Lost: act = "lost"; break;
            case Dogs.Above: (act, since) = !stands ? (null, since) : Treed ? ("tree", _up % 210) : Knows ? ("growl", since) : _hark > 25 ? ("harks", since) : (null, since); watch = Knows ? Eye : null; break;
            // Nearer than it likes, it is afraid and shows it. From farther off it is a warning.
            case Dogs.Warn: act = Shuns is { } shun && Far(Feet, shun.At) < shun.Keep * .8f ? "fear" : "danger"; watch = Eye + new Vector3(0, 1.2f, 0); break;
            case Dogs.Sit when Rides is { } seat: (act, watch) = ("sit", seat.Face); break;
            case Dogs.Sit when _visit is { } v && _onward.Asks: act = stands ? "come" : null; watch = stands ? face : null; break;
            case Dogs.Sit when _visit is { } v: act = stands ? v.Stroked ? "stroked" : Manner is { } way ? way : Naps ? "sleep" : Lies ? "lie" : "sit" : null; watch = v.Stroked ? null : v.Face + new Vector3(0, Manner == null ? 1.2f : 1.62f, 0); since = Manner == null ? _still : Math.Min(_still, ++_mannered); break;
            case Dogs.Sit: act = near < 1.3f && Ticks < 230 ? "petted" : "sit"; watch = near < 5 ? face : foe; if (act == "sit") since = Math.Max(0, Ticks - 200); if (near < 1.1f && Ticks is >= 230 and < 560) (act, watch) = (stands ? "lean" : null, null); if (!stands) act = null; break;
            case Dogs.Fight: act = Poised ? "poised" : Barking ? "bark" : "growl"; watch = foe; break;
            case Dogs.Spring: act = game.Rival is { } it && Far(Feet, it.Feet) < 2.6f ? "leap" : null; watch = foe; break;
            case Dogs.Dart: (act, since, watch) = _turned is > 0 and < 32 ? ("snaps", _turned, foe) : _turned == 0 && Ticks > 6 ? ("leap", Ticks, foe) : (null, since, foe); break;
            case Dogs.Hang: act = "hang"; break;
            case Dogs.Bars when game.Smell == ProjectGame.Nose.Leaves && stands:
                int t = game.SmellTicks; (act, watch) = (t < Hears ? "bars" : t < Growls ? "hears" : t < Stops ? "warns" : "frozen", t < Hears ? face : Eye); break;
            case Dogs.Taken when Ticks < Leap: act = "leap"; watch = foe; break;
            case Dogs.Taken: act = "taken"; since = Ticks % 140; watch = null; break;
            case Dogs.Hurt: act = stands && Ticks % 260 > 110 ? "lick" : "hurt"; watch = face; break;
        }
        Shows = Math.Clamp(Shows + (Mood == Dogs.Bars || Mood == Dogs.Above && Knows ? .025f : -.02f), 0, 1);
        if (Treads is { } led) (act, watch) = (led.Act, led.Act is null or "track" ? null : led.Face);
        if (_shakes > 0) (act, since, watch) = ("shake", 92 - _shakes, null);
        if (_flies > 0) (act, since, watch) = (_high > 0 ? "drops" : "thrown", _long - _flies, null); else if (_lands > 0) (act, since, watch) = ("lands", Down - _lands, null);
        Doing = act; Motion.Tick(new(Feet, MathF.Atan2(Ahead.X, -Ahead.Z), act, since, watch, near < 3 ? .5f : 0), p => Treads is { } own ? p with { Y = own.Floor(p) } : Rides != null ? p with { Y = Feet.Y } : _flies > 0 ? Ground.On(p) + new Vector3(0, Feet.Y - Ground.On(Feet).Y, 0) : Mood == Dogs.Taken ? p with { Y = Feet.Y - (Dot(p - Feet, Ahead) > 0 ? .24f : 0) } : Ground.On(p));
    }

    /// <summary>Where it was against the beast when its teeth closed. From there it wheels round to the heel, and the beast turns after it.</summary>
    private Vector3 _bit;
    private Vector3 Heel(Foe foe)
    {
        var to = Scale(foe.Ahead, -.55f) + Scale(Right(foe.Ahead), .5f); float far = Length(_bit) + (Length(to) - Length(_bit)) * .10f;
        return _bit = Scale(Turn(Unit(_bit), Unit(to), MathF.Min(.03f + Ticks * .006f, .15f)), far);
    }

    /// <summary>Thrown off, it flies in a low arc, goes down where it lands and has its feet under it again a moment later.</summary>
    private const int Flight = 24, Down = 20;
    private int _flies, _long; private float _high; private Vector3 _thrown;
    private void Fly()
    {
        _flies--; float u = 1 - _flies / (float)_long; Feet = Ground.Walk(Ground.On(Feet), _thrown, .3f); Feet.Y += _high * (1 - u * u) + 1.7f * u * (1 - u); if (_flies == 0) { game.Cue("leaves", Feet, .9f); _lands = Down; }
        Show();
    }
    private int _lands;
    /// <summary>When the light dies it leaps at the beast, and the hand catches it: so many ticks.</summary>
    private const int Leap = 18; private Vector3 _from;
    /// <summary>Let go in the fork of a tree, it jumps down.</summary>
    public void Freed()
    {
        Go(Dogs.Fight); float high = Feet.Y - Ground.On(Feet).Y; if (high < .5f) { Feet = Ground.On(Feet); return; }
        (_high, _speed) = (high, 0); _flies = _long = (int)(60 * MathF.Sqrt(2 * high / 9.8f)); _thrown = Scale(Ahead, 1.6f / _long);
    }

    /// <summary>Whose head it turns, for how long it has been turned, and how often in a row the same has been done. After two times it is expected; a bite in between, and it is new again.</summary>
    private Foe? _drawn; private int _turned, _tricks;
    /// <summary>How often a blow went past because of it. For the player of whole games.</summary>
    internal int Turned { get; private set; }
    /// <summary>How often it came too late or once too often, and how often it had a hold.</summary>
    internal int Late { get; private set; } internal int Bites { get; private set; }
    /// <summary>A blow that you could let it spoil is on its way: it goes down in front and waits for the whistle.</summary>
    internal bool Poised => Ready && _covered == 0 && game.Rival is { Heeds: true, Soon: > 14 and < 52 } foe && Far(Feet, foe.Feet) < 7;
    private void Hit(Foe foe) { Late++; Go(Dogs.Hang); Shaken(); Rest += 120; game.Cue("whine", Feet, .7f); }

    private int _covered;
    /// <summary>For the player and the tests: does it stand behind you now?</summary>
    internal bool Covered => _covered > 0 && Mood == Dogs.Fight && Far(Feet, game.Hunter.Feet) < 2.6f && Dot(Feet - game.Hunter.Feet, game.Hunter.Ahead) < 0;
    /// <summary>A great blow was held in front of it. It forgets its pain and comes out from behind you.</summary>
    /// <returns>Whether it was there.</returns>
    internal bool Shielded() { if (!Covered) return false; (_covered, Rest) = (0, 0); game.Cue("bark", Feet, 1.1f); if (Ready) Go(Dogs.Spring); return true; }

    /// <summary>The beast shakes it off. A god shakes harder.</summary>
    public void Shaken()
    {
        if (Mood != Dogs.Hang) return;
        _thrown = Scale(Unit(Flat(Feet - (game.Rival?.Feet ?? Feet + Ahead))), 1.9f / Flight); _flies = _long = Flight; (_high, _speed) = (0, 0);
        Rest = game.Nature.FearsDog ? 420 : 660;
        Go(Dogs.Fight);
        game.Cue("yelp", Feet, .8f);
    }
}
