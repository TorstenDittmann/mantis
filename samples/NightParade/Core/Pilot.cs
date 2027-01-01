using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;
using static System.Math;

namespace MantisProject;

/// <summary>
/// Plays the hunt with the same buttons as a person and sees only what a person sees: the raised arm, the dog, the signs.
/// Skill is how often it answers a blow in time. The recorded run, the tests and the balance come from it.
/// </summary>
internal sealed class Pilot(ProjectGame game, int seed, float skill, Verdict wish = Verdict.Settled, bool wise = true)
{
    private static readonly Lazy<Replay<PlayerCommand>> Run = new(() =>
    {
        // NIGHT_PLAYER="1 .15" records another player, for pictures of what the good one never suffers.
        // One player in four falls in the den. The recorded one is among the others: if a change of the rules lets it fall, look at many (rounds.cs -- players) and take another number.
        string[] player = (Environment.GetEnvironmentVariable("NIGHT_PLAYER") ?? "2 .8").Split(' ');
        if (player[0] == "new") return Newcomer.Record(60 * 60 * 40, player.Length > 1 ? int.Parse(player[1]) : 3);
        // "follow 1" is somebody who knows only the mark and the line on top.
        if (player[0] == "follow") { var g = new ProjectGame(); g.Reset(); var who = new Follower(g, player.Length > 1 ? int.Parse(player[1]) : 1); var pressed = new List<ScheduledInput<PlayerCommand>>(); int until = player.Length > 2 ? int.Parse(player[2]) : 35900; while (g.Tick < until) { var c = who.Think(); pressed.Add(new(g.Tick + 1, c)); g.StepCommand(c); } return new([.. pressed]); }
        // Ten minutes are the longest that one recording of the tools may be. It ends in the wake.
        return Record(35900, int.Parse(player[0]), float.Parse(player[1], System.Globalization.CultureInfo.InvariantCulture), further: true);
    });
    public static Replay<PlayerCommand> Recorded => Run.Value;

    private static readonly bool NoRound = Environment.GetEnvironmentVariable("NOROUND") == "1", Learnt = Environment.GetEnvironmentVariable("LEARNT") == "1";
    private readonly SeededRandom _random = new(seed, 5);
    private double _yaw, _pitch;
    private int _answer, _wait, _stuck, _aside, _asked;
    private Blow? _seen;
    private int _seenAt = -1;
    private Vector3 _was;
    private bool _held, _stoneSeen;

    /// <summary>Whoever has fallen looks more closely the next time.</summary>
    internal void Learns(float to) => skill = to;

    /// <summary>Play one whole hunt, from the title to the page behind it, and keep what was pressed.</summary>
    public static Replay<PlayerCommand> Record(int most, int seed = 3, float skill = .8f, Verdict wish = Verdict.Settled, bool wise = true, int hunts = 1, Action<ProjectGame, PlayerCommand>? watch = null, bool further = false, string? contract = null)
    {
        var game = new ProjectGame { Staged = contract == null ? further ? null : "litter" : "hunt:" + contract + (Environment.GetEnvironmentVariable("HOUR") is { } hour ? "@" + hour : seed % 3 == 0 || contract == "night" ? "@20.6" : "@16.5") };
        game.Reset();
        var pilot = new Pilot(game, seed, skill, wish, wise) { Further = further };
        var inputs = new List<ScheduledInput<PlayerCommand>>();
        int over = 0;
        // In the studio a minute is enough for a picture, except for the way to the lake.
        if (Show.Stage is not (null or "litter")) most = 60 * (Show.Stage.StartsWith("vixen:") ? 150 : Show.Stage.StartsWith("hunt:sarugami") || Show.Stage.StartsWith("hunt:parade") || Show.Stage.StartsWith("hunt:tengu") || Show.Stage.StartsWith("hunt:lord") ? 240 : 90);
        while (game.Tick < most && over < 240)
        {
            // For tests: LEARNT=1 gives the hands the round cut from the beginning.
            if (game.Tick == 60 && Learnt) game.Facts["art.turn"] = "1";
            var command = pilot.Think();
            inputs.Add(new(game.Tick + 1, command));
            game.StepCommand(command);
            watch?.Invoke(game, command);
            if (contract != null) { if (game.Chapter == Chapter.Free && game.Fact("hunt." + contract) is "killed" or "bound" or "settled" or "none") over++; continue; }
            if (further ? game.Fact("met.oyuki") != "" : game.Chapter == Chapter.Page && game.Hunt >= hunts) over++;
        }
        return new([.. inputs]);
    }

    private static PlayerCommand Press(PlayerButtons buttons, double x = 0, double y = 0, PlayerButtons held = None) => new(MoveX: x, MoveY: y, Held: held | buttons, Pressed: buttons);

    private void Aim(Vector3 at, double share = .16, double most = .11)
    {
        var to = at - game.Hunter.Eyes;
        double yaw = Atan2(-to.X, -to.Z), pitch = Atan2(to.Y, Sqrt(to.X * to.X + to.Z * to.Z));
        _yaw = Clamp(IEEERemainder(yaw - game.Hunter.Yaw, Tau) * share, -most, most);
        _pitch = Clamp((pitch - game.Hunter.Pitch) * share, -most, most);
    }

    public PlayerCommand Think()
    {
        (_yaw, _pitch) = (0, 0);
        var c = Choose(); if (Rounds()) c = c with { Pressed = c.Pressed | Fire, Held = c.Held | Fire };
        // Right is positive for the mouse and negative for the yaw.
        return game.Chapter == Chapter.Free && (game.Running != null || _road != null || _monk != null || _beans != null || _silk != null || _snow != null || _cold != null || _white != null || _marsh != null || _lost != null || _wheel != null || _leaps != null || _swims != null || _dam != null || _saddles != null || _sister != null || _still != null || _ropes != null || _ask != null || Show.Stage?.StartsWith("back") == true) ? c : c with { LookX = -_yaw, LookY = _pitch };
    }

    private Blade.SaddleGuide? _saddles; private Blade.SisterGuide? _sister; private Blade.StillGuide? _still;
    private Blade.AskGuide? _ask; private Yokai.WalkerGuide? _road; private Yokai.MikoshiGuide? _monk; private Yokai.BeansGuide? _beans; private Yokai.SilkGuide? _silk; private Hounds.KuzuhaGuide? _snow; private Hounds.ColdfireGuide? _cold; private Hounds.WhiteoutGuide? _white; private Blade.MarshGuide? _marsh; private Blade.RoadGuide? _lost; private Blade.WheelGuide? _wheel; private Blade.LeapGuide? _leaps; private Blade.SwimGuide? _swims; private Yokai.UnderDamGuide? _dam; private Blade.RopeGuide? _ropes;
    // Whoever has learnt the round cut uses it now and then, when it occurs to them in time.
    private int _since; private bool _goesRound;
    private bool Rounds()
    {
        var h = game.Hunter; if (NoRound && !game.Ape.Ends || !h.MayRound) { _since = 0; return false; }
        if (_since++ == 0) _goesRound = _random.Value() < (game.Ape.Ends ? .35f + .6f * skill : skill * .75f); return _goesRound && _since == 4 + (int)(8 * (1 - skill));
    }

    private PlayerCommand Choose()
    {
        if (game.Stage == Stage.Title) return Press(game.Tick == 30 ? Jump : None);
        if (Drill.On) return Drill.Press(game.Tick);
        if (Show.Stage?.StartsWith("ape:rope") == true) { _pitch = Clamp((-.62 - game.Hunter.Pitch) * .2, -.05, .05); return game.Tick == 60 ? Press(Prone) : game.Tick is >= 100 and < 170 ? new(Held: Crouch, Pressed: game.Tick == 120 ? Fire : None, MoveY: 0) : default; }
        if (Show.Stage?.StartsWith("stems") == true) return game.Tick % 50 == 40 ? Press(Fire, game.Tick % 100 == 40 ? 1 : -1) : default;
        if (Show.Stage?.StartsWith("windstones:") == true && Show.Stage.Contains(":goes")) return game.Tick < 20 ? default : (_leaps ??= new()).Press(game);
        if (Show.Stage?.StartsWith("still:") == true && Show.Stage.Contains(":goes")) return game.Tick < 20 ? default : (_still ??= new()).Press(game);
        if (Show.Stage?.StartsWith("sister:") == true && Show.Stage.Contains(":goes")) return game.Tick < 20 ? default : (_sister ??= new()).Press(game);
        if (Show.Stage?.StartsWith("saddle:") == true && Show.Stage.Contains(":goes")) return game.Tick < 20 ? default : (_saddles ??= new(Show.Stage.Contains(":careless"))).Press(game);
        if (Show.Stage?.StartsWith("behind:") == true && Show.Stage.Contains(":goes")) return game.Tick < 20 ? default : (_ropes ??= new(Show.Stage.Contains(":climbs"))).Press(game);
        if ((Show.Stage ?? game.Staged)?.StartsWith("underdam:goes") == true) return game.Tick < 20 ? default : (_dam ??= new()).Press(game);
        if (Show.Stage?.StartsWith("under:") == true && Show.Stage.Contains(":goes")) return game.Tick < 20 ? default : (_swims ??= new(Show.Stage.Contains(":stays"))).Press(game);
        if (Show.Stage?.StartsWith("back") == true) return Tale.WayBack.Guide(game);
        if (Show.Stage?.StartsWith("whiteout:") == true) return (_white ??= new(Show.Stage[9..].Split('@')[0])).Press(game);
        if (Show.Stage?.StartsWith("longroads:ask") == true) return (_ask ??= new(Environment.GetEnvironmentVariable("NIGHT_ASK") ?? "win")).Press(game);
        if (Show.Stage?.StartsWith("longroads:wheel") == true) return (_wheel ??= new(Show.Stage.Split('@')[0].EndsWith("wheel-out") ? "out" : "up")).Press(game);
        if (Show.Stage?.StartsWith("longroads:") == true) return (_lost ??= new(Show.Stage[10..].Split('@')[0] switch { "drill" or "follow" => "teach", "post" => "walk", var other => other })).Press(game);
        if (Show.Stage?.StartsWith("marsh:fight") == true || Show.Stage?.StartsWith("marsh:walk") == true || Show.Stage?.StartsWith("marsh:seek") == true) return (_marsh ??= new(Show.Stage.Split('@')[0].Split(':') is [_, "fight", var side] ? side : Show.Stage.StartsWith("marsh:walk") ? "walk" : "gong")).Press(game);
        if (Show.Stage?.StartsWith("coldfire:") == true) return (_cold ??= new(Show.Stage[9..].Split('@')[0])).Press(game);
        if (Show.Stage?.StartsWith("vixen:") == true) return (_snow ??= new(Show.Stage[6..].Split('@')[0])).Press(game);
        if (Show.Stage?.StartsWith("walker:") == true) return (_road ??= new(Show.Stage[7..].Split('@')[0])).Press(game);
        if (Show.Stage?.StartsWith("mikoshi:") == true) return (_monk ??= new(Show.Stage[8..].Split('@')[0])).Press(game);
        if (Show.Stage?.StartsWith("beans:") == true) return (_beans ??= new(Show.Stage[6..].Split('@')[0])).Press(game);
        if (Show.Stage?.StartsWith("silk:guide:") == true) return (_silk ??= new(Show.Stage[11..].Split('@')[0])).Press(game);
        if (_wait > 0) _wait--;
        if (game.Chapter == Chapter.Page) { game.Again = !Further; return Press(game.Since >= 260 && game.Since % 40 == 20 && game.Hunt < 99 ? Further ? Interact : Reload : None); }
        if (game.Reading) return Show.Stage?.StartsWith("read:") == true || Show.Stage?.StartsWith("guidepost:map") == true ? default : Leaf();
        if (game.Hunter.Act == Act.Down) return default;
        return game.Chapter switch
        {
            Chapter.Litter => Sit(),
            Chapter.Judge => Decide(),
            Chapter.Free => game.Running?.Guide(game, _random, skill) ?? (Further && Show.Stage is null or "litter" ? Stroll() : default),
            _ when game.Ape.Here && game.Ape.Mood is not (Mood.Flee or Mood.Rest) => Fight(),
            Chapter.Den when game.Ape.Mood == Mood.Rest => Creep(),
            _ => Follow()
        };
    }

    private PlayerCommand Sit()
    {
        // The throat, just below the jaw.
        var goal = game.Ape.Head - new Vector3(0, .27f, 0); Aim(game.MayStab ? goal : game.Smell == ProjectGame.Nose.Above && game.SmellTicks > 150 ? game.Ape.Hand(true) : game.Ape.Head, .12);
        return Press(game.MayStab && game.Stared > ProjectGame.Stare + 10 + seed % 5 * 24 && Dot(Unit(goal - game.Hunter.Eyes), game.Hunter.Sight) > .995f && game.Hunter.Act == Act.Ready ? Fire : None);
    }

    private PlayerCommand Leaf()
    {
        if (_wait > 0) return default;
        _wait = 24;
        if (game.Chapter == Chapter.Free) return Leaves.Riddle(game) is not { Bar: "" } ? Press(Reload) : game.Running!.Wants(game) is var name && game.Leafed == Leaves.Names && game.Focus != name ? Press(None, 0, -1) : Press(Interact);
        if (!game.Camped) return Press(Reload);
        int want = wise ? Array.IndexOf(Nature.All, game.Nature) : (Array.IndexOf(Nature.All, game.Nature) + 1) % 4;
        return game.Focus == want ? Press(Interact) : Press(None, 0, -1);
    }

    private PlayerCommand Decide()
    {
        if (game.Since < 200) { Aim(game.Ape.Head, .05); return default; }
        var verdict = game.RightName ? wish : Verdict.Killed;
        Aim(game.Ape.Head, .1);
        bool far = Far(game.Ape.Feet, game.Hunter.Feet) > (verdict == Verdict.Killed ? 1.7f : 3);
        if (far) return new(MoveY: 1);
        if (verdict == Verdict.Bound) return new(Held: Reload);
        if (_wait > 0) return default;
        _wait = 40;
        return Press(verdict == Verdict.Settled ? Interact : Fire);
    }

    private PlayerCommand Walk(Vector3 to, bool run, bool low = false)
    {
        var h = game.Hunter;
        Aim(to with { Y = h.Eyes.Y - .35f }, .1, .07);
        _stuck = Far(_was, h.Feet) < .012f ? _stuck + 1 : Max(0, _stuck - 1); _was = h.Feet;
        if (_stuck > 20) { _stuck = 0; _aside = _random.Chance(.5f) ? 34 : -34; }
        double side = 0;
        if (_aside != 0) { side = Sign(_aside); _aside -= Sign(_aside); }
        bool facing = Dot(Unit(Flat(to - h.Feet)), h.Ahead) > .7f;
        return new(MoveX: side, MoveY: facing ? 1 : 0, Held: (run ? Sprint : None) | (low ? Crouch : None));
    }

    private PlayerCommand Follow()
    {
        var h = game.Hunter;
        if (game.Near is { } sign)
        {
            Aim(sign.At);
            _asked++;
            return _asked > 24 ? Press(Reset(Interact)) : default;
        }
        _asked = 0;
        // Along the trail to the next sign, the way the dog shows, and by the stones where it cannot.
        var next = game.Trail.Signs.FirstOrDefault(s => !s.Read && Valley.Near(s.From ?? s.At).Along > game.Trail.Reached - 14);
        // Both lies: it believes one as often as it fails to turn a blow. Down the stream it goes until the stone comes, and then it knows better.
        if (next?.Look == "stones") { _down ??= _random.Range(0f, 1f) > skill; if (_down == true && !game.Trail.Lies.Paid) return Walk(new(-19, 0, Valley.Stream(-19) + 1), true); }
        if (next == game.Trail.Trick) { _false ??= _random.Range(0f, 1f) > skill; if (_false == false) return Walk(game.Trail.Toward(h.Feet, Valley.Way[10]), true); }
        // What has no words it only looks at.
        if (next is { Spoken: false } && next != game.Trail.Trick && Far(h.Feet, next.At) < 3.4f) { Aim(next.Face); return default; }
        if (next?.From is { } aside && next == game.Trail.Sought && Far(h.Feet, next.At) > 4.5f && _searched < 60 * 60) return Search(aside);
        _searched = 0;
        var step = next != null ? game.Trail.Step(h.Feet, next) : Far(h.Feet, Valley.Den) < 7 ? Valley.Den : game.Trail.Toward(h.Feet, Valley.Den);
        return Walk(step, true);
    }

    private int _searched; private float _heading; private bool? _down, _false;
    /// <summary>It does not know where the sign is. It walks some steps, looks at the dog, and turns when the dog stays behind. When the dog runs ahead it follows the dog.</summary>
    private PlayerCommand Search(Vector3 aside)
    {
        var h = game.Hunter; if (_searched++ == 0) _heading = _random.Range(0f, 6.28f);
        if (game.Dog.Mood == Dogs.Point || game.Dog.Warm) return Walk(game.Dog.Feet, true);
        if (_searched % 170 == 0) _heading += 2.4f; var (sin, cos) = Exact.SinCos(_heading);
        return Walk(Far(h.Feet, aside) > 13 ? aside : h.Feet + new Vector3((float)sin * 5, 0, (float)cos * 5), true);
    }

    private PlayerButtons Reset(PlayerButtons b) { _asked = 0; return b; }

    /// <summary>Whether it goes on into the open island after the first hunt: down the road to the town, to talk to the oldest bride.</summary>
    internal bool Further { get; init; }

    private PlayerCommand Stroll()
    {
        var h = game.Hunter;
        if (Tale.Bride.Next(game) is { } next)
        {
            if (Far(h.Feet, next.At) > (next.Id == "" ? 0 : 1.7f)) return Walk(next.At, true);
            Aim(next.At); return Press(game.Offer?.Id == next.Id && game.Tick % 30 == 0 ? Interact : None);
        }
        var bride = game.Souls.First(s => s.Id == "oyuki");
        if (bride.Here && Far(h.Feet, bride.Feet) < 30)
        {
            if (Far(h.Feet, bride.Feet) > 2) return Walk(bride.Feet, true);
            Aim(bride.Feet + new Vector3(0, 1.45f, 0));
            return Press(game.Offer?.Id == "soul.oyuki" && game.Tick % 30 == 0 && game.Fact("met.oyuki") == "" ? Interact : None);
        }
        var road = Isle.Beds.First();
        int near = Enumerable.Range(0, road.Count).MinBy(i => Far(road[i], h.Feet));
        return Walk(road[Min(road.Count - 1, near + 2)], true);
    }

    private PlayerCommand Creep()
    {
        var h = game.Hunter;
        float far = Far(h.Feet, game.Ape.Feet);
        if (game.Carried > 0 && far < 11 && !game.Nature.Hears && _wait == 0 && Dot(Unit(Flat(game.Ape.Feet - h.Feet)), h.Ahead) > .9f) { _wait = 60; return Press(Prone); }
        if (far < 2.1f) { Aim(game.Ape.Head); return _held ? new PlayerCommand(Held: h.Act == Act.Draw && h.Heavy ? Crouch : Fire | Crouch) : Start(); }
        return Walk(game.Ape.Feet, false, far < 13);
    }

    private PlayerCommand Start() { _held = true; return Press(Fire, 0, 0, Crouch); }

    private PlayerCommand Fight()
    {
        _held = false;
        var h = game.Hunter; var ape = game.Ape; if (ape.Finished) return default;
        float far = Far(h.Feet, ape.Feet);
        if (h.Act == Act.Held) return Press(game.Tick % 14 == 0 ? Fire : None);
        if (h.Act == Act.Thrown) return Press(h.Lying && _random.Chance(.06f * skill) ? Jump : None, 1);
        Aim(ape.Mood is Mood.Fall or Mood.Laugh or Mood.Stuck ? ape.Head : Mix(ape.Heart, ape.Head, .4f), .2, .13);

        if (ape.Hunts && !ape.Landed && ape.Mood is Mood.Perch or Mood.Climb or Mood.Attack or Mood.Stalk && !(ape.Mood == Mood.Attack && _hears)) return Stalked();
        // A stone comes: turn it back or step aside.
        if (ape.Stones.FirstOrDefault(s => !s.Returned) is { } stone && (!ape.Hunts || Dot(Unit(stone.At - h.Eyes), h.Sight) > .25f))
        {
            Aim(stone.At, .3, .2);
            if (!_stoneSeen) { _stoneSeen = true; _answer = _random.Value() < skill ? 1 : 2; }
            float left = Length(stone.At - h.Eyes) / MathF.Max(.01f, Length(stone.Speed));
            return _answer == 1 && left < 7 ? new(Held: PlayerButtons.Aim) : _answer == 2 && left < 16 ? Press(_random.Chance(.5f) ? Jump : None, 1) : default;
        }
        _stoneSeen = false;

        if (ape.Mood == Mood.Attack && ape.Blow is { } blow)
        {
            int at = ape.Wind(blow) - ape.Ticks;
            if (_seen != blow || at > _seenAt) { _seen = blow; _answer = _random.Value() < skill ? 1 : _random.Value() < .5f ? 2 : 0; }
            _seenAt = at; if (_answer == 1 && at > 24) _whistles = blow.Parry ? _random.Value() < .25f * skill : _random.Value() < skill && blow != Blow.Grab; if (_whistles && at is < 24 and > 12 && game.Dog.Poised) { _whistles = false; return Press(Vault); }
            int hits = blow.Name switch { "leap" => blow.Strike, "backhand" => 3, _ => 5 };
            if (at > -blow.Strike - 1)
            {
                if (_answer != 1 && blow == Blow.Grab) return default;
                if (_answer == 0) return Swing(far);
                if (blow.Parry) return at + hits is < 7 && at + hits > -6 ? new(Held: _answer == 1 ? PlayerButtons.Aim : None) : _answer == 2 ? new(Held: PlayerButtons.Aim) : new(MoveY: far > 2.3f ? .3 : 0);
                // Not to be stopped by a blade: to the side, or a thrust into the open arms.
                if (blow == Blow.Grab && at is > 8 and < 26 && far < 2.6f && _answer == 1) return Swing(far, true);
                return at + hits is <= 8 and > 2 && h.Act != Act.Cut ? Press(Jump, 1, blow.Name == "leap" ? -.3 : 0) : default;
            }
            return Swing(far);
        }
        if (ape.Mood is Mood.Perch or Mood.Climb) return Wait();
        if (game.Charms > 0 && game.Named >= 0 && game.Chapter == Chapter.Den && far is < 9 and > 2 && ape.Mood == Mood.Stalk && ape.Ticks > 20 && Dot(Unit(ape.Heart - h.Eyes), h.Sight) > .93f && game.Paper is null or { Gone: true } && _wait == 0) { _wait = 420; return Press(Use); }
        if (game.Pictures > 0 && game.Called == 0 && far < 6 && game.Chapter == Chapter.Den) return Press(Reload);
        // Who is good keeps it back for a blow as often as he sends it for the leg.
        if (game.Dog.Ready && far < 6 && ape.Mood == Mood.Stalk && _wait < 380 && (game.Dog.Turned + game.Dog.Bites) % 2 < 2 - skill * 1.6f) return Press(Vault);
        if (ape.Open) return Swing(far);
        // Between the blows a little pressure, but not against one that hears it.
        if (ape.Mood is Mood.Stalk && !game.Nature.Hears && _random.Chance(.03f * skill) && far < 4) return Swing(far);
        double back = far < 2.6f ? -.7 : far > 4.8f ? .8 : 0;
        return new(MoveX: .3 * Sin(game.Tick / 70.0) is var x ? Round(x, 3) : 0, MoveY: back);
    }

    /// <summary>It is up there. Somebody who knows what he does lights the fire, gets his dog back, and never stands still. Others stand and stare.</summary>
    private PlayerCommand Wait()
    {
        var h = game.Hunter;
        if (_wits < 0 || game.Ape.Ticks == 1) _wits = _random.Value();
        if (_wits > skill + .15f) return default;
        if (!game.Fire)
        {
            if (Far(h.Feet, ProjectGame.Embers) > 1.7f) return Walk(ProjectGame.Embers + Scale(Unit(Flat(h.Feet - ProjectGame.Embers)), 1.2f), true);
            return new(Held: Interact);
        }
        if (game.Dog.Mood == Hounds.Dogs.Taken && game.Ape.Prey is { } dog) return Far(h.Feet, dog) > 4 ? Walk(dog, true) : Press(game.Tick % 40 == 0 ? Vault : None);
        return Walk(Valley.Den + new Vector3((float)(4 * Sin(game.Tick / 90.0)), 0, (float)(4 * Cos(game.Tick / 90.0))), false);
    }
    private bool _whistles; private float _wits = -1;

    /// <summary>It is above. Nobody sees through leaves: this player turns to what it has heard, true or not, and to where the dog looks if it is clever enough to look at the dog.</summary>
    private PlayerCommand Stalked()
    {
        var h = game.Hunter; var ape = game.Ape;
        if (ape.Noise.Tick != _noise) { _noise = ape.Noise.Tick; _turns = game.Tick + 16 + (int)((1 - skill) * 45); float wrong = (1 - skill) * .9f * (_random.Value() - .5f); var to = ape.Noise.At - h.Eyes; _heard = h.Eyes + to + Scale(Right(Unit(Flat(to))), wrong * Far(ape.Noise.At, h.Eyes)); _asks = _random.Value() < skill; _hears = false; }
        if (game.Dog.Mood == Hounds.Dogs.Above && game.Dog.Knows && _asks) (_look, _turns) = (game.Dog.Eye, long.MaxValue); else if (game.Tick >= _turns) (_look, _turns) = (_heard, long.MaxValue);
        // The branch, or the shadow itself. Who has neither stands where it lands.
        if (ape.Mood == Mood.Attack && !_hears && ape.Ticks == 2) _hears = Dot(Unit(ape.Head - h.Eyes), h.Sight) > .55f || _random.Value() < skill * .75f;
        if (_look == default) _look = h.Eyes + h.Ahead; Aim(_look, .09, .06);
        // Looking round it goes on slowly, and stands again. Who has understood the lantern lifts it.
        if (ape.Noise.At is var last && Far(last, h.Feet) > 13 && Dot(Unit(Flat(last - h.Feet)), h.Ahead) > .8f) _follows = 60; else if (_follows > 0) _follows--;
        if (h.Lamp is { Lit: false, Yours: true } && game.Tick % 90 == 0 && h.Act == Act.Ready) return new(Held: HandLamp.Key, Pressed: HandLamp.Key);
        bool goes = _follows > 0 || game.Tick / 170 % 3 == 0; return new(MoveY: goes ? .5 : 0, Held: skill > .5f && game.Dog.Knows ? HandLamp.Key : None);
    }
    private long _noise, _turns = long.MaxValue; private Vector3 _heard, _look; private bool _asks, _hears; private int _follows;

    private PlayerCommand Swing(float far, bool thrust = false)
    {
        var h = game.Hunter;
        if (far > 2.0f && !thrust) return new(MoveY: 1, Held: far > 3 ? Sprint : None);
        bool again = h.Act == Act.Ready || h.Act == Act.Recover && h.Ticks == 4;
        double side = thrust || game.Tick / 40 % 3 == 0 ? 0 : game.Tick / 40 % 3 == 1 ? 1 : -1;
        return again ? Press(Fire, side, thrust || side == 0 ? 1 : 0) : new(MoveY: far > 1.4f ? .4 : 0);
    }
}
