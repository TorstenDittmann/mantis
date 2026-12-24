// A character that walks, runs, jumps and pulls itself onto ledges, with a camera that follows. X switches to first person.
// CharacterCapsule moves through a RigidWorld: slopes, steps, crates it can push and platforms it rides.
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : CommandGame
{
    private static readonly CameraRig Behind = CameraRig.Orbit(5, 1.4f), Inside = CameraRig.FirstPerson(1.6f);

    private RigidWorld _world = null!;
    private CharacterCapsule _hero = null!;
    private CameraDirector _camera = null!;
    private Vector3 _heroBefore;
    private Vector2 _facing;
    private bool _inside;

    public override string Title => "Walk";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 420;

    // Walk to the wall, hold jump to pull up onto it, then look around in first person. Each entry lasts one tick.
    public override Replay<PlayerCommand> CommandReplay { get; } = new([.. Enumerable.Range(1, 420).Select(tick =>
        new ScheduledInput<PlayerCommand>(tick, tick switch
        {
            < 150 => new(MoveY: 1),
            < 230 => new(MoveY: 1, Held: PlayerButtons.Jump, Pressed: tick == 150 ? PlayerButtons.Jump : 0),
            300 => new(Pressed: PlayerButtons.Use),
            > 300 => new(LookX: .01),
            _ => default
        }))]);

    protected override void OnReset()
    {
        _world = new();
        foreach (var (center, size, _) in Level) _world.Add(RigidMotion.Static, [RigidShape.Box(size / 2)], center);
        _hero = new(_world, new(0, 0, 6), new() { Climb = new() { JumpSpeed = 4.6f } });
        _camera = new(Behind, new(_hero.Feet), yaw: 0, pitch: .3f, obstacles: Clear);
        (_heroBefore, _facing, _inside) = (_hero.Feet, new(0, -1), false);
    }

    // The camera stays out of walls: how far can a ball travel from the head toward the eye?
    private float Clear(Vector3 from, Vector3 way, float distance, float radius) =>
        _world.CastShape(RigidShape.Sphere(radius), from, from + way * distance, out var hit, filter: new() { Dynamic = false }) ? hit.Fraction * distance : distance;

    protected override void OnCommand(PlayerCommand input)
    {
        _heroBefore = _hero.Feet;
        if ((input.Pressed & PlayerButtons.Use) != 0)
        {
            _inside = !_inside;
            _camera.Cut(_inside ? Inside : Behind, new(_hero.Feet));
        }
        // A mouse to the right turns the view right, and so the eye to the left.
        _camera.Turn((float)-input.LookX, (float)-input.LookY);

        // Forward is where the camera looks. Rounding keeps the replay the same on every machine.
        float sin = Exact(MathF.Sin(_camera.Yaw)), cos = Exact(MathF.Cos(_camera.Yaw));
        float x = (float)input.MoveX, y = (float)input.MoveY, length = MathF.Sqrt(x * x + y * y);
        if (length > 1) (x, y) = (x / length, y / length);
        var way = new Vector2(cos * x - sin * y, -sin * x - cos * y);
        if (length > .1f) _facing = way / MathF.Sqrt(way.X * way.X + way.Y * way.Y);

        bool held = (input.Held & PlayerButtons.Jump) != 0;
        var step = _hero.Move(new(way * ((input.Held & PlayerButtons.Sprint) != 0 ? 5.5f : 3),
            Jump: (input.Pressed & PlayerButtons.Jump) != 0, Grab: held, Drop: (input.Pressed & PlayerButtons.Crouch) != 0));
        if (step.Event != TraversalEvent.None) Emit(new(step.Event.ToString(), "hero"));
        _world.Step();
        _camera.Tick(new(_hero.Feet));
    }

    private static float Exact(float n) => MathF.Round(n * 4096) / 4096;

    public override JsonObject State => new()
    {
        ["hero"] = new JsonObject { ["x"] = _hero.Feet.X, ["y"] = _hero.Feet.Y, ["z"] = _hero.Feet.Z, ["mode"] = _hero.Mode.ToString(), ["grounded"] = _hero.Grounded },
        ["camera"] = new JsonObject { ["inside"] = _inside }
    };

    // Center, size and color.
    private static readonly (Vector3 Center, Vector3 Size, Vector3 Color)[] Level =
    [
        (new(0, -.5f, 0), new(40, 1, 40), new(.09f, .13f, .05f)),
        (new(0, .8f, -3), new(7, 1.6f, 4), new(.22f, .2f, .17f)),
        (new(5, .4f, -1), new(3, .8f, 3), new(.24f, .14f, .07f)),
        (new(-5.5f, 1.6f, -5), new(1, 3.2f, 8), new(.2f, .18f, .16f)),
    ];

    private readonly Mesh _box = Solid.Box(Vector3.One).With(new(Vector4.One, 0, .85f));
    private readonly Mesh _body = Solid.Capsule(.3f, 1.35f).With(new(new(.05f, .13f, .24f, 1), 0, .7f));
    private readonly Mesh _head = Solid.Sphere(.19f).With(new(new(.75f, .5f, .36f, 1), 0, .6f));
    private readonly DaySky _sky = new();

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        var scene = new Scene { SunShadows = new() { Distance = 40 }, AmbientOcclusion = new(), Atmosphere = new() { Density = .003f } };
        var eye = _camera.PoseAt(blend).Eye;
        var sky = _sky.At(16.5);
        scene.Lighting = new(Lighting.DirectionalShadow(_hero.Feet, sky.LightDirection, 30), new(eye, (float)TickAt(blend) / 60), new(0, 1, 0, 1), default, default);
        sky.Apply(scene);
        _camera.Apply(scene, aspect, blend);
        scene.Batches.Add(new(_box, [.. Level.Select(b => new Instance(Matrix4x4.CreateScale(b.Size) * Matrix4x4.CreateTranslation(b.Center), new(b.Color, 1)))]));
        if (_inside) return scene;
        var hero = Matrix4x4.CreateRotationY(MathF.Atan2(_facing.X, _facing.Y)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_heroBefore, _hero.Feet, blend));
        scene.Batches.Add(new(_body, [new(Matrix4x4.CreateTranslation(0, .72f, 0) * hero, Vector4.One)]));
        scene.Batches.Add(new(_head, [new(Matrix4x4.CreateTranslation(0, 1.58f, .04f) * hero, Vector4.One)]));
        return scene;
    }
}
