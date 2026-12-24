using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Mannequin;

namespace MantisProject;

/// <summary>
/// A traveller walks up to a closed gate at night. Coming near starts a cutscene that lights two braziers and raises the
/// portcullis. The player may skip it, scene by scene, and walks on through the open gate either way.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    public const float StepLength = WalkSpeed / 60, Trigger = 5.5f, Goal = -11, WallZ = -4, Reach = .5f;

    private static readonly SkinnedModel Rig = Build();
    private static readonly MotionClip Idle = Rig.Clips.First(c => c.Name == "idle"), Stride = Rig.Clips.First(c => c.Name == "walk_fwd");
    private static readonly SoundClip Whoosh = SoundClip.Sweep(420, 90, 240, .85f, .3f), Clank = SoundClip.Sweep(90, 900, 420, .5f, .2f),
        Latch = SoundClip.Sweep(260, 120, 50, .4f, .35f), Fire = SoundClip.Hum(1700, 60, noise: .95f, volume: .12f);

    private readonly TimelinePlayer _cutscene = new();
    private CameraDirector _camera = null!;
    private Vector3 _position, _before, _entry;
    private float _yaw, _yawBefore, _pace, _stride;
    private Bone[] _bones = new Bone[Rig.Bones.Count], _bonesBefore = new Bone[Rig.Bones.Count];
    private readonly Bone[] _still = new Bone[Rig.Bones.Count];
    private readonly int[] _lit = new int[2];
    private bool _open, _met;

    public override string Title => "Portcullis";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => _position.Z <= Goal;
    /// <summary>Walk to the gate, watch the cutscene and walk through.</summary>
    public override Replay<PlayerCommand> CommandReplay { get; } = Walkthrough();

    /// <summary>The same walk with the skip button pressed on the given ticks of the game.</summary>
    public static Replay<PlayerCommand> Walkthrough(params int[] skips) => new([.. Enumerable.Range(1, 1400).Select(tick =>
        new ScheduledInput<PlayerCommand>(tick, new(MoveY: 1, Pressed: skips.Contains(tick) ? PlayerButtons.Use : 0)))]);

    public TimelinePlayer Playback => _cutscene;
    internal static SkinnedModel Model => Rig;
    internal CameraDirector Camera => _camera;
    internal bool Open => _open;
    /// <summary>The tick when a brazier caught fire, or -1.</summary>
    internal int LitAt(int brazier) => _lit[brazier];
    internal static Vector3 Brazier(int index) => new(index == 0 ? -2.1f : 2.1f, 1.1f, WallZ + 1.9f);

    /// <summary>The gate follows the timeline while it plays. Before and after, the game's own flag decides.</summary>
    internal float GateHeight(float blend) => _cutscene.Playing ? Cutscene.Gate.At(_cutscene.At(blend)) : _open ? Cutscene.GateHeight : 0;
    internal (Vector3 Position, float Yaw) Body(float blend) => (Vector3.Lerp(_before, _position, blend), float.Lerp(_yawBefore, _yaw, blend));
    internal void Pose(SkinPose pose, float blend) => pose.Blend(_bonesBefore, _bones, blend);
    internal double Moment(float blend) => TickAt(blend);

    protected override void OnReset()
    {
        _cutscene.Stop();
        _position = _before = new(0, 0, 8);
        _yaw = _yawBefore = MathF.PI;
        _pace = _stride = 0;
        _open = _met = false;
        _lit.AsSpan().Fill(-1);
        _camera = new(CameraRig.Orbit(4.2f, 1.45f), new(_position), yaw: 0, pitch: .2f);
        Animate();
        _bones.CopyTo(_bonesBefore, 0);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        (_before, _yawBefore) = (_position, _yaw);
        if (!_met && _position.Z <= Trigger)
        {
            _met = true;
            _entry = _position;
            _cutscene.Play(Cutscene.Timeline);
            Emit(new("cutscene", "gate"));
        }
        if ((input.Pressed & (PlayerButtons.Use | PlayerButtons.Interact | PlayerButtons.Jump)) != 0) _cutscene.Skip();

        _cutscene.Advance();
        foreach (var cue in _cutscene.Cues) Handle(cue);
        // The mark also places the traveller on the last tick, so a skip leaves them where the walk ends.
        if (_cutscene.Playing || _cutscene.Ended)
        {
            _position = Vector3.Lerp(_entry, Cutscene.Mark, Cutscene.Walk.At(_cutscene.Tick));
            Face(_position - _before);
            if (_cutscene.Jumped) _before = _position;
        }
        if (_cutscene.Ended)
        {
            _yaw = MathF.PI;
            Emit(new(_cutscene.Jumped ? "skipped" : "watched", "gate"));
        }
        if (!_cutscene.Playing && !_cutscene.Ended)
        {
            _camera.Turn((float)-input.LookX, (float)-input.LookY);
            Move(input);
        }

        Animate();
        // A jump moved the traveller, so the camera that waits underneath must not swing after them.
        if (_cutscene.Jumped) _camera.Cut(null, new(_position));
        else _camera.Tick(new(_position));
        _cutscene.Direct(_camera, Cutscene.Shots);
    }

    private void Handle(TimelineCue cue)
    {
        switch (cue.Name)
        {
            case "light": _lit[cue.Target == "west" ? 0 : 1] = Tick; break;
            case "open": _open = true; break;
        }
        Emit(new(cue.Name, cue.Target ?? "gate"));
    }

    private void Move(PlayerCommand input)
    {
        // Relative to the view. At yaw zero the camera looks down negative Z.
        var step = Vector3.Transform(new((float)input.MoveX, 0, (float)-input.MoveY), Quaternion.CreateFromAxisAngle(Vector3.UnitY, _camera.Yaw));
        if (step.LengthSquared() > 1) step = Vector3.Normalize(step);
        step *= StepLength;
        var next = _position + step;
        // The wall is solid apart from the gateway, and the gateway until the gate is up.
        bool wall = MathF.Abs(next.Z - WallZ) < .4f + Reach && (MathF.Abs(next.X) > 1.5f - Reach || !_open);
        if (!wall && MathF.Abs(next.X) < 9 && next.Z < 11) _position = next;
        Face(_position - _before);
    }

    private void Face(Vector3 step)
    {
        if (step.LengthSquared() < 1e-7f) return;
        float turn = MathF.IEEERemainder(MathF.Atan2(step.X, step.Z) - _yaw, MathF.Tau);
        _yaw += Math.Clamp(turn, -.14f, .14f);
    }

    // The stride advances with the ground covered, so the feet hold it in play and in the cutscene alike.
    private void Animate()
    {
        float moved = Vector3.Distance(_position, _before);
        _pace += (Math.Clamp(moved / StepLength, 0, 1) - _pace) * .2f;
        _stride += moved / WalkSpeed;
        (_bonesBefore, _bones) = (_bones, _bonesBefore);
        for (int i = 0; i < _bones.Length; i++) _bones[i] = _still[i] = Rig.Bones[i];
        Idle.Sample(_still, Tick / 60f);
        Stride.Sample(_bones, _stride);
        for (int i = 0; i < _bones.Length; i++) _bones[i] = Bone.Lerp(_still[i], _bones[i], _pace);
        _cutscene.Lay(Cutscene.Acting, _bones);
        if (_cutscene.Jumped) _bones.CopyTo(_bonesBefore, 0);
    }

    public override AudioListener Listener
    {
        get
        {
            var pose = _camera.Pose;
            return new(pose.Eye, Vector3.Normalize(Vector3.Cross(pose.Target - pose.Eye, Vector3.UnitY)));
        }
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "light" => new(Whoosh, Brazier(item.ObjectId == "west" ? 0 : 1), ReferenceDistance: 4),
        "unlatch" => new(Latch, new(0, 1, WallZ), ReferenceDistance: 5),
        "clank" => new(Clank, new(0, 3, WallZ), Volume: .7f, ReferenceDistance: 5),
        "open" => new(Latch, new(0, 3, WallZ), ReferenceDistance: 5, Pitch: 1.4f),
        _ => base.SpatialSoundFor(item)
    };

    public override void Loops(AudioLoops loops)
    {
        for (int i = 0; i < _lit.Length; i++)
            if (_lit[i] >= 0) loops.Add(i == 0 ? "fire west" : "fire east", new(Fire, Brazier(i), Volume: .8f, ReferenceDistance: 2, Group: AudioGroup.Ambience));
        Cutscene.Sounds.AddTo(loops, _cutscene);
    }

    public override JsonObject State => new()
    {
        ["traveller"] = new JsonObject
        {
            ["x"] = Q(_position.X), ["z"] = Q(_position.Z), ["yaw"] = Q(_yaw), ["control"] = !_cutscene.Playing
        },
        ["gate"] = new JsonObject { ["open"] = _open, ["height"] = Q(GateHeight(1)) },
        ["braziers"] = new JsonObject { ["lit"] = _lit.Count(t => t >= 0) },
        ["cutscene"] = new JsonObject
        {
            ["playing"] = _cutscene.Playing, ["tick"] = _cutscene.Tick,
            ["shot"] = _cutscene.Playing ? Cutscene.Shots.IndexAt(_cutscene.Tick) : -1
        },
        ["camera"] = new JsonObject
        {
            ["shot"] = _camera.Shot, ["x"] = Q(_camera.Pose.Eye.X), ["y"] = Q(_camera.Pose.Eye.Y), ["z"] = Q(_camera.Pose.Eye.Z)
        }
    };

    private static float Q(float n) => MathF.Round(n, 3);

    private View? _view;
    /// <summary>Hosts prepare the burning braziers while loading.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        // Another traveller walks ahead, so that this one stays at the start.
        var scout = new ProjectGame { _view = _view ??= new(), Output = Output };
        scout.Reset();
        while (scout.StepCommand(new(MoveY: 1)) && scout.Tick <= 280)
        {
            if (scout.Tick is 260 or 270 or 280) yield return scout.Draw(is3D, aspect, 0, 1);
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
