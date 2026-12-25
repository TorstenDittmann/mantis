using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>One way to attack. The foe winds up, which can be seen and heard, strikes at the place it has chosen, and is open for a while.</summary>
/// <param name="Windup">Ticks before the blow, of the blow, and until it can move again.</param>
/// <param name="Reach">Metres from its middle that the blow reaches, and the width of the arc as a cosine.</param>
/// <param name="Near">It is used between these distances.</param>
/// <param name="Arms">How many arms it needs.</param>
internal sealed record Blow(string Name, int Windup, int Strike, int Recover, float Reach, float Arc, float Harm, float Push, float Near, float Far, int Arms, float Often)
{
    public static readonly Blow Drop = new("drop", 34, 36, 40, 1.9f, -1, .24f, 8, 0, 12, 0, 0);
}

/// <summary>How a kind of being fights.</summary>
/// <param name="Poise">How much weight throws it off balance.</param>
/// <param name="Apart">How far it keeps away while others attack.</param>
internal sealed record Style(string Name, float Walk, float Run, float Poise, float Apart, params Blow[] Blows)
{
    /// <summary>Two of them may attack at once.</summary>
    public bool Small { get; init; }
    public bool Fears { get; init; } = true;
    /// <summary>It covers its eyes when it knows what a gun does.</summary>
    public bool Clever { get; init; }
    /// <summary>How likely another blow follows at once. Five arms do not need to rest.</summary>
    public float Chain { get; init; }
    /// <summary>It can climb a roof and come down from there.</summary>
    public bool Climbs { get; init; }

    public static readonly Style
        Elder = new("elder", 1.7f, 4.6f, 1.25f, 11,
            new("lash", 32, 9, 38, 3.0f, .2f, .2f, 5.5f, 0, 2.9f, 1, 3), new("slam", 50, 8, 62, 2.7f, -.1f, .34f, 8, 0, 2.5f, 3, 1.6f), new("grasp", 38, 12, 60, 2.7f, .5f, .08f, 0, 0, 2.8f, 2, 1.8f),
            new("throw", 54, 6, 34, 0, 0, 0, 0, 8.5f, 17, 2, .5f), new("rush", 30, 34, 46, 1.7f, .1f, .26f, 9, 3.2f, 8.5f, 3, 1.6f)) { Clever = true, Chain = .55f, Climbs = true },
        Shed = new("shed", 1.6f, 3.4f, .35f, 5, new Blow("leap", 34, 26, 44, 1.1f, -1, .11f, 3, 1.6f, 5, 0, 2), new Blow("cling", 26, 10, 50, 1.4f, .2f, .06f, 0, 0, 1.4f, 0, 1)) { Small = true },
        Dog = new("dog", 2.4f, 6.4f, .3f, 5, new Blow("bite", 20, 8, 34, 1.7f, .3f, .1f, 2, 0, 1.6f, 0, 2), new Blow("leap", 24, 24, 46, 1.3f, 0, .14f, 5, 2, 5, 0, 1.4f)) { Small = true },
        Man = new("man", 1.6f, 3.8f, .5f, 9, new Blow("stab", 28, 8, 36, 2.1f, .5f, .12f, 1.5f, 0, 2, 1, 2), new Blow("shoot", 60, 4, 70, 0, 0, .16f, 2, 4, 30, 2, 2)) { Fears = false };
}

/// <summary>
/// The mind of whoever fights the player. It walks the ground like a body, keeps to the edge of what the player can see, asks the
/// <see cref="Fray"/> for its turn, and learns from what is done to it. The kinds draw <see cref="Move"/>, <see cref="Phase"/> and <see cref="Share"/>.
/// </summary>
internal sealed class Fighter(Being me, Style style)
{
    private enum Mood { Wait, Stalk, Close, Blow, Stagger, Flee, Holds, Shield, Jink, Climb, Lurk, Tear, Crawl, Errand, Fuse }
    public Being Me { get; } = me;
    public Style Style { get; set; } = style;
    private Mood _mood; private Perch _perch; private Hanging? _sheet; private float _tough; private int _aimed, _jinked, _chain, _climbed, _since, _side = 1, _turnBegan, _stagger = 78, _brave, _flick;

    /// <summary>What it does, for whoever draws it: the name of a <see cref="Blow"/>, "stalk", "watch", "shield", "stagger", "flee", "hold", "jink", "climb", "lurk", "tear" or "pipe".</summary>
    public string Move => _mood switch { Mood.Blow => _blow!.Name, Mood.Stagger => "stagger", Mood.Flee => "flee", Mood.Holds => "hold", Mood.Shield => "shield", Mood.Wait => Stance ?? "watch", Mood.Jink => "jink", Mood.Climb => "climb", Mood.Lurk => "lurk", Mood.Tear => "tear", Mood.Crawl => "crawl", Mood.Errand when _works => "tear", Mood.Fuse when _picks > 0 => "grab", _ => _call > 0 ? "pipe" : Me.Speed < .2f ? "watch" : "stalk" };
    /// <summary>"windup", "strike", "recover" or "none".</summary>
    public string Phase => _mood != Mood.Blow ? "none" : _since < _windup ? "windup" : _since < _windup + _blow!.Strike ? "strike" : "recover";
    /// <summary>How far it is in the phase, from 0 to 1.</summary>
    public float Share => _mood switch { Mood.Blow => _since < _windup ? _since / (float)_windup : _since < _windup + _blow!.Strike ? (_since - _windup) / (float)_blow.Strike : (_since - _windup - _blow.Strike) / (float)_blow.Recover, Mood.Stagger => _since / (float)_stagger, Mood.Climb => Math.Clamp(_since / (float)Climbing, 0, 1), Mood.Tear => _since / (float)Tearing, Mood.Errand when _works => _work % Tearing / (float)Tearing, _ => 0 };
    /// <summary>The point it strikes at, and the arm that does it.</summary>
    public Vector3 Reach { get; private set; }
    public int Arm { get; private set; }
    /// <summary>It cannot defend itself: off balance, or after a blow.</summary>
    public bool Open => _mood == Mood.Stagger || Phase == "recover";
    /// <summary>The tick at which what it does now began.</summary>
    public int Clock { get; private set; }
    public bool Shields => _mood == Mood.Shield;
    /// <summary>It cannot see for so many ticks.</summary>
    public int Dazzled { get; private set; }
    /// <summary>How well it knows a kind of harm by now.</summary>
    public int Knows(string kind) => _knows.GetValueOrDefault(kind);

    private readonly Dictionary<string, int> _knows = []; private Blow? _blow; private int _windup, _call, _calm = 60; private bool _landed, _parried; private int _missed; private float _poise, _lost; private Vector3? _lair, _leave; private float _leash; private bool _wait; private Being? _want, _prey; private CharacterCapsule? _body; private Vector2 _pushed; private Vector3 _from; private Mood _after;

    // ---- Orders of the one who wrote the chapter

    /// <summary>Stay within some metres of a place.</summary>
    private Vector3 _stood; private int _stuck; private long _back;
    public Fighter Lair(Vector3 at, float reach) { (_lair, _leash) = (at, reach); return this; }
    /// <summary>Watch and do nothing until it is let go.</summary>
    public Fighter Wait(bool waits) { _wait = waits; if (waits) Be(Mood.Wait); else if (_mood == Mood.Wait) Be(Mood.Stalk); return this; }
    /// <summary>Go away for good. It counts as beaten when it is out of sight.</summary>
    public Fighter Leave(Vector3 at) { _leave = at; Be(Mood.Flee); return this; }
    /// <summary>Go for this friend of the player first.</summary>
    public Fighter Want(Being? whom) { _want = whom; return this; }

    /// <summary>It fights alone and to the end: when little is left of it, it does not run any more, and when it is beaten it drags itself away. One can let it go.</summary>
    public bool Duel { get => _duel; set { _duel = value; if (value) _calm = 400; } }
    private bool _duel;
    /// <summary>The white is its cover. Hurt, it goes away in a gust. Then one hears it, and the next gust brings it back from that side.</summary>
    public bool White { get => _hidden; set { _hidden = value; if (value) Be(Mood.Flee); } }
    private bool _hidden;
    private int _omen; private void Clatter(World world, float loud) => world.Say("knock", Me.Head, default, loud, Me.Id, "rings");
    /// <summary>What it crawls to when it is beaten, instead of away. It lies down beside it and does nothing to anybody.</summary>
    public Func<Vector3>? Wish { get; set; }
    /// <summary>It has come to what it wanted.</summary>
    public bool There { get; private set; }
    /// <summary>It is beaten and crawls. It dies if it is hit again.</summary>
    public bool Beaten { get; private set; }
    private bool Last => Duel && Me.Life < Me.Whole * .4f; private bool _feinted, _grabbed; private int _rounds;
    /// <summary>How much of a harm it takes. The blow that would kill it in a duel leaves it crawling.</summary>
    public float Spare(float harm, string kind) => Duel && !Beaten && kind is not ("blast" or "burn") ? MathF.Min(harm, Me.Life - .05f) : harm;

    /// <summary>
    /// Go somewhere and mind nothing else, past these points and in this pace, and do something there for a while. A hit makes it forget the errand.
    /// </summary>
    /// <param name="work">Ticks that it works at the last point.</param>
    public void Send(World world, Vector3[] way, float pace, int work = 0, Vector3? at = null, Action<World>? done = null) { world.Fray.Done(this, 0); (_errand, _stop, _pace, _work, _works, _toward, _done) = (way, 0, pace, work, false, at, done); Be(Mood.Errand); }
    /// <summary>It is on its way for somebody else, and whether it has nothing better to do.</summary>
    public bool Sent => _mood == Mood.Errand; public bool Works => Sent && _works;
    /// <summary>What it does while it waits, one of the acts of its body, so that no two of them stand alike.</summary>
    public string? Stance { get; set; }
    public bool Idle => _mood is Mood.Stalk or Mood.Wait or Mood.Shield;
    private Vector3[] _errand = []; private int _stop, _work; private float _pace; private bool _works; private Vector3? _toward; private Action<World>? _done;
    private void Run(World world)
    {
        if (_works) { Walk(world, default, 0); if (_toward is { } it) { var to2 = (it - Me.Feet) with { Y = 0 }; Me.Look(to2, .1); Reach = Me.Feet + Shorten(to2, 1.1f) + new Vector3(0, 1.5f, 0); } if (--_work > 0) return; _works = false; var done = _done; _done = null; Be(Mood.Stalk); _calm = 90; done?.Invoke(world); return; }
        _goal = _errand[_stop]; var to = _goal - Me.Feet; to.Y = 0; float left = Length(to); if (left < .7f || _since > 60 * 14) { if (++_stop >= _errand.Length) { if (_work > 0 && left < 1.6f) { _works = true; world.Say("tear", Me.Head, default, 1, Me.Id, "lamp"); } else { Be(Mood.Stalk); _calm = 60; } } return; }
        Walk(world, Scale(to, 1 / left), _pace); Me.Look(to, .14); if (_pace > Style.Walk * 1.5f && _since % 22 == 0) world.Say("rush", Me.Feet, to, 1, Me.Id, Below(world).ToString().ToLowerInvariant());
    }

    /// <summary>A red star opens above it. It stops and looks up, less long each time. Whatever it had begun it finishes first.</summary>
    public void Stare(World world, int stars) { if (Style.Small || Beaten || _works || _mood is not (Mood.Stalk or Mood.Close or Mood.Shield or Mood.Errand)) return; _stare = world.Fray.Dice.Next(130, 260) / Math.Max(1, stars); world.Fray.Done(this, 0); Be(Mood.Stalk); }
    private int _stare;
    private void Be(Mood mood) => (_mood, _since) = (mood, 0);
    /// <summary>Whom it holds: a friend, or null for nobody or the player.</summary>
    public Being? Holds => _mood == Mood.Holds ? _prey : null;

    // ---- Every tick

    public void Tick(World world)
    {
        _since++; Clock = world.Tick - _since; Me.Halt(); if (Dazzled > 0) Dazzled--; if (_call > 0) _call--; if (_calm > 0) _calm--; if (_jinked > 0) _jinked--; if (_climbed > 0) _climbed--; _tough = MathF.Max(0, _tough - .0016f); _poise = MathF.Max(0, _poise - .004f); _pushed *= .88f; var fray = world.Fray;
        _body ??= new(world.Level.Rigid, Me.Feet + new Vector3(0, .02f, 0), new CapsuleSettings { Radius = Math.Clamp(Me.Girth * .72f, .22f, .5f), Height = Me.Tall, MaxSlope = 1.1f, Climb = new() { StepHeight = MathF.Min(.6f, Me.Tall * .3f), Acceleration = 26 } });
        if (Length(_body.Feet - Me.Feet) > .3f) _body.Place(Me.Feet + new Vector3(0, .02f, 0));
        var prey = Prey(world); var at = prey?.Feet ?? world.Hero.Feet; _goal = at; var way = at - Me.Feet; float up = way.Y; way.Y = 0; float far = Length(way);
        if (_stare > 0) { if (--_stare > 0 && _mood == Mood.Stalk && prey == null && world.Fray.Star is { } star) { Me.Look(star.At - Me.Feet, .06); Walk(world, default, 0); _calm = Math.Max(_calm, 25); return; } _stare = 0; }
        // Whoever has been in the sights for a moment does not wait for the shot.
        bool aimed = _mood is Mood.Stalk or Mood.Close && far is > 4 and < 30 && prey == null && Dazzled <= 0 && fray.Aimed(Me.Head, .99f); _aimed = aimed ? _aimed + 1 : 0;
        if (_aimed > (int)(((Duel ? 20 : 30) - Math.Min(4, Knows("bullet")) * 3) * fray.Patience) && _jinked == 0 && !Style.Small) { _side = fray.Dice.Chance(.5f) ? 1 : -1; _jinked = fray.Dice.Next(80, 170); _aimed = 0; _after = _mood; Be(Mood.Jink); world.Say("jink", Me.Feet, way, 1, Me.Id); }
        if (_mood is Mood.Stalk or Mood.Close or Mood.Shield or Mood.Errand && !_works) Smell(world);
        Heed(world, prey, way, far);
        switch (_mood)
        {
            case Mood.Crawl: Crawl(world, way, far); break;
            case Mood.Errand: Run(world); break;
            case Mood.Fuse: Mind(world, way, far); break;
            case Mood.Jink:
                Me.Look(way, .2); Walk(world, far < .1f ? default : Scale(new Vector3(-way.Z * _side, 0, way.X * _side) + Scale(way, .45f), 1 / far), Style.Run * 1.25f); if (_since > 24) { int began = _turnBegan; Be(_after); _turnBegan = began; } break;
            case Mood.Climb: Climb(world); break;
            case Mood.Lurk: Lurk(world, at, way, far); break;
            case Mood.Tear: Tear(world, way); break;
            case Mood.Wait: Me.Look(way); Walk(world, default, 0); if (!_wait) Be(Mood.Stalk); break;
            case Mood.Stalk: Stalk(world, at, way, far); break;
            case Mood.Shield:
                Me.Look(way, .1); var side = new Vector3(-way.Z, 0, way.X); Walk(world, Scale(way + Scale(side, _side * .5f), 1 / MathF.Max(.1f, far)), Style.Walk * 1.35f);
                // Behind its arms it comes closer, step by step. Fire, a shot at the foot or patience until it strikes gets past them.
                if (Dazzled > 0 || !fray.Aimed(Me.Head, .95f) && _since > 40 || _since > 300) { _shielded = world.Tick + 420; Be(Mood.Stalk); _calm = 25; } else if (far < 4 && fray.Ask(this)) Choose(world, far, up); break;
            case Mood.Close: Close(world, way, far, up); break;
            case Mood.Blow: Strike(world, prey, at, way, far); break;
            case Mood.Stagger: Walk(world, default, 0); if (_since >= _stagger) { if (Beaten) Be(Mood.Crawl); else if ((Enough || Duel && (White || ++_rounds % 2 == 1)) && !Last) { _lost = 0; Be(Mood.Flee); world.Say("flees", Me.Head, default, 1, Me.Id); } else if (Duel && Dazzled <= 0 && prey == null && fray.Dice.Chance(.75f) && fray.Ask(this)) { _turnBegan = world.Tick; _side = fray.Dice.Chance(.5f) ? 1 : -1; _after = Mood.Close; Be(Mood.Jink); world.Say("jink", Me.Feet, way, 1, Me.Id); } else { Be(Mood.Stalk); _calm = Last ? 8 : 40; } } break;
            case Mood.Flee: Flee(world, way, far); break;
            case Mood.Holds: Hold(world, prey, way, far); break;
        }
    }

    // It counts the shots. While the bolt is back or the rifle is being loaded nobody can shoot, and that is when it comes.
    private void Heed(World world, Being? prey, Vector3 way, float far)
    {
        if (!Duel || prey != null || Dazzled > 0 || Beaten || _mood is not (Mood.Stalk or Mood.Close or Mood.Shield) || far is < 3.2f or > 13) return; var arms = world.Arms;
        if (arms.Now?.Id != "rifle" || arms.Since != 7 || arms.Act is not (Act.Fire or Act.Open) || !world.Fray.Dice.Chance(Knows("bullet") > 0 ? .8f : .45f) || !world.Level.Sees(Me.Head, world.Hero.Eye) || !world.Fray.Ask(this)) return;
        world.Say("piping", Me.Head, default, 1, Me.Id, Style.Name); _turnBegan = world.Tick; _marked = false; _calm = 0; if (far <= 8.4f && Arms() >= 3 && Style.Blows.FirstOrDefault(b => b.Name == "rush") is { } rush) Begin(world, rush, .72f); else Be(Mood.Close);
    }
    // Slowly, with a trail behind it. Whoever steps close is taken by the arm once more.
    private void Crawl(World world, Vector3 way, float far)
    {
        if (Wish?.Invoke() is { } wish)
        {
            var to = (wish - Me.Feet) with { Y = 0 }; float left = Length(to); There |= left < 1.25f || _since > 60 * 9; Me.Look(to, .05); bool pulls = !There && _since > 50 && _since % 110 < 85; Walk(world, pulls ? Scale(to, 1 / left) : default, 1.15f);
            if (pulls && _since % 26 == 0) world.Say("smear", Me.Feet, to, .5f, Me.Id); if (_since % 130 == 60) world.Say("piping", Me.Head, default, .3f, Me.Id, Style.Name); return;
        }
        if (_since % 100 == 30) world.Say("piping", Me.Head, default, .35f, Me.Id, Style.Name); if (_since > 70 && far < 2.1f && !_grabbed && Arms() > 0 && Style.Blows.FirstOrDefault(b => b.Name == "grasp") is { } grasp) { _grabbed = true; Begin(world, grasp, 1.1f); return; }
        bool rests = _since % 150 > 105 || _since < 50; Walk(world, rests || far < .1f ? default : Scale(way, -1 / far), .62f); if (!rests && _since % 26 == 0) world.Say("smear", Me.Feet, Scale(way, -1 / MathF.Max(.1f, far)), .5f, Me.Id);
        if (_since < 60 * 20 && !(far > world.Fray.View * 1.1f && _since > 300)) return; Me.Foe = false; world.Fray.Done(this, 1); world.Facts.Add("spared"); world.Say("gone", Me.Feet, who: Me.Id);
    }

    // Whom it goes for: the one it was sent for, a friend who stands closer, or the player.
    private Being? Prey(World world)
    {
        if (_prey is { Dead: true } or Person { Up: false }) _prey = null; if (_mood is Mood.Blow or Mood.Holds || _marked && _prey != null) return _prey; if (_want is { Dead: false } want) return _prey = want; if (_since % 90 != 1 && _prey != null) return _prey;
        _prey = null; if (White || Style == Style.Shed || Style == Style.Dog) return null; float best = world.Hero.Flat(Me.Feet) * .75f; foreach (var being in world.Beings) if (being.Fair) { var way = being.Feet - Me.Feet; way.Y = 0; float far = Length(way); if (far < best && world.Fray.Dice.Chance(.5f)) (best, _prey) = (far, being); }
        return _prey;
    }

    private void Stalk(World world, Vector3 at, Vector3 way, float far)
    {
        if (_wait) { Be(Mood.Wait); return; }
        var fray = world.Fray; if (White && Comes(world, at, way, far)) return; bool mine = _calm <= 0 && Dazzled <= 0 && _brave <= world.Tick && fray.Ask(this); if (mine) { _turnBegan = world.Tick; _marked = false; Pick(world, far); Be(Mood.Close); if (!fray.Faces(Me.Feet)) Warn(world); return; }
        if (Hunts && (far > 7 || _since < 3) && Dazzled <= 0 && world.Level.Sees(Me.Head, world.Hero.Eye) && fray.Ask(this)) { _turnBegan = world.Tick; _marked = false; Be(Mood.Close); return; }
        if (Style.Clever && !(Hunts && far < 9) && world.Tick > _shielded && Knows("bullet") >= 3 && fray.Aimed(Me.Head, .992f) && far < 25 && Dazzled <= 0) { Be(Mood.Shield); world.Say("shield", Me.Head, way, 1, Me.Id); return; }
        if (Style.Climbs && _climbed == 0 && _since > 90 && _want == null && Roof(world, at) is { } roof) { _perch = roof; Be(Mood.Climb); return; }
        if (Duel && !White && _calm > 0 && Cross(world, at, far)) return;
        // Just beyond what one can see, around to where the player does not look.
        float ring = White ? 23 : Math.Clamp(fray.View * 1.08f, Style.Apart * .7f, Style.Apart * 1.7f); double yaw = world.Hero.Yaw, mineAt = Math.Atan2(-way.X, way.Z), turn = mineAt - yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; if (Math.Abs(turn) > .4) _side = turn > 0 ? 1 : -1;
        double goal = mineAt + (Math.Abs(turn) < 2.5 ? _side * .5 : 0); var spot = at + Scale(Direction(goal, 0), ring); if (_lair is { } lair) { var off = spot - lair; off.Y = 0; if (Length(off) > _leash) spot = lair + Shorten(off, _leash); }
        // Whoever runs against a wall for a second goes back towards the open middle of its lair and comes another way.
        if (_lair is { } open) { if (_since % 30 == 0) { _stuck = Length(Me.Feet - _stood) < .25f && _flick == 0 && far > 4 ? _stuck + 1 : 0; _stood = Me.Feet; if (_stuck >= 2) (_stuck, _back, _side) = (0, world.Tick + 100, -_side); } if (_back > world.Tick) spot = open; }
        var to = spot - Me.Feet; to.Y = 0; float left = Length(to); bool seen = far < fray.View && fray.Faces(Me.Feet, .8f);
        // It stops now and then, listens, and shows itself for a moment.
        if (_flick > 0) { _flick--; Me.Look(way); Walk(world, default, 0); if (_flick == 0 && fray.Dice.Chance(.35f)) Call(world); return; }
        if (left < 1 || _since % 150 == 149) { _flick = fray.Dice.Next(30, 80); return; }
        Walk(world, Scale(to, 1 / left), seen || far > ring * 1.6f ? Style.Run * .75f : Style.Walk); if (far < ring * 1.3f) Me.Look(way, .08);
    }
    // Out in the white one hears it: the tins on its strings. Then the gust comes from where it was heard, and it comes with it.
    private bool Comes(World world, Vector3 at, Vector3 way, float far)
    {
        if (_omen > 0)
        {
            Me.Look(way, .1); Walk(world, default, 0); if (--_omen == 60) world.Say("knock", _white, default, 1, Me.Id, "rings"); if (_omen > 0) return true; if (!world.Fray.Ask(this)) { _omen = 20; return true; }
            // While nobody sees his own hands it comes nearer than it could have walked.
            if (Gale.Within(world, world.Tick / 60.0, world.Hero.Feet) > .5f && Length(_white - Me.Feet) > 1) { Me.Put(_white, (float)Math.Atan2(at.X - _white.X, _white.Z - at.Z)); _body = null; }
            _turnBegan = world.Tick; _marked = false; Be(Mood.Close); return true;
        }
        if (_since % 75 == 40 && far > 7) Clatter(world, .7f); if (_calm > 0 || Dazzled > 0 || far < 11) return false;
        double from = Math.Atan2(-way.X, way.Z); _white = Me.Feet;
        for (int i = 0; i < 16; i++)
        {
            double turn = (i + 1) / 2 * .4 * (i % 2 == 0 ? _side : -_side); var spot = at + Scale(Direction(from + turn, 0), 10); spot = world.Level.On(spot.X, spot.Z);
            if (MathF.Abs(spot.Y - at.Y) < 1.5f && world.Level.Sees(world.Hero.Eye, spot + new Vector3(0, .8f, 0)) && world.Level.Sees(world.Hero.Eye, spot + new Vector3(0, 2.2f, 0))) { _white = spot; break; }
        }
        _omen = 125; world.Say("knock", _white, default, 1, Me.Id, "rings"); Gale.Strike(world, at, 1.5f, 1.7f, 1, at - _white); return true;
    }
    private Vector3 _white;
    // It passes between the player and a light, there and back, stops in front of it and looks.
    private bool Cross(World world, Vector3 at, float far)
    {
        Vector3? lamp = null; float best = 34; foreach (var glow in world.Fray.Glows) { float d = Length((glow - at) with { Y = 0 }); if (d < best) (best, lamp) = (d, glow); } if (lamp is not { } light) return false;
        static double Wrap(double a) => a - Math.Round(a / Math.Tau) * Math.Tau; double to = Math.Atan2(light.X - at.X, at.Z - light.Z), mine = Math.Atan2(Me.Feet.X - at.X, at.Z - Me.Feet.Z), off = Wrap(mine - to); if (off * _side > .42) _side = -_side;
        float ring = best > 7.5f ? Math.Clamp(best - 2.2f, 6, world.Fray.View * 1.15f) : world.Fray.View * 1.12f; if (Math.Abs(off) < .05 && _flick == 0 && _since > 80 && world.Fray.Dice.Chance(.08f)) { _flick = 55; _since = 1; if (world.Fray.Dice.Chance(.4f)) Call(world); }
        if (_flick > 0) { _flick--; Me.Look(at - Me.Feet, .1); Walk(world, default, 0); return true; }
        // Far off its line it goes there first, in a bow around the player.
        double next = Math.Abs(off) > .7 ? mine - Math.Sign(off) * .35 : mine + _side * .16; var step = at + Scale(Direction(next, 0), ring) - Me.Feet; step.Y = 0; float left = Length(step); if (left < .05f) return false; Walk(world, Scale(step, 1 / left), Math.Abs(off) > .7 || Math.Abs(far - ring) > 4 ? Style.Run * .7f : Style.Walk * 1.15f); return true;
    }
    // Now and then it goes for a friend. Three in ten times, and never twice in a row while one is held.
    private void Pick(World world, float far)
    {
        if (Style != Style.Elder || White || Arms() < 2 || !world.Fray.Dice.Chance(.35f)) return; Being? pick = null; float best = far * 1.7f;
        foreach (var being in world.Beings) { if (being.Ally is not { } ally || being.Dead) continue; if (ally.Held != null) return; if (!being.Fair) continue; var way = being.Feet - Me.Feet; way.Y = 0; float to = Length(way); if (to < best) (best, pick) = (to, being); }
        if (pick != null) (_prey, _marked) = (pick, true);
    }
    private bool _marked;
    private void Call(World world) { _call = 50; world.Say("piping", Me.Head, default, .7f, Me.Id, Style.Name); }
    // Nobody is hit from behind without a sound.
    private void Warn(World world) => world.Say("behind", Me.Head, default, 1, Me.Id, Style.Name);

    private void Close(World world, Vector3 way, float far, float up)
    {
        if (world.Tick - _turnBegan > 420 || Dazzled > 0) { Finish(world, .5f); return; }
        if (world.Fray.Between(Me.Feet, Me.Feet + way) is { } wall && far > .5f)
        {
            // Canvas is no wall. It goes to where the way is shortest and opens it.
            var sheet = wall.Hanging; var gap = sheet.Closest(wall.At); gap.Y = Me.Feet.Y; var there = gap - Me.Feet; float left = Length(there); if (left < Me.Girth + .55f) { _sheet = sheet; Be(Mood.Tear); return; }
            Me.Look(there, .16); Walk(world, Scale(there, 1 / left), Style.Walk * 1.5f); if (_since % 24 == 0) world.Say("rush", Me.Feet, way, .6f, Me.Id, "snow"); return;
        }
        if (world.Fray.Fire(Me.Feet, 2.2f) is { } fire && Style.Fears && Knows("fire") < 3 && Dot(fire.At - Me.Feet, way) > 0) { world.Fray.Done(this, .3f); _brave = world.Tick + 120; Be(Mood.Flee); return; }
        bool sees = world.Level.Sees(Me.Head, Me.Feet + way + new Vector3(0, up + 1.4f, 0)); if (sees && MathF.Abs(up) < 2 && Choose(world, far, up)) return;
        // To and fro behind a wall is no way either. Whoever has come no nearer in a second looks for one.
        if (_since % 60 == 1) { if (_since > 1 && (far > 3.4f || !sees) && far > _nearer - .6f && _route.Length == 0) { _asked = world.Tick + 120; _route = Paths.Find(world.Level, Me.Feet, Me.Feet + way, 1.5f, most: 700); _passed = 0; } _nearer = far; }
        Me.Look(way, .16); Walk(world, far > .01f ? Scale(way, 1 / far) : default, far > 3.4f ? Style.Run : Style.Walk * 1.3f); if (_since % 24 == 0) world.Say("rush", Me.Feet, way, Style.Small ? .4f : 1, Me.Id, Below(world).ToString().ToLowerInvariant());
    }

    private bool Choose(World world, float far, float up)
    {
        Span<float> often = stackalloc float[Style.Blows.Length]; float sum = 0; int arms = Arms();
        for (int i = 0; i < often.Length; i++) { var b = Style.Blows[i]; bool fits = far >= b.Near && far <= b.Far && arms >= b.Arms && (b.Name != "grasp" || world.Fray.Step > 0 || _prey != null); if (b.Name == "throw" && (world.Tick - _turnBegan < 50 || world.Air.Deep > .5f || Duel && far > world.Fray.View || White)) fits = false; if (b.Name == "rush" && world.Tick - _turnBegan < 20) fits = false; often[i] = !fits ? 0 : _marked && b.Name == "grasp" ? 12 : _marked && b.Name == "throw" ? 0 : b.Often; sum += often[i]; }
        // Whoever can still come closer waits for the better blow.
        if (sum <= 0) return false; if (far > 3 && !world.Fray.Dice.Chance(.06f)) return false;
        Begin(world, Style.Blows[world.Fray.Dice.PickWeighted(often)], 1); return true;
    }
    private void Begin(World world, Blow blow, float quick)
    {
        _blow = blow; bool behind = _prey == null && !world.Fray.Faces(Me.Feet, .2f); _windup = (int)(_blow.Windup * quick * world.Fray.Patience * (behind ? 1.5f : 1)); _landed = _parried = false; _missed = _chain = 0; Arm = NextArm(); _from = Me.Feet;
        Reach = Me.Feet; Be(Mood.Blow); world.Say(behind ? "behind" : "windup", Me.Head, default, 1, Me.Id, _blow.Name);
    }
    private int Arms() { int n = 0; for (int i = 0; i < 5; i++) if (Me.Harms.GetValueOrDefault($"arm{i}") < Being.ArmLife) n++; return n; }
    private int NextArm() { for (int i = 1; i <= 5; i++) if (Me.Harms.GetValueOrDefault($"arm{(Arm + i) % 5}") < Being.ArmLife) return (Arm + i) % 5; return 0; }

    private void Strike(World world, Being? prey, Vector3 at, Vector3 way, float far)
    {
        var blow = _blow!; int into = _since - _windup;
        if (into < 0)
        {
            // It follows the player with its eyes until shortly before the blow. Whoever moves in that last moment escapes.
            // In the sights it breaks off now and then, so that the shot goes past, and comes for good.
            if (Duel && into == -12 && blow.Name == "rush" && !_feinted && prey == null && Knows("bullet") >= 2 && world.Arms.Aimed > .6f && world.Fray.Aimed(Me.Head, .985f) && world.Fray.Dice.Chance(.45f)) { _feinted = true; _side = -_side; _after = Mood.Close; Be(Mood.Jink); world.Say("jink", Me.Feet, way, 1, Me.Id); return; }
            if (into < -11) { Reach = at + new Vector3(0, 1, 0); Me.Look(way, .14); } Walk(world, blow.Name == "rush" || far < blow.Reach * .8f || far < .01f ? default : Scale(way, 1 / far), Style.Walk * .8f); return;
        }
        if (into < blow.Strike)
        {
            var to = Reach - Me.Feet; to.Y = 0; float reach = Length(to); var ahead = reach > .05f ? Scale(to, 1 / reach) : Direction(Me.Yaw, 0);
            if (into == 0) { world.Say("claw", Me.Head, ahead, blow.Harm * 3, Me.Id, blow.Name); if (blow.Name is "rush" or "leap" or "drop") Reach = _from + Scale(ahead, MathF.Min(reach + 1.6f, blow.Far)) + new Vector3(0, 1, 0); }
            if (blow.Name is "rush" or "leap" or "drop") { Walk(world, reach > .3f ? ahead : default, blow.Name == "rush" ? 9.5f : 7.5f); if (!_landed && _missed < 12) Land(world, prey, blow, at, ahead); return; }
            Walk(world, default, 0);
            if (blow.Name == "throw") { if (into == 2) { var from = Me.Feet + new Vector3(0, Me.Tall * .85f, 0); var aim = at + new Vector3(0, 1.1f, 0) - from; float t = MathF.Max(.3f, Length(aim) / 15); world.Say("hurl", from, aim, 1, Me.Id); world.Fray.Send("block", from, Scale(aim, 1 / t) + new Vector3(0, 4.9f * t, 0), Me.Id, 0); } return; }
            if (blow.Name == "shoot") { if (into == 1) Shoot(world, blow, at); return; }
            if (!_landed && into >= blow.Strike / 2) Land(world, prey, blow, at, ahead); if (into == blow.Strike - 1 && blow.Name == "slam") world.Say("slam", Reach with { Y = Me.Feet.Y }, Vector3.UnitY, 1, Me.Id, Below(world).ToString().ToLowerInvariant()); return;
        }
        Walk(world, default, 0);
        // From the roof it goes straight on, before anybody has turned around.
        if (Hunts && blow.Name == "drop" && into >= blow.Strike + 10 && far < 8.4f && Arms() >= 3 && Dazzled <= 0) { Begin(world, Style.Blows.First(b => b.Name == "rush"), .72f); return; }
        // The next arm follows the first one, faster, and it has turned a fifth of a circle.
        if (Style.Chain > 0 && blow.Name is "lash" or "slam" or "rush" && (blow.Name != "rush" || _landed) && into == blow.Strike + 9 && _chain < 2 + world.Fray.Step / 2 && !_parried && far < 3.6f && Dazzled <= 0 && Arms() > 1 && world.Fray.Dice.Chance(Style.Chain * (1.15f - .15f * _chain)))
        {
            _chain++; float pick = world.Fray.Dice.Range(0, 1); _blow = Style.Blows[pick < .5f || Arms() < 3 ? 0 : pick < .72f || world.Fray.Step == 0 && prey == null ? 1 : 2]; _windup = (int)(_blow.Windup * .68f * world.Fray.Patience); _landed = false; _missed = 0; Arm = NextArm(); _from = Me.Feet; Be(Mood.Blow); world.Say("windup", Me.Head, default, .8f, Me.Id, _blow.Name); return;
        }
        if (into >= blow.Strike + blow.Recover) Finish(world, _landed ? 1.5f : .8f);
    }

    private void Land(World world, Being? prey, Blow blow, Vector3 at, Vector3 ahead)
    {
        var way = at - Me.Feet; if (MathF.Abs(way.Y) > 2) return; way.Y = 0; float far = Length(way); if (far > blow.Reach || far > .5f && Dot(way, ahead) < blow.Arc * far) return; if (prey == null && world.Arms.Slips) { if (blow.Name is not ("rush" or "leap" or "drop")) { _landed = true; _parried = true; } if (_missed++ == 0) world.Say("whiff", world.Hero.Eye, ahead, 1, Me.Id, blow.Name); return; } _landed = true; float harm = blow.Harm * world.Fray.Harm * (Me.Fierce.Blow / .3f is var f && Style == Style.Elder ? f : 1);
        if (prey != null) { prey.Hurt(world, new(Me.Head, ahead, blow.Harm * .8f, "claw", Me.Id) { At = prey.Head }); if (blow.Name == "grasp" && prey.Fair && prey.Ally is { } ally) { ally.Take(world, this); Be(Mood.Holds); } return; }
        int guard = world.Arms.Guards(world, Me.Head); if (guard > 0) { world.Say("parry", world.Hero.Eye + Scale(world.Hero.Forward, .5f), ahead, guard, Me.Id); world.Needs.Breath = MathF.Max(0, world.Needs.Breath - (guard == 2 ? .04f : .22f)); if (guard == 2) { _parried = true; Reel(world, 95, true); return; } world.Wound(harm * .15f, Me.Head, blow.Push * .6f); return; }
        world.Wound(harm, Me.Head, blow.Push); world.Fray.Breathe(1.3f * world.Fray.Patience); if (blow.Name is "grasp" or "cling") { Be(Mood.Holds); world.Fray.Grab(this); }
    }
    private void Shoot(World world, Blow blow, Vector3 at)
    {
        var from = Me.Feet + new Vector3(0, 1.45f, 0); var aim = at + new Vector3(0, 1.3f, 0) - from; float far = Length(aim); world.Say("shot", from, Scale(aim, 1 / far), 1, Me.Id, "rifle"); bool sees = world.Level.Sees(from, from + aim);
        if (sees && world.Fray.Dice.Chance(Math.Clamp(1.1f - far / 26 - world.Hero.Speed * .09f, .1f, .9f))) world.Wound(blow.Harm * world.Fray.Harm, from, blow.Push);
    }

    // It has somebody in its arms and drags him away.
    private void Hold(World world, Being? prey, Vector3 way, float far)
    {
        if (prey == null)
        {
            Me.Look(way, .1); Walk(world, default, 0); if (world.Fray.Held != this) { Reel(world, 40); return; } if (_since % 30 == 0) world.Wound(.035f * world.Fray.Harm, Me.Head, 0);
            if (_since > (Style.Small ? 150 : 200)) { world.Fray.Free(); if (Style.Small) return; world.Wound(.12f * world.Fray.Harm, Me.Head, 11); Finish(world, 2); }
            return;
        }
        if (prey.Ally?.Held != this) { Finish(world, 1.5f); return; } var away = Me.Feet - world.Hero.Feet; away.Y = 0; float n = Length(away); Walk(world, n < .1f ? default : Scale(away, 1 / n), 1.1f);
        prey.Put(Me.Feet + Scale(Direction(Me.Yaw, 0), Me.Girth + .35f), Me.Yaw + MathF.PI, world); if (_since % 60 == 0) world.Say("help", prey.Head, default, 1, prey.Id); if (_since > 60 * 11 * world.Fray.Patience) { prey.Ally.Drop(world); prey.Hurt(world, new(Me.Head, way, 5, "claw", Me.Id) { At = prey.Head }); Finish(world, 3); }
    }
    /// <summary>What it held got away.</summary>
    public void Lost() { if (_mood == Mood.Holds) { Be(Mood.Stagger); _stagger = 55; } }

    private void Finish(World world, float pause) { world.Fray.Done(this, pause); if (world.Fray.Held == this) world.Fray.Free(); _marked = _feinted = false; if (Beaten) { Be(Mood.Crawl); return; } _calm = Last || Hunts ? 12 : world.Fray.Dice.Next(50, 130); _side = world.Fray.Dice.Chance(.5f) ? 1 : -1; Be(White && !Last && pause > 0 ? Mood.Flee : Mood.Stalk); }

    private void Flee(World world, Vector3 way, float far)
    {
        if (_since == 1) { if (White && _leave == null) Gale.Strike(world, world.Hero.Feet, .35f, 2.4f, 1, -way); world.Fray.Done(this, 1.2f); if (_leave == null && Up(world)) return; } var to = _leave is { } end ? end - Me.Feet : Scale(way, -1); to.Y = 0; float n = Length(to); Walk(world, n < .1f ? default : Scale(to, 1 / n), Style.Run);
        if (_leave != null) { if (n < 2 || far > world.Fray.View * 1.6f && _since > 120) { Me.Foe = false; world.Say("gone", Me.Feet, who: Me.Id); } return; }
        if (_since > 60 && far > (White ? 21 : MathF.Min(22, world.Fray.View * 1.4f)) || _since > 260) { Call(world); _calm = White ? world.Fray.Dice.Next(110, 210) : Duel ? world.Fray.Dice.Next(200, 380) : 120; if (Duel) _side = -_side; Be(Mood.Stalk); }
    }

    // ---- Roofs and canvas

    private const int Climbing = 75, Tearing = 62;
    // A roof close to the player, that he does not look at.
    private Perch? Roof(World world, Vector3 at)
    {
        Perch? best = null; float near = 26; foreach (var perch in world.Fray.Perches) { var way = perch.At - at; way.Y = 0; float far = Length(way), walk = Length(perch.Below - Me.Feet); if (far > 10 || walk > near || world.Fray.Taken(this, perch)) continue; (near, best) = (walk, perch); }
        if (best == null) return null; _climbed = 60 * 9; return world.Fray.Dice.Chance(.6f) ? best : null;
    }
    public bool Uses(in Perch perch) => _mood is Mood.Climb or Mood.Lurk && _perch == perch;
    private void Climb(World world)
    {
        var to = _perch.Below - Me.Feet; to.Y = 0; float left = Length(to); if (!_up && left > .6f) { if (_since > 420) { Be(Mood.Stalk); return; } Me.Look(to); Walk(world, Scale(to, 1 / left), Style.Run * .8f); return; }
        if (!_up) { _up = true; _from = Me.Feet; _since = 0; world.Say("climb", Me.Feet, Vector3.UnitY, 1, Me.Id); }
        float t = Math.Clamp(_since / (float)Climbing, 0, 1), high = MathF.Min(1, t * 1.35f), over = Math.Clamp((t - .55f) / .45f, 0, 1); Me.Step(new(_from.X + (_perch.At.X - _from.X) * over, _from.Y + (_perch.At.Y - _from.Y) * high, _from.Z + (_perch.At.Z - _from.Z) * over), 1.2f); Me.Look(_perch.At - Me.Feet, .1);
        if (_since % 22 == 0) world.Say("scrape", Me.Feet, Vector3.UnitY, .6f, Me.Id); if (_since >= Climbing) { _up = false; Me.Step(_perch.At, 0); _body = null; Be(Mood.Lurk); }
    }
    private bool _up; private int _patience;
    // It waits above, creaks, and comes down when it gets its turn.
    private void Lurk(World world, Vector3 at, Vector3 way, float far)
    {
        // Until somebody comes near enough it does not move at all.
        if (_hides) { if (far > 6) { _since = 0; return; } _since = 1; _hides = false; _strikes = true; }
        // The roof is gone from under it.
        if (Hunts && !world.Fray.Perches.Contains(_perch)) { _body = null; Down(); Me.Hurt(world, new(Me.Feet, -Vector3.UnitY, 1.6f, "blast", "roof") { At = Me.Head, Weight = 3 }); if (!Me.Dead && _mood != Mood.Stagger) Reel(world, 150); world.Say("falls", Me.Feet, default, 1, Me.Id); return; }
        Me.Look(way, .1); if (_since == 1) _patience = _strikes ? 4 : world.Fray.Dice.Next(70, 200); if (_since % 70 == 35) world.Say("creak", Me.Feet, default, .8f, Me.Id); if (Hunts ? _since > 60 * 7 : far > 13 || _since > 60 * 14) { Down(); return; }
        if (_since < _patience || Dazzled > 0 || !world.Fray.Ask(this)) return; _turnBegan = world.Tick; _blow = Blow.Drop; _windup = (int)((_blow.Windup + (Hunts ? 18 : 0)) * world.Fray.Patience * (world.Fray.Faces(Me.Feet, .3f) ? 1 : 1.45f)); _landed = _parried = false; _chain = 0; Arm = NextArm(); _from = Me.Feet; Reach = Me.Feet; Be(Mood.Blow); world.Say("behind", Me.Head, default, 1, Me.Id, "drop"); world.Say("sift", Me.Feet, way, 1, Me.Id, "snow"); world.Say("scrape", Me.Feet, Vector3.UnitY, 1, Me.Id);
    }
    /// <summary>It sits on a roof already, and comes down on whoever passes below.</summary>
    public void Ambush(Perch perch) { _perch = perch; _up = false; _hides = true; Me.Step(perch.At, 0); _body = null; Be(Mood.Lurk); }
    /// <summary>It has waited long enough and comes down by itself.</summary>
    public void Rouse() { if (_hides) (_hides, _strikes, _since) = (false, true, 0); }
    private bool _hides;
    /// <summary>Nobody has seen it yet, so nobody shoots at it.</summary>
    public bool Hides => _hides || _strikes && _mood == Mood.Lurk;
    private bool _strikes;
    /// <summary>It hunts alone in clear air. In the open it runs in at once, and wounded it goes back up, for as long as there is a roof.</summary>
    public bool Hunts { get; set; }
    private bool Up(World world)
    {
        if (!Hunts || _want != null) return false; Perch? best = null; float near = 30; foreach (var perch in world.Fray.Perches) { float walk = Length(perch.Below - Me.Feet), from = world.Hero.Flat(perch.Below); if (walk - from * .5f < near) (near, best) = (walk - from * .5f, perch); }
        if (best is not { } roof) return false; world.Fray.Done(this, 1); _perch = roof; Be(Mood.Climb); return true;
    }
    private void Down() { Be(Mood.Stalk); _climbed = 60 * 12; }
    private void Tear(World world, Vector3 way)
    {
        if (_sheet is not { Torn: false } sheet) { Be(Mood.Close); return; } Me.Look(way, .2); Walk(world, default, 0); if (_since is 1 or 26) world.Say("scratch", Me.Head, way, 1, Me.Id, sheet.Id); if (_since < Tearing * world.Fray.Patience) return;
        world.Fray.Rip(world, sheet, Me.Feet + new Vector3(0, 1.3f, 0), way, Me.Id); _sheet = null; Be(Mood.Close);
        // It comes through the cut without a stop.
        if (Arms() >= 3) Begin(world, Style.Blows.FirstOrDefault(b => b.Name == "rush") ?? Style.Blows[0], .75f);
    }

    // ---- Dynamite

    private Missile? _stick; private int _picks; private bool _wary;
    /// <summary>Something hisses on the ground in front of it. One that has never seen dynamite comes closer to look. After the first explosion they all know, and throw it back if there is time.</summary>
    private void Smell(World world)
    {
        if (Style != Style.Elder || Dazzled > 0 || Beaten || Duel) return; float near = 9; Missile? found = null;
        foreach (var it in world.Fray.Missiles) { if (it.Kind != "dynamite" || !it.Lies && (it.Age < 30 || Length(it.Speed) > 3) || it.Left < 12 || MathF.Abs(it.At.Y - Me.Feet.Y) > 2) continue; float far = Length((it.At - Me.Feet) with { Y = 0 }); if (far < near && !Minded(world, it) && world.Level.Sees(Me.Head, it.At + new Vector3(0, .15f, 0))) (near, found) = (far, it); }
        if (found == null) return; _stick = found; _picks = 0; _wary = world.Fray.Blasts > 0; world.Fray.Done(this, .4f); Be(Mood.Fuse); world.Say("piping", Me.Head, default, _wary ? 1 : .5f, Me.Id, Style.Name);
    }
    private bool Minded(World world, Missile it) { foreach (var being in world.Beings) if (being != Me && being.Foe && !being.Dead && being.Fight._mood == Mood.Fuse && being.Fight._stick == it && being.Fight._wary && world.Fray.Blasts > 0 && !being.Fight.Late(world)) return true; return false; }
    // Whether it cannot be there, pick it up and leave the player a chance to run. They dare it once in a while, not with every stick.
    private bool Late(World world) => _stick is { } it && _picks == 0 && (world.Tick < world.Fray.Returned || it.Left < Length((it.At - Me.Feet) with { Y = 0 }) / (Style.Run * 1.3f) * 60 + Picking + Away * world.Fray.Patience);
    private const int Picking = 16, Away = 58;
    private void Mind(World world, Vector3 way, float far)
    {
        if (_stick is not { } it || !world.Fray.Missiles.Contains(it)) { _stick = null; _picks = 0; Be(Mood.Stalk); _calm = 40; return; }
        var to = (it.At - Me.Feet) with { Y = 0 }; float left = Length(to); _goal = it.At; if (left > .05f) Me.Look(to, .16);
        if (!_wary) { Reach = it.At; if (_since % 70 == 60) world.Say("piping", Me.Head, default, .35f, Me.Id, Style.Name); Walk(world, left < .95f ? default : Scale(to, 1 / left), Style.Walk * 1.7f); return; }
        if (Late(world)) { if (left > .05f) Me.Look(-to, .2); Walk(world, left < .05f ? Direction(Me.Yaw, 0) : Scale(to, -1 / left), Style.Run * 1.1f); if (_since % 22 == 0) world.Say("rush", Me.Feet, -to, 1, Me.Id, Below(world).ToString().ToLowerInvariant()); return; }
        if (_picks == 0 && left > 1.15f) { Walk(world, Scale(to, 1 / left), Style.Run * 1.3f); return; }
        Reach = it.At; Walk(world, default, 0); if (_picks++ == 0) world.Say("grip", it.At, default, 1, Me.Id, "dynamite"); Me.Look(way, .3); if (_picks < Picking) return;
        // A little short, so that it rolls to the feet of the one who threw it.
        var from = Me.Feet + new Vector3(0, Me.Tall * .8f, 0); var aim = world.Hero.Feet + new Vector3(0, .3f, 0) - from; float t = Math.Clamp(Length(aim) / 15, .35f, 1.1f); world.Fray.Missiles.Remove(it); world.Say("hurl", from, aim, 1, Me.Id, "dynamite"); world.Fray.Returned = world.Tick + 480; world.Fray.Send("dynamite", from, Scale(aim, .92f / t) + new Vector3(0, 4.9f * t, 0), Me.Id, it.Left);
        _stick = null; _picks = 0; Be(Mood.Stalk); _calm = 70;
    }

    // ---- Steps

    private Stuff Below(World world) => world.Level.Rigid.CastRay(Me.Feet + new Vector3(0, .5f, 0), Me.Feet - new Vector3(0, 1, 0), out var hit, Still) ? world.Level.Of(hit.Body, hit.Point) : Stuff.Snow;
    // It walks where it wants to, around what stands in the way and around fire.
    private void Walk(World world, Vector3 way, float pace)
    {
        // Whoever runs against a wall for half a second tries to pass it on one side, then on the other, and then looks for a way.
        if (_blocked > 30 && world.Tick > _asked)
        {
            _blocked = 0; _tries = world.Tick < _asked + 300 ? _tries + 1 : 0; _asked = world.Tick + 120; _side = -_side; if (_tries % 3 == 2) { _route = Paths.Find(world.Level, Me.Feet, _goal, 1.5f, most: 700); _passed = 0; }
        }
        if (world.Tick < _asked && _route.Length == 0 && pace > 0) { var (s, c) = SinCos(1.25f * _side); way = new(way.X * c - way.Z * s, 0, way.X * s + way.Z * c); }
        while (_passed < _route.Length && Length((_route[_passed] - Me.Feet) with { Y = 0 }) < .6f) _passed++; if (_passed < _route.Length && world.Tick < _asked + 200 && pace > 0) { var on = _route[_passed] - Me.Feet; on.Y = 0; way = Scale(on, 1 / Length(on)); } else _route = [];
        var body = _body!; if (pace > 0 && Dot(way, way) > .01f)
        {
            float best = float.MaxValue; var pick = way; float look = 1.2f + pace * .55f; var from = Me.Feet + new Vector3(0, MathF.Min(.9f, Me.Tall * .5f), 0);
            for (int i = 0; i < 9; i++)
            {
                float turn = (i + 1) / 2 * .42f * (i % 2 == 0 ? _side : -_side); var (s, c) = SinCos(turn); var to = new Vector3(way.X * c - way.Z * s, 0, way.X * s + way.Z * c); float cost = MathF.Abs(turn);
                if (world.Level.Rigid.CastRay(from, from + Scale(to, look), out var hit, Still)) cost += (1 - hit.Fraction) * 5; if (Style.Fears && Knows("fire") < 5 && world.Fray.Fire(from + Scale(to, 1.5f), .9f) != null) cost += 3; if (cost < best) (best, pick) = (cost, to); if (i == 0 && cost == 0) break;
            }
            way = pick;
        }
        // Two of them never stand in one place.
        foreach (var other in world.Beings) { if (other == Me || !other.Foe || other.Dead) continue; var off = Me.Feet - other.Feet; if (MathF.Abs(off.Y) > 1.5f) continue; off.Y = 0; float room = (Me.Girth + other.Girth) * 1.05f, apart = Length(off); if (apart >= room) continue; if (apart < .02f) (off, apart) = (string.CompareOrdinal(Me.Id, other.Id) < 0 ? Vector3.UnitX : -Vector3.UnitX, 1); _pushed += new Vector2(off.X, off.Z) * ((room - MathF.Min(room, apart)) * .5f / apart + .02f); }
        if (Dazzled > 0) pace *= .5f; if (Me.Harms.GetValueOrDefault("foot") > 1) pace *= .75f; var before = body.Feet; body.Move(new(new(way.X * pace + _pushed.X, way.Z * pace + _pushed.Y))); var moved = body.Feet - before; moved.Y = 0; _blocked = pace > 1 && Length(moved) < pace * World.Dt * .35f ? _blocked + 1 : Math.Max(0, _blocked - 2); Me.Step(body.Feet, Length(moved) / World.Dt); if (Me.Speed > .4f && _mood is Mood.Stalk or Mood.Flee or Mood.Close) Me.Look(moved, .1);
    }
    private Vector3[] _route = []; private int _shielded, _passed, _blocked, _asked, _tries; private float _nearer; private Vector3 _goal;
    private static readonly RigidFilter Still = new() { Dynamic = false };

    // ---- What a hit does to the fight

    /// <summary>It took enough to pull back into the snow.</summary>
    private bool Enough => _lost > Me.Whole * .34f && !Style.Small;

    private void Reel(World world, int ticks, bool parried = false) { if (!parried) _tough = MathF.Min(1.6f, _tough + .55f); if (world.Fray.Held == this) world.Fray.Loosen(1); if (_prey?.Ally?.Held == this) _prey.Ally.Drop(world); world.Fray.Done(this, .9f); _poise = 0; _stagger = ticks; Be(Mood.Stagger); world.Say("stagger", Me.Head, default, 1, Me.Id); }

    /// <summary>How a hit changes what it does. The harm itself is already done.</summary>
    public void Felt(World world, in Hit hit, float harm)
    {
        _knows[hit.Kind] = Knows(hit.Kind) + 1; if (_wait) Wait(false); var way = hit.Way; way.Y = 0; _pushed += new Vector2(way.X, way.Z) * MathF.Min(4, hit.Weight * 3.2f) * (Style.Small ? 1.6f : 1);
        if (Duel && !Beaten && Me.Life < Me.Whole * .1f) { Beaten = true; world.Fray.Done(this, 2); if (world.Fray.Held == this) world.Fray.Free(); Be(Mood.Crawl); world.Say("beaten", Me.Head, default, 1, Me.Id); return; }
        // An arm that reached into the axe is gone, and with it the blow.
        if (hit.Part.StartsWith("arm") && Style == Style.Elder)
        {
            float now = Me.Harms.GetValueOrDefault(hit.Part); bool into = hit.Kind == "axe" && hit.Part == $"arm{Arm}" && Phase is "windup" or "strike"; if (into && now < Being.ArmLife) Me.Harms[hit.Part] = Being.ArmLife;
            if (now - harm < Being.ArmLife && Me.Harms[hit.Part] >= Being.ArmLife) { world.Say("sever", hit.At, way, 1, Me.Id, hit.Part); if (into && !Beaten) { _lost += harm; Reel(world, 96); return; } }
        }
        if (Beaten) return; if (Duel && !White) _calm = Math.Min(_calm, 10);
        if (hit.Kind is "fire" or "light" && Style.Fears) Dazzled = Math.Max(Dazzled, Knows("fire") < 4 ? 110 : 50); if (hit.Part.StartsWith("eye")) Dazzled = Math.Max(Dazzled, 80);
        if (_mood is Mood.Climb or Mood.Lurk) { _hides = _strikes = false; _lost += harm; if (hit.Weight >= .3f && (!Hunts || _lost > .9f)) { _up = false; _body = null; Down(); Reel(world, 100); world.Say("falls", Me.Feet, way, 1, Me.Id); } return; }
        if (_mood == Mood.Holds) { if (hit.Kind is "axe" or "fire" or "blast" || (_poise += hit.Weight) > .55f) Reel(world, 70); return; }
        _lost += harm; bool early = _mood == Mood.Blow && _since < _windup, sore = hit.Part == "head" || hit.Part.StartsWith("eye") || hit.Part == $"arm{Arm}"; _poise += hit.Weight * (hit.Part.StartsWith("eye") ? 2.5f : hit.Part is "head" or "foot" ? 1.35f : 1);
        if (_mood != Mood.Stagger && (!Duel && _poise > Style.Poise * (1 + _tough) || early && sore && hit.Weight >= .3f * (1 + _tough))) { Reel(world, Duel ? early ? 58 : 40 : early ? 80 : 52); return; }
        // It has had enough for the moment.
        if (Enough && !Last && _mood is not Mood.Stagger) { _lost = 0; world.Fray.Done(this, 1); Be(Mood.Flee); world.Say("flees", Me.Head, default, 1, Me.Id); }
    }
}
