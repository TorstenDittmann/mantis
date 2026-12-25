using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using static System.MathF;
using static Mantis.Core.Behavior<MantisProject.Mind>;

namespace MantisProject;

/// <summary>Where somebody waits, what wakes it and how far it follows.</summary>
internal sealed record Post(Vector3 At, float Yaw)
{
    /// <summary>Metres that it sees, and half the angle of its view in degrees.</summary>
    public float Sees { get; init; } = 14;
    public float View { get; init; } = 70;
    /// <summary>How well it hears. Below one it sleeps.</summary>
    public float Hears { get; init; } = 1;
    /// <summary>It does nothing before this fact of the story.</summary>
    public string? After { get; init; }
    /// <summary>The room it does not leave: two corners.</summary>
    public (Vector3 Min, Vector3 Max)? Room { get; init; }
    /// <summary>Places that it walks to in turn while it knows of nobody.</summary>
    public Vector3[] Round { get; init; } = [];
    /// <summary>Wait on a ceiling or a wall with this normal.</summary>
    public Vector3? Hangs { get; init; }
}

/// <summary>One way to attack: what to press, from how far, how often, and when it makes sense.</summary>
internal sealed record Plan(string Name, Act[] Acts, float Near, float Far, float Weight = 1, int Cool = 0)
{
    public Func<Mind, bool>? If { get; init; }
    /// <summary>For how many ticks the button is held, chosen anew each time, so that nobody can count along.</summary>
    public int[] Holds { get; init; } = [0];
    public Pace Pace { get; init; } = Pace.Run;
}

/// <summary>
/// What drives a vampire. It sees, hears and remembers, waits for its turn, and presses the same buttons as a player. It knows
/// what the knight does only a moment later, as anybody would. Everything random comes from its own seed, so a replay repeats it.
/// </summary>
internal abstract class Mind : IMind
{
    private readonly BehaviorTree<Mind> _tree; protected readonly Random Luck; private TargetMemory _memory; private float _notice; private int _leg, _born = -1;
    private (Plan What, int Step, int Hold, int Since)? _plan; private readonly Dictionary<Plan, int> _ready = []; private Plan? _last; private Move? _motion; private float _at;
    // What the knight did in the last half second, one entry a tick.
    private readonly (Move? Motion, float At, Doing Doing, bool Guards, float Distance)[] _past = new (Move?, float, Doing, bool, float)[32]; private int _head;

    protected Mind(Post post, int seed)
    {
        Post = post; Luck = new(seed); Side = Luck.Next(2) * 2 - 1;
        _tree = new(Selector("mind",
            Sequence("prey", Condition("knows of the knight", m => m.Knows, m => $"{m.Distance:0.0} m, seen {m._memory.Age(m.World.Tick)} ticks ago"), Fight()),
            Sequence("trail", Condition("remembers a place", m => m._memory.Known && m.World.Tick - m._lostAt < 420), Action("searches", m => m.Search())),
            Action("waits", m => { m.Wait(); return BehaviorStatus.Running; })));
    }
    private int _lostAt = -10000;

    public Post Post { get; }
    public Fighter Self { get; private set; } = null!;
    public World World { get; private set; } = null!;
    public Pack Pack { get; private set; } = null!;
    public Fighter Hero => World.Hero;
    /// <summary>Sure of where the knight is.</summary>
    public bool Knows { get; private set; }
    /// <summary>How sure it is that somebody is there, from zero to one.</summary>
    public float Notice => _notice;
    public int Side { get; protected set; }
    public float Distance { get; private set; }
    /// <summary>What it is doing, for whoever builds the game.</summary>
    public string Doing => _tree.Active;
    protected Intent Will;
    /// <summary>What to do about a knight whose place is known.</summary>
    protected abstract BehaviorNode<Mind> Fight();
    protected abstract Plan[] Plans { get; }
    /// <summary>Ticks until it understands what it sees.</summary>
    protected virtual int Reaction => 13;

    public Intent Think(Fighter self, World world)
    {
        (Self, World, Will) = (self, world, default); if (_born < 0) { _born = world.Tick; Begin(); }
        if (Post.After is { } fact && !world.Facts.Contains(fact) && (Self.Kneels || Self.Health >= Self.HealthMost)) { Wait(); return Will; }
        Distance = Flat(Hero.Feet - self.Feet).Length() + Max(0, Abs(Hero.Feet.Y - self.Feet.Y) - 1.2f) * 2; if (Distance > 45 && !Knows) return Will;
        Pack = Pack.Of(world); Pack.Tick(); _head = (_head + 1) % _past.Length; _past[_head] = (Hero.Motion, Hero.At, Hero.Doing, Hero.Guarding, Distance);
        // Whoever has greeted the knight knows of him.
        if (Post.After != null && !_met) { _met = true; _notice = 1; _wary = 100; _memory.Observe(new(SightResult.Seen, Distance, 0, -1, default), Hero.Feet, World.Tick); }
        Sense(); self.Target = Knows ? Hero : null; if (Self.Motion != _motion || Self.At < _at) Changed(); (_motion, _at) = (Self.Motion, Self.At);
        _tree.Tick(this, world.Tick); return Will;
    }
    protected virtual void Begin() { }
    /// <summary>For how many ticks it looks for a knight whom it neither sees nor hears.</summary>
    protected virtual int Remembers => 360;

    /// <summary>The knight as it was a moment ago.</summary>
    protected (Move? Motion, float At, Doing Doing, bool Guards, float Distance) Seen(int ago) => _past[(_head - Math.Min(ago, _past.Length - 1) + _past.Length) % _past.Length];

    // ------------------------------------------------------------------ senses

    private void Sense()
    {
        var hero = Hero; if (!hero.Alive) { if (Knows) { Knows = false; _memory.Forget(); Pack.Done(Self); _plan = null; } return; }
        bool asleep = Post.Hears < 1 && !Knows && _notice < .5f; var ear = Self.Joint(Rig.Head).Position; var solids = CollectionsMarshal.AsSpan(World.Level.Solids);
        if ((World.Tick + Self.Id.Length * 3 + Self.Id[^1]) % 4 == 0)
        {
            var sight = Perception.Look(ear, Self.Heading, new(Knows ? Post.Sees * 1.6f : Post.Sees, (Knows ? 170 : Post.View) * PI / 180), hero.Middle, solids); _seen = sight.Seen && !asleep;
            if (_seen) { _memory.Observe(sight, hero.Feet, World.Tick); _notice += Distance < 3.5f ? .5f : .05f + .30f * (1 - Distance / (Post.Sees * 1.6f)); }
            else if (!Knows) _notice = Max(0, _notice - .008f);
        }
        foreach (var (noise, stirs) in Pack.Noises)
        {
            if (Vector3.Distance(noise.Position, ear) > noise.Radius) continue; bool fight = stirs > 1, wakes = Post.Hears < 1 && fight;
            // From another room it comes through the door, and that is where somebody who does not know better goes to look.
            // A vault carries the sound of a fight around its pillars, but a floor keeps it in.
            var heard = Pack.Ears.Listen(ear, noise, solids, fight && Abs(noise.Position.Y - ear.Y) > 3 ? .2f : wakes ? .85f : .45f); if (!heard.Heard) continue;
            _notice += heard.Loudness * Post.Hears * .5f * (wakes ? stirs : 1); if (heard.Loudness > .1f) { _memory.Observe(new(SightResult.Seen, Distance, 0, -1, default), !Knows && heard.Portals > 0 ? heard.Apparent : hero.Feet, World.Tick); _lostAt = World.Tick; }
        }
        if (Self.Doing is MantisProject.Doing.Reeling or MantisProject.Doing.Broken or MantisProject.Doing.Caught) { _notice = 1; _memory.Observe(new(SightResult.Seen, Distance, 0, -1, default), hero.Feet, World.Tick); }
        _notice = Min(_notice, 1.5f); if (Post.Room == null) _wary = 0; else if (_seen && _notice >= 1) _wary = 100; else if (_wary > 0 && Flat(hero.Feet - Self.Feet).Length() > 9) _wary--;
        // The keeper of a room does not forget somebody who waits before it.
        if (_wary > 0) _notice = Max(_notice, 1);
        if (!Knows && _notice >= 1 && Allowed(hero.Feet)) { Knows = true; _notice = 1; Woke(); if (Self.Doing != MantisProject.Doing.Caught) Pack.Call(Self.Feet, 13); }
        if (Knows && (_memory.Age(World.Tick) > Remembers || !Allowed(hero.Feet) && !Near(hero.Feet))) { Knows = false; _notice = .4f; _lostAt = World.Tick; Pack.Done(Self); _plan = null; }
    }
    private bool _seen; private int _wary; private bool _met;
    protected bool Sees => _seen;
    protected virtual void Woke() { }
    // Whoever stands right on the border is still in the room.
    private const float Edge = .8f;
    private bool Allowed(Vector3 at) => Post.Room is not { } room || at.X > room.Min.X - Edge && at.X < room.Max.X + Edge && at.Z > room.Min.Z - Edge && at.Z < room.Max.Z + Edge && at.Y > room.Min.Y - 1.5f && at.Y < room.Max.Y + 1.5f;
    private bool Near(Vector3 at) => Vector3.Distance(at, Self.Feet) < 4;

    // ------------------------------------------------------------------ walking

    protected static Vector3 Flat(Vector3 v) => v with { Y = 0 };
    protected Vector3 ToHero { get { var to = Flat(Hero.Feet - Self.Feet); return to.LengthSquared() > 1e-4f ? Vector3.Normalize(to) : Self.Heading; } }
    protected float Speed(Pace pace) => (pace == Pace.Sprint ? Self.Kind.Sprint : pace == Pace.Run ? Self.Kind.Run : Self.Kind.Walk) * Self.Kind.Scale;

    /// <summary>Whether a straight walk leads to the knight. One who presses himself against a wall can still be reached.</summary>
    protected bool Clear => Distance < 1.7f && _seen || Pack.Straight(Self.Feet, Hero.Feet);

    /// <summary>Walk to a place, around what stands in the way.</summary>
    protected void Go(Vector3 goal, Pace pace, bool faces = false, float share = 1)
    {
        var to = Flat(goal - Self.Feet); float far = to.Length(); if (far < .12f) { Will = Will with { Face = Hero.Middle }; return; }
        var way = Pack.Way(Self, goal, Speed(pace)); if (way == default && far < 3) way = new Vector2(to.X, to.Z) / far;
        Will = Will with { Move = way * (share * Math.Clamp(far * 1.6f, .3f, 1)), Pace = pace, Face = faces ? Hero.Middle : null };
    }

    /// <summary>Keep a distance to the knight and walk around him.</summary>
    protected void Circle(float near, float far, Pace pace, float share = 1)
    {
        var dir = ToHero; var across = new Vector3(dir.Z, 0, -dir.X) * Side; float radial = Distance > far ? Min(1, (Distance - far) * 1.2f + .25f) : Distance < near ? -Min(1, (near - Distance) * 1.2f + .25f) : 0;
        if (Distance > far + 2.5f || Abs(Hero.Feet.Y - Self.Feet.Y) > 1.2f) { Go(Hero.Feet, Pace.Run, Distance < 8); return; }
        var move = dir * radial + across * (1 - .75f * Abs(radial)); foreach (var other in World.Foes) if (other != Self && other.Alive) { var off = Flat(Self.Feet - other.Feet); float gap = off.Length(); if (gap < 2.2f && gap > .01f) move += off / gap * (1 - gap / 2.2f) * .9f; }
        if (move.Length() > 1) move = Vector3.Normalize(move);
        if (!Pack.Straight(Self.Feet, Self.Feet + move * .9f)) { if (World.Tick - _turned > 30) (Side, _turned) = (-Side, World.Tick); move = Pack.Straight(Self.Feet, Self.Feet + dir * radial * .6f) ? dir * radial : default; if (move == default && Distance > far) { Go(Hero.Feet, pace, true, share); return; } }
        Will = Will with { Move = new Vector2(move.X, move.Z) * share, Pace = pace, Face = Hero.Middle };
    }
    private int _turned;

    private BehaviorStatus Search()
    {
        var place = _memory.LastSeen; if (!Allowed(place)) return BehaviorStatus.Failure; if (Flat(place - Self.Feet).Length() > 1.2f) Go(place, Pace.Walk);
        else { float look = Sin((World.Tick - _lostAt) * .03f) * 1.4f; Will = Will with { Face = Self.Feet + Turn.Heading(Self.Yaw + look * .3f) * 5 }; } return BehaviorStatus.Running;
    }

    /// <summary>Stand at the post, or walk a round.</summary>
    protected virtual void Wait()
    {
        if (Pack == null) return; if (_wary > 0 && Hero.Alive) { Bar(); return; } bool rounds = Post.Round.Length > 0; var goal = rounds ? Post.Round[_leg % Post.Round.Length] : Post.At; float far = Flat(goal - Self.Feet).Length();
        if (far > .5f) { Go(goal, Pace.Walk, false, .7f); return; }
        if (rounds && World.Tick % 240 == Self.Id.Length * 7) _leg++; if (!rounds) Will = Will with { Face = Self.Feet + Turn.Heading(Post.Yaw) * 4 };
    }

    /// <summary>It sees the knight in a place to which it does not follow him: it comes to the end of its room and holds its guard there.</summary>
    private void Bar()
    {
        var near = Hero.Feet - ToHero * 3.2f; near.Y = Self.Feet.Y; bool comes = Flat(Hero.Feet - Self.Feet).Length() > 3.7f && Pack.Straight(Self.Feet, near) && Allowed(Self.Feet + ToHero * .5f);
        Self.Ready = true; Will = Will with { Move = comes ? new Vector2(ToHero.X, ToHero.Z) * .8f : default, Pace = Pace.Walk, Face = Hero.Middle, Guard = Self.Kind.CanGuard && Distance < 8 };
    }

    // ------------------------------------------------------------------ attacks

    protected bool Striking => _plan != null;
    public Plan? Now => _plan?.What;
    /// <summary>What it will press next in the attack that it is in, or null after the last one.</summary>
    protected Act? Coming => _plan is { } p && p.Step < p.What.Acts.Length ? p.What.Acts[p.Step] : null;

    /// <summary>Choose an attack that could begin near this distance. The one before is less likely.</summary>
    protected Plan? Pick(float distance, float slack = 0)
    {
        float sum = 0; Span<float> weights = stackalloc float[Plans.Length];
        for (int i = 0; i < Plans.Length; i++) { var p = Plans[i]; bool fits = distance >= p.Near - slack && distance <= p.Far + slack && World.Tick >= _ready.GetValueOrDefault(p, 0) && p.If?.Invoke(this) != false; weights[i] = fits ? p.Weight * (p == _last ? .35f : 1) : 0; sum += weights[i]; }
        if (sum <= 0) return null; float at = Luck.NextSingle() * sum; for (int i = 0; i < Plans.Length; i++) if ((at -= weights[i]) < 0) return Plans[i]; return null;
    }
    protected void Strike(Plan plan) { _plan = (plan, 0, plan.Holds[Luck.Next(plan.Holds.Length)], World.Tick); _last = plan; _ready[plan] = World.Tick + plan.Cool; }
    protected void GiveUp() { _plan = null; Pack.Done(Self); }

    // A new movement began: either the next one of the plan or something that was done to it.
    private void Changed() { if (_plan is { } p && Self.Doing == MantisProject.Doing.Moving && Self.Motion != null) _plan = p with { Step = p.Step + 1, Since = World.Tick }; }

    /// <summary>Carry on with the attack. Returns whether it goes on.</summary>
    protected bool Follow()
    {
        if (_plan is not { } p) return false;
        if (Self.Doing is MantisProject.Doing.Reeling or MantisProject.Doing.Broken or MantisProject.Doing.Caught or MantisProject.Doing.Falling || World.Tick - p.Since > 150) { GiveUp(); return false; }
        bool moving = Self.Doing == MantisProject.Doing.Moving && Self.Motion != null; Will = Will with { Face = Hero.Middle, Hold = p.Hold > 0 };
        if (moving && Self.Motion!.Charge.Most > 0 && Self.At >= Self.Motion.Charge.At && p.Hold > 0) _plan = p with { Hold = p.Hold - 1 };
        if (p.Step == 0) { Will = Will with { Act = p.What.Acts[0] }; return true; }
        if (p.Step < p.What.Acts.Length) { if (!moving || Self.At >= Self.Motion!.Next - 2) Will = Will with { Act = p.What.Acts[p.Step] }; if (moving) return true; if (World.Tick - p.Since > 12 && !moving) { GiveUp(); return false; } return true; }
        if (moving && Self.At < Self.Motion!.Free) return true; GiveUp(); return false;
    }

    /// <summary>The knight has begun a blow that would reach this far, and there was time to see it.</summary>
    protected bool Threatened(float reach) { var then = Seen(Reaction); return then.Motion is { Cuts.Length: > 0 } move && then.Motion == Hero.Motion && then.At < move.Cuts[^1].To && Distance < reach; }
    /// <summary>The knight drinks, or is still bound by a blow that is over.</summary>
    protected bool Careless { get { var then = Seen(Reaction); return then.Motion is { } move && (move.Sip.At > 0 || move.Cuts.Length > 0 && then.At > move.Cuts[^1].To && then.At + Reaction < move.Free); } }
    /// <summary>The share of the last half second that the knight stood behind his shield.</summary>
    protected float Guarded { get { int n = 0; foreach (var p in _past) if (p.Guards) n++; return n / (float)_past.Length; } }
}
