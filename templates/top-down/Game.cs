using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

/// <summary>Top-down: walk with one hand and aim with the other, seen from above.</summary>
public sealed class ProjectGame : MenuGame
{
    public override string Title => "__TITLE__";
    public override GameProfile Profile { get; } = new("__ID__", version: 1);
    protected override string[] Controls => ["Walk    W A S D or left stick", "Aim     Mouse or right stick", "Shoot   Left button or right trigger", "Pause   Escape or Start"];
    public override Replay<PlayerCommand> CommandReplay { get; } = Script((60, new(MoveY: 1)), (30, new(MoveX: 1, LookX: .03)), (20, new(MoveX: 1, Held: Fire)), (30, default));

    private const float WalkSpeed = 5, ShotSpeed = 20;
    private const int ShotPause = 10, ShotLife = 60;
    private static readonly CapsuleSettings Body = new() { Radius = .4f, Height = 1.6f };

    private record struct Shot(Vector3 Before, Vector3 At, Vector3 Way, int Left);

    private RigidWorld _world = null!;
    private CharacterCapsule _hero = null!;
    private readonly List<Shot> _shots = [];
    private Vector3 _before;
    // Where the player aims, from the character: X is east and Y is south.
    private Vector2 _aim, _aimBefore;
    private int _wait;

    protected override void Begin(JsonObject? saved)
    {
        _world = new();
        Ground.AddTo(_world);
        var start = saved == null ? new Vector3(0, 0, 12) : new((float)(double)saved["x"]!, (float)(double)saved["y"]!, (float)(double)saved["z"]!);
        _hero = new(_world, start, Body);
        _before = _hero.Feet;
        _aim = _aimBefore = new(0, -3);
        _shots.Clear();
        _wait = 0;
    }

    protected override JsonObject Keep() => new() { ["x"] = (double)_hero.Feet.X, ["y"] = (double)_hero.Feet.Y, ["z"] = (double)_hero.Feet.Z };

    protected override void Play(PlayerCommand input)
    {
        // The mouse or the stick pushes the aim around the character.
        var look = Look(input);
        _aimBefore = _aim;
        var aim = _aim + new Vector2((float)look.X, -(float)look.Y) * 8;
        float far = aim.Length();
        if (far > .5f) _aim = aim * MathF.Min(1, 6 / far);

        var move = new Vector2((float)input.MoveX, -(float)input.MoveY);
        if (move.LengthSquared() > 1) move = Vector2.Normalize(move);
        _before = _hero.Feet;
        _hero.Move(new(move * WalkSpeed));
        _world.Step();

        _wait = Math.Max(0, _wait - 1);
        if ((input.Held & Fire) != 0 && _wait == 0)
        {
            _wait = ShotPause;
            var way = Vector2.Normalize(_aim);
            var from = _hero.Center + new Vector3(way.X, 0, way.Y) * .5f;
            _shots.Add(new(from, from, new Vector3(way.X, 0, way.Y) * (ShotSpeed / 60), ShotLife));
            Emit(new("shot", "hero"));
        }
        for (int i = _shots.Count - 1; i >= 0; i--)
        {
            var shot = _shots[i];
            // Nothing takes damage yet. hit.Body says which body it was.
            bool struck = _world.CastRay(shot.At, shot.At + shot.Way, out _);
            if (struck) Emit(new("hit", "shot"));
            if (struck || shot.Left == 0) _shots.RemoveAt(i);
            else _shots[i] = shot with { Before = shot.At, At = shot.At + shot.Way, Left = shot.Left - 1 };
        }
    }

    protected override JsonObject World => new()
    {
        ["hero"] = new JsonObject { ["x"] = Math.Round(_hero.Feet.X, 3), ["y"] = Math.Round(_hero.Feet.Y, 3), ["z"] = Math.Round(_hero.Feet.Z, 3), ["aimX"] = Math.Round(_aim.X, 3), ["aimZ"] = Math.Round(_aim.Y, 3) },
        ["shots"] = new JsonObject { ["count"] = _shots.Count }
    };

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch { "shot" => Sounds.Shot, "hit" => Sounds.Hit, "menu" => Sounds.Menu, _ => null };
    private static class Sounds
    {
        public static readonly SoundClip Shot = SoundClip.Sweep(90, 900, 300), Hit = SoundClip.Sweep(80, 180, 80, .4f), Menu = SoundClip.Sweep(50, 700, 700);
    }

    // ---------------------------------------------------------------- the picture

    private Ground? _ground;
    private readonly DynamicInstances _body = new(1), _face = new(1), _aimed = new(1), _flying = new(16);
    private static readonly Mesh Shape = Ground.Capsule(.4f, 1.6f), Face = Ground.Box(new(.3f, .16f, .5f)), Mark = Ground.Box(new(.25f, .02f, .25f)), Bullet = Ground.Box(new(.12f, .12f, .4f));

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        blend = PlayBlend(blend);
        var feet = Vector3.Lerp(_before, _hero.Feet, blend);
        var aim = Vector2.Lerp(_aimBefore, _aim, blend);
        var turn = Matrix4x4.CreateRotationY(MathF.Atan2(aim.X, aim.Y));
        _body[0] = new(Matrix4x4.CreateTranslation(feet + new Vector3(0, .8f, 0)), new(.25f, .5f, .85f, 1));
        _face[0] = new(Matrix4x4.CreateTranslation(0, 1, .4f) * turn * Matrix4x4.CreateTranslation(feet), new(.9f, .9f, .9f, 1));
        _aimed[0] = new(Matrix4x4.CreateTranslation(feet + new Vector3(aim.X, .03f, aim.Y)), new(1, .3f, .2f, 1));
        for (int i = 0; i < 16; i++)
            _flying[i] = i < _shots.Count
                ? new(Matrix4x4.CreateRotationY(MathF.Atan2(_shots[i].Way.X, _shots[i].Way.Z)) * Matrix4x4.CreateTranslation(Vector3.Lerp(_shots[i].Before, _shots[i].At, blend)), new(1, .8f, .3f, 1))
                : new(Matrix4x4.CreateScale(0), Vector4.One);
        // Above and a little behind.
        var camera = new CameraPose(feet + new Vector3(0, 16, 8), feet, .8f);
        return DrawMenu((_ground ??= new()).Draw(camera, 0, aspect, Tick / 60f, _body.Bind(Shape), _face.Bind(Face), _aimed.Bind(Mark), _flying.Bind(Bullet)), aspect);
    }
}
