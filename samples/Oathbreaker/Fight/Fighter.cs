using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>What a body is busy with.</summary>
internal enum Doing : byte
{
    /// <summary>Standing, walking or guarding, and ready for anything.</summary>
    Free,
    /// <summary>Performing <see cref="Fighter.Motion"/>.</summary>
    Moving,
    /// <summary>Thrown out of balance by a blow.</summary>
    Reeling,
    /// <summary>Its stance is gone and it lies open to a riposte.</summary>
    Broken,
    /// <summary>In the hands of somebody else, see <see cref="Pair"/>.</summary>
    Caught,
    Falling,
    /// <summary>On its way up a wall, see <see cref="MantisProject.Climb"/>.</summary>
    Climbing,
    /// <summary>Thrown to the ground. It gets up by itself.</summary>
    Down,
    /// <summary>Beaten but not dead, because <see cref="Fighter.Kneels"/> was set.</summary>
    Kneeling,
    Dead
}

/// <summary>How a blow ended for the one who struck it.</summary>
internal enum Outcome : byte { Missed, Hit, Blocked, Parried }

/// <summary>
/// A body that walks, strikes, guards and falls. The player and the vampires all are this. A mind or a player only ever hands
/// it an <see cref="Intent"/>, and it decides what the moment allows.
/// </summary>
internal sealed class Fighter
{
    private readonly Feet _soles;
    private readonly Bone[] _bones, _before;
    private readonly JointPose[] _world = new JointPose[Rig.Count], _worldBefore = new JointPose[Rig.Count];
    private readonly Vector3[] _last = new Vector3[7];
    private Pose _shown, _shownBefore; private Bridge _bridge; private bool _bridging; private float _bridgeFor = 3;
    private Spring _hips = new(3.4f, .55f), _lean = new(2.9f, .45f), _arm = new(4.5f, .5f), _shield = new(5, .5f);
    private Vector3 _root, _velocity; private float _calm = 1, _dash, _guardWeight, _seconds, _aimHeight;
    private const int Soon = 16, Waits = 40; private Act _wanted; private int _wantedFor; private float _warp = 1, _extra; private (float From, float Till) _span; private Vector3 _travelled; private int _ordered;
    private readonly HashSet<(Fighter, int)> _struck = []; private int _charged, _stopFor, _windedFor, _guardUp, _guardDown = 99, _scrape; private float _stopRate, _backward;
    private float _course, _bound; private Reel _reel; private Fall? _fall; private Vector3 _hitAt; private Fighter? _partner; private Pair? _pair; private int _shaken; private float _firm;
    private Climb? _climb; private Vector3 _slack; private float _sink, _sinks; private float _packed; private int _packedFor; private Quaternion _palm = Quaternion.Identity;

    public Fighter(string id, Vector3 feet, float yaw, Kind? kind = null)
    {
        Id = id; Kind = kind ?? Swordsman.Kind; (_bones, _before) = ([.. Kind.Bind], [.. Kind.Bind]); Motor = new(feet, Kind.Bulk); _soles = new(Kind); (Health, Stamina, Stance, Flasks) = (Kind.Health, Kind.Stamina, Kind.Stance, Kind.Flasks);
        Place(feet, yaw);
    }

    public string Id { get; }
    public Kind Kind { get; private set; }
    /// <summary>Fight in another manner from now on, with other moves and stances. The size, the health and the bones must be the same.</summary>
    public void Change(Kind kind) { Kind = kind; _soles.Change(kind); Bridged(9); }
    public IMind? Mind { get; init; }
    public CharacterMotor Motor { get; private set; }
    public Vector3 Feet => Motor.Feet;
    public Vector3 Before { get; private set; }
    public float Yaw { get; private set; }
    public float YawBefore { get; private set; }
    public Vector3 Heading => Turn.Heading(Yaw);
    /// <summary>The middle of the chest, to look at or aim for.</summary>
    public Vector3 Middle => _world[Rig.Chest].Position;

    public float Health { get; set; }
    public float HealthMost => Kind.Health;
    /// <summary>The share of every blow that gets through to the body.</summary>
    public float Mail { get; set; } = 1;
    private void Lose(float damage) => Health = Max(Health - damage * Mail * Kind.Mail, Min(Health, Floor));
    public float Stamina { get; private set; }
    public float StaminaMost => Kind.Stamina;
    /// <summary>The balance that is left. At nothing the body breaks open.</summary>
    public float Stance { get; private set; }
    public float StanceMost => Kind.Stance;
    public int Flasks { get; set; }
    public int FlasksMost => Kind.Flasks;
    public bool Alive => Doing is not (Doing.Dead or Doing.Kneeling);

    public Doing Doing { get; private set; }
    /// <summary>The other one of a riposte or a bite, or null.</summary>
    public Fighter? Partner => _partner;
    /// <summary>The climb it is in, or null.</summary>
    public Climb? Climb => _climb;
    /// <summary>The ticks since <see cref="Doing"/> last changed.</summary>
    public int Since { get; private set; }
    /// <summary>How far the body has burnt to ash: 0 for whole, black and glowing up to a third, then full of holes, and at 1 nothing is left.</summary>
    public float Ash { get; set; }
    /// <summary>What it performs, and how far it is. <see cref="Kind.Film"/> gives the pose for any tick, also one that is still to come.</summary>
    public Move? Motion { get; private set; }
    public float At { get; private set; }
    /// <summary>The way in which a dodge is going, or zero. Brittle wood gives way to it.</summary>
    public Vector3 Rolls => Doing == Doing.Moving && Motion is { Steered: true } dodge && At >= 1 && At <= dodge.Safe.To ? Turn.Heading(_bound) : default;
    public bool Guarding => _guardUp > 0;
    /// <summary>A guard raised this recently parries.</summary>
    public bool Parrying => _guardUp > 0 && _guardUp <= (_guardDown < 24 ? Kind.ParryFor / 3 : Kind.ParryFor);
    /// <summary>A light blow from the front now starts a riposte.</summary>
    public bool Open => Doing == Doing.Broken && _partner == null;
    /// <summary>Whom it fights: the foe it is locked on, or the one it last aimed at.</summary>
    public Fighter? Target { get; set; }

    /// <summary>Nothing touches it, as in a cutscene.</summary>
    public bool Untouchable { get; set; }
    /// <summary>It goes to its knees instead of dying and stays there. The story ends it with <see cref="Die"/>.</summary>
    public bool Kneels { get; set; }
    /// <summary>Blows cannot take more health than this leaves, while the story still needs the body.</summary>
    public float Floor { get; set; }
    /// <summary>Weapons stay ready even when no foe is near.</summary>
    public bool Ready { get; set; }
    public Acting? Acting { get; set; }
    /// <summary>What a mind has decided to do next and the world's tick at which it will start, for a shadow that moves first. Null when nothing is decided.</summary>
    public (Move Move, int Tick)? Omen { get; set; }

    /// <summary>
    /// Draw the body as it is at any tick of a move that would begin here, without touching what happens. Bones are the same
    /// local transforms as <see cref="Bones"/>, and they go with the returned placement.
    /// </summary>
    public Matrix4x4 Foresee(Move move, float tick, Span<Bone> bones)
    {
        var film = Kind.Film(move); tick = Math.Clamp(tick, 0, move.Length); Span<Sole> soles = [_soles.Sole(0, _root, Yaw), _soles.Sole(1, _root, Yaw)];
        // Soles stay where they stood while the body travels, until a step moves them.
        var gone = film.Travel(tick); var at = 0f;
        for (int i = 0; i < 2; i++) soles[i] = soles[i] with { At = soles[i].At - gone with { Y = 0 } };
        foreach (var s in move.Steps)
        {
            if (s.Lift > tick) continue; at = Math.Clamp((tick - s.Lift) / (s.Land - s.Lift), 0, 1); var after = film.Travel(s.Land) - gone; var land = new Sole(new Vector3(s.Left, 0, s.Forward) + after with { Y = 0 }, s.Yaw * PI / 180, 0);
            var sole = Sole.Lerp(soles[(int)s.Foot], land, Turn.Smooth(at)); soles[(int)s.Foot] = sole with { At = sole.At + Vector3.UnitY * (s.Height * Sin(PI * at)) };
        }
        Kind.Solve(film.At(tick), soles[0], soles[1], bones);
        return Rig.Placement(_root + Vector3.Transform(gone * Kind.Scale, Turn.Yaw(Yaw)), Yaw, Kind.Scale);
    }

    // ------------------------------------------------------------------ what a picture needs

    public Matrix4x4 PlacementAt(float blend) => Rig.Placement(Vector3.Lerp(_rootBefore, _root, blend), YawBefore + Turn.Wrap(Yaw - YawBefore) * blend, Kind.Scale);
    private Vector3 _rootBefore;
    /// <summary>The local transforms after this tick and the one before, for <see cref="SkinPose.Blend(ReadOnlySpan{Bone}, ReadOnlySpan{Bone}, float)"/>.</summary>
    public ReadOnlySpan<Bone> Bones => _bones;
    /// <summary>How far the legs hold the hips back from where the pose wants them, for judging whether the steps of a move come in time.</summary>
    public Vector3 Strain => _last[2];
    public ReadOnlySpan<Bone> BonesBefore => _before;
    /// <summary>Where a bone is in the world after this tick, and where it was.</summary>
    public JointPose Joint(int bone) => _world[bone];
    public JointPose JointBefore(int bone) => _worldBefore[bone];
    public Pose Shown => _shown;
    public Feet Soles => _soles;

    // ------------------------------------------------------------------ orders from outside

    /// <summary>Stand at a mark at once, idle and whole in motion, with nothing left of the way there.</summary>
    public void Place(Vector3 feet, float yaw)
    {
        Motor = new(feet, Kind.Bulk); Before = _root = _rootBefore = feet; Yaw = YawBefore = yaw; _velocity = default; _soles.Reset(feet, yaw, null, !Ready);
        Motion = null; At = 0; Become(Alive ? Doing.Free : Doing); _bridge.Clear(); _bridging = false; _calm = Ready ? 0 : 1; _dash = _guardWeight = 0; (_guardUp, _wantedFor, _stopFor, _answers) = (0, 0, 0, 0); _reel = default; _fall = null; _climb = null; _slack = default; _sink = _sinks = 0; _packed = 0; _hips.Value = _hips.Speed = _lean.Value = _lean.Speed = _arm.Value = _arm.Speed = _shield.Value = _shield.Speed = default;
        _last.AsSpan().Clear(); _shown = _shownBefore = Carriage.Of(Kind, _soles, _calm, 0, 0, _seconds); Solve(null); _bones.CopyTo(_before, 0); _world.CopyTo(_worldBefore, 0);
    }

    /// <summary>Set the body somewhere in this tick, for a kind that moves itself on walls or ceilings.</summary>
    public void Carry(Vector3 feet, float yaw) { _velocity = (feet - Feet) * 60; Motor = new(feet, Kind.Bulk); Yaw = yaw; }

    /// <summary>Full health, stamina, stance and flasks, as after a rest at a brazier.</summary>
    public void Restore() { (Health, Stamina, Stance, Flasks) = (Kind.Health, Kind.Stamina, Kind.Stance, Kind.Flasks); if (Doing is not (Doing.Falling or Doing.Climbing)) { LetGo(); Become(Doing.Free); } Motion = null; _fall = null; }

    /// <summary>Begin a move now, whatever it costs and whatever the body was doing.</summary>
    public void Start(Move move) => Begin(move, 3);

    /// <summary>Throw the body out of balance from outside: a falling stone, a slammed door.</summary>
    public void Knock(World world, Heft heft, Vector3 push, Vector3 way, bool breaks = false) { Throw(world, heft, Vector3.Normalize(push), way, this); if (breaks) { Stance = 0; Become(Doing.Broken); } }

    public void Die(World world, Vector3 push = default, string? by = null)
    {
        if (Doing == Doing.Dead) return;
        if (Vector3.Distance(_hitAt, Middle) > 1.5f) _hitAt = Middle;
        Health = 0; Motion = null; _climb = null; LetGo(); Become(Doing.Dead); _guardUp = 0; Lay(push); world.Say("death", Middle, push, 1, Id, by);
    }

    // ------------------------------------------------------------------ one tick

    public void Step(World world, in Intent asked)
    {
        var will = Outside(world, asked);
        (Before, YawBefore, _rootBefore) = (Feet, Yaw, _root); _bones.CopyTo(_before, 0); _world.CopyTo(_worldBefore, 0); _shownBefore = _shown; Since++;
        float rate = 1; if (_stopFor > 0) { _stopFor--; rate = _stopRate; }
        _seconds += rate / 60; Regain();
        // What was asked for waits a moment. A blow asked for during another one waits until that one is done, but nobody strikes on out of a hit or a fresh guard.
        bool struck = Doing == Doing.Moving && Motion is { Cuts.Length: > 0 }, strikes = _wanted is Act.Light or Act.Heavy;
        if (will.Act != Act.None) (_wanted, _wantedFor) = (will.Act, struck && will.Act is Act.Light or Act.Heavy ? Waits : Soon); else if (_wantedFor > 0) _wantedFor--;
        if (strikes && will.Act == Act.None) _wantedFor = will.Guard && !_covers ? 0 : struck ? _wantedFor : Math.Min(_wantedFor, Soon);
        if (Kind.Drive != null && Doing is not (Doing.Caught or Doing.Dead) && Kind.Drive(this, world, will)) { _root = Feet; Finish(world, will, rate, carried: true); return; }

        if (_fall is { Risen: true }) _fall = null;
        if (Doing == Doing.Caught) Held(world);
        else if (Doing is Doing.Dead or Doing.Down) Lie(rate);
        else
        {
            if (Doing != Doing.Climbing) Decide(world, will);
            if (Doing == Doing.Climbing) { Climbs(world, will); Finish(world, will, rate, carried: true); return; }
            Vector3 go = Doing switch { Doing.Moving => Perform(world, will, rate), Doing.Reeling or Doing.Broken => Stagger(rate), Doing.Free or Doing.Falling => Walk(will), _ => _velocity * .8f };
            Travel(world, go, rate); if (Motor.Grounded) { if (Doing == Doing.Falling) Landed(world, will); else if (Plunges) Alighted(world); }
        }
        // Stairs lift the feet at once and the body smoothly.
        _slack = Turn.Damp(_slack, default, .05f, 1 / 60f); _root = Feet + _slack with { Y = 0 }; _root.Y = Abs(Feet.Y - _rootBefore.Y) > .6f ? Feet.Y : Turn.Damp(_rootBefore.Y, Feet.Y, Motor.Grounded ? .045f : .004f, 1 / 60f);
        // A landing goes on down into the knees with the speed of the fall and comes up again.
        if (_sinks != 0 || _sink != 0) { const float w = 15, dt = 1 / 60f; float c = _sinks + w * _sink, fade = Exp(-w * dt); _sink = (_sink + c * dt) * fade; _sinks = (_sinks - c * w * dt) * fade; if (Abs(_sink) + Abs(_sinks) * .05f < .001f) _sink = _sinks = 0; _root.Y = Feet.Y + _sink; }
        Finish(world, will, rate, carried: false);
    }

    private void Decide(World world, in Intent will)
    {
        bool grounded = Motor.Grounded || Since < 6 && Doing != Doing.Falling;
        // A step down is no fall.
        if (Doing == Doing.Free && !grounded && Motor.Velocity.Y < -1.5f && !world.Level.Ground(Feet, 0, .5f, out _)) { Bridged(6); Become(Doing.Falling); _guardUp = 0; }
        _fallSpeed = Motor.Velocity.Y;
        if (Doing == Doing.Falling && _fallSpeed < -6 && !Doomed && !world.Level.Ground(Feet, 0, 40, out _)) { Doomed = true; world.Say("plunge", Middle, -Vector3.UnitY, 1, Id); }
        if (Doomed && _fallSpeed < -24) { Die(world); return; }
        if (Doing == Doing.Broken && Since >= Kind.BrokenFor) { Stance = Kind.Stance; Free(6); }
        if (Doing == Doing.Reeling && _reel.Done) Free(4);
        // A guard may rise as soon as the body is its own again.
        // So may one in a swing that has not come forward yet: whoever sees a blow coming can take his own back.
        bool own = Doing == Doing.Free || Doing == Doing.Moving && Motion != null && (At >= Motion.Free || Regrets && will.Guard && !_covers); _covers = will.Guard;
        bool guard = will.Guard && own && Kind.CanGuard && grounded && !(will.Pace == Pace.Sprint && will.Move != default) && _windedFor == 0;
        if (guard)
        {
            if (Doing == Doing.Moving) Free(3);
            if (_guardUp++ == 0) world.Say("raise", Middle, Heading, .5f, Id);
        }
        else if (_guardUp > 0) { _guardUp = 0; _guardDown = 0; }
        else _guardDown++;
        if (will.Climb && will.Face == null && will.Move.LengthSquared() > .2f && Doing is Doing.Free or Doing.Falling && Wall(world, will)) return;
        if (will.Grows && Motion is { } small && Regrets && small == Kind.Open(Act.Light, When.Stand) && Kind.Open(Act.Heavy, When.Stand) is { } big && Stamina + small.Cost > 0) { Stamina += small.Cost; Begin(big, 4, At); return; }
        if (_wantedFor > 0 && Choose(world, will) is { } move) { _wantedFor = 0; Begin(move, 2.6f); Steer(move, will); if (move.Cuts is [{ From: >= 12 } first, ..]) world.Say("windup", _world[Rig.Sword].Position, Heading, first.Damage / 20, Id); }
        else if (Doing == Doing.Moving && Motion != null && At >= Motion.Free && will.Move.LengthSquared() > .04f) Free(5);
    }
    private float _fallSpeed;
    /// <summary>Falls where no ground is below anymore.</summary>
    public bool Doomed { get; private set; }

    private void Landed(World world, in Intent will)
    {
        float fall = Max(0, -_fallSpeed); Become(Doing.Free); _soles.Land(world, Feet); world.Say("land", Feet, -Vector3.UnitY, Math.Clamp(fall / 8, .2f, 2), Id); Bridged(4); _lean.Kick(new(0, Min(fall * .34f, 4), 0)); _sinks = -Min(fall, 18);
        // From more than two floors it hurts, and from more than one the knees need a moment.
        if (fall > 12) { Health -= (fall - 12) * 9; world.Say("hurt", Middle, Vector3.UnitY, (fall - 12) / 4, Id); if (Health <= 0) { Fell(world, default, null); return; } }
        if (fall > (will.Move.LengthSquared() > .2f ? 10.4f : 8.4f)) { _hips.Kick(Vector3.Transform(_velocity, Turn.Yaw(-Yaw)) * .30f); Begin(fall > 12 ? Climb.Landing : Climb.Alights, 3); return; }
    }

    // ------------------------------------------------------------------ a blow out of a fall

    /// <summary>On the way down with the sword raised, before the feet touch the ground.</summary>
    public bool Plunges => Doing == Doing.Moving && Motion is { Falls: > 0 } && !_alit;
    /// <summary>Whom a blow from above comes down on.</summary>
    public Fighter? Prey => Doing == Doing.Moving && Motion is { Falls: > 0 } ? _prey : null;
    private bool _alit; private float _deep, _owes; private Fighter? _prey;

    // Whom a blow out of the air can reach: the one asked for, or else whoever is nearest to where the body comes down.
    private Fighter? Below(World world)
    {
        Fighter? best = null; float least = 3.4f; var way = _velocity with { Y = 0 };
        foreach (var foe in world.Fighters)
        {
            float drop = Feet.Y - foe.Feet.Y; if (foe == this || !foe.Alive || !world.Hostile(this, foe) || foe.Untouchable || drop < 1) continue;
            float far = ((foe.Feet - Feet - way * Reaches(drop)) with { Y = 0 }).Length() - (foe == Target ? 1.5f : 0); if (far < least) (least, best) = (far, foe);
        }
        return best;
    }

    // Seconds until the body has fallen so far.
    private float Reaches(float drop) { float v = Max(0, -Motor.Velocity.Y); return (Sqrt(v * v + 36 * Max(0, drop)) - v) / 18; }

    // Steer through the air so that the blade comes down on the foe and the feet beside him.
    private Vector3 Plunge(in Intent will)
    {
        if (_prey is not { Alive: true } foe) return _velocity + new Vector3(will.Move.X, 0, will.Move.Y) * .04f;
        var to = (foe.Feet - Feet) with { Y = 0 }; float far = to.Length(); if (far > .1f) TurnTo(Atan2(to.X, to.Z), 12);
        var want = far > .01f ? to / far * Math.Clamp((far - .80f * foe.Kind.Scale) / Max(Reaches(Feet.Y - foe.Feet.Y), 1 / 30f), -2, 6) : default;
        var change = want - _velocity; return change.Length() > .6f ? _velocity + Vector3.Normalize(change) * .6f : want;
    }

    private void Alighted(World world)
    {
        float fall = Max(0, -_fallSpeed); _alit = true; if (At < Motion!.Falls + Move.Alights) { At = Motion.Falls + Move.Alights; Bridged(1.5f); }
        _soles.Stamp(Feet.Y); world.Say("land", Feet, -Vector3.UnitY, Math.Clamp(fall / 11, .4f, 1.3f), Id); _sinks = -Min(fall, 18) * .3f; _owes = _struck.Count > 0 ? 0 : Max(0, fall - 12) * 9; _velocity = default;
    }

    // ------------------------------------------------------------------ climbing

    // Who asks to climb from below a scaffold steps back into the open first, with the eyes on its edge.
    private Intent Outside(World world, in Intent will)
    {
        if (_underFor == 0 && will.Climb && will.Act == Act.Dodge && will.Face == null && Doing == Doing.Free && will.Move.LengthSquared() > .2f && Climb.Under(world.Level, Motor, Vector2.Normalize(will.Move))) (_under, _underFor) = (Vector2.Normalize(will.Move), 50);
        if (_underFor == 0) return will;
        if (Doing != Doing.Free || Vector2.Dot(will.Move, _under) < -.3f) { _underFor = 0; return will; }
        if (Climb.Find(world.Level, Motor, _under, .5f, Climb.Tallest, out var ledge) && ledge.Gap > .06f) { _underFor = 0; return will with { Act = Act.Dodge, Move = _under, Climb = true, Face = null }; }
        _underFor--; return new(-_under, Pace.Run, Middle + new Vector3(_under.X, .2f, _under.Y) * 3);
    }
    private Vector2 _under; private int _underFor;

    // Is there an edge ahead that the hands can reach?
    private bool Wall(World world, in Intent will)
    {
        var way = Vector2.Normalize(will.Move); bool falls = Doing == Doing.Falling, asked = _wantedFor > 0 && _wanted == Act.Dodge;
        if (!Climb.Find(world.Level, Motor, way, falls ? .12f : asked ? 1.9f : .10f, falls ? 1.92f : Climb.Tallest, out var ledge)) return false;
        _climb = falls ? Climb.Catch(ledge) : new(ledge, _soles.Speed); if (falls) _climb.Leave(this, _root); _wantedFor = 0; _guardUp = 0; Bridged(falls ? 4 : 2.6f); Motion = null; Become(Doing.Climbing); return true;
    }

    private void Climbs(World world, in Intent will)
    {
        var climb = _climb!; var part = climb.Now; climb.Step(world, this, will, _root);
        if (climb.Now != part && climb.Now is Climb.Part.Hang or Climb.Part.Over && part != Climb.Part.Hang && part != Climb.Part.Over) { Bridged(3.5f); if (climb.Now == Climb.Part.Hang) { _hips.Kick(new(0, -.7f, .5f)); _lean.Kick(new(0, -.8f, 0)); } } Yaw = Turn.Wrap(Yaw + Math.Clamp(Turn.Wrap(climb.Yaw - Yaw) * .30f, -.24f, .24f)); _velocity = Motor.Velocity with { Y = 0 };
        // The body follows its motor softly, which rounds off the corner over the edge.
        _root = Turn.Damp(_root, Feet, climb.Walks ? .012f : climb.Now == Climb.Part.Over ? .042f : .016f, 1 / 60f); _slack = _root - Feet;
        if (climb.Now is not (Climb.Part.Done or Climb.Part.Lost)) return;
        for (int i = 0; i < 2; i++) { var (at, yaw, heel) = climb.Foot(i); _soles.Put(i, at, yaw, heel); }
        bool stands = climb.Now == Climb.Part.Done; _climb = null; Bridged(stands ? 6 : 5); Become(stands ? Doing.Free : Doing.Falling); _fallSpeed = Motor.Velocity.Y; if (stands) _velocity = will.Move.LengthSquared() > .2f ? Turn.Heading(climb.Yaw) * climb.Leaves : default;
    }

    private Move? Choose(World world, in Intent will)
    {
        if (Doing == Doing.Falling && !Doomed && _wanted is Act.Light or Act.Heavy && Kind.Moves.TryGetValue("plunge", out var plunge) && !world.Level.Ground(Feet, 0, 1.4f, out _)) { _prey = Below(world); Target = _prey ?? Target; return plunge; }
        if (!Motor.Grounded && Since > 6) return null;
        // A light blow lets go early enough to slip away from the next one.
        bool slips = Doing == Doing.Reeling && _wanted == Act.Dodge && !_reel.Heavy && _reel.At >= 11;
        if (Doing is not (Doing.Free or Doing.Moving) && !slips) return null;
        if (_wanted == Act.Heal && Flasks <= 0) return null;
        Move? next;
        if (Doing == Doing.Moving && Motion is { } now)
        {
            bool dodge = _wanted == Act.Dodge;
            if (dodge && Regrets) next = Kind.Open(_wanted, When.Stand);
            // A blow is brought to its end before the next one. A dodge may leave it a little sooner.
            else if (At < (dodge ? Math.Min(now.Free, now.Cuts.Length > 0 ? now.Next - 4 : now.Next) : now.Next)) return null;
            else
            {
                string? name = null; foreach (var (act, move) in now.Then) if (act == _wanted) { name = move; break; }
                next = name != null && Kind.Moves.TryGetValue(name, out var follows) ? follows : Kind.Open(_wanted, now.Safe.To > 0 ? When.Dodge : When.Stand);
            }
        }
        else next = Kind.Open(_wanted, Situation(will));
        if (_wanted is Act.Light or Act.Heavy && Answers && Kind.Moves.TryGetValue("answer", out var answer)) { next = answer; _answers = 0; }
        if (_wanted == Act.Light && Riposte() is { } victim) { Seize(world, victim, Finishes(victim)); return null; }
        if (_wanted is Act.Light or Act.Heavy && Doing == Doing.Free && Unseen() is { } quarry) { Seize(world, Target!, quarry); return null; }
        if (next == null || next.Cost > 0 && Stamina <= 0) return null;
        return next;
    }

    // The blade still goes back, so nothing has been given away.
    private bool _covers;
    private bool Regrets => Motion is { Cuts.Length: > 0 } move && At < move.Yield;

    private When Situation(in Intent will) => _guardUp > 0 || will.Guard ? When.Guard : will.Pace == Pace.Sprint && _soles.Speed > Kind.Dashes ? When.Sprint : When.Stand;

    // Whoever would die of it is cut down. A lord who is to kneel is only run through.
    private Pair Finishes(Fighter victim) { var pair = Kind.Moves["riposte"].Pair!; return victim.Health <= pair.Damage && !victim.Kneels && Kind.Moves.TryGetValue("finish", out var last) ? last.Pair! : pair; }
    // How to kill a foe who knows nothing of him: in its sleep on the ground, or from behind.
    private Pair? Unseen()
    {
        if (Target is not { Unaware: true } foe || Abs(foe.Feet.Y - Feet.Y) > .5f) return null;
        var to = (foe.Feet - Feet) with { Y = 0 }; float far = to.Length(); if (far > 2.2f || far < .05f || Vector3.Dot(Heading, to) < .2f * far) return null;
        bool lies = foe.Asleep; if (!lies && Vector3.Dot(foe.Heading, to) < .3f * far) return null;
        return Kind.Moves.GetValueOrDefault(lies ? "stake" : "ambush")?.Pair;
    }
    /// <summary>It stands or sleeps and has not noticed anybody.</summary>
    public bool Unaware => Alive && Mind != null && Target == null && Doing == Doing.Free && !Kneels;
    /// <summary>It sleeps, curled up on the ground.</summary>
    public bool Asleep => Unaware && Joint(Rig.Hips).Position.Y - Feet.Y < .45f * Kind.Scale;
    private Fighter? Riposte() => Target is { Open: true } foe && Kind.Moves.TryGetValue("riposte", out var move) && move.Pair != null && Vector3.Distance(foe.Feet, Feet) < 2.3f && Vector3.Dot(Heading, Vector3.Normalize(foe.Feet - Feet)) > .3f ? foe : null;

    // A blow that grows out of a smaller one goes on from where that one is.
    private void Begin(Move move, float halfLife, float at = 0)
    {
        Bridged(halfLife); Motion = move; At = at; Become(Doing.Moving); _travelled = default; _ordered = 0; _struck.Clear(); _charged = 0; _backward = 0; _guardUp = 0; _warp = 1; _extra = 0; _course = 0; _entry = _velocity; _alit = false; _deep = Feet.Y; _owes = 0;
        Stamina = Max(-Kind.Stamina * .15f, Stamina - move.Cost); if (move.Cost > 0) _windedFor = Stamina <= 0 ? 60 : Math.Max(_windedFor, 0); _rest = move.Cost > 0 ? move.Length + 14 : _rest;
        if (move.Reach > 0 && Target is { Alive: true } foe && move.Cuts.Length > 0)
        {
            // Stretch or shorten the way so that the first cut lands at its best distance.
            var to = foe.Feet - Feet; int bites = move.Cuts[0].From + 1; float far = (to with { Y = 0 }).Length(), way = Kind.Film(move).Travel(bites).Z * Kind.Scale, want = far - move.Reach * (Kind.Scale + foe.Kind.Scale) / 2;
            if (way > .05f && far < move.Reach + way + 1.6f)
            {
                if (want < way) _warp = Max(.05f, want / way);
                else
                {
                    // What is missing comes in with the step before the cut, never faster than a leap.
                    var step = move.Steps.LastOrDefault(s => s.Land <= bites + 5, new Step(default, bites - 12, bites, 0, 0)); _span = (Max(0, Min(step.Lift - 3, bites - 11)), Max(step.Land, bites) + 1);
                    _extra = Min(Min(want - way, .8f), (_span.Till - _span.From) * Quick) / Kind.Scale;
                }
            }
        }
        if (at > 0) _travelled = Gone(Kind.Film(move), at);
    }
    private const float Quick = .055f;
    // How far a move has led forward at a tick, with what it was stretched or shortened by.
    private Vector3 Gone(Film film, float at) { var way = film.Travel(at); way.Z *= _warp; if (_extra > 0) way.Z += _extra * Turn.Smooth(_span.From, _span.Till, at); return way; }
    private int _rest;

    private void Steer(Move move, in Intent will)
    {
        _course = 0; if (!move.Steered) return;
        bool asked = will.Move.LengthSquared() > .04f; _course = asked ? Turn.Wrap(Atan2(will.Move.X, will.Move.Y) - Yaw) : PI; _bound = Turn.Wrap(Yaw + _course);
        // Throw the weight that way.
        var way = Turn.Heading(_course); _hips.Kick(way * .9f); _lean.Kick(new(0, way.Z * 2.4f, -way.X * 2.6f));
    }

    private void Free(float halfLife) { Bridged(halfLife); Motion = null; At = 0; Become(Doing.Free); }
    // A leap that ends does not go on lifting.
    private void Become(Doing next) { Doing = next; Since = 0; if (next != Doing.Dead) _dies = null; if (next != Doing.Moving) _up = null; }
    private void Bridged(float halfLife) { _bridging = true; _bridgeFor = halfLife; }

    private void Regain()
    {
        if (_rest > 0) _rest--; else Stamina = Min(Kind.Stamina, Stamina + Kind.StaminaBack / 60 * (_guardUp > 0 ? .45f : 1));
        if (_windedFor > 0) _windedFor--; if (_shaken > 0) _shaken--; if (_answers > 0) _answers--; if (_firm > 0) _firm--; if (_scrape > 0) _scrape--;
        if (Doing is not (Doing.Broken or Doing.Caught) && _calmFor > 90) Stance = Min(Kind.Stance, Stance + Kind.StanceBack / 60); _calmFor++;
    }
    private int _calmFor;

    // ------------------------------------------------------------------ walking

    private Vector3 Walk(in Intent will)
    {
        var facing = will.Face is { } point ? new Vector2(point.X - Feet.X, point.Z - Feet.Z) : will.Move; bool sprint = will.Pace == Pace.Sprint && _windedFor == 0 && will.Move != default;
        if (sprint) facing = will.Move;
        if (facing.LengthSquared() > .01f) TurnTo(Atan2(facing.X, facing.Y), Kind.Turning);
        if (Doomed) return _velocity * .955f;
        if (Doing == Doing.Falling) return _velocity + new Vector3(will.Move.X, 0, will.Move.Y) * .04f;
        float speed = sprint ? Kind.Sprint : will.Pace == Pace.Walk ? Kind.Walk : Kind.Stroll > 0 ? float.Lerp(Kind.Run, Kind.Stroll, _calm) : Kind.Run;
        var want = new Vector3(will.Move.X, 0, will.Move.Y);
        if (want != default)
        {
            // Slower to the side and slowest backward.
            float along = Vector3.Dot(Vector3.Normalize(want), Heading); speed *= sprint ? Math.Clamp(.4f + along * .6f, .35f, 1) : along > .5f ? 1 : float.Lerp(.72f, 1, Math.Clamp((along + 1) / 1.5f, 0, 1));
            if (_guardUp > 0) speed *= .55f;
        }
        // With no foe near, he has breath enough to run as far as he likes.
        if (sprint && _calm < .5f) { Stamina -= .16f; _rest = Math.Max(_rest, 20); if (Stamina <= 0) _windedFor = 70; }
        want *= speed * Kind.Scale; var change = want - _velocity; float most = (want == default ? Kind.Thrust.Down : Kind.Thrust.Up) * Kind.Scale / 60; if (sprint && _soles.Speed > Min(3.7f, Kind.Run * 1.5f)) most *= .55f;
        return change.Length() > most ? _velocity + Vector3.Normalize(change) * most : want;
    }

    /// <summary>Turn toward a heading by at most so many degrees, easing into it.</summary>
    private void TurnTo(float yaw, float degrees)
    {
        float off = Turn.Wrap(yaw - Yaw), most = degrees * PI / 180; Yaw = Turn.Wrap(Yaw + Math.Clamp(off * .34f, -most, most));
    }

    private void Travel(World world, Vector3 go, float rate)
    {
        // Bodies do not walk through each other.
        var own = go; var away = Vector3.Zero;
        foreach (var other in world.Fighters)
        {
            if (other == this || !other.Alive || other == _partner) continue;
            var apart = (Feet - other.Feet) with { Y = 0 }; float least = .45f * (Kind.Scale + other.Kind.Scale), far = apart.Length(); if (far >= least + 1 || Abs(Feet.Y - other.Feet.Y) > 1.7f) continue;
            // Whoever rushes at somebody slows down just before him and does not stop dead against him.
            var out_ = far > .01f ? apart / far : -Heading; float into = -Vector3.Dot(go, out_), most = Max(0, far - least) * 13 / Max(rate, .01f); if (into > most) own = go += out_ * (into - most); if (far < least) away += out_ * Min(2.4f, (least - far) * 9);
        }
        // The rocks have closed the road behind him. He turns before he stands against them, or the camera would have no room.
        if (world.Hero == this) { float most = Max(0, (Layout.RoadTurn - Feet.Z) * 60); own.Z = Min(own.Z, most); go.Z = Min(go.Z, most); away.Z = Min(away.Z, most); }
        var level = world.Level; _velocity = own; go += away;
        // The push of a blow slides out as soon as the blow lets go.
        if (_shove.LengthSquared() > 1e-5f) { var slide = _shove * (.16f * 60); _shove *= 1 - .16f * rate; go += world.Hero == this ? Brink(level, slide) : slide; }
        if (_up == null && (Doing == Doing.Moving || world.Hero == this && (Doing is Doing.Reeling or Doing.Broken || Doing == Doing.Free && _soles.Speed < Kind.Dashes && Target is { Alive: true } foe && Vector3.DistanceSquared(foe.Feet, Feet) < 30))) { go = Brink(level, go); if (go == default) _velocity = default; }
        if (_up is { } up)
        {
            // A leap follows its own height and not gravity.
            var center = Feet + Vector3.UnitY * Motor.HalfSize.Y; var velocity = go + Vector3.UnitY * up; Physics3D.Move(ref center, ref velocity, Motor.HalfSize, CollectionsMarshal.AsSpan(level.Solids));
            var feet = center - Vector3.UnitY * Motor.HalfSize.Y;
            if (up < 0 && level.Ground(feet, .5f, .02f, out var ground)) feet.Y = ground.Height;
            Motor = new(feet, Motor.HalfSize); Rise(level); return;
        }
        float haste = Doing == Doing.Falling ? 30 : Plunges ? 60 : 4000; PhysicsContact Walk(float x, float z) => Motor.Traverse(new(x * rate, z * rate), CollectionsMarshal.AsSpan(level.Solids), [], CollectionsMarshal.AsSpan(level.Ramps), stepHeight: .41f, acceleration: haste, gravity: 18);
        // A wall at the shoulder would keep him from climbing a step in front of him, so he then tries the longer half of his way alone.
        var from = Feet; if (Walk(go.X, go.Z).Blocked && Motor.Grounded && haste > 60 && Min(Abs(go.X), Abs(go.Z)) > .001f && (Feet - from).Length() < go.Length() * rate / 60 * .2f) { if (Abs(go.X) > Abs(go.Z)) Walk(go.X, 0); else Walk(0, go.Z); }
        Rise(level);
        // What a wall took away does not come back when the wall ends.
        var kept = Motor.Velocity; if (rate > .9f && new Vector2(kept.X, kept.Z).LengthSquared() < go.LengthSquared() * .8f) _velocity = kept with { Y = 0 };
    }
    private float? _up;

    // Stairs are planes without thickness, and whoever comes below one would fall through.
    private void Rise(Level level) { if (!Motor.Grounded && level.Ground(Feet, .5f, 0, out var ground) && ground.Height > Feet.Y + .0005f) Motor = new(Feet with { Y = ground.Height }, Motor.HalfSize); }

    // A blow, a dodge or a shove of the player ends at the brink of a deep drop, and nobody backs over a deadly one with his eyes on a foe.
    // Otherwise a step of one's own leads over it.
    private Vector3 Brink(Level level, Vector3 go)
    {
        if (!Motor.Grounded || go.LengthSquared() < .01f) return go;
        float deep = Doing == Doing.Free || Motion is { Steered: true } ? 4.2f : 1.3f; bool Holds(Vector3 way) => level.Ground(Feet + way / 60 + Vector3.Normalize(way) * .16f, .5f, deep, out _);
        if (Holds(go)) return go;
        // Along the edge it goes on.
        Vector3 x = go with { Z = 0 }, z = go with { X = 0 }; bool a = Abs(go.X) > .01f && Holds(x), b = Abs(go.Z) > .01f && Holds(z);
        return a && (!b || Abs(go.X) > Abs(go.Z)) ? x : b ? z : default;
    }

    // ------------------------------------------------------------------ moves

    private Vector3 Perform(World world, in Intent will, float rate)
    {
        var move = Motion!; var film = Kind.Film(move); _up = null;
        if (_backward > 0)
        {
            // Steel stopped the blade. It springs back along its own path.
            _backward -= rate; At = Max(0, At - .55f * rate); if (_backward <= 0) { Free(4.5f); _windedFor = Math.Max(_windedFor, 6); }
            return -Heading * .5f;
        }
        float was = At; bool waits = move.Charge.Most > 0 && will.Hold && At >= move.Charge.At && At < move.Charge.At + 1 && _charged < move.Charge.Most;
        if (waits) { if (_charged++ == move.Charge.Most / 2) world.Say("charge", _world[Rig.Sword].Position, default, 1, Id); }
        else At += rate;
        if (Plunges && At > move.Falls) At = !world.Level.Ground(Feet, 0, Max(1, -Motor.Velocity.Y) * Move.Alights / 60 + .1f, out _) ? move.Falls : Min(At, move.Falls + Move.Alights);
        if (_owes > 0 && At > move.Cuts[^1].To + 1) { world.Say("hurt", Middle, Vector3.UnitY, _owes / 36, Id); Health -= _owes; _owes = 0; if (Health <= 0) { Fell(world, default, null); return default; } }
        // A blade that finds nobody strikes the stones.
        if (move.Falls > 0 && _struck.Count == 0 && was < move.Falls + 8 && At >= move.Falls + 8) { var sword = _world[Rig.Sword]; world.Say("clang", (sword.Position + Vector3.Transform(Kind.Weapon.To * Kind.Scale, sword.Rotation)) with { Y = Feet.Y + .02f }, Vector3.UnitY, 1, Id); }
        if (move.Digs > 0 && was < move.Digs && At >= move.Digs)
        {
            var sword = _world[Rig.Sword]; var tip = sword.Position + Vector3.Transform(Kind.Weapon.To * Kind.Scale, sword.Rotation);
            if (world.Level.Ground(tip with { Y = Feet.Y }, .5f, .5f, out var stone)) world.Say("thud", tip with { Y = stone.Height + .02f }, Vector3.UnitY, move.Cuts[^1].Damage * Power / (world.Hero == this ? 56 : 40), Id);
        }
        for (int i = 0; i < move.Notes.Length; i++) { var note = move.Notes[i]; if (note.At > was && note.At <= At || note.At == 0 && was == 0 && rate > 0 && At > 0) world.Say(note.Cue, _world[note.Bone].Position, Heading, note.Strength, Id); }
        foreach (var cut in move.Cuts)
        {
            int swing = cut.From - 2; if (was < swing && At >= swing && (cut.With == null || cut.With.Stuff == Stuff.Claw)) world.Say("swing", _world[Rig.Sword].Position, Heading, cut.Damage / (world.Hero == this ? 28 : 20), Id);
        }
        if (At < move.Aim && will.Face is { } point) TurnTo(Atan2(point.X - Feet.X, point.Z - Feet.Z), move.Turn);
        else if (At < move.Aim && will.Move.LengthSquared() > .1f && will.Face == null)
        {
            // A dodge keeps the way it began with, whichever way the body still turns.
            TurnTo(move.Steered && At < move.Next ? _bound : Atan2(will.Move.X, will.Move.Y), move.Turn); if (move.Steered) _course = Turn.Wrap(_bound - Yaw);
        }
        if (move.Sip.At > 0 && was < move.Sip.At && At >= move.Sip.At && Flasks > 0) { Flasks--; Health = Min(Kind.Health, Health + Kind.Health * move.Sip.Share); world.Say("heal", Middle, default, 1, Id); }
        if (Plunges) return Plunge(will);
        if (move.Walks > 0 && At < move.Length)
        {
            var change = new Vector3(will.Move.X, 0, will.Move.Y) * (move.Walks * Kind.Scale) - _velocity; float most = 18 * Kind.Scale / 60;
            return change.Length() > most ? _velocity + Vector3.Normalize(change) * most : _velocity + change;
        }
        if (Beside is { } spot)
        {
            for (; _ordered < move.Steps.Length && move.Steps[_ordered].Lift <= At; _ordered++) { var s = move.Steps[_ordered]; var (to, yaw) = Landing(film, s); _soles.Order((int)s.Foot, s.Land - s.Lift, to, yaw, s.Height); }
            for (int i = 0; i < _ordered; i++) if (move.Steps[i].Land > At) { var s = move.Steps[i]; var (to, yaw) = Landing(film, s); _soles.Aim((int)s.Foot, to, yaw); }
            TurnTo(spot.Yaw, 12); return (spot.At - Feet) with { Y = 0 } * (Turn.Smooth(At / 16) * 20);
        }
        var travel = Gone(film, At); var ahead = travel - _travelled; _travelled = travel;
        if (move.Way.Any(w => w.Up > 0) && travel.Y + Abs(ahead.Y) > .001f) _up = ahead.Y * 60 * Kind.Scale;
        // The steps of the move, in the order of their lift.
        while (_ordered < move.Steps.Length && move.Steps[_ordered].Lift <= At) { var s = move.Steps[_ordered++]; var (to, yaw) = Landing(film, s); _soles.Order((int)s.Foot, s.Land - s.Lift, to, yaw, s.Height); }
        for (int i = 0; i < _ordered; i++) if (move.Steps[i].Land > At) { var s = move.Steps[i]; var (to, yaw) = Landing(film, s); _soles.Aim((int)s.Foot, to, yaw); }
        if (At >= move.Length) { Free(move.Length > 20 ? 7 : 4); return default; }
        var go = Vector3.Transform(ahead with { Y = 0 }, Turn.Yaw(Yaw + _course)) * (60 * Kind.Scale / Max(rate, .01f)); if (At > Glide) return go;
        // The speed of the run goes over into the move. Of a dodge it keeps only what already went that way.
        float left = 1 - At / Glide; if (!move.Steered) return go + (_entry - go) * (left * left); var way = Turn.Heading(_bound); return go + way * Max(0, Vector3.Dot(_entry - go, way) * left);
    }

    // The place from which he reaches somebody who lies on the ground.
    private (Vector3 At, float Yaw)? Beside
    {
        get
        {
            if (_pair is not { Lies: true } pair || _partner is not { } down || Doing != Doing.Moving || At > 20) return null;
            var to = (down.Feet - Feet) with { Y = 0 }; to = to.LengthSquared() > .01f ? Vector3.Normalize(to) : Heading; return ((down.Feet - to * pair.Distance) with { Y = Feet.Y }, Atan2(to.X, to.Z));
        }
    }

    private const float Glide = 6; private Vector3 _entry;

    private (Vector3 At, float Yaw) Landing(Film film, Step step)
    {
        if (Beside is { } spot) return (spot.At + Vector3.Transform(new Vector3(step.Left, 0, step.Forward) * Kind.Scale, Turn.Yaw(spot.Yaw)), spot.Yaw + step.Yaw * PI / 180);
        var rest = Gone(film, step.Land) - Gone(film, At);
        // The feet of a dodge lead the way it goes and not the way the body looks.
        float ahead = film.Move.Steered ? step.Forward * .7f : 0;
        return (_root + (Vector3.Transform(new Vector3(step.Left, 0, step.Forward - ahead), Turn.Yaw(Yaw)) + Vector3.Transform(rest with { Y = 0 } + Vector3.UnitZ * ahead, Turn.Yaw(Yaw + _course))) * Kind.Scale, Yaw + step.Yaw * PI / 180);
    }

    /// <summary>How hard the blow of this moment is: a charged one, and one from high above, up to twice.</summary>
    private float Power => Motion is { Charge.Most: > 0 } move ? 1 + (float)_charged / move.Charge.Most : Motion is { Falls: > 0 } ? 1 + Math.Clamp((_deep - Feet.Y - 2) / 6, 0, 1) : 1;

    /// <summary>Sweep the edges that cut in this tick against everyone who may be hit. Called after every body has moved.</summary>
    public void Cuts(World world)
    {
        if (Doing != Doing.Moving || Motion is not { } move || _backward > 0) return;
        for (int c = 0; c < move.Cuts.Length; c++)
        {
            var cut = move.Cuts[c]; if (At < cut.From || At > cut.To + .99f) continue;
            var edge = cut.With ?? Kind.Weapon; JointPose was = _worldBefore[edge.Bone], now = _world[edge.Bone];
            foreach (var other in world.Fighters)
            {
                if (other == this || !other.Alive || !world.Hostile(this, other) || other.Untouchable || other.Doing == Doing.Caught || _struck.Contains((other, c))) continue;
                if (!Clash.Sweep(edge, was, now, Kind.Scale, other, out var touch)) continue;
                _struck.Add((other, c)); var outcome = other.Take(world, this, cut, Power, touch);
                if (outcome == Outcome.Missed) continue;
                _owes = 0; // The foe breaks the fall.
                if (outcome == Outcome.Hit && (cut.Traits & Traits.Grab) != 0 && move.Pair != null) { Seize(world, other, move.Pair); return; }
                if (outcome == Outcome.Parried) { Thrown(world, other); return; }
                if (outcome == Outcome.Blocked) { if (cut.Heft < Heft.Heavy && !Kind.Unstopped) { Stop(cut.Stop, 0); _backward = 6; } else Stop(cut.Stop, .15f); }
                // The last blow hangs a little longer, and longest on one who had a name.
                else if (other.Alive) { Stop(cut.Stop, .08f); _arm.Kick(new(0, .5f, -.9f)); }
                else { int hangs = cut.Stop + (other.Kneels || other.Kind.Health > 150 ? 12 : 4); Stop(hangs, .08f); other.Stop(hangs, .08f); }
            }
            if ((cut.Traits & Traits.Ghost) == 0) Walls(world, cut, edge, now);
        }
    }

    private void Walls(World world, Cut cut, Edge edge, JointPose now)
    {
        Vector3 from = now.Position + Vector3.Transform(edge.From * Kind.Scale, now.Rotation), to = now.Position + Vector3.Transform(edge.To * Kind.Scale, now.Rotation);
        if (!Clash.Wall(world.Level, Middle, from, to, out float share, out var at, out var normal)) return;
        if ((cut.Traits & Traits.Breaks) != 0 && world.Strike(at, Vector3.Normalize(to - from), cut.Damage)) return;
        if (cut.Heft >= Heft.Heavy && world.Smash(at, Vector3.Transform(Vector3.UnitZ, Turn.Yaw(Yaw)))) return;
        if (share < .5f && cut.Heft < Heft.Heavy && !Kind.Unstopped && edge.Stuff == Stuff.Steel) { world.Say("clang", at, normal, .8f, Id); Stop(3, 0); _backward = 6; }
        else if (_scrape == 0) { world.Say("scrape", at, normal, 1 - share * .6f, Id); _scrape = 3; }
    }

    private void Stop(int ticks, float rate) { _stopFor = Math.Max(_stopFor, ticks); _stopRate = rate; }

    /// <summary>Something heavy falls on this one, such as a piece of the vault. No guard helps against it.</summary>
    public void Crush(World world, Vector3 way, float damage)
    {
        if (!Alive || Untouchable || Doing == Doing.Caught) return; Lose(damage); _calmFor = 0; world.Say("hit", Middle, way, Math.Clamp(damage / 16, .5f, 2.5f), Id); Stop(5, .1f);
        if (Health <= 0) { Fell(world, way * 2, null); return; }
        Stance -= damage / Max(1, Kind.Weight); if (Stance <= 0 && Doing != Doing.Broken) Break(world, this, way); else if (Kind.Weight < 3) Throw(world, Heft.Heavy, way, way, this);
    }

    /// <summary>A blow arrives.</summary>
    private Outcome Take(World world, Fighter by, Cut cut, float power, in Touch touch)
    {
        if (Doing == Doing.Down) return Outcome.Missed;
        if (Doing == Doing.Moving && Motion is { } move && At >= move.Safe.From && At < move.Safe.To)
        {
            // Whoever slips a blow by a hair has it hang in the air for a moment, and gets time and breath to answer it.
            world.Say("evade", Middle, by.Heading, 1, Id, by.Id); if (Kind.Moves.ContainsKey("answer") && _answers == 0) { by.Stop(6, .3f); _answers = 34; Stamina = Min(Kind.Stamina, Stamina + 8); } return Outcome.Missed;
        }
        var toward = by.Feet - Feet; float off = Abs(Turn.Wrap(Atan2(toward.X, toward.Z) - Yaw)) * 180 / PI; bool covered = _guardUp > 0 && off < Kind.GuardArc;
        var push = Vector3.Normalize((-toward with { Y = 0 }) + new Vector3(1e-5f, 0, 0)); Target ??= by; float stance = cut.Stance * power * (1 + by.Kind.Might) / 2; _calmFor = 0;
        if (covered && Parrying && (cut.Traits & Traits.NoParry) == 0)
        {
            var at = Meeting(touch); world.Say("parry", at, touch.Way, 1, Id, by.Id); Stop(7, 0); _shield.Kick(new(0, .4f, 1.6f)); _lean.Kick(new(.8f, .6f, 0)); Stamina = Min(Kind.Stamina, Stamina + 18); _rest = 0;
            return Outcome.Parried;
        }
        if (covered && (cut.Traits & Traits.NoBlock) == 0)
        {
            var at = Meeting(touch); world.Say("clash", at, touch.Way, Math.Clamp(cut.Damage * power / (by == world.Hero ? 30 : 22), .3f, 2), Id, by.Id); Stop(cut.Stop, 0); Stamina -= cut.Damage * by.Kind.Might * power * .85f; _rest = 40;
            var local = Vector3.Transform(push, Turn.Yaw(-Yaw)); _shield.Kick(local * 2.2f + new Vector3(0, .3f, 0)); _hips.Kick(local * 1.1f); _lean.Kick(new(0, -.9f * cut.Flings, 0)); _shove += push * cut.Push * cut.Flings * .8f; _jar = local * (.012f * cut.Flings);
            _answers = 32; if (Stamina <= 0) { _answers = 0; Stance -= stance; _windedFor = 80; if (Stance <= 0) Break(world, by, push); else Throw(world, Heft.Heavy, push, touch.Way, by); }
            return Outcome.Blocked;
        }
        // Struck in the back or while open it hurts more.
        float damage = cut.Damage * by.Kind.Might * power * (Doing == Doing.Broken ? 1.5f : off > 125 ? 1.25f : 1); Lose(damage); bool steel = Kind.Skin == Stuff.Steel;
        world.Say("hit", touch.At, touch.Way, Math.Clamp(damage / (by == world.Hero ? 28 : 20), .3f, 2.5f), Id, by.Id); Stop(cut.Stop, .12f);
        var side = Vector3.Transform(Vector3.Normalize(touch.Way + push * .5f), Turn.Yaw(-Yaw)); float weigh = Math.Clamp(cut.Damage * power / 16, .5f, 2) / Sqrt(Max(.6f, Kind.Weight));
        _hips.Kick(side with { Y = side.Y * .4f } * (1.5f * weigh)); _lean.Kick(new Vector3(side.X * 4.2f, side.Z * 4.0f, -side.X * 2.6f) * weigh); _arm.Kick(side * (steel ? .9f : 1.4f) * weigh); _shield.Kick(side * weigh); _jar = side with { Y = 0 } * Min(.032f, .016f * weigh * cut.Flings);
        if (Health <= 0) { _hitAt = touch.At; Fell(world, push * Min(7.5f, 2 + cut.Push * (cut.Flings > 1 ? 1.2f * cut.Flings : 2)) + touch.Way, by.Id); return Outcome.Hit; }
        if (Doing is not Doing.Broken) Stance -= stance;
        if (Stance <= 0 && Doing != Doing.Broken) { Break(world, by, push); return Outcome.Hit; }
        bool steady = _firm > 0 || Doing == Doing.Moving && Motion is { } own && At >= own.Steady.From && At < own.Steady.To; float force = (int)cut.Heft * (power > 1.6f ? 1.5f : 1);
        // Big ones too give ground when a blow finds them between two of their own.
        bool open = Kind.Weight >= 2 && (Doing != Doing.Moving || Motion is not { Cuts.Length: > 0 } mine || At < mine.Cuts[0].From - 14 || At > mine.Cuts[^1].To);
        if (Doing != Doing.Broken && cut.Heft != Heft.Graze && force >= (steady ? Max(2, Kind.Weight + 1) : open ? Kind.Weight - 1 : Kind.Weight))
        {
            // Nobody is held in one place by quick blows forever.
            _shaken += Kind.Weight >= 2 ? 100 : 70; if (_shaken > 190) { _firm = 70; _shaken = 0; }
            Throw(world, cut.Heft, push, touch.Way, by, far: Math.Clamp(cut.Flings / Sqrt(Max(.8f, Kind.Weight)), 1, 2.6f));
        }
        else
        {
            // He goes on with what he does, but it is seen that he was struck.
            _shove += push * cut.Push * cut.Flings * .42f / Kind.Weight; float jolt = .9f * Max(0, cut.Flings - 1);
            var back = Vector3.Transform(push, Turn.Yaw(-Yaw));
            _lean.Kick(new Vector3(side.X * 2.5f, back.Z * 9, -(side.X + back.X * .5f) * 7) * jolt); _hips.Kick((side with { Y = 0 } + back) * (1.2f * jolt));
        }
        return Outcome.Hit;
    }
    private Vector3 _shove;
    // How far a struck body shivers to and fro while the blow hangs in it.
    private Vector3 _jar;
    /// <summary>A blow has just been caught on the shield or slipped by a hair, and the next one now answers it at once.</summary>
    public bool Answers => _answers > 0; private int _answers;

    // A guard meets the blade on the shield and not inside the arm behind it.
    private Vector3 Meeting(in Touch touch)
    {
        if (Kind.Paired) { var sword = _world[Rig.Sword]; return Vector3.Lerp(touch.At, sword.Position + Vector3.Transform(new(0, 0, .5f * Kind.Scale), sword.Rotation), .6f); }
        var board = _world[Rig.Shield]; return Vector3.Lerp(touch.At, board.Position + Vector3.Transform(new(0, .05f, .09f * Kind.Scale), board.Rotation), .75f);
    }

    /// <summary>The blade is beaten aside by a parry.</summary>
    private void Thrown(World world, Fighter by)
    {
        Stance -= Max(26, Kind.Stance * .38f); _calmFor = 0; var push = Vector3.Normalize((Feet - by.Feet) with { Y = 0 } + new Vector3(1e-5f, 0, 0)); Stop(7, 0);
        if (Stance <= 0) Break(world, by, push); else Throw(world, Heft.Heavy, push, Vector3.Transform(new(-1, .4f, 0), Turn.Yaw(Yaw)), by, open: true);
    }

    private void Break(World world, Fighter by, Vector3 push) { world.Say("break", Middle, push, 1, Id, by.Id); Stance = 0; Throw(world, Heft.Heavy, push, push, by); Become(Doing.Broken); }

    private void Throw(World world, Heft heft, Vector3 push, Vector3 way, Fighter by, bool open = false, float far = 1)
    {
        if (heft == Heft.Fell) { LetGo(); _climb = null; Motion = null; _guardUp = 0; Become(Doing.Down); Lay(push * 3.4f + Vector3.UnitY * 1.6f); world.Say("reel", Middle, push, 1.5f, Id, by.Id); return; }
        LetGo(); Bridged(1.6f); Motion = null; _climb = null; _guardUp = 0; _backward = 0; _up = null; var local = Vector3.Transform(push, Turn.Yaw(-Yaw)); var cut = Vector3.Transform(way, Turn.Yaw(-Yaw));
        _soles.Falter(_root, Yaw); _reel = new(heft, local, cut.X, open, far); Become(Doing.Reeling); world.Say("reel", Middle, push, (int)heft / 2f * Sqrt(far), Id, by.Id);
    }

    private Vector3 Stagger(float rate)
    {
        _guardUp = 0; float was = _reel.At; _reel.At += rate; var way = _reel.Travel(_reel.At) - _reel.Travel(was);
        foreach (var s in _reel.Steps())
        {
            if (s.Lift > _reel.At || s.Land <= _reel.At) continue;
            var rest = _reel.Travel(s.Land) - _reel.Travel(_reel.At); var to = _root + Vector3.Transform((new Vector3(s.Left, 0, s.Forward) + rest) * Kind.Scale, Turn.Yaw(Yaw)); float yaw = Yaw + s.Yaw * PI / 180;
            if (s.Lift > was || s.Lift == 0 && was == 0) _soles.Order((int)s.Foot, s.Land - s.Lift, to, yaw, s.Height); else _soles.Aim((int)s.Foot, to, yaw);
        }
        return Vector3.Transform(way, Turn.Yaw(Yaw)) * (60 * Kind.Scale / Max(rate, .01f));
    }

    // Get ready to go down. The blow still hangs for a few ticks before the body lets go.
    private void Lay(Vector3 push)
    {
        _stood = Feet; Push = push; Bridged(1.6f); _fall = null; _up = null; _backward = 0; var way = push.LengthSquared() > .01f ? Vector3.Transform(Vector3.Normalize(push with { Y = 0 } + new Vector3(0, 0, 1e-4f)), Turn.Yaw(-Yaw)) : -Vector3.UnitZ; _reel = new(Heft.Heavy, way, 0, false);
    }

    // The body goes where it falls, and a living one gets up again.
    private void Lie(float rate)
    {
        _reel.At += rate; _velocity = default; if (_fall == null) return;
        var rest = _fall.Rest; var level = _level!; var solids = CollectionsMarshal.AsSpan(level.Solids); var ramps = CollectionsMarshal.AsSpan(level.Ramps); Motor = new(level.Ground(rest.Hips, .4f, 1.6f, out var ground) ? rest.Hips with { Y = ground.Height } : Feet, Motor.HalfSize);
        if (Doing != Doing.Down || rest.Still < .12f && Since < 110 || Since < 34) return;
        // Between broken stones there may be no room beside the body. Then it climbs out over them, or gets up where it was struck.
        if (!Physics3D.FindStanding(rest.Hips + rest.Facing * (Rises.Behind * Kind.Scale), Motor.HalfSize, .4f, .35f, .6f, solids, [], ramps, out var feet) && !Physics3D.FindStanding(rest.Hips, Motor.HalfSize, 1.5f, .35f, 1, solids, [], ramps, out feet)
            && (Since < 60 || !Physics3D.FindStanding(rest.Hips + Vector3.UnitY, Motor.HalfSize, 2.2f, .5f, 2, solids, [], ramps, out feet)) && (Since < 100 || !Physics3D.FindStanding(_stood + Vector3.UnitY, Motor.HalfSize, 4, 1, 2, solids, [], ramps, out feet))) return;
        // From here on the place of the body is where it will stand. What is shown stays where it lay and blends over.
        var hips = _world[Rig.Hips]; _fall.Rise(); Motor = new(feet, Motor.HalfSize); _root = _rootBefore = Before = feet; Yaw = YawBefore = rest.Yaw; var back = Turn.Yaw(-Yaw);
        _before[Rig.Hips] = _before[Rig.Hips] with { Translation = Vector3.Transform(hips.Position - feet, back) / Kind.Scale, Rotation = Quaternion.Normalize(back * hips.Rotation) };
        for (int i = 0; i < 2; i++) _soles.Put(i, feet + Vector3.Transform(Rises.Foot(rest.FaceUp, i) * Kind.Scale, Turn.Yaw(Yaw)), Yaw, rest.FaceUp ? 0 : 1.3f);
        Begin(rest.FaceUp ? Rises.Back : Rises.Front, 0); _bridge.Clear(); _bridging = false; Stance = Max(Stance, Kind.Stance * .5f);
    }
    private Level? _level; private Vector3 _stood;

    private void Fell(World world, Vector3 push, string? by)
    {
        if (!Kneels) { Push = push; Die(world, push, by); return; }
        Health = 0; Motion = null; LetGo(); Bridged(6); _guardUp = 0; Become(Doing.Kneeling); world.Say("kneel", Middle, push, 1, Id, by);
    }
    /// <summary>The last blow, in metres a second, for a body that falls.</summary>
    public Vector3 Push { get; private set; }

    // ------------------------------------------------------------------ two bodies in one movement

    private void Seize(World world, Fighter other, Pair pair)
    {
        Begin(pair.Mine, 3); (_pair, _partner) = (pair, other); _stopFor = 0; _wantedFor = 0;
        other.LetGo(); other.Bridged(3); other.Motion = pair.Theirs; other.At = 0; other._ordered = 0; other._travelled = default; other._guardUp = 0; other._stopFor = 0; other._up = null; other.Become(Doing.Caught); (other._pair, other._partner) = (pair, this);
        world.Say("seize", other.Middle, Heading, 1, other.Id, Id);
    }

    private void LetGo() { if (_partner is not { } other) return; _partner = null; _pair = null; if (other._partner == this) other.LetGo(); if (other.Doing == Doing.Caught) other.Free(5); }

    // Neither remembers the other after it, or the camera would stay with a foe who is long dead.
    private void Part() { if (_partner is { } other && other._partner == this) (other._partner, other._pair) = (null, null); (_partner, _pair) = (null, null); }

    // The one who holds decides where both stand.
    private void Held(World world)
    {
        if (_partner is not { } by || _pair is not { } pair || by.Motion != pair.Mine) { Part(); Free(5); return; }
        float was = At; At = by.At; float close = Turn.Smooth(Since / 13f); var mark = pair.Lies ? Feet : by.Feet + by.Heading * pair.Distance * (Kind.Scale + by.Kind.Scale) / 2; float yaw = pair.Lies ? Yaw : pair.Behind ? by.Yaw : by.Yaw + PI;
        var center = Feet + Vector3.UnitY * Motor.HalfSize.Y; var velocity = (Vector3.Lerp(Feet, mark, close) - Feet) with { Y = 0 } * 60; Physics3D.Move(ref center, ref velocity, Motor.HalfSize, CollectionsMarshal.AsSpan(world.Level.Solids));
        Motor = new(center - Vector3.UnitY * Motor.HalfSize.Y, Motor.HalfSize); if (world.Level.Ground(Feet, .5f, .3f, out var floor)) Motor = new(Feet with { Y = floor.Height }, Motor.HalfSize); Yaw = Turn.Wrap(Yaw + Turn.Wrap(yaw - Yaw) * Max(.22f, close)); _velocity = default; var film = Kind.Film(pair.Theirs);
        for (int i = 0; i < pair.Theirs.Steps.Length; i++)
        {
            var s = pair.Theirs.Steps[i]; if (s.Lift > At || s.Land <= At && i < _ordered) continue;
            var to = (Since < 12 ? mark with { Y = _root.Y } : _root) + Vector3.Transform(new Vector3(s.Left, 0, s.Forward) * Kind.Scale, Turn.Yaw(yaw)); float turn = yaw + s.Yaw * PI / 180;
            if (i >= _ordered) { _ordered = i + 1; _soles.Order((int)s.Foot, s.Land - s.Lift, to, turn, s.Height); } else _soles.Aim((int)s.Foot, to, turn);
        }
        if (was < pair.Wound && At >= pair.Wound)
        {
            Lose(pair.Damage); Stance = Kind.Stance; world.Say("hit", Middle, Vector3.Normalize(Vector3.Transform(pair.Throws, Turn.Yaw(by.Yaw))), 2.5f, Id, by.Id); int hangs = Health > 0 ? 9 : 14; by.Stop(hangs, .05f); Stop(hangs, .05f);
        }
        if (Health <= 0 && At >= pair.Loose) { Part(); _dies = (Kind.Film(pair.Theirs), At); Fell(world, Vector3.Transform(pair.Throws, Turn.Yaw(by.Yaw)), by.Id); return; }
        if (At >= pair.Theirs.Length) { Part(); Free(8); }
    }

    // ------------------------------------------------------------------ the pose

    private void Finish(World world, in Intent will, float rate, bool carried)
    {
        float seconds = rate / 60; bool ready = Ready || Target is { Alive: true } foe && Vector3.Distance(foe.Feet, Feet) < 9 || Doing != Doing.Free || _guardUp > 0;
        _calm = Turn.Damp(_calm, ready ? 0 : 1, ready ? .05f : .28f, seconds); _dash = Turn.Damp(_dash, _soles.Speed > Kind.Dashes ? 1 : 0, .09f, seconds); _guardWeight = Turn.Damp(_guardWeight, _guardUp > 0 ? 1 : 0, _guardUp > 0 ? .032f : .075f, 1 / 60f);
        var moved = (Feet - Before) * 60; bool busy = Doing == Doing.Moving && Motion is not { Walks: > 0 } || Doing is Doing.Reeling or Doing.Broken or Doing.Caught or Doing.Kneeling or Doing.Dead or Doing.Down;
        if (_climb is { Walks: false } up) for (int i = 0; i < 2; i++) { var (at, yaw, heel) = up.Foot(i); _soles.Put(i, at, yaw, heel); }
        else _soles.Step(world, this, _root, Yaw, moved, busy, !Motor.Grounded && (Doing == Doing.Falling || _up != null || Plunges), _calm, rate);

        Pose Now(float ahead) => Doing switch
        {
            Doing.Moving when Motion is { } move => Kind.Film(move).At(At + ahead),
            Doing.Caught when Motion is { } move => Kind.Film(move).At(At + ahead),
            Doing.Dead when _dies is { } last => last.Of.At(last.From + _reel.At + ahead),
            Doing.Reeling or Doing.Dead or Doing.Down => _reel.On(Kind, _reel.At + ahead),
            Doing.Broken => _reel.Broken(Kind, Since + ahead, Kind.BrokenFor),
            Doing.Kneeling => Reel.Kneeling(Kind, _seconds),
            Doing.Falling => Reel.InAir(Kind, Kind.Stand, Motor.Velocity.Y),
            Doing.Climbing when _climb is { } climb => climb.Drawn(Kind, ahead, Carriage.Of(Kind, _soles, _calm, _dash, 0, _seconds + ahead / 60)),
            _ => Carriage.Of(Kind, _soles, _calm, _dash, _guardWeight, _seconds + ahead / 60),
        };
        var pose = Now(0);
        if (_bridging) { _bridge.Begin(_shown, _shownBefore, pose, Now(1), _bridgeFor); _bridging = false; }
        _bridge.Tick(rate); pose = _bridge.On(pose);
        _hips.Tick(seconds); _lean.Tick(seconds); _arm.Tick(seconds); _shield.Tick(seconds);
        pose = pose.Lean(_hips.Value, _lean.Value, .8f); pose.Grip += _arm.Value * .5f; pose.Fist += _shield.Value * .5f;
        if (_stopFor == 0) _jar = default; else pose.Hips += _jar * ((_stopFor & 2) == 0 ? -1 : 1);
        // Strike higher or lower at a foe on a stair.
        float height = Doing == Doing.Moving && !Plunges && Target is { } aimed && Vector3.Distance(aimed.Feet, Feet) < 4 ? Math.Clamp(aimed.Middle.Y - (Feet.Y + 1.33f * Kind.Scale), -.45f, .45f) : 0;
        _aimHeight = Turn.Damp(_aimHeight, height, .06f, seconds); pose.Grip.Y += _aimHeight * .7f; pose.Chest.Y -= _aimHeight * .35f;
        Look(ref pose, will, seconds); pose.Hips.Y += _drop = Turn.Damp(_drop, _soles.Drop(_root), .05f, seconds);
        Pack(ref pose);
        _shown = pose;
        if (Acting is { } acting && acting.Weight > 0) _shown = Pose.Lerp(pose, acting.Pose, Math.Clamp(acting.Weight, 0, 1));
        Solve(world); _level = world.Level;
        if (Doing is Doing.Dead or Doing.Down && _fall == null && _stopFor == 0)
        {
            var going = (Feet - Before) * 60; if (going.Length() > 5) going *= 5 / going.Length();
            _fall = new(Kind, world, _before, (_rootBefore, YawBefore), _bones, (_root, Yaw), going, Push, _hitAt, drops: Doing == Doing.Dead);
        }
        else if (_fall != null) { _fall.Step(world, Id, _bones, _root, Yaw); Rig.Resolve(_bones, _root, Yaw, Kind.Scale, _world); }
    }
    private float _drop, _lookYaw, _lookPitch;
    // What a body that dies in somebody's hands was drawn as, so that it sinks on from there.
    private (Film Of, float From)? _dies;
    /// <summary>The movement in which it died in the hands of another, and how far that has come.</summary>
    public (Move Move, float At)? Dying => _dies is { } last ? (last.Of.Move, last.From + _reel.At) : null;

    // Put the sword to the hip and the shield on the back for a climb, and draw again afterwards.
    private void Pack(ref Pose pose)
    {
        bool away = _climb is { Bare: true }, hurry = _guardUp > 0 || Doing is Doing.Moving or Doing.Reeling || Target is { Alive: true } foe && Vector3.Distance(foe.Feet, Feet) < 6; if (Kind.Paired) return;
        if (away) _packedFor = 0; else _packedFor++;
        if (away) _packed = Min(1, _packed + 1 / 8f); else if (_packed > 0 && (hurry || _packedFor > 14 && Doing == Doing.Free)) _packed = Max(0, _packed - (hurry ? 1 / 7f : 1 / 20f));
        if (_packed > 0)
        {
            // The hand goes across to the hilt on both ways.
            float reach = Turn.Smooth(.04f, .42f, _packed) * (1 - Turn.Smooth(.72f, 1, _packed)); var pelvis = Turn.About(pose.Pelvis); pose.Grip = Vector3.Lerp(pose.Grip, pose.Hips + Vector3.Transform(Packed.Hip, pelvis), reach); pose.Blade = Quaternion.Normalize(Quaternion.Slerp(pose.Blade, pelvis * Packed.HipHand, reach));
            if (_climb == null) _palm = Quaternion.Normalize(Quaternion.Slerp(_palm, Pose.Edge(new(-.25f, .2f, 1), new(0, -1, .2f)), .2f));
        }
        if (_climb != null) { var palm = _palm; _climb.Lay(ref pose, ref palm, _root, Yaw, Kind.Scale); _palm = Quaternion.Normalize(Quaternion.Slerp(_palm, palm, .35f)); }
    }
    private Packed Hands => new(Turn.Smooth(.45f, .68f, _packed), Turn.Smooth(.10f, .85f, _packed), _palm);

    // The eyes stay on the foe while the body turns under them.
    private void Look(ref Pose pose, in Intent will, float seconds)
    {
        float yaw = 0, pitch = 0; bool looks = Doing is Doing.Free or Doing.Falling || Doing == Doing.Moving && Motion is { } move && Kind.Film(move).Looks;
        if (looks && (will.Face ?? (Target is { Alive: true } foe && Vector3.Distance(foe.Feet, Feet) < 9 ? foe.Middle + Vector3.UnitY * .3f : null)) is { } point)
        {
            var to = Vector3.Transform(point - (_root + Vector3.UnitY * 1.68f * Kind.Scale), Turn.Yaw(-Yaw)); yaw = Math.Clamp(Atan2(to.X, to.Z), -1.25f, 1.25f); if (Abs(Atan2(to.X, to.Z)) > 2.3f) yaw = 0;
            pitch = Math.Clamp(-Atan2(to.Y, Sqrt(to.X * to.X + to.Z * to.Z)), -.6f, .6f) * .8f;
        }
        _lookYaw = Turn.Damp(_lookYaw, yaw, .07f, seconds); _lookPitch = Turn.Damp(_lookPitch, pitch, .07f, seconds);
        pose.Head += new Vector3(_lookYaw, _lookPitch, 0);
        // A neck turns only so far against the chest.
        pose.Head.X = pose.Chest.X + Math.Clamp(Turn.Wrap(pose.Head.X - pose.Chest.X), -1.15f, 1.15f);
    }

    private void Solve(World? world)
    {
        Sole left = _soles.Sole(0, _root, Yaw), right = _soles.Sole(1, _root, Yaw);
        if (Doing == Doing.Kneeling)
        {
            // Brace on the left boot and tuck the right toes behind the knee as the hips sink.
            left = Sole.Lerp(left, new(new(.12f, 0, .33f), .10f, 0), Turn.Smooth(Since / 12f));
            right = Sole.Lerp(right, new(new(-.12f, .034f, -.485f), -.14f, 1.1f), Turn.Smooth(Since / 18f));
        }
        if (Acting is { } acting) { if (acting.Left is { } l) left = MantisProject.Sole.Lerp(left, l, acting.Weight); if (acting.Right is { } r) right = MantisProject.Sole.Lerp(right, r, acting.Weight); }
        Kind.Solve(_shown, left, right, _bones, _last, Hands);
        if (world != null) Kind.Shape?.Invoke(this, world, _bones);
        Rig.Resolve(_bones, _root, Yaw, Kind.Scale, _world);
    }
}
