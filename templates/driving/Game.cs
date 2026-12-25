using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

/// <summary>Driving: a car with springs, engine, brakes and handbrake, and a camera that follows it.</summary>
public sealed class ProjectGame : MenuGame
{
    public override string Title => "__TITLE__";
    public override GameProfile Profile { get; } = new("__ID__", version: 1);
    protected override string[] Controls => ["Drive      W S or triggers", "Steer      A D or left stick", "Handbrake  Space or A", "Reset      R or X", "Pause      Escape or Start"];
    public override Replay<PlayerCommand> CommandReplay { get; } = Script((90, new(MoveY: 1)), (60, new(MoveX: .6, MoveY: 1)), (60, new(MoveY: -1)), (30, default));

    private static readonly VehicleDesign Design = new()
    {
        Chassis = [RigidShape.Box(new(.85f, .25f, 1.9f), density: 500), RigidShape.Box(new(.7f, .3f, .9f), new(0, .5f, -.2f), density: 60)],
        Wheels =
        [
            new(new(.8f, -.2f, 1.25f), .36f, Steered: true), new(new(-.8f, -.2f, 1.25f), .36f, Steered: true),
            new(new(.8f, -.2f, -1.25f), .36f, Handbrake: true), new(new(-.8f, -.2f, -1.25f), .36f, Handbrake: true)
        ],
        TopSpeed = 22, Acceleration = 8
    };
    private static readonly Vector3 Start = new(0, .8f, 20);
    // The car is made along +Z, and it starts toward -Z.
    private static readonly Quaternion North = new(0, 1, 0, 0);

    private RigidWorld _world = null!;
    private Vehicle _car = null!;
    private CameraDirector _camera = null!;
    private readonly RigidBodyState[] _now = new RigidBodyState[5], _before = new RigidBodyState[5];

    protected override void Begin(JsonObject? saved)
    {
        _world = new();
        Ground.AddTo(_world);
        _car = saved == null ? new(_world, Design, Start, North)
            : new(_world, Design, new((float)(double)saved["x"]!, (float)(double)saved["y"]! + .1f, (float)(double)saved["z"]!), Quaternion.Normalize(new(0, (float)(double)saved["turnY"]!, 0, (float)(double)saved["turnW"]! + 1e-6f)));
        Remember();
        Remember();
        _camera = new(CameraRig.Orbit(7, 1.2f) with { FollowHalfLife = .05f }, new(_car.Body.Position), Behind, .25f);
    }

    protected override JsonObject Keep() => new()
    {
        ["x"] = (double)_car.Body.Position.X, ["y"] = (double)_car.Body.Position.Y, ["z"] = (double)_car.Body.Position.Z, ["turnY"] = (double)_car.Body.Orientation.Y, ["turnW"] = (double)_car.Body.Orientation.W
    };

    protected override void Play(PlayerCommand input)
    {
        // Keys and the left stick give gas, and so do the triggers.
        float gas = (float)input.MoveY + ((input.Held & Fire) != 0 ? 1 : 0) - ((input.Held & Aim) != 0 ? 1 : 0);
        _car.Drive(new(Math.Clamp(gas, -1, 1), (float)input.MoveX, Handbrake: (input.Held & Jump) != 0));
        if ((input.Pressed & Reload) != 0)
        {
            _car.Place(Start, North);
            Emit(new("reset", "car"));
        }
        _world.Step();
        Remember();
        _camera.Look(_camera.Yaw + MathF.IEEERemainder(Behind - _camera.Yaw, MathF.Tau) * .06f, .25f);
        _camera.Tick(new(_car.Body.Position));
    }

    private float Behind => MathF.Atan2(-_car.Forward.X, -_car.Forward.Z);

    // The chassis and the wheels before and after the last tick, to draw between them.
    private void Remember()
    {
        _now.CopyTo(_before, 0);
        _now[0] = _car.Body;
        for (int i = 0; i < 4; i++) _now[i + 1] = _world[_car.WheelBody(i)];
    }

    protected override JsonObject World => new()
    {
        ["car"] = new JsonObject { ["x"] = Math.Round(_car.Body.Position.X, 3), ["y"] = Math.Round(_car.Body.Position.Y, 3), ["z"] = Math.Round(_car.Body.Position.Z, 3), ["speed"] = Math.Round(_car.Speed, 3) }
    };

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch { "reset" or "menu" => Sounds.Menu, _ => null };
    // The engine turns faster with the car.
    public override void Loops(AudioLoops loops)
    {
        if (Stage == Stage.Play) loops.Add("engine", new(Sounds.Engine, Volume: .5f, Pitch: .7f + MathF.Abs(_car.Speed) * .06f));
    }
    private static class Sounds
    {
        public static readonly SoundClip Menu = SoundClip.Sweep(50, 700, 700), Engine = SoundClip.Hum(1000, 60, .1f);
    }

    // ---------------------------------------------------------------- the picture

    private Ground? _ground;
    private readonly DynamicInstances _body = new(1), _cabin = new(1), _wheels = new(4);
    private static readonly Mesh Body = Ground.Box(new(1.7f, .5f, 3.8f)), Cabin = Ground.Box(new(1.4f, .6f, 1.8f)), Wheel = Ground.Cylinder(.36f, .24f);
    private readonly Hud _hud = new(640, 360);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        blend = PlayBlend(blend);
        Matrix4x4 Place(int i) => Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(_before[i].Orientation, _now[i].Orientation, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_before[i].Position, _now[i].Position, blend));
        _body[0] = new(Place(0), new(.8f, .16f, .12f, 1));
        _cabin[0] = new(Matrix4x4.CreateTranslation(0, .5f, -.2f) * Place(0), new(.12f, .14f, .18f, 1));
        for (int i = 0; i < 4; i++) _wheels[i] = new(Matrix4x4.CreateRotationZ(MathF.PI / 2) * Place(i + 1), new(.05f, .05f, .05f, 1));
        var scene = (_ground ??= new()).Draw(_camera.PoseAt(blend), _camera.Shot, aspect, Tick / 60f, _body.Bind(Body), _cabin.Bind(Cabin), _wheels.Bind(Wheel));
        if (Stage == Stage.Play)
        {
            _hud.Begin(aspect);
            _hud.Text(_hud.Width - 24, _hud.Height - 40, $"{MathF.Abs(_car.Speed) * 3.6f:0} km/h", Vector4.One, 2, TextAlign.Right);
            _hud.AppendTo(scene);
        }
        return DrawMenu(scene, aspect);
    }
}
