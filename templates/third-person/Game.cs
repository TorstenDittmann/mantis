using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

/// <summary>Third person: a character that runs and jumps, and a camera that orbits it and stays out of walls.</summary>
public sealed class ProjectGame : MenuGame
{
    public override string Title => "__TITLE__";
    public override GameProfile Profile { get; } = new("__ID__", version: 1);
    protected override string[] Controls => ["Walk    W A S D or left stick", "Look    Mouse or right stick", "Jump    Space or A", "Run     Shift or left stick click", "Pause   Escape or Start"];
    public override Replay<PlayerCommand> CommandReplay { get; } = Script((60, new(MoveY: 1)), (45, new(MoveY: 1, LookX: .02, Pressed: Jump)), (60, new(MoveY: 1, Held: Sprint)), (30, default));

    private const float WalkSpeed = 3, RunSpeed = 6;
    private static readonly CapsuleSettings Body = new() { Radius = .3f, Height = 1.8f };
    private static readonly CameraRig Rig = CameraRig.Orbit(5);

    private RigidWorld _world = null!;
    private CharacterCapsule _hero = null!;
    private CameraDirector _camera = null!;
    private Vector3 _before;
    private double _yaw, _pitch;
    private float _facing, _facingBefore;

    protected override void Begin(JsonObject? saved)
    {
        _world = new();
        Ground.AddTo(_world);
        var start = saved == null ? new Vector3(0, 0, 12) : new((float)(double)saved["x"]!, (float)(double)saved["y"]!, (float)(double)saved["z"]!);
        _hero = new(_world, start, Body);
        _before = _hero.Feet;
        (_yaw, _pitch, _facing, _facingBefore) = (0, .25, MathF.PI, MathF.PI);
        _camera = new(Rig, new(_hero.Feet), 0, (float)_pitch, (origin, direction, distance, radius) =>
            // Only what stands still pulls the camera in. Leave thin posts out as well, with a layer of their own.
            _world.CastShape(RigidShape.Sphere(radius), origin, origin + direction * distance, out var hit, filter: new() { Dynamic = false }) ? hit.Fraction * distance : distance);
    }

    protected override JsonObject Keep() => new() { ["x"] = (double)_hero.Feet.X, ["y"] = (double)_hero.Feet.Y, ["z"] = (double)_hero.Feet.Z };

    protected override void Play(PlayerCommand input)
    {
        var look = Look(input);
        // Rounding keeps a recording the same on every machine.
        _yaw = Math.Round(_yaw - look.X, 5);
        _pitch = Math.Clamp(Math.Round(_pitch - look.Y, 5), Rig.MinPitch, Rig.MaxPitch);

        // Walk where the camera looks. At yaw 0 that is -Z.
        var turn = Rotation2D.FromAngle((float)_yaw);
        var move = new Vector2((float)input.MoveX, (float)input.MoveY);
        if (move.LengthSquared() > 1) move = Vector2.Normalize(move);
        var wish = new Vector2(turn.Cos * move.X - turn.Sin * move.Y, -turn.Sin * move.X - turn.Cos * move.Y) * ((input.Held & Sprint) != 0 ? RunSpeed : WalkSpeed);
        bool air = !_hero.Grounded, jump = !air && (input.Pressed & Jump) != 0;
        _before = _hero.Feet;
        _hero.Move(new(wish, jump));
        if (jump) Emit(new("jumped", "hero"));
        if (air && _hero.Grounded && PlayTicks > 1) Emit(new("landed", "hero"));
        _world.Step();

        // The body turns to where it goes.
        _facingBefore = _facing;
        // Only the picture uses it. What the rules or State read must not come from Atan2, see AGENTS.md.
        if (wish != default) _facing += MathF.IEEERemainder(MathF.Atan2(wish.X, wish.Y) - _facing, MathF.Tau) * .2f;
        _camera.Look((float)_yaw, (float)_pitch);
        _camera.Tick(new(_hero.Feet));
    }

    protected override JsonObject World => new()
    {
        ["hero"] = new JsonObject { ["x"] = Math.Round(_hero.Feet.X, 3), ["y"] = Math.Round(_hero.Feet.Y, 3), ["z"] = Math.Round(_hero.Feet.Z, 3), ["grounded"] = _hero.Grounded }
    };

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch { "jumped" => Sounds.Jump, "landed" => Sounds.Land, "menu" => Sounds.Menu, _ => null };
    private static class Sounds
    {
        public static readonly SoundClip Jump = SoundClip.Sweep(120, 260, 520), Land = SoundClip.Sweep(90, 140, 60, .3f), Menu = SoundClip.Sweep(50, 700, 700);
    }

    // ---------------------------------------------------------------- the picture

    private Ground? _ground;
    private readonly DynamicInstances _body = new(1), _face = new(1);
    // Put your own model here. The small box shows where the front is.
    private static readonly Mesh Shape = Ground.Capsule(.3f, 1.8f), Face = Ground.Box(new(.36f, .14f, .14f));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        blend = PlayBlend(blend);
        // A camera that a wall pushes into the head shows only its inside. Leave the body out then.
        var place = Matrix4x4.CreateScale(_camera.Reach < 1 ? 0 : 1) * Matrix4x4.CreateRotationY(float.Lerp(_facingBefore, _facing, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_before, _hero.Feet, blend));
        _body[0] = new(Matrix4x4.CreateTranslation(0, .9f, 0) * place, new(.25f, .5f, .85f, 1));
        _face[0] = new(Matrix4x4.CreateTranslation(0, 1.5f, .26f) * place, new(.9f, .9f, .9f, 1));
        return DrawMenu((_ground ??= new()).Draw(_camera.PoseAt(blend), _camera.Shot, aspect, Tick / 60f, _body.Bind(Shape), _face.Bind(Face)), aspect);
    }
}
