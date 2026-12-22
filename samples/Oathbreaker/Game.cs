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
public sealed class ProjectGame : CommandGame, IProfileGame
{
    public ProjectGame() : base(256) => _tale = new(_world, Audio);
    public override string Title => "Oathbreaker";
    public override bool SupportsViewSwitch => false;
    public override bool EscapePauses => true;
    public override bool IsComplete => _tale.Phase == Phase.Over && _tale.Age > 150;
    public override Replay<PlayerCommand> CommandReplay => Walkthrough.Replay;
    internal float CameraYaw => _camera.Yaw;

    private readonly World _world = new();
    private readonly Tale _tale;
    private Overlay? _overlay;
    private readonly Night _night = new();
    private readonly Soundscape _sound = new();
    private readonly List<LocalLight> _lights = [];
    private CameraDirector _camera = null!;
    private Armoury? _armoury;
    internal World World => _world;
    internal Tale Tale => _tale;
    public GameProfile Profile => _tale.Profile;

    protected override void OnReset()
    {
        _tale.Reset(); LookNorth();
    }

    // Behind the knight, wherever that is now.
    private void LookNorth()
    {
        int shot = _camera?.Shot ?? 0;
        _camera = new(CameraRig.Orbit(3.6f, 1.55f) with { FieldOfView = .92f, Radius = .18f }, new(_world.Hero.Feet), yaw: _world.Hero.Yaw + PI, pitch: .16f, obstacles: CameraProbes.Boxes(_world.Level.Solids));
        while (_camera.Shot <= shot) _camera.Cut(null, new(_world.Hero.Feet));
    }

    protected override void OnCommand(PlayerCommand command)
    {
        var input = _tale.Read(command);
        if (_tale.Moved) LookNorth();
        if (_tale.Still) { Announce(); return; }
        _tale.Perform();
        _camera.Turn((float)-input.LookX, (float)-input.LookY);
        var move = Vector3.Transform(new((float)input.MoveX, 0, (float)-input.MoveY), Turn.Yaw(_camera.Yaw));
        var flat = new Vector2(move.X, move.Z); if (flat.LengthSquared() > 1) flat = Vector2.Normalize(flat);
        _world.Advance(_tale.Will ?? new(flat, (input.Held & PlayerButtons.Sprint) != 0 ? Pace.Sprint : Pace.Run));
        _tale.Follow(input);
        if (_tale.Moved) LookNorth(); else _camera.Tick(new(_world.Hero.Feet));
        _tale.Direct(_camera);
        Announce();
    }

    private void Announce() { for (int i = 0; i < _world.Cues.Count; i++) Emit(new(_world.Cues[i].Name, i.ToString(), _world.Cues[i].Who)); }

    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.Normalize(Vector3.Cross(_camera.Pose.Target - _camera.Pose.Eye, Vector3.UnitY)));
    public override SpatialSound? SpatialSoundFor(GameEvent item) => int.TryParse(item.ObjectId, out int i) && i < _world.Cues.Count ? _sound.For(_world, _world.Cues[i]) : null;
    public override void Loops(AudioLoops loops) => _sound.Loops(_world, loops);

    public override JsonObject State => new()
    {
        ["hero"] = new JsonObject { ["x"] = _world.Hero.Feet.X, ["y"] = _world.Hero.Feet.Y, ["z"] = _world.Hero.Feet.Z, ["health"] = _world.Hero.Health },
        ["foes"] = _world.Foes.Count(f => f.Alive),
        ["tale"] = new JsonObject
        {
            ["phase"] = _tale.Phase.ToString(), ["stage"] = _tale.Stage, ["cutscene"] = _tale.Cutscene?.Name, ["page"] = _tale.Page?.Name, ["line"] = _tale.Line?.Id, ["deaths"] = _tale.Deaths,
            ["facts"] = new JsonArray([.. _world.Facts.Order(StringComparer.Ordinal).Select(f => JsonValue.Create(f))]),
        },
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (Studio.Stage == "armoury") return (_armoury ??= new()).Draw((float)TickAt(blend), aspect);
        var scene = new Scene(); float drawn = blend;
        // Nothing moves between two ticks of a world that stands still.
        if (_tale.Still) blend = 1;
        var pose = Studio.Eye ?? _camera.PoseAt(blend);
        _lights.Clear();
        var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), (float)TickAt(blend), blend, _lights);
        _camera.Apply(scene, aspect, blend);
        if (Studio.Eye != null) scene.ViewProjection = pose.ViewProjection(aspect, .05f, 900);
        _night.Light(scene, _world, sight);
        if (Studio.Eye == null && _tale.Lens(blend) is { } focus) scene.DepthOfField = focus;
        foreach (var place in _world.Level.Places) place.Draw(scene, _world, sight);
        if (Studio.Grey) Studio.DrawSolids(scene, _world.Level);
        var hero = _world.Hero; var feet = Vector3.Lerp(hero.Before, hero.Feet, blend);
        scene.Add(Figure, Matrix4x4.CreateRotationY(hero.YawBefore + Turn.Wrap(hero.Yaw - hero.YawBefore) * blend) * Matrix4x4.CreateTranslation(feet), Vector4.One);
        scene.LocalLights = [.. _lights];
        if (Studio.Eye == null) (_overlay ??= new()).Draw(scene, aspect, _tale, drawn);
        return scene;
    }

    // A plain upright box with a nose, until the knight arrives.
    private static readonly Mesh Figure = new([.. Geometry.Cube.Vertices.Select(v => v with { Position = v.Position * new Vector3(.5f, 1.86f, .34f) + new Vector3(0, .93f, 0) })], Geometry.Cube.Indices) { Material = new PbrMaterial(new(.5f, .5f, .52f, 1), .2f, .5f) };
}
