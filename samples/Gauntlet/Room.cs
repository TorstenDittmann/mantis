using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// The corridor and its traps, made of ordinary bodies. A plate lifts the gate while something stands on it. One laser
/// blinks, and another one never does but stops at whatever stands in its way. Two blades swing across the last stretch.
/// </summary>
public sealed class Room
{
    public const float Half = 3.4f, Length = 32, GateX = 9, GateRise = 2.3f, Reach = 4, Pivot = 4.55f, BeamHeight = .8f;
    public const float Walk = 3.6f, Radius = .3f, Waist = .45f, Standing = Radius + Waist, BlockHalf = .6f;
    public const int Blink = 165, Lit = 95;
    /// <summary>Blades hang through the ceiling, so they pass through stone and only meet what is loose.</summary>
    private const int Loose = 1, Machine = 2;

    public static readonly float[] Blades = [23, 26.5f];
    public static readonly Vector3 Plate = new(6.3f, 0, -1.6f), Crate = new(3.4f, .5f, -1.6f), Block = new(13.6f, BlockHalf, -2.3f);
    public static readonly float BlinkX = 11.6f, SteadyX = 16.4f;
    /// <summary>Where an explorer starts again: at the entrance, before the lasers and before the blades.</summary>
    public static readonly Vector3[] Rests = [new(1.2f, Standing, .6f), new(10.3f, Standing, .6f), new(20.6f, Standing, .6f)];

    /// <summary>Everything that never moves, as a center and half extents.</summary>
    public static readonly (Vector3 Center, Vector3 Half)[] Stone =
    [
        (new(Length / 2, -.5f, 0), new(Length / 2 + 1, .5f, Half + 1)),
        (new(Length / 2, 1.5f, -Half - .4f), new(Length / 2 + 1, 1.5f, .4f)),
        (new(Length / 2, 1.5f, Half + .4f), new(Length / 2 + 1, 1.5f, .4f)),
        (new(-.4f, 1.5f, 0), new(.4f, 1.5f, Half)),
        (new(Length + .4f, 1.5f, 0), new(.4f, 1.5f, Half)),
        .. Arch(GateX), .. Arch(19.6f), .. Arch(29.2f),
    ];

    private static IEnumerable<(Vector3, Vector3)> Arch(float x)
    {
        const float open = .95f, half = (Half - open) / 2;
        yield return (new(x, 1.5f, -open - half), new(.3f, 1.5f, half));
        yield return (new(x, 1.5f, open + half), new(.3f, 1.5f, half));
        yield return (new(x, 2.65f, 0), new(.3f, .35f, open));
    }

    private readonly RigidWorld _world = new();
    private readonly int _plate, _blink, _exit, _slide, _grip, _rails;
    private readonly int[] _rests = new int[2], _hinges = new int[Blades.Length];
    private Vector3 _aim;
    private Quaternion _facing = Quaternion.Identity;

    public Room()
    {
        _world.SetLayersMeet(0, Machine, false);
        var level = _world.Add(RigidMotion.Static, [.. Stone.Select(s => RigidShape.Box(s.Half, s.Center))], default, friction: .5f);

        Crated = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f), density: 2)], Crate, friction: .5f, layer: Loose);
        _plate = _world.AddTrigger([RigidShape.Box(new(.55f, .1f, .55f))], Plate + new Vector3(0, .1f, 0));
        Gate = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.1f, 1.14f, .93f), density: 2)], new(GateX, 1.15f, 0), layer: Machine);
        _slide = _world.AddSlider(level, Gate, new(GateX, 1.15f, 0), Vector3.UnitY, 0, GateRise);

        _blink = _world.AddTrigger([RigidShape.Capsule(Half, .02f, rotation: new(.70710678f, 0, 0, .70710678f))], new(BlinkX, BeamHeight, 0));
        // A block on rails. Its slider lets it move along the wall and nowhere else.
        Blocked = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(BlockHalf, BlockHalf - .02f, BlockHalf), density: 2)], Block, friction: 0, layer: Loose);
        _rails = _world.AddSlider(level, Blocked, Block, Vector3.UnitX, 0, SteadyX - Block.X, friction: 12);

        Rods = new int[Blades.Length];
        Discs = new int[Blades.Length];
        for (int i = 0; i < Blades.Length; i++)
        {
            float x = Blades[i];
            Rods[i] = _world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(Reach / 2 - .4f, .07f, density: 3)], new(x, Pivot - Reach / 2 + .3f, 0), layer: Machine);
            Discs[i] = _world.Add(RigidMotion.Dynamic, [RigidShape.Cylinder(.05f, .6f, rotation: new(0, 0, .70710678f, .70710678f), density: 8)],
                new(x, Pivot - Reach + .3f, 0), layer: Machine);
            _hinges[i] = _world.AddHinge(level, Rods[i], new(x, Pivot, 0), Vector3.UnitX);
            _world.AddWeld(Rods[i], Discs[i], new(x, Pivot - Reach + .9f, 0));
        }

        for (int i = 0; i < _rests.Length; i++)
            _rests[i] = _world.AddTrigger([RigidShape.Box(new(.4f, 1, 1))], Rests[i + 1] + new Vector3(0, .25f, -.6f));
        _exit = _world.AddTrigger([RigidShape.Box(new(.6f, 1, 1.2f))], new(31, 1, 0));

        // The explorer is a loose body too. A motor carries it, so walls stop it, crates resist it and a blade throws it.
        Explorer = _world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(Waist, Radius, density: 4)], Rests[0], friction: 0, layer: Loose);
        _grip = _world.AddMotor(level, Explorer, 60, 25, hertz: 4);
        _aim = Rests[0];
        Trace();
    }

    public RigidWorld World => _world;
    public int Crated { get; }
    public int Blocked { get; }
    public int Gate { get; }
    public int Explorer { get; }
    public int[] Rods { get; }
    public int[] Discs { get; }
    public bool GateOpen { get; private set; }
    public bool BeamLit { get; private set; } = true;
    /// <summary>Where the steady laser ends.</summary>
    public float SteadyEnd { get; private set; }
    /// <summary>The newest place to start again.</summary>
    public int Rest { get; private set; }
    public bool Escaped { get; private set; }
    /// <summary>What hurt the explorer in the latest tick.</summary>
    public string? Hurt { get; private set; }
    public bool Carried { get; private set; } = true;
    public Vector3 Facing { get; private set; } = Vector3.UnitX;
    public float Pressure => _world[Crated].Mass + _world[Explorer].Mass;

    /// <summary>Walk in a direction on the ground, up to a length of one.</summary>
    public void Step(Vector3 walk)
    {
        Hurt = null;
        long tick = _world.Tick;
        BeamLit = tick % Blink < Lit;
        if (_world[_blink].Enabled != BeamLit) _world.SetEnabled(_blink, BeamLit);
        if (Carried) Carry(walk);
        Swing();
        _world.DriveSlider(_slide, GateOpen ? GateRise : 0, 1.6f, 1, 120);
        _world.Step();

        foreach (var e in _world.TriggerEvents)
        {
            if (e.Body != Explorer || !e.Entered) continue;
            if (e.Trigger == _blink && BeamLit) Hurt = "laser";
            else if (e.Trigger == _exit) Escaped = true;
            else if (Array.IndexOf(_rests, e.Trigger) is >= 0 and var rest) Rest = Math.Max(Rest, rest + 1);
        }
        GateOpen = _world.IsInside(_plate, Crated) || _world.IsInside(_plate, Explorer);
        Trace();
        for (int i = 0; i < _world.ContactCount; i++)
        {
            var c = _world.Contact(i);
            if (c.Speed > 1.5f && (c.BodyA == Explorer && Array.IndexOf(Discs, c.BodyB) >= 0 || c.BodyB == Explorer && Array.IndexOf(Discs, c.BodyA) >= 0)) Hurt = "blade";
        }
        if (!Carried || Escaped) Hurt = null;
    }

    // The steady laser is a ray. It ends at the first thing in its way, and the block's shadow is safe.
    private void Trace()
    {
        var lamp = new Vector3(SteadyX, BeamHeight, -Half + .02f);
        _world.CastRay(lamp, lamp with { Z = Half }, out var hit, new() { Layers = RigidFilter.Only(0, Loose) });
        SteadyEnd = hit.Point.Z;
        if (hit.Body == Explorer) Hurt = "laser";
    }

    /// <summary>Normalize with plain arithmetic, which gives the same bits in .NET and in WebAssembly.</summary>
    public static Vector3 Unit(Vector3 v)
    {
        float length = MathF.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
        return new(v.X / length, v.Y / length, v.Z / length);
    }

    private void Carry(Vector3 walk)
    {
        var body = _world[Explorer];
        if (walk != Vector3.Zero)
        {
            // The spring lags behind its target by this much at a steady speed.
            const float lag = Walk / (4 * MathF.PI);
            _aim = body.Position + walk * lag;
            Facing = Unit(walk);
            // Half of the turn from +X points halfway between the two directions.
            var half = Unit(new(1 + Facing.X, 0, -Facing.Z));
            _facing = Facing.X < -.999f ? new(0, 1, 0, 0) : new(0, half.Z, 0, half.X);
        }
        _aim.Y = Standing;
        _world.MoveMotor(_grip, _aim, _facing);
    }

    // Push each blade while it passes the middle, until it swings high enough.
    private void Swing()
    {
        for (int i = 0; i < Blades.Length; i++)
        {
            var disc = _world[Discs[i]];
            float speed = _world[Rods[i]].AngularVelocity.X, energy = .5f * disc.Velocity.LengthSquared() + 9.81f * (disc.Position.Y - (Pivot - Reach + .3f));
            bool push = energy < 9.81f * .85f && MathF.Abs(disc.Position.Z) < .8f;
            float way = speed == 0 ? i % 2 == 0 ? 1 : -1 : MathF.Sign(speed);
            _world.RunJoint(_hinges[i], push ? way * 4 : 0, push ? 25 : 0);
        }
    }

    /// <summary>Let go of the explorer. A laser knocks them back, and a blade throws them its own way.</summary>
    public void Drop()
    {
        Carried = false;
        _world.BreakJoint(_grip);
        var back = Hurt == "laser" ? -2.2f * Facing : _world[Explorer].Velocity - 1.5f * Facing;
        // Turn about the axis across the push, so the head goes first.
        _world.SetVelocity(Explorer, back + new Vector3(0, 1.5f, 0), new(back.Z * 1.6f, 0, -back.X * 1.6f));
    }

    /// <summary>Stand the explorer up where they last rested. The crate and the block go back too, unless their work is done.</summary>
    public void Recover()
    {
        _aim = Rests[Rest];
        (Facing, _facing) = (Vector3.UnitX, Quaternion.Identity);
        _world.SetPose(Explorer, _aim, _facing);
        _world.SetVelocity(Explorer, default);
        if (!Carried) _world.RepairJoint(_grip);
        _world.MoveMotor(_grip, _aim, _facing);
        Carried = true;
        if (Rest == 0 && !GateOpen) Return(Crated, Crate);
        if (Rest == 1 && _world.Joint(_rails).Length < 2) Return(Blocked, Block);
    }

    private void Return(int id, Vector3 position)
    {
        _world.SetPose(id, position, Quaternion.Identity);
        _world.SetVelocity(id, default);
    }
}
