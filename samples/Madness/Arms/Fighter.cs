using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>One way to attack. The foe winds up, which can be seen and heard, strikes at the place it has chosen, and is open for a while.</summary>
/// <param name="Windup">Ticks before the blow, of the blow, and until it can move again.</param>
/// <param name="Reach">Metres from its middle that the blow reaches, and the width of the arc as a cosine.</param>
/// <param name="Near">It is used between these distances.</param>
/// <param name="Arms">How many arms it needs.</param>
internal sealed record Blow(string Name, int Windup, int Strike, int Recover, float Reach, float Arc, float Harm, float Push, float Near, float Far, int Arms, float Often);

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

    public static readonly Style
        Elder = new("elder", 1.7f, 4.6f, 1.25f, 11,
            new("lash", 32, 9, 38, 3.0f, .2f, .2f, 5.5f, 0, 2.9f, 1, 3), new("slam", 50, 8, 62, 2.7f, -.1f, .34f, 8, 0, 2.5f, 3, 1.6f), new("grasp", 42, 10, 60, 2.3f, .55f, .08f, 0, 0, 2.2f, 2, 1.2f),
            new("throw", 54, 6, 34, 0, 0, 0, 0, 8.5f, 17, 2, .5f), new("rush", 30, 34, 46, 1.7f, .1f, .26f, 9, 4, 8.5f, 3, 1.6f)) { Clever = true },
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
    private enum Mood { Wait, Stalk, Close, Blow, Stagger, Flee, Holds, Shield }
    public Being Me { get; } = me;
    public Style Style { get; set; } = style;
    private Mood _mood; private int _since, _side = 1, _turnBegan, _stagger = 78, _brave, _flick;

    /// <summary>What it does, for whoever draws it: the name of a <see cref="Blow"/>, "stalk", "watch", "shield", "stagger", "flee", "hold", "climb" or "pipe".</summary>
    public string Move => _mood switch { Mood.Blow => _blow!.Name, Mood.Stagger => "stagger", Mood.Flee => "flee", Mood.Holds => "hold", Mood.Shield => "shield", Mood.Wait => "watch", _ => _call > 0 ? "pipe" : Me.Speed < .2f ? "watch" : "stalk" };
    /// <summary>"windup", "strike", "recover" or "none".</summary>
    public string Phase => _mood != Mood.Blow ? "none" : _since < _windup ? "windup" : _since < _windup + _blow!.Strike ? "strike" : "recover";
    /// <summary>How far it is in the phase, from 0 to 1.</summary>
    public float Share => _mood switch { Mood.Blow => _since < _windup ? _since / (float)_windup : _since < _windup + _blow!.Strike ? (_since - _windup) / (float)_blow.Strike : (_since - _windup - _blow.Strike) / (float)_blow.Recover, Mood.Stagger => _since / (float)_stagger, _ => 0 };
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

    private readonly Dictionary<string, int> _knows = []; private Blow? _blow; private int _windup, _call, _calm = 60; private bool _landed; private float _poise, _lost; private Vector3? _lair, _leave; private float _leash; private bool _wait; private Being? _want, _prey; private CharacterCapsule? _body; private Vector2 _pushed; private Vector3 _from;

    // ---- Orders of the one who wrote the chapter

    /// <summary>Stay within some metres of a place.</summary>
    public Fighter Lair(Vector3 at, float reach) { (_lair, _leash) = (at, reach); return this; }
    /// <summary>Watch and do nothing until it is let go.</summary>
    public Fighter Wait(bool waits) { _wait = waits; if (waits) Be(Mood.Wait); else if (_mood == Mood.Wait) Be(Mood.Stalk); return this; }
    /// <summary>Go away for good. It counts as beaten when it is out of sight.</summary>
    public Fighter Leave(Vector3 at) { _leave = at; Be(Mood.Flee); return this; }
    /// <summary>Go for this friend of the player first.</summary>
    public Fighter Want(Being? whom) { _want = whom; return this; }

    private void Be(Mood mood) => (_mood, _since) = (mood, 0);
    /// <summary>Whom it holds: a friend, or null for nobody or the player.</summary>
    public Being? Holds => _mood == Mood.Holds ? _prey : null;

    // ---- Every tick

    public void Tick(World world)
    {
        _since++; Clock = world.Tick - _since; Me.Halt(); if (Dazzled > 0) Dazzled--; if (_call > 0) _call--; if (_calm > 0) _calm--; _poise = MathF.Max(0, _poise - .004f); _pushed *= .88f; var fray = world.Fray;
        _body ??= new(world.Level.Rigid, Me.Feet + new Vector3(0, .02f, 0), new CapsuleSettings { Radius = Math.Clamp(Me.Girth * .72f, .22f, .5f), Height = Me.Tall, MaxSlope = 1.1f, Climb = new() { StepHeight = MathF.Min(.6f, Me.Tall * .3f), Acceleration = 26 } });
        if (Length(_body.Feet - Me.Feet) > .3f) _body.Place(Me.Feet + new Vector3(0, .02f, 0));
        var prey = Prey(world); var at = prey?.Feet ?? world.Hero.Feet; var way = at - Me.Feet; float up = way.Y; way.Y = 0; float far = Length(way);
        switch (_mood)
        {
            case Mood.Wait: Me.Look(way); Walk(world, default, 0); if (!_wait) Be(Mood.Stalk); break;
            case Mood.Stalk: Stalk(world, at, way, far); break;
            case Mood.Shield:
                Me.Look(way, .1); var side = new Vector3(-way.Z, 0, way.X); Walk(world, Scale(way + Scale(side, _side * .5f), 1 / MathF.Max(.1f, far)), Style.Walk * 1.35f);
                // Behind its arms it comes closer, step by step. Fire, a shot at the foot or patience until it strikes gets past them.
                if (Dazzled > 0 || !fray.Aimed(Me.Head, .95f) && _since > 40) { Be(Mood.Stalk); _calm = 25; } else if (far < 4 && fray.Ask(this)) Choose(world, far, up); break;
            case Mood.Close: Close(world, way, far, up); break;
            case Mood.Blow: Strike(world, prey, at, way, far); break;
            case Mood.Stagger: Walk(world, default, 0); if (_since >= _stagger) { if (Enough) { _lost = 0; Be(Mood.Flee); world.Say("flees", Me.Head, default, 1, Me.Id); } else { Be(Mood.Stalk); _calm = 40; } } break;
            case Mood.Flee: Flee(world, way, far); break;
            case Mood.Holds: Hold(world, prey, way, far); break;
        }
    }

    // Whom it goes for: the one it was sent for, a friend who stands closer, or the player.
    private Being? Prey(World world)
    {
        if (_prey is { Dead: true }) _prey = null; if (_mood is Mood.Blow or Mood.Holds) return _prey; if (_want is { Dead: false } want) return _prey = want; if (_since % 90 != 1 && _prey != null) return _prey;
        _prey = null; if (Style == Style.Shed || Style == Style.Dog) return null; float best = world.Hero.Flat(Me.Feet) * .75f; foreach (var being in world.Beings) if (being.Ally != null && !being.Dead && being.Ally.Held == null) { var way = being.Feet - Me.Feet; way.Y = 0; float far = Length(way); if (far < best && world.Fray.Dice.Chance(.5f)) (best, _prey) = (far, being); }
        return _prey;
    }

    private void Stalk(World world, Vector3 at, Vector3 way, float far)
    {
        var fray = world.Fray; bool mine = _calm <= 0 && Dazzled <= 0 && _brave <= world.Tick && fray.Ask(this); if (mine) { _turnBegan = world.Tick; Be(Mood.Close); if (!fray.Faces(Me.Feet)) Warn(world); return; }
        if (Style.Clever && Knows("bullet") >= 3 && fray.Aimed(Me.Head, .992f) && far < 25 && Dazzled <= 0) { Be(Mood.Shield); world.Say("shield", Me.Head, way, 1, Me.Id); return; }
        // At the edge of what one can see, around to where the player does not look.
        float ring = Math.Clamp(fray.View * .95f, Style.Apart * .7f, Style.Apart * 1.35f); double yaw = world.Hero.Yaw, mineAt = Math.Atan2(-way.X, way.Z), turn = mineAt - yaw; turn -= Math.Round(turn / Math.Tau) * Math.Tau; if (Math.Abs(turn) > .4) _side = turn > 0 ? 1 : -1;
        double goal = mineAt + (Math.Abs(turn) < 2.5 ? _side * .5 : 0); var spot = at + Scale(Direction(goal, 0), ring); if (_lair is { } lair) { var off = spot - lair; off.Y = 0; if (Length(off) > _leash) spot = lair + Shorten(off, _leash); }
        var to = spot - Me.Feet; to.Y = 0; float left = Length(to); bool seen = far < fray.View && fray.Faces(Me.Feet, .8f);
        // It stops now and then, listens, and shows itself for a moment.
        if (_flick > 0) { _flick--; Me.Look(way); Walk(world, default, 0); if (_flick == 0 && fray.Dice.Chance(.35f)) Call(world); return; }
        if (left < 1 || _since % 150 == 149) { _flick = fray.Dice.Next(30, 80); return; }
        Walk(world, Scale(to, 1 / left), seen || far > ring * 1.6f ? Style.Run * .75f : Style.Walk); if (far < ring * 1.3f) Me.Look(way, .08);
    }
    private void Call(World world) { _call = 50; world.Say("piping", Me.Head, default, .7f, Me.Id, Style.Name); }
    // Nobody is hit from behind without a sound.
    private void Warn(World world) => world.Say("behind", Me.Head, default, 1, Me.Id, Style.Name);

    private void Close(World world, Vector3 way, float far, float up)
    {
        if (world.Tick - _turnBegan > 420 || Dazzled > 0) { Finish(world, .5f); return; }
        if (world.Fray.Fire(Me.Feet, 2.2f) is { } fire && Style.Fears && Knows("fire") < 3 && Dot(fire.At - Me.Feet, way) > 0) { world.Fray.Done(this, .3f); _brave = world.Tick + 120; Be(Mood.Flee); return; }
        bool sees = world.Level.Sees(Me.Head, Me.Feet + way + new Vector3(0, up + 1.4f, 0)); if (sees && MathF.Abs(up) < 2 && Choose(world, far, up)) return;
        Me.Look(way, .16); Walk(world, far > .01f ? Scale(way, 1 / far) : default, far > 3.4f ? Style.Run : Style.Walk * 1.3f); if (_since % 24 == 0) world.Say("rush", Me.Feet, way, Style.Small ? .4f : 1, Me.Id, world.Level.Of(-2, Me.Feet).ToString().ToLowerInvariant());
    }

    private bool Choose(World world, float far, float up)
    {
        Span<float> often = stackalloc float[Style.Blows.Length]; float sum = 0; int arms = Arms();
        for (int i = 0; i < often.Length; i++) { var b = Style.Blows[i]; bool fits = far >= b.Near && far <= b.Far && arms >= b.Arms && (b.Name != "grasp" || world.Fray.Step > 0 || _prey != null); if (b.Name == "throw" && (world.Tick - _turnBegan < 50 || world.Air.Deep > .5f)) fits = false; if (b.Name == "rush" && world.Tick - _turnBegan < 20) fits = false; often[i] = fits ? b.Often : 0; sum += often[i]; }
        // Whoever can still come closer waits for the better blow.
        if (sum <= 0) return false; if (far > 3 && !world.Fray.Dice.Chance(.03f)) return false;
        _blow = Style.Blows[world.Fray.Dice.PickWeighted(often)]; bool behind = _prey == null && !world.Fray.Faces(Me.Feet, .2f); _windup = (int)(_blow.Windup * world.Fray.Patience * (behind ? 1.5f : 1)); _landed = false; Arm = NextArm(); _from = Me.Feet;
        Reach = Me.Feet; Be(Mood.Blow); world.Say(behind ? "behind" : "windup", Me.Head, default, 1, Me.Id, _blow.Name); return true;
    }
    private int Arms() { int n = 0; for (int i = 0; i < 5; i++) if (Me.Harms.GetValueOrDefault($"arm{i}") < Being.ArmLife) n++; return n; }
    private int NextArm() { for (int i = 1; i <= 5; i++) if (Me.Harms.GetValueOrDefault($"arm{(Arm + i) % 5}") < Being.ArmLife) return (Arm + i) % 5; return 0; }

    private void Strike(World world, Being? prey, Vector3 at, Vector3 way, float far)
    {
        var blow = _blow!; int into = _since - _windup;
        if (into < 0)
        {
            // It follows the player with its eyes until shortly before the blow. Whoever moves in that last moment escapes.
            if (into < -11) { Reach = at + new Vector3(0, 1, 0); Me.Look(way, .14); } Walk(world, blow.Name == "rush" || far < blow.Reach * .8f || far < .01f ? default : Scale(way, 1 / far), Style.Walk * .8f); return;
        }
        if (into < blow.Strike)
        {
            var to = Reach - Me.Feet; to.Y = 0; float reach = Length(to); var ahead = reach > .05f ? Scale(to, 1 / reach) : Direction(Me.Yaw, 0);
            if (into == 0) { world.Say("claw", Me.Head, ahead, blow.Harm * 3, Me.Id, blow.Name); if (blow.Name is "rush" or "leap") Reach = _from + Scale(ahead, MathF.Min(reach + 1.6f, blow.Far)) + new Vector3(0, 1, 0); }
            if (blow.Name is "rush" or "leap") { Walk(world, reach > .3f ? ahead : default, blow.Name == "rush" ? 9.5f : 7.5f); if (!_landed) Land(world, prey, blow, at, ahead); return; }
            Walk(world, default, 0);
            if (blow.Name == "throw") { if (into == 2) { var from = Me.Feet + new Vector3(0, Me.Tall * .85f, 0); var aim = at + new Vector3(0, 1.1f, 0) - from; float t = MathF.Max(.3f, Length(aim) / 15); world.Say("hurl", from, aim, 1, Me.Id); world.Fray.Send("block", from, Scale(aim, 1 / t) + new Vector3(0, 4.9f * t, 0), Me.Id, 0); } return; }
            if (blow.Name == "shoot") { if (into == 1) Shoot(world, blow, at); return; }
            if (!_landed && into >= blow.Strike / 2) Land(world, prey, blow, at, ahead); if (into == blow.Strike - 1 && blow.Name == "slam") world.Say("slam", Reach with { Y = Me.Feet.Y }, Vector3.UnitY, 1, Me.Id, world.Level.Of(-2, Me.Feet).ToString().ToLowerInvariant()); return;
        }
        Walk(world, default, 0); if (into >= blow.Strike + blow.Recover) Finish(world, _landed ? 1.8f : 1.1f);
    }

    private void Land(World world, Being? prey, Blow blow, Vector3 at, Vector3 ahead)
    {
        var way = at - Me.Feet; if (MathF.Abs(way.Y) > 2) return; way.Y = 0; float far = Length(way); if (far > blow.Reach || far > .5f && Dot(way, ahead) < blow.Arc * far) return; _landed = true; float harm = blow.Harm * world.Fray.Harm * (Me.Fierce.Blow / .3f is var f && Style == Style.Elder ? f : 1);
        if (prey != null) { prey.Hurt(world, new(Me.Head, ahead, blow.Harm * .8f, "claw", Me.Id) { At = prey.Head }); if (blow.Name == "grasp" && !prey.Dead && prey.Ally is { } ally) { ally.Take(world, this); Be(Mood.Holds); } return; }
        int guard = world.Arms.Guards(world, Me.Head); if (guard > 0) { world.Say("parry", world.Hero.Eye + Scale(world.Hero.Forward, .5f), ahead, guard, Me.Id); world.Needs.Breath = MathF.Max(0, world.Needs.Breath - (guard == 2 ? .04f : .22f)); if (guard == 2) { Reel(world, 95); return; } world.Wound(harm * .15f, Me.Head, blow.Push * .6f); return; }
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
        prey.Put(Me.Feet + Scale(Direction(Me.Yaw, 0), Me.Girth + .35f), Me.Yaw + MathF.PI); if (_since % 60 == 0) world.Say("help", prey.Head, default, 1, prey.Id); if (_since > 60 * 11 * world.Fray.Patience) { prey.Ally.Drop(world); prey.Hurt(world, new(Me.Head, way, 5, "claw", Me.Id) { At = prey.Head }); Finish(world, 3); }
    }
    /// <summary>What it held got away.</summary>
    public void Lost() { if (_mood == Mood.Holds) { Be(Mood.Stagger); _stagger = 55; } }

    private void Finish(World world, float pause) { world.Fray.Done(this, pause); if (world.Fray.Held == this) world.Fray.Free(); _calm = world.Fray.Dice.Next(50, 130); _side = world.Fray.Dice.Chance(.5f) ? 1 : -1; Be(Mood.Stalk); }

    private void Flee(World world, Vector3 way, float far)
    {
        if (_since == 1) world.Fray.Done(this, 1.2f); var to = _leave is { } end ? end - Me.Feet : Scale(way, -1); to.Y = 0; float n = Length(to); Walk(world, n < .1f ? default : Scale(to, 1 / n), Style.Run);
        if (_leave != null) { if (n < 2 || far > world.Fray.View * 1.6f && _since > 120) { Me.Foe = false; world.Say("gone", Me.Feet, who: Me.Id); } return; }
        if (_since > 60 && far > MathF.Min(22, world.Fray.View * 1.4f) || _since > 260) { Call(world); _calm = 120; Be(Mood.Stalk); }
    }

    // ---- Steps

    // It walks where it wants to, around what stands in the way and around fire.
    private void Walk(World world, Vector3 way, float pace)
    {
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
        if (Dazzled > 0) pace *= .5f; if (Me.Harms.GetValueOrDefault("foot") > 1) pace *= .75f; var before = body.Feet; body.Move(new(new(way.X * pace + _pushed.X, way.Z * pace + _pushed.Y))); var moved = body.Feet - before; moved.Y = 0; Me.Step(body.Feet, Length(moved) / World.Dt); if (Me.Speed > .4f && _mood is Mood.Stalk or Mood.Flee or Mood.Close) Me.Look(moved, .1);
    }
    private static readonly RigidFilter Still = new() { Dynamic = false };

    // ---- What a hit does to the fight

    /// <summary>It took enough to pull back into the snow.</summary>
    private bool Enough => _lost > Me.Whole * .3f && !Style.Small;

    private void Reel(World world, int ticks) { if (world.Fray.Held == this) world.Fray.Loosen(1); if (_prey?.Ally?.Held == this) _prey.Ally.Drop(world); world.Fray.Done(this, .9f); _poise = 0; _stagger = ticks; Be(Mood.Stagger); world.Say("stagger", Me.Head, default, 1, Me.Id); }

    /// <summary>How a hit changes what it does. The harm itself is already done.</summary>
    public void Felt(World world, in Hit hit, float harm)
    {
        _knows[hit.Kind] = Knows(hit.Kind) + 1; if (_wait) Wait(false); var way = hit.Way; way.Y = 0; _pushed += new Vector2(way.X, way.Z) * MathF.Min(4, hit.Weight * 3.2f) * (Style.Small ? 1.6f : 1);
        if (hit.Kind is "fire" or "light" && Style.Fears) Dazzled = Math.Max(Dazzled, Knows("fire") < 4 ? 110 : 50); if (hit.Part.StartsWith("eye")) Dazzled = Math.Max(Dazzled, 80);
        if (_mood == Mood.Holds) { if (hit.Kind is "axe" or "fire" or "blast" || (_poise += hit.Weight) > .55f) Reel(world, 70); return; }
        _lost += harm; bool early = _mood == Mood.Blow && _since < _windup, sore = hit.Part == "head" || hit.Part.StartsWith("eye") || hit.Part == $"arm{Arm}"; _poise += hit.Weight * (hit.Part.StartsWith("eye") ? 2.5f : hit.Part is "head" or "foot" ? 1.35f : 1);
        if (_mood != Mood.Stagger && (_poise > Style.Poise || early && sore && hit.Weight >= .3f)) { Reel(world, early ? 95 : 72); return; }
        // It has had enough for the moment.
        if (Enough && _mood is not Mood.Stagger) { _lost = 0; world.Fray.Done(this, 1); Be(Mood.Flee); world.Say("flees", Me.Head, default, 1, Me.Id); }
    }
}
