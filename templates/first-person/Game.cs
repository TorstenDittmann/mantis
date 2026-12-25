using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

/// <summary>First person: walk, run, jump and look around.</summary>
public sealed class ProjectGame : MenuGame
{
    public override string Title => "__TITLE__";
    public override GameProfile Profile { get; } = new("__ID__", version: 1);
    protected override string[] Controls => ["Walk    W A S D or left stick", "Look    Mouse or right stick", "Jump    Space or A", "Run     Shift or left stick click", "Pause   Escape or Start"];
    public override Replay<PlayerCommand> CommandReplay { get; } = Script((60, new(MoveY: 1)), (45, new(MoveY: 1, LookX: .02, Pressed: Jump)), (60, new(MoveY: 1, Held: Sprint)), (30, default));

    private const float WalkSpeed = 3.5f, RunSpeed = 6.5f, EyeHeight = 1.65f, FieldOfView = 1.2f;
    private static readonly CapsuleSettings Body = new() { Radius = .3f, Height = 1.8f };

    private RigidWorld _world = null!;
    private CharacterCapsule _hero = null!;
    private Vector3 _before;
    private double _yaw, _pitch, _yawBefore, _pitchBefore;

    protected override void Begin(JsonObject? saved)
    {
        _world = new();
        Ground.AddTo(_world);
        var start = saved == null ? new Vector3(0, 0, 12) : new((float)(double)saved["x"]!, (float)(double)saved["y"]!, (float)(double)saved["z"]!);
        _hero = new(_world, start, Body);
        _before = _hero.Feet;
        _yaw = _yawBefore = (double?)saved?["yaw"] ?? 0;
        _pitch = _pitchBefore = 0;
    }

    protected override JsonObject Keep() => new() { ["x"] = (double)_hero.Feet.X, ["y"] = (double)_hero.Feet.Y, ["z"] = (double)_hero.Feet.Z, ["yaw"] = _yaw };

    protected override void Play(PlayerCommand input)
    {
        var look = Look(input);
        (_yawBefore, _pitchBefore) = (_yaw, _pitch);
        // Rounding keeps a recording the same on every machine.
        _yaw = Math.Round(_yaw - look.X, 5);
        _pitch = Math.Clamp(Math.Round(_pitch + look.Y, 5), -1.5, 1.5);

        // At yaw 0 the player looks along -Z.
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
    }

    protected override JsonObject World => new()
    {
        ["hero"] = new JsonObject { ["x"] = Math.Round(_hero.Feet.X, 3), ["y"] = Math.Round(_hero.Feet.Y, 3), ["z"] = Math.Round(_hero.Feet.Z, 3), ["yaw"] = _yaw, ["grounded"] = _hero.Grounded }
    };

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch { "jumped" => Sounds.Jump, "landed" => Sounds.Land, "menu" => Sounds.Menu, _ => null };
    private static class Sounds
    {
        public static readonly SoundClip Jump = SoundClip.Sweep(120, 260, 520), Land = SoundClip.Sweep(90, 140, 60, .3f), Menu = SoundClip.Sweep(50, 700, 700);
    }

    // ---------------------------------------------------------------- the picture

    private Ground? _ground;
    private readonly Hud _hud = new(640, 360);

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        blend = PlayBlend(blend);
        var eye = Vector3.Lerp(_before, _hero.Feet, blend) + new Vector3(0, EyeHeight, 0);
        var (sin, cos) = MathF.SinCos((float)double.Lerp(_yawBefore, _yaw, blend));
        var (up, flat) = MathF.SinCos((float)double.Lerp(_pitchBefore, _pitch, blend));
        var scene = (_ground ??= new()).Draw(new(eye, eye + new Vector3(-sin * flat, up, -cos * flat), FieldOfView), 0, aspect, Tick / 60f);
        if (Stage == Stage.Play)
        {
            // A dot in the middle to aim with.
            _hud.Begin(aspect);
            _hud.Fill(new(_hud.Width / 2 - 1, _hud.Height / 2 - 1, 2, 2), Vector4.One);
            _hud.AppendTo(scene);
        }
        return DrawMenu(scene, aspect);
    }
}
