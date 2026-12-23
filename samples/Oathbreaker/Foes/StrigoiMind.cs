using System.Numerics;
using Mantis.Core;
using static System.MathF;
using static Mantis.Core.Behavior<MantisProject.Mind>;

namespace MantisProject;

/// <summary>
/// A strigoi sleeps until it hears something. Then it circles on all fours, just out of reach, comes in from the side, tears
/// and springs away again. One that hangs on the ceiling creeps over its prey and lets go.
/// </summary>
internal sealed class StrigoiMind(Post post, int seed) : Mind(post, seed)
{
    private static readonly Plan[] Claws =
    [
        new("rake", [Act.Light], 0, 2.1f, 1), new("both claws", [Act.Light, Act.Light], 0, 2.1f, 1.3f), new("claws and away", [Act.Light, Act.Light, Act.Heavy], 0, 2.1f, .8f),
        new("pounce", [Act.Heavy], 3.0f, 5.2f, 1.6f, 150), new("seize", [Act.SpecialA], .6f, 2.4f, .5f, 360) { If = m => m.Hero.Health > 0 }, new("seize the coward", [Act.SpecialA], .6f, 2.4f, 3.5f, 420) { If = m => ((StrigoiMind)m).Guarded > .8f },
    ];
    protected override Plan[] Plans => Claws; protected override int Reaction => 11;
    private float _ring; private int _hops, _wakes = -1, _until, _dodged;
    private Prowl Body => Prowl.Of(Self);

    protected override void Begin()
    {
        _ring = 4.3f + Luck.NextSingle() * 1.2f; Body.Asleep = Post.Hears < 1 && Post.Hangs == null; Body.Upright = Post.Hears >= 1;
        if (Post.Hangs is { } normal) Body.Cling(Self, Post.At, normal, Turn.Heading(Post.Yaw));
    }
    protected override void Woke() { _wakes = World.Tick; _hops = 0; }

    protected override void Wait() { if (Body.Hold != null) { if (Notice > .35f && Distance < 9) Body.Face(Hero.Feet); return; } Body.Asleep = Post.Hears < 1 && Notice < .55f; if (Body.Asleep) return; base.Wait(); if (Post.Hears >= 1) Body.Upright = true; }

    protected override BehaviorNode<Mind> Fight() => Selector("hunts",
        Sequence("above", Condition("hangs above", m => ((StrigoiMind)m).Body.Hold != null), Action("creeps", m => ((StrigoiMind)m).Creep())),
        Sequence("rising", Condition("just woke", m => ((StrigoiMind)m).Rises()), Action("gets up", _ => BehaviorStatus.Running)),
        Sequence("attack", Condition("is striking", m => ((StrigoiMind)m).Striking), Action("strikes", m => ((StrigoiMind)m).Follow() ? BehaviorStatus.Running : ((StrigoiMind)m).Leave())),
        Sequence("escape", Condition("sees a blow coming", m => ((StrigoiMind)m).Startled()), Action("springs away", m => ((StrigoiMind)m).Hop())),
        Sequence("turn", Condition("has the turn", m => m.Pack.Ask(m.Self, ((StrigoiMind)m).Place())), Action("comes in", m => ((StrigoiMind)m).Come())),
        Action("circles", m => ((StrigoiMind)m).Prowls()));

    private bool Rises()
    {
        Body.Asleep = false; Body.Upright = false; if (_wakes < 0) return false; int t = World.Tick - _wakes; if (t == 0) { _close = Distance < 4.2f; _shrieks = !_close && Luck.Next(3) > 0; }
        // Whoever stands over it when it wakes sees it leap away first.
        if (_close && t >= 7) { (_wakes, _hops) = (-1, 1); return false; } if (t < 14) return true; if (t == 14 && _shrieks) { Will = Will with { Act = Act.Taunt, Face = Hero.Middle }; Pack.Call(Self.Feet, 18); return true; }
        if (_shrieks && t < 60) { Will = Will with { Face = Hero.Middle }; return true; } _wakes = -1; return false;
    }
    private bool _shrieks, _close;

    // It prefers to come from where the knight does not look.
    private float Place() => 1 + (Vector3.Dot(Hero.Heading, -ToHero) < .2f ? 1.2f : 0) - .15f * Distance;

    private BehaviorStatus Leave() { _hops = Luck.Next(3) == 0 ? 0 : 1; _until = World.Tick + 26; return BehaviorStatus.Success; }

    private bool Startled()
    {
        // After a blow it does not wait for the next one.
        if (Self.Doing == MantisProject.Doing.Reeling) _struck = true; else if (_struck && Self.Doing == MantisProject.Doing.Free) { _struck = false; if (_hops == 0 && Distance < 2.8f && Luck.Next(100) < 70) _hops = 1; }
        if (_hops > 0 && Self.Doing == MantisProject.Doing.Free) return true; if (World.Tick < _dodged || Self.Doing != MantisProject.Doing.Free || !Threatened(2.7f)) return false;
        _dodged = World.Tick + 50; return Luck.Next(100) < 45;
    }
    private bool _struck;
    private BehaviorStatus Hop()
    {
        if (_hops > 0) _hops--; _dodged = World.Tick + 60; var away = -ToHero + new Vector3(ToHero.Z, 0, -ToHero.X) * (Side * (.3f + Luck.NextSingle())); away = Vector3.Normalize(away);
        if (!Pack.Straight(Self.Feet, Self.Feet + away * 2.5f)) { Side = -Side; away = -ToHero; if (!Pack.Straight(Self.Feet, Self.Feet + away * 2.5f)) return BehaviorStatus.Failure; }
        Will = new(new(away.X, away.Z), Pace.Run, Hero.Middle, Act.Dodge); return BehaviorStatus.Running;
    }

    private BehaviorStatus Come()
    {
        bool level = Abs(Hero.Feet.Y - Self.Feet.Y) < .7f, clear = level && Clear;
        if (clear && Vector3.Dot(ToHero, Self.Heading) > .85f && Pick(Distance) is { } plan && (Distance < 2.2f || plan.Acts[0] != Act.Heavy || Luck.Next(20) == 0)) { Strike(plan); Follow(); return BehaviorStatus.Running; }
        if (clear) { var way = ToHero + new Vector3(ToHero.Z, 0, -ToHero.X) * (Side * Math.Clamp((Distance - 2) * .22f, 0, .8f)); way = Vector3.Normalize(way); Will = new(new(way.X, way.Z), Distance > 4 ? Pace.Sprint : Pace.Run, Hero.Middle); } else Go(Hero.Feet, Distance > 4 ? Pace.Sprint : Pace.Run, Distance < 5); return BehaviorStatus.Running;
    }

    private BehaviorStatus Prowls()
    {
        if (Luck.Next(170) == 0) Side = -Side; if (World.Tick < _until) { Circle(_ring + 1, _ring + 2, Pace.Run); return BehaviorStatus.Running; }
        // Quick, then still, then quick again.
        int beat = (World.Tick + Self.Id[^1] * 37) % 130; Circle(_ring, _ring + 1.2f, Pace.Run, beat < 78 ? .85f : Distance < _ring - .6f ? .7f : .16f); if (Luck.Next(900) == 0 && Distance > 4) Will = Will with { Act = Act.Taunt }; return BehaviorStatus.Running;
    }

    private BehaviorStatus Creep()
    {
        var body = Body; if (body.Drops) return BehaviorStatus.Running; var above = Post.At with { X = Hero.Feet.X, Z = Hero.Feet.Z }; var way = Hero.Feet - Hero.Before; above += Flat(way) * 26; float far = Flat(above - Self.Feet).Length(); if (_wakes >= 0) { _hold = World.Tick + 30; _wakes = -1; }
        if (World.Tick < _hold) { body.Face(Hero.Feet); return BehaviorStatus.Running; } if (Post.Room is { } room) above = Vector3.Clamp(above, room.Min with { Y = above.Y }, room.Max with { Y = above.Y });
        if (Flat(Hero.Feet - Self.Feet).Length() < 1.1f && Pack.Ask(Self, 6) || World.Tick - _hold > 420) { body.Drop(); return BehaviorStatus.Running; } if (far > 7.5f) { body.Drop(); return BehaviorStatus.Running; }
        body.Creep(above, 3.1f); return BehaviorStatus.Running;
    }
    private int _hold;
}
