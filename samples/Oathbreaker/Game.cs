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
    public override bool IsComplete => _world.Facts.Contains("freed");
    public override Replay<PlayerCommand> CommandReplay { get; } = new([new(Armoury.Shots * Armoury.ShotTicks, new())]);

    private readonly World _world = new();
    private readonly Night _night = new();
    private readonly Soundscape _sound = new();
    private readonly List<LocalLight> _lights = [];
    private readonly List<Fire> _fires = [];
    // One scene for the whole game, so that the hosts keep shadow maps between frames.
    private readonly Scene _scene = new();
    private CameraDirector _camera = null!;
    private Armoury? _armoury;
    internal World World => _world;

    protected override void OnReset()
    {
        _world.Reset(); _night.Reset();
        _camera = new(CameraRig.Orbit(3.6f, 1.55f) with { FieldOfView = .92f, Radius = .18f }, new(_world.Hero.Feet), yaw: _world.Hero.Yaw + PI, pitch: .16f, obstacles: CameraProbes.Boxes(_world.Level.Solids));
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _camera.Turn((float)-input.LookX, (float)-input.LookY);
        var move = Vector3.Transform(new((float)input.MoveX, 0, (float)-input.MoveY), Turn.Yaw(_camera.Yaw));
        var flat = new Vector2(move.X, move.Z); if (flat.LengthSquared() > 1) flat = Vector2.Normalize(flat);
        _world.Advance(new(flat, (input.Held & PlayerButtons.Sprint) != 0 ? Pace.Sprint : Pace.Run));
        _camera.Tick(new(_world.Hero.Feet)); Studio.Prompt(_world);
        _night.Tick(_world);
        for (int i = 0; i < _world.Cues.Count; i++) Emit(new(_world.Cues[i].Name, i.ToString(), _world.Cues[i].Who));
    }

    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.Normalize(Vector3.Cross(_camera.Pose.Target - _camera.Pose.Eye, Vector3.UnitY)));
    public override SpatialSound? SpatialSoundFor(GameEvent item) => int.TryParse(item.ObjectId, out int i) && i < _world.Cues.Count ? _sound.For(_world, _world.Cues[i]) : null;
    public override void Loops(AudioLoops loops) => _sound.Loops(_world, loops);

    public override JsonObject State => new()
    {
        ["hero"] = new JsonObject { ["x"] = _world.Hero.Feet.X, ["y"] = _world.Hero.Feet.Y, ["z"] = _world.Hero.Feet.Z, ["health"] = _world.Hero.Health },
        ["foes"] = _world.Foes.Count(f => f.Alive),
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (Studio.Stage == "armoury") return (_armoury ??= new()).Draw((float)TickAt(blend), aspect);
        var scene = _scene; scene.Batches.Clear(); scene.LocalLights = [];
        var pose = Studio.Eye ?? _camera.PoseAt(blend);
        _lights.Clear(); _fires.Clear();
        var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), (float)TickAt(blend), blend, _lights, _fires);
        _camera.Apply(scene, aspect, blend);
        if (Studio.Eye != null) scene.ViewProjection = pose.ViewProjection(aspect, .05f, 900);
        _night.Light(scene, _world, sight);
        foreach (var place in _world.Level.Places) place.Draw(scene, _world, sight);
        if (Studio.Grey) Studio.DrawSolids(scene, _world.Level);
        var hero = _world.Hero; var feet = Vector3.Lerp(hero.Before, hero.Feet, blend);
        scene.Add(Figure, Matrix4x4.CreateRotationY(hero.YawBefore + Turn.Wrap(hero.Yaw - hero.YawBefore) * blend) * Matrix4x4.CreateTranslation(feet), Vector4.One);
        _night.Finish(scene, _world, sight);
        return scene;
    }

    // A plain upright box with a nose, until the knight arrives.
    private static readonly Mesh Figure = new([.. Geometry.Cube.Vertices.Select(v => v with { Position = v.Position * new Vector3(.5f, 1.86f, .34f) + new Vector3(0, .93f, 0) })], Geometry.Cube.Indices) { Material = new PbrMaterial(new(.5f, .5f, .52f, 1), .2f, .5f) };
}
