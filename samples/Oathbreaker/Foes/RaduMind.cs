using System.Numerics;
using Mantis.Core;
using static System.MathF;
using static Mantis.Core.Behavior<MantisProject.Mind>;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// How Radu thinks. He decides on every attack half a second before he begins it and never changes his mind, so his shadow,
/// which acts first, always tells the truth (<see cref="Fighter.Omen"/>). The story decides when he may fight and when the sun rises.
/// </summary>
internal sealed class RaduMind(Post post, int seed) : Mind(post, seed)
{
    /// <summary>How many ticks before an attack he has made up his mind.</summary>
    public const int Lead = 28;
    /// <summary>The share of his health at which he stops being polite, and the one he keeps until the roof is open.</summary>
    public const float Smashes = .66f, Keeps = .30f;
    /// <summary>So long he fights for the roof, and so long he lets himself be hit without falling. Then he brings the hall down himself.</summary>
    private const int Patience = 60 * 70, Pride = 60 * 12;

    private static readonly Plan[] Courteous =
    [
        new("one cut", [Act.Light], 0, 2.9f, .8f), new("two cuts", [Act.Light, Act.Light], 0, 2.9f, 1.1f), new("the whole lesson", [Act.Light, Act.Light, Act.Light], 0, 2.9f, 1, 200), new("cut and wait", [Act.Light, Act.Light, Act.Heavy], 0, 2.9f, .7f, 300),
        new("late", [Act.Heavy], 0, 2.9f, .7f, 240), new("glide", [Act.SpecialA], 3.0f, 6.5f, 1.4f, 90), new("glide and answer", [Act.SpecialA, Act.Light], 3.0f, 6.5f, .8f, 260), new("leaf", [Act.SpecialB], 0, 2.8f, .8f), new("two leaves", [Act.SpecialB, Act.Light], 0, 2.8f, .8f, 160), new("leaves and point", [Act.SpecialB, Act.Light, Act.Light], 0, 2.8f, .6f, 300),
        new("rebuke", [Act.Bash], 0, 1.5f, 1.6f, 150), new("rebuke and answer", [Act.Bash, Act.Light], 0, 1.5f, 1, 260),
    ], Furious =
    [
        new("storm", [Act.Light], 0, 3.0f, .7f), new("two storms", [Act.Light, Act.Light], 0, 3.0f, 1.1f), new("three storms", [Act.Light, Act.Light, Act.Light], 0, 3.0f, .8f, 240), new("storm and gale", [Act.Light, Act.Heavy], 0, 3.0f, .8f, 200),
        new("ruin", [Act.Heavy], 0, 3.0f, .9f, 200) { Holds = [0, 14, 30] }, new("gale", [Act.SpecialB], 0, 2.9f, .7f, 160), new("gale and ruin", [Act.SpecialB, Act.Heavy], 0, 2.9f, .5f, 400), new("wings", [Act.SpecialA], 3.4f, 9, 1.5f, 240), new("rush", [Act.SpecialC], 3.6f, 10, 1.3f, 260), new("rebuke", [Act.Bash], 0, 1.4f, 1.2f, 200),
    ], Desperate =
    [
        new("flare", [Act.Light, Act.Light], 0, 2.9f, .8f), new("three flares", [Act.Light, Act.Light, Act.Light], 0, 2.9f, 1.2f), new("four flares", [Act.Light, Act.Light, Act.Light, Act.Light], 0, 2.9f, .9f, 200), new("flares and point", [Act.Light, Act.Light, Act.Light, Act.Heavy], 0, 2.9f, .6f, 260),
        new("late", [Act.Heavy], 0, 2.9f, .6f, 220), new("plunge", [Act.SpecialA], 2.8f, 7, 1.6f), new("plunge and flares", [Act.SpecialA, Act.Light, Act.Light], 2.8f, 7, 1.1f, 200),
    ];
    protected override Plan[] Plans => Self.Kind == Radu.Duel ? Courteous : Self.Kind == Radu.Fury ? Furious : Desperate;
    protected override int Reaction => Self.Kind == Radu.Duel ? 11 : 13;

    // The pillar that he means to cut down, and since when he has been on his way there.
    private int _pillar = -1, _walks; private Ruin? _hall; private readonly int[] _barred = new int[10]; private bool _turnabout;
    private (Plan What, int At)? _next; private int _patience = 70, _cover, _since, _held, _last = -1, _bowed = -1; private float _nerve = 1; private Vector3 _shade; private bool _lit;

    protected override BehaviorNode<Mind> Fight() => Selector("fights",
        Sequence("greeting", Condition("has not bowed", m => ((RaduMind)m).Bows()), Action("bows", _ => BehaviorStatus.Running)),
        Sequence("change", Condition("is no longer polite", m => ((RaduMind)m).Changes()), Action("changes", _ => BehaviorStatus.Running)),
        Sequence("attack", Condition("is striking", m => ((RaduMind)m).Striking), Action("strikes", m => ((RaduMind)m).Carry())),
        Sequence("omen", Condition("has decided", m => ((RaduMind)m)._next != null), Action("lets his shadow go first", m => ((RaduMind)m).Await())),
        Sequence("cover", Condition("sees a blow coming", m => ((RaduMind)m).Covers()), Action("covers", m => ((RaduMind)m).Hold())),
        Sequence("ruin", Condition("wants a pillar", m => ((RaduMind)m)._pillar >= 0), Action("goes behind it", m => ((RaduMind)m).Approach())),
        Sequence("crossing", Condition("finds no way", m => ((RaduMind)m).Shut()), Action("flies", m => ((RaduMind)m).Fly())),
        Sequence("answer", Condition("sees a mistake", m => ((RaduMind)m).Careless && m.Distance < 6.5f), Action("decides at once", m => ((RaduMind)m).Decide())),
        Sequence("attack soon", Condition("is ready", m => --((RaduMind)m)._patience <= 0), Action("decides", m => ((RaduMind)m).Decide())),
        Action("measures", m => ((RaduMind)m).Measures()));

    protected override void Begin() { _patience = 80; Self.Floor = Self.HealthMost * Keeps; }

    // It is his own hall. Nobody hides from him there.
    protected override int Remembers => int.MaxValue;
    private bool Free => Self.Doing == MantisProject.Doing.Free;

    private bool Bows()
    {
        Self.Ready = true; if (_bowed < 0) { _bowed = World.Tick; } if (_bowed == 0) return false;
        if (Self.Motion?.Name == "bow") { if (Distance < 2.6f || Self.At > Self.Motion.Length - 4) { _bowed = 0; return Distance >= 2.6f; } return true; }
        if (World.Tick - _bowed > 30) { _bowed = 0; return false; } Will = Will with { Act = Act.Taunt, Face = Hero.Middle }; return true;
    }

    // The three parts of the fight.
    private bool Changes()
    {
        var facts = World.Facts;
        if (Self.Kind == Radu.Duel && !facts.Contains("radu-burns"))
        {
            if (Self.Health > Self.HealthMost * Smashes || Self.Doing is not (MantisProject.Doing.Free or MantisProject.Doing.Reeling)) return false;
            facts.Add("radu-smashes"); Forget(); GiveUp(); Self.Change(Radu.Fury); Self.Start(Radu.Unveil); _since = World.Tick; _patience = 0; return true;
        }
        if (Self.Kind != Radu.Burning && facts.Contains("radu-burns")) { Forget(); GiveUp(); Self.Change(Radu.Burning); Self.Floor = 0; Self.Health = Min(Self.Health, Self.HealthMost * (Keeps + .04f)); _patience = 40; return false; }
        if (Self.Kind == Radu.Fury)
        {
            _hall ??= World.Level.Places.OfType<Inside>().FirstOrDefault()?.Ruin; _held = Self.Health <= Self.Floor + 1 ? _held + 1 : 0;
            // Without a hall there is no morning to wait for.
            if (_hall == null && World.Tick - _since > Patience) Self.Floor = 0;
            if (_hall?.Fallen < Ruin.Enough && _last < 0 && Free && (_held > Pride || World.Tick - _since > Patience)) { Forget(); GiveUp(); Self.Start(Radu.Unveil); _last = World.Tick; }
            if (_last >= 0) Breaks(); if (Self.Motion == Radu.Unveil) return Self.At < Radu.Unveil.Next;
        }
        return false;
    }

    // He opens his wings a second time, and what still carries the roof breaks, one pillar after the other. None of them falls toward the knight.
    private void Breaks()
    {
        int t = World.Tick - _last - 52; if (t < 0 || t % 38 != 0 || _hall!.Fallen >= Ruin.Enough) return; int next = -1; float best = 1e9f;
        for (int p = 0; p < 10; p++) { float far = Vector3.Distance(HallStones.Foot(p), Self.Feet); if (_hall.State(p) < 2 && far < best) (best, next) = (far, p); }
        var foot = HallStones.Foot(next); var away = Flat(foot - Hero.Feet); away = away.LengthSquared() > .04f ? Vector3.Normalize(away) : Vector3.UnitZ; _hall.Strike(World, foot + new Vector3(0, 2.4f, 0) - away * .7f, away, Ruin.Terrible + 1);
    }

    private void Forget() { _next = null; _pillar = -1; Self.Omen = null; }
    private Move? Meant(Act act) { if (Self.Doing == MantisProject.Doing.Moving && Self.Motion is { } now) foreach (var (a, name) in now.Then) if (a == act && Self.Kind.Moves.TryGetValue(name, out var then)) return then; return Self.Kind.Open(act, When.Stand); }

    private BehaviorStatus Decide()
    {
        if (!Free) return BehaviorStatus.Failure; if (Self.Kind == Radu.Fury && Chooses()) return Approach(); var plan = Pick(Distance, .3f); if (plan == null) { _patience = 6; return Distance > 3 ? Closer() : Measures(); }
        _next = (plan, World.Tick + Lead); Self.Omen = Meant(plan.Acts[0]) is { } move ? (move, World.Tick + Lead) : null; return Await();
    }

    // His shadow has begun. He comes to the right distance meanwhile.
    private BehaviorStatus Await()
    {
        var (plan, at) = _next!.Value;
        if (Self.Doing is MantisProject.Doing.Reeling or MantisProject.Doing.Broken or MantisProject.Doing.Caught or MantisProject.Doing.Down or MantisProject.Doing.Falling) { Forget(); _patience = 20; return BehaviorStatus.Success; }
        if (World.Tick >= at) { _next = null; Strike(plan); Self.Omen = null; return Carry(); }
        if (_pillar >= 0) { var foot = HallStones.Foot(_pillar); var off = Flat(Self.Feet - foot); Will = Will with { Face = foot + Vector3.UnitY * 1.5f, Move = off.Length() > Stands + .12f ? -new Vector2(off.X, off.Z) / off.Length() * .5f : default, Pace = Pace.Walk }; return BehaviorStatus.Running; }
        float want = Math.Clamp(Distance, plan.Near + .4f, Max(plan.Near + .5f, plan.Far - .5f)); if (Distance > want + .1f) return Closer(); Circle(want - .3f, want + .4f, Pace.Walk, .6f); return BehaviorStatus.Running;
    }
    // Rubble lies between the two, or the knight stands on a stone that nobody can walk up to. Then he flies.
    private int _shut, _looked; private static readonly Plan Over = new("over the rubble", [Act.SpecialA], 0, 99);
    private bool Shut()
    {
        if (Self.Kind == Radu.Duel || Distance < 1.3f || Pack.Straight(Self.Feet, Hero.Feet)) { _shut = 0; return false; }
        if (!Free) return false; if (World.Tick - _looked >= 15) { _looked = World.Tick; _shut = Pack.Reaches(Self.Feet, Hero.Feet) ? 0 : _shut + 1; }
        // Someone close by whom he sees, as one with his back to a wall, can mostly be struck from here.
        return _shut > (Clear ? 12 : 2);
    }
    private BehaviorStatus Fly() { _shut = 0; _next = (Self.Kind == Radu.Fury ? Over : Over with { Acts = [Act.SpecialC] }, World.Tick + Lead); Self.Omen = (Radu.Wings, World.Tick + Lead); return Await(); }

    private BehaviorStatus Closer()
    {
        if (Clear) Will = Will with { Move = new Vector2(ToHero.X, ToHero.Z), Pace = Pace.Run, Face = Hero.Middle }; else Go(Hero.Feet, Pace.Run, true); return BehaviorStatus.Running;
    }

    private BehaviorStatus Carry()
    {
        bool goes = Follow(); if (_pillar >= 0) Will = Will with { Face = HallStones.Foot(_pillar) + Vector3.UnitY * 1.5f }; if (!goes) { Self.Omen = null; _pillar = -1; Rest(); return BehaviorStatus.Success; }
        // What comes after this blow is decided too.
        if (Self.Doing == MantisProject.Doing.Moving && Self.Motion is { } now && Coming is { } act && now.Next - Self.At <= Lead && Meant(act) is { } move) Self.Omen = (move, World.Tick + Math.Max(1, (int)(now.Next - Self.At))); else if (Self.Motion != null) Self.Omen = null;
        return BehaviorStatus.Running;
    }
    private void Rest() { _nerve = 1; _patience = Self.Kind == Radu.Duel ? Luck.Next(50, 120) : Self.Kind == Radu.Fury ? Luck.Next(30, 80) : Luck.Next(14, 50); }

    // ------------------------------------------------------------------ the pillars

    /// <summary>How far from the middle of a pillar he stands when he cuts it down.</summary>
    private const float Stands = 2.05f;
    private static readonly Plan Fell = new("fells a pillar", [Act.Heavy], 0, 9, 1);
    private Vector3 Behind(int pillar) { var foot = HallStones.Foot(pillar); var from = Flat(foot - Hero.Feet); from = from.LengthSquared() > .04f ? Vector3.Normalize(from) : Vector3.UnitX; return foot + from * Stands; }

    // Every second time he does not go for the knight, but for the pillar next to him, so that it falls on him.
    private bool Chooses()
    {
        _hall ??= World.Level.Places.OfType<Inside>().FirstOrDefault()?.Ruin; if (_hall == null || _hall.Fallen >= Ruin.Enough) return false; bool done = Self.Health <= Self.Floor + 1; if (_turnabout && !done || Luck.NextSingle() > (done ? .85f : .7f)) { _turnabout = false; return false; }
        // Fallen stones may lie before the nearest one, so he looks at a few.
        for (int look = 0, no = 0; look < 3; look++)
        {
            Nearest(no); if (_pillar < 0 || Pack.Reaches(Self.Feet, Behind(_pillar))) break; no |= 1 << _pillar; _pillar = -1;
        }
        _walks = 0; _turnabout = _pillar >= 0; return _turnabout;
    }
    private void Nearest(int except)
    {
        float best = 1e9f; for (int p = 0; p < 10; p++)
        {
            if (_hall!.State(p) == 2 || World.Tick < _barred[p] || (except & 1 << p) != 0) continue; var foot = HallStones.Foot(p); var spot = Behind(p); if (Abs(spot.X) > HallHalf - .9f || spot.Z < HallNorth + 1) continue;
            float far = Vector3.Distance(spot, Self.Feet) + 1.5f * Max(0, Vector3.Distance(foot, Hero.Feet) - 3.5f); if (far < best) (best, _pillar) = (far, p);
        }
    }
    private BehaviorStatus Approach()
    {
        if (!Free || _hall!.State(_pillar) == 2 || ++_walks > 150) { if (_walks > 150) _barred[_pillar] = World.Tick + 60 * 12; _pillar = -1; _patience = 1; return BehaviorStatus.Failure; }
        var foot = HallStones.Foot(_pillar); var spot = Behind(_pillar); var off = Flat(Self.Feet - foot); bool there = off.Length() < Stands + .45f && (Vector3.Distance(Flat(spot - Self.Feet), default) < 1.2f || _walks > 80);
        if (!there)
        {
            Go(spot, Pace.Sprint); var way = Flat(spot - Self.Feet); float far = way.Length();
            // He does not let himself be cut down on the way.
            if (_walks == 1 && Distance < 2.8f && far > 2.6f && Pack.Straight(Self.Feet, Self.Feet + way / far * 2.5f)) Will = Will with { Act = Act.Dodge, Face = Hero.Middle }; return BehaviorStatus.Running;
        }
        _next = (Fell, World.Tick + Lead); Self.Omen = (Radu.Ruin, World.Tick + Lead); return Await();
    }

    // He slips aside, or lets the blow slide off the flat of his blade.
    private Move? _judged; private float _judgedAt;
    private bool Covers()
    {
        if (_cover > 0) { _cover--; return true; } var then = Seen(Reaction); if (!Threatened(3.1f)) { _judged = null; return false; } if (_judged == then.Motion && then.At > _judgedAt) { _judgedAt = then.At; return false; }
        (_judged, _judgedAt) = (then.Motion, then.At); float trusts = Self.Kind == Radu.Duel ? .70f : Self.Kind == Radu.Fury ? .16f : .45f; if (!Free || Luck.NextSingle() > trusts * _nerve) return false; _nerve *= .74f;
        if (!Self.Kind.CanGuard || Luck.NextSingle() < .55f)
        {
            var to = ToHero; Side = -Side; var way = new Vector3(to.Z, 0, -to.X) * Side - to * .35f; if (!Pack.Straight(Self.Feet, Self.Feet + way * 2.4f)) way = -to; Will = new(new Vector2(way.X, way.Z), Pace.Run, Hero.Middle, Act.Dodge); _patience = Math.Min(_patience, 10); return false;
        }
        _cover = 24 + Luck.Next(16); return true;
    }
    private BehaviorStatus Hold() { Will = new(default, Pace.Walk, Hero.Middle, Guard: true); if (_cover == 1) _patience = Math.Min(_patience, 4); return BehaviorStatus.Running; }

    private BehaviorStatus Measures()
    {
        if (Will.Act == Act.Dodge) return BehaviorStatus.Running; if (Luck.Next(260) == 0) Side = -Side;
        if (Self.Kind == Radu.Burning && Shaded()) return BehaviorStatus.Running;
        float near = Self.Kind == Radu.Duel ? 2.9f : 3.2f; Circle(near, near + 1.0f, Distance > 5.5f ? Pace.Run : Pace.Walk, Self.Kind == Radu.Duel ? .75f : .9f); return BehaviorStatus.Running;
    }

    // The light hurts. Between two attacks he looks for the shadow of a pillar.
    private bool Shaded()
    {
        if (World.Tick % 12 == 0)
        {
            var head = Vector3.UnitY * 1.9f; _lit = World.Dawn.Touches(World.Level, Self.Feet + head); if (_lit) { if (Self.Health > Self.HealthMost * .06f) Self.Health -= .6f; float best = 99; _shade = default; for (int i = 0; i < 24; i++) { var at = Self.Feet + Turn.Heading(i * Tau / 12) * (i < 12 ? 2 : 4); float far = Vector3.Distance(at, Self.Feet) + .4f * Vector3.Distance(at, Hero.Feet); if (far < best && !World.Dawn.Touches(World.Level, at + head) && Pack.Straight(Self.Feet, at)) (best, _shade) = (far, at); } }
        }
        if (!_lit || _shade == default) return false; Go(_shade, Pace.Run, true); return true;
    }
}
