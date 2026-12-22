using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// Oathbreaker. A knight breaks the oath to a lord who no longer dies, and climbs through the castle to end him.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    public ProjectGame() : base(256) { }
    public override string Title => "Oathbreaker";
    public override bool SupportsViewSwitch => false;
    public override CommandBindings Bindings => Player.Bindings;
    public override bool IsComplete => _world.Facts.Contains("freed");
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new(Armoury.Shots * Armoury.ShotTicks, new())]);

    private readonly World _world = new();
    private readonly Night _night = new();
    private readonly Soundscape _sound = new();
    private readonly List<LocalLight> _lights = [];
    private readonly Player _player = new();
    private readonly Bodies _bodies = new();
    private CameraDirector _camera = null!;
    private Eye _eye = null!;
    private Armoury? _armoury;
    internal World World => _world;

    protected override void OnReset()
    {
        _world.Reset(); _player.Reset();
        _eye = new(_world);
        _camera = new(CameraRig.Orbit(3.4f), new(_world.Hero.Feet)); _camera.Show(_eye.Pose, cut: true);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _world.Advance(Spar.Play(_world) ?? _player.Read(_world, input, _eye.Yaw));
        _eye.Tick(_world, _player.Lock ?? (Spar.Playing ? _world.Hero.Target : null), (float)-input.LookX, (float)-input.LookY);
        _camera.Tick(new(_world.Hero.Feet)); _camera.Show(_eye.Pose);
        for (int i = 0; i < _world.Cues.Count; i++) Emit(new(_world.Cues[i].Name, i.ToString(), _world.Cues[i].Who));
    }

    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.Normalize(Vector3.Cross(_camera.Pose.Target - _camera.Pose.Eye, Vector3.UnitY)));
    public override SpatialSound? SpatialSoundFor(GameEvent item) => int.TryParse(item.ObjectId, out int i) && i < _world.Cues.Count ? _sound.For(_world, _world.Cues[i]) : null;
    public override Rumble? RumbleFor(GameEvent item) => int.TryParse(item.ObjectId, out int i) && i < _world.Cues.Count ? Shake.For(_world, i) : null;
    public override void Loops(AudioLoops loops) => _sound.Loops(_world, loops);

    public override JsonObject State => new()
    {
        ["hero"] = new JsonObject { ["x"] = _world.Hero.Feet.X, ["y"] = _world.Hero.Feet.Y, ["z"] = _world.Hero.Feet.Z, ["health"] = _world.Hero.Health },
        ["foes"] = _world.Foes.Count(f => f.Alive),
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (Studio.Stage == "sheet") return Sheet.At((int)Tick, aspect);
        if (Studio.Stage == "armoury") return (_armoury ??= new()).Draw((float)TickAt(blend), aspect);
        var scene = new Scene();
        var pose = Studio.Eye ?? _camera.PoseAt(blend);
        _lights.Clear();
        var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), (float)TickAt(blend), blend, _lights);
        _camera.Apply(scene, aspect, blend);
        if (Studio.Eye != null) scene.ViewProjection = pose.ViewProjection(aspect, .05f, 900);
        _night.Light(scene, _world, sight);
        foreach (var place in _world.Level.Places) place.Draw(scene, _world, sight);
        if (Studio.Grey) Studio.DrawSolids(scene, _world.Level);
        _bodies.Draw(scene, _world, blend);
        scene.LocalLights = [.. _lights];
        return scene;
    }
}
