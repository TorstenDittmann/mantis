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
    public ProjectGame() : base(256) => (_tale, _sound) = (new(_world, Audio), new(Audio));
    public override string Title => "Oathbreaker";
    public override bool SupportsViewSwitch => false;
    public override bool EscapePauses => true;
    public override bool Fullscreen => World.Settings.Full;
    public override bool HdrOutput => World.Settings.Hdr;
    public override bool SmoothEdges => World.Settings.Edges == 1;
    public override CommandBindings Bindings => Player.Bindings;
    public override bool IsComplete => _tale.Phase == Phase.Over && _tale.Age > 150;
    public override Replay<PlayerCommand> CommandReplay => Walkthrough.Replay;
    internal float StickYaw => _eye.Way;
    internal CameraPose View => _camera.Pose;

    private readonly World _world = new();
    private readonly Tale _tale;
    private Overlay? _overlay;
    private readonly Night _night = new();
    private readonly Soundscape _sound;
    private readonly List<LocalLight> _lights = [];
    private readonly List<Fire> _fires = [];
    // One scene for the whole game, so that the hosts keep shadow maps between frames.
    private readonly Scene _scene = new();
    private readonly DetailStream _details = new() { GpuBytes = 192L << 20, CpuBytes = 24L << 20, Ahead = 15 }; private Vector3 _drawnFrom;
    private readonly Player _player = new();
    private readonly Photo _photo = new();
    private readonly Bodies _bodies = new();
    private readonly Smear _smear = new();
    private CameraDirector _camera = null!;
    private Eye _eye = null!;
    private Armoury? _armoury; private Paces? _paces; private Cabinet? _cabinet;
    internal World World => _world;
    internal Tale Tale => _tale;
    /// <summary>Nobody looks at this game, so its cloaks need not swing.</summary>
    internal bool Unseen { get; init; }
    public GameProfile Profile => _tale.Profile;

    protected override void OnReset()
    {
        _tale.Reset(); _bodies.Reset(); _smear.Reset(); _night.Reset(); _sound.Reset(_world); LookNorth();
    }

    // Behind the knight, wherever that is now.
    private void LookNorth()
    {
        _player.Reset(); _eye = new(_world);
        if (_camera == null) _camera = new(CameraRig.Orbit(3.4f), new(_world.Hero.Feet)); else _camera.Tick(new(_world.Hero.Feet));
        _camera.Show(_eye.Pose, cut: true);
    }

    protected override void OnCommand(PlayerCommand command)
    {
        var input = _tale.Read(command);
        if (_tale.Moved) LookNorth();
        _photo.Tick(_tale, command, _camera.Pose);
        if (_tale.Still) { Announce(); return; }
        _tale.Perform();
        _world.Advance(_tale.Will ?? Spar.Play(_world) ?? _player.Read(_world, input, _eye.Way));
        Studio.Prompt(_world); Studio.Hammer(_world); Studio.Perform(_world);
        if (!Unseen && (long)Tick >= Studio.Seen) _bodies.Tick(_world, Night.Air(_world.Hero.Feet, _world.Tick)); _smear.Tick(_world);
        // The night hears what the tale says too, such as the ash at the end of a scene.
        _tale.Marked = _player.Lock; _tale.Follow(input); _night.Tick(_world);
        if (_tale.Moved) LookNorth();
        else
        {
            // Behind a cutscene the view waits at the knight's back.
            if (_tale.Covered) _eye.Behind(_world.Hero); else _eye.Tick(_world, _player.Watched ?? (Spar.Playing ? _world.Hero.Target : null), (float)-input.LookX, (float)-input.LookY);
            _camera.Tick(new(_world.Hero.Feet)); _camera.Show(_eye.Pose);
        }
        _tale.Direct(_camera);
        Announce();
    }

    private void Announce()
    {
        for (int i = 0; i < _world.Cues.Count; i++) Emit(new(_world.Cues[i].Name, i.ToString(), _world.Cues[i].Who));
        _sound.Tick(_world, _camera.Pose.Eye, Showing.Of(_tale));
        for (int i = 0; i < _sound.Now.Count; i++) Emit(new("sound", i.ToString()));
    }

    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.Normalize(Vector3.Cross(_camera.Pose.Target - _camera.Pose.Eye, Vector3.UnitY)));
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind == "sound" && int.TryParse(item.ObjectId, out int i) && i < _sound.Now.Count ? _sound.Now[i] : null;
    public override Rumble? RumbleFor(GameEvent item) => item.Kind != "sound" && int.TryParse(item.ObjectId, out int i) && i < _world.Cues.Count ? Shake.For(_world, i) : null;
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

    // Where something shows for the first time, for how many ticks the game runs there, and what must happen to show it. Art/story/looks.cs finds what is missing.
    private static readonly (string Place, int Ticks, string[] Cues)[] Firsts =
    [
        ("opening", 400, []), ("opening", 1500, []), ("pass", 150, ["land", "step", "hit", "clash", "parry"]), ("castle", 60, ["lightning"]), ("bridge", 20, ["burn"]), ("ward", 20, ["ash", "bat"]), ("walls", 20, []), ("tower", 20, ["bell"]), ("crypt", 20, ["land", "hit"]), ("chapel", 20, ["scrape", "fall"]),
        ("hall", 20, ["break", "rubble", "land", "hit", "clash", "parry"]), ("throne", 500, []), ("throne", 900, []), ("dawn", 300, ["burn"]), ("mercy", 400, []), ("sun", 700, []),
    ];

    /// <summary>
    /// Hosts prepare these while loading. The game itself walks ahead, because a second one would have to build the whole castle again, and then begins anew.
    /// </summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        if (Tick != 0 || Studio.Stage != null) yield break;
        _tale.Rehearses = true;
        try
        {
            foreach (var (place, ticks, cues) in Firsts)
            {
                _tale.Go(place); LookNorth(); for (int t = 0; t < ticks; t++) StepCommand(default);
                if (cues.Length > 0)
                {
                    var ahead = _world.Hero.Feet + Turn.Heading(_world.Hero.Yaw) * 1.5f; foreach (string cue in cues) _world.Say(cue, ahead + new Vector3(0, cue is "land" or "fall" or "step" or "ash" ? 0 : 1.2f, 0), Vector3.UnitY, 1.5f, "hero");
                    _night.Tick(_world); for (int t = 0; t < 2; t++) StepCommand(default);
                }
                yield return Draw(is3D, aspect, 0, 1);
                // Whoever burns to ash is drawn in another pass.
                foreach (var foe in _world.Foes) foe.Ash = .6f; yield return Draw(is3D, aspect, 0, 1);
            }
        }
        finally { _tale.Rehearses = false; Reset(); }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (Studio.Stage == "sheet") return Sheet.At((int)Tick, aspect);
        if (Studio.Stage == "paces") { var paces = new Scene(); (_paces ??= new()).To((int)Tick); _paces.Draw(paces, _armoury ??= new(), blend, aspect); return paces; }
        if (Studio.Stage == "armoury") return (_armoury ??= new()).Draw((float)TickAt(blend), aspect);
        if (Studio.Stage is { } stage && stage.StartsWith("foes:")) return (_cabinet ??= new(stage)).Draw((float)TickAt(blend), aspect);
        var scene = _scene; scene.Batches.Clear(); scene.LocalLights = []; float drawn = blend;
        // Nothing moves between two ticks of a world that stands still.
        if (_tale.Still) blend = 1;
        var pose = Studio.EyeAt((float)TickAt(blend)) ?? (_photo.Open ? _photo.Pose(drawn) : _camera.PoseAt(blend));
        _lights.Clear(); _fires.Clear();
        var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), (float)TickAt(blend), blend, _lights, _fires);
        _camera.Apply(scene, aspect, blend);
        if (Studio.Eye != null || _photo.Open) scene.ViewProjection = pose.ViewProjection(aspect, .05f, 900);
        else if (aspect < 1.5f && !_tale.Covered)
            scene.ViewProjection = Eye.ForScreen(pose, aspect).ViewProjection(aspect, _camera.Rig.Near, _camera.Rig.Far);
        // Fine detail loads as the camera moves. A cut to another place waits for it, so that nothing pops up there.
        _details.Wait = drawn == 1 || Vector3.DistanceSquared(pose.Eye, _drawnFrom) > 9; _drawnFrom = pose.Eye; scene.Details = _details;
        _night.Light(scene, _world, sight);
        scene.DepthOfField = Studio.Eye == null && !_photo.Open ? _tale.Lens(blend) : null;
        foreach (var place in _world.Level.Places) place.Draw(scene, _world, sight);
        if (Studio.Grey) Studio.DrawSolids(scene, _world.Level);
        // Fighters have a layer of their own, so that a lamp which is meant for them leaves the walls and the ground alone.
        int solid = scene.Batches.Count;
        bool playing = Studio.Eye == null && !_photo.Open && !_tale.Covered;
        _bodies.Draw(scene, _world, blend, sight.Eye, playing);
        for (int i = solid; i < scene.Batches.Count; i++) scene.Batches[i] = scene.Batches[i] with { Layers = 1 | Night.Fighters };
        Burning.Light(_world, sight); Moonlight.Fall(_world, sight); _smear.Draw(scene, _world, blend); Handwriting.Draw(scene, sight.Eye);
        _lights.AddRange(_tale.Lamps(blend)); _night.Finish(scene, _world, sight);
        if (Studio.Eye == null) (_overlay ??= new()).Draw(scene, aspect, _tale, drawn, _photo);
        Studio.Count(scene);
        return scene;
    }
}
