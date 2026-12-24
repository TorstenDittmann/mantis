using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed partial class ProjectGame : Game
{
    public override string Title => "The Crossing";
    public override bool Cinematic => true;
    public override bool IsComplete => Tick >= 1920;
    public override bool Succeeded => IsComplete && _arrived && _vaulted && _breach.Open;
    public override Replay<GameInput> Replay { get; } = new([new(1920, GameInput.None)]);

    private readonly Breach _breach = new();
    private readonly Courier _figure = new();
    private CharacterMotor _courier = null!;
    private bool _jumped, _vaulted, _passed, _arrived;
    private float _yaw;
    /// <summary>The courier's motion on one tick. Draw blends the last two.</summary>
    private readonly record struct Stride(Vector3 Feet, float Yaw, float Speed)
    {
        public static Stride Lerp(Stride a, Stride b, float t) => t >= 1 ? b
            : new(Vector3.Lerp(a.Feet, b.Feet, t), float.Lerp(a.Yaw, b.Yaw, t), float.Lerp(a.Speed, b.Speed, t));
    }
    private Stride _before;
    private Stride Now => new(_courier.Feet, _yaw, new Vector2(_courier.Velocity.X, _courier.Velocity.Z).Length());
    private float Seconds => Tick * Physics3D.TickSeconds;
    private readonly AnimationCurve _duck = new(new(10.7f, 0), new(11.65f, .58f),
        new(12.94f, .69f), new(13.13f, 1), new(14.16f, .88f), new(14.88f, 0));

    protected override void OnReset()
    {
        _courier = new(new(0, 0, 32), new(.235f, .875f, .235f));
        _breach.Reset(Seed);
        _yaw = 0;
        _jumped = _vaulted = _passed = _arrived = false;
        _steps = 0;
        _figure.Reset();
        _before = Now;
        Listen();
    }

    // The director only requests velocities and a jump. Contact resolution determines the actual route.
    protected override void OnTick(GameInput input)
    {
        _before = Now;
        bool intact = !_breach.Open, quiet = _breach.Shell is null;
        _breach.Step(Tick);
        if (quiet && _breach.Shell is not null) Emit(new("fired", "wall"));
        if (intact && _breach.Open) Emit(new("breached", "wall"));
        if (Tick == Breach.Impact + 22) Emit(new("collapsed", "wall"));

        Span<PhysicsBox> solids = stackalloc PhysicsBox[7];
        solids[0] = new(new(0, -.5f, 0), new(80, .5f, 80));
        solids[1] = new(new(-4, .5f, 19), new(.35f, .5f, 8));
        solids[2] = new(new(4, .5f, 19), new(.35f, .5f, 8));
        solids[3] = new(new(0, .4f, 6), new(3.6f, .4f, .4f));
        solids[4] = new(new(-2.6f, .55f, -29), new(2, .55f, 2));
        int count = 5 + _breach.WriteColliders(solids[5..]);

        var before = _courier.Feet;
        bool charge = Tick >= 879;
        float maxSpeed = Tick < 96 ? 1.65f : charge ? 4.15f : 4;
        float lane = before.Z switch { > 20 => -.63f, > 4 => .73f, > -8 => -.64f, > -16 => .15f, _ => 1.12f };
        var target = new Vector2(Math.Clamp((lane - before.X) * 1.2f, -1.12f, 1.12f),
            Math.Clamp(((charge ? -34 : -3.2f) - before.Z) * 2, -maxSpeed, maxSpeed));
        bool jump = !_jumped && before.Z <= 7.95f && _courier.Grounded;
        if (jump)
        {
            _jumped = true;
            Emit(new("jumped", "courier"));
        }
        _courier.Step(target, solids[..count], jump ? 4.6f : 0, 12);
        var feet = _courier.Feet;
        var v = _courier.Velocity;
        float facing = v.LengthSquared() > .14f ? MathF.Atan2(-v.X, -v.Z) : _arrived ? .75f : 0;
        _yaw += (facing - _yaw) * .09f;
        if (_figure.Step(feet, _yaw, new Vector2(v.X, v.Z).Length(), _courier.Grounded, _duck.Sample(Seconds) > .35f)) Stepped();

        if (!_vaulted && _jumped && _courier.Grounded && feet.Z < 5.4f)
        {
            _vaulted = true;
            Emit(new("vaulted", "courier"));
        }
        if (!_passed && feet.Z < -9.7f)
        {
            _passed = true;
            Emit(new("crossed", "wall"));
        }
        if (!_arrived && feet.Z <= -33.9f)
        {
            _arrived = true;
            Emit(new("arrived", "courier"));
        }
        Listen();
    }

    private static float Quantize(float value) => MathF.Round(value, 3);
    public override JsonObject State => new()
    {
        ["courier"] = new JsonObject
        {
            ["x"] = Quantize(_courier.Feet.X), ["y"] = Quantize(_courier.Feet.Y),
            ["z"] = Quantize(_courier.Feet.Z), ["speed"] = Quantize(_courier.Velocity.Length()),
            ["grounded"] = _courier.Grounded, ["vaulted"] = _vaulted,
            ["crouch"] = Quantize(_duck.Sample(Seconds)), ["arrived"] = _arrived
        },
        ["wall"] = new JsonObject
        {
            ["open"] = _breach.Open, ["crossed"] = _passed, ["movingBlocks"] = _breach.Moving,
            ["fragmentY"] = _breach.Open ? Quantize(_breach.Marker.Y) : 0
        }
    };

    private Presentation? _view;
    /// <summary>Hosts prepare the shot at the wall and its breach while loading.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        // Another courier runs ahead on the same set, so that this one stays at its start.
        var scout = new ProjectGame { _view = _view ??= new(), Output = Output };
        scout.Reset();
        while (scout.Tick < Breach.Impact + 30)
        {
            scout.Step(default);
            if (scout.Tick >= Breach.Impact - 20 && scout.Tick % 10 == 0) yield return scout.Draw(is3D, aspect, 0, 1);
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_view ??= new Presentation()).Draw(this, blend, aspect);
}
