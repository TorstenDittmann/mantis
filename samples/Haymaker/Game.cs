using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// One cut through a roll of straw, first plain and then with hit stop, slow motion, shake, easing, a spring and
/// scattered straw. The blade meets the straw on the same tick of the swing both times.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private const PlayerButtons StrikeButtons = PlayerButtons.Fire | PlayerButtons.Jump, SwitchButtons = PlayerButtons.Use | PlayerButtons.Interact;
    /// <summary>Middle of the straw, and the height and slope of the cut.</summary>
    internal static readonly Vector3 Straw = new(0, 0, 1.28f);
    internal const float Bottom = .72f, Cut = 1.3f, Top = 1.78f, Radius = .1f, Slope = -.6f;
    private const int Stalks = 70;

    internal static readonly SkinnedModel Rig = Mannequin.Build(rifle: false);
    private static readonly SoundClip Whoosh = SoundClip.Sweep(260, 220, 900, .9f, .22f), Slice = SoundClip.Sweep(240, 1500, 260, .8f, .32f),
        Thud = SoundClip.Sweep(190, 120, 45, .45f, .4f), Boom = SoundClip.Sweep(700, 85, 32, .25f, .5f), Fire = SoundClip.Hum(1700, 60, noise: .95f, volume: .1f);
    private static readonly Shake Blow = Shake.Hit with { Seconds = .45f };
    private static readonly Spring Wobble = new(Hertz: 5, Damping: .14f);

    private readonly GameClock _world = new();
    private readonly CameraShake _shake = new();
    private GameClock _fighter = null!;
    private CameraDirector _camera = null!;
    private RigidWorld _physics = null!;
    private SeededRandom _dice = null!;
    private int _piece, _swings, _landed;
    private bool _full, _fullNext, _struck;
    private double _start;
    private JointPose _pieceNow, _pieceBefore;
    private float _bend, _bendSpeed, _bendBefore, _zoom, _zoomSpeed, _zoomBefore;
    private double _cutAt;
    private uint _seed;

    public override string Title => "Haymaker";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 620;
    public override Replay<PlayerCommand> CommandReplay { get; } = new([
        new(39, default), new(40, new(Pressed: PlayerButtons.Fire)), new(259, default), new(260, new(Pressed: PlayerButtons.Use)),
        new(309, default), new(310, new(Pressed: PlayerButtons.Fire)), new(620, default)]);

    internal GameClock World => _world;
    internal GameClock Fighter => _fighter;
    internal CameraShake Shaking => _shake;
    internal bool Full => _full;
    internal bool Struck => _struck;
    internal double SwingAt(float blend) => _swings == 0 ? 0 : _fighter.TimeAt(blend) - _start;
    /// <summary>Seconds of the world's time since the cut, for the loose straw.</summary>
    internal float SinceCut(float blend) => (float)Math.Max(0, (_world.TimeAt(blend) - _cutAt) / 60);
    internal uint StalkSeed => _seed;
    internal static int StalkCount => Stalks;
    internal float Bend(float blend) => _bendBefore + (_bend - _bendBefore) * blend;
    internal bool Wobbling => MathF.Abs(_bend) + MathF.Abs(_bendSpeed) * .05f > .01f;
    internal JointPose Piece(float blend) => JointPose.Lerp(_pieceBefore, _pieceNow, _world.Blend(blend));

    protected override void OnReset()
    {
        _world.Reset();
        _fighter = new(_world);
        _shake.Clear();
        _dice = new(Seed);
        _camera = new(CameraRig.Fixed(new(-2.75f, 1.5f, 2.35f), .72f), new(new(.05f, -.42f, .72f)));
        (_swings, _full, _fullNext, _start, _zoom, _zoomSpeed, _zoomBefore) = (0, false, false, 0, 0, 0, 0);
        SetUp();
    }

    /// <summary>A new roll of straw on the post.</summary>
    private void SetUp()
    {
        _physics = new();
        _physics.Add(RigidMotion.Static, [RigidShape.Box(new(8, .25f, 8))], new(0, -.25f, 0));
        _physics.Add(RigidMotion.Static, [RigidShape.Box(new(.09f, .5f, .09f))], Straw with { Y = .5f });
        _piece = -1;
        _struck = false;
        _landed = 0;
        _pieceNow = _pieceBefore = new(Straw + new Vector3(0, (Cut + Top) / 2, 0), Quaternion.Identity);
        (_bend, _bendSpeed, _bendBefore, _cutAt) = (0, 0, 0, 0);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _world.Advance();
        _fighter.Advance();
        Audio.Speed = _world.SoundSpeed;
        double before = _swings == 0 ? Swing.Length : SwingAt(0), now = SwingAt(1);
        bool ready = _swings == 0 || now >= Swing.Length;
        if ((input.Pressed & SwitchButtons) != 0) _fullNext = !_fullNext;
        if (ready && (input.Pressed & StrikeButtons) != 0)
        {
            _full = _fullNext;
            _swings++;
            _start = _fighter.Time;
            _world.EndSlowMotion();
            SetUp();
            (before, now) = (0, 0);
        }
        if (before < Swing.Strike && now >= Swing.Strike) Emit(new("whoosh", "sword"));
        if (!_struck && _swings > 0 && now >= Swing.Contact) Hit();

        for (int i = 0; i < _world.Ticks; i++) Fall();
        _bendBefore = _bend;
        _zoomBefore = _zoom;
        Wobble.Step(ref _bend, ref _bendSpeed, 0, _full ? _fighter.Seconds : 0);
        new Spring(3).Step(ref _zoom, ref _zoomSpeed, _full && _world.Slowed ? 1 : 0, 1 / 60f);
        _camera.Tick(new(new(.05f, -.42f, .72f)));
        _shake.Tick();
    }

    private void Hit()
    {
        _struck = true;
        _cutAt = _world.Time;
        // Down along the cut, away from the fighter and to their left.
        var way = Vector3.Normalize(new(.75f, -.35f, .35f));
        var half = new Vector3(Radius * .7f, (Top - Cut) / 2, Radius * .7f);
        _piece = _physics.Add(RigidMotion.Dynamic, [RigidShape.Box(half, density: 90)], _pieceNow.Position, friction: .7f);
        _physics.SetVelocity(_piece, new(.95f, 1.5f, .45f), new(.8f, .3f, -3.4f));
        Emit(new("cut", "straw"));
        if (!_full) return;
        _seed = (uint)_dice.NextBits();
        _fighter.HitStop(7);
        _world.HitStop(4, .05f);
        _world.SlowMotion(.18f, hold: 70, enter: 3, leave: 45);
        _shake.Add(Blow, 1, push: way * .05f);
        _bendSpeed = 2.4f;
        Emit(new("boom", "straw"));
    }

    private void Fall()
    {
        _pieceBefore = _pieceNow;
        if (_piece < 0) return;
        float speed = _physics[_piece].Velocity.Y;
        _physics.Step();
        var body = _physics[_piece];
        _pieceNow = new(body.Position, body.Orientation);
        if (speed < -1 && body.Velocity.Y > speed + 1 && _landed++ < 3) Emit(new("land", "straw"));
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind == "cut" ? _full ? new(.9f, .6f, 220) : new(.3f, .3f, 90) : null;

    public override AudioListener Listener => new(_camera.Pose.Eye, Vector3.Normalize(Vector3.Cross(_camera.Pose.Target - _camera.Pose.Eye, Vector3.UnitY)));

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "whoosh" => new(Whoosh, Straw + Vector3.UnitY, ReferenceDistance: 3),
        "cut" => new(Slice, Straw + Vector3.UnitY, ReferenceDistance: 3),
        "boom" => new(Boom, Straw + Vector3.UnitY, ReferenceDistance: 4) { KeepSpeed = true },
        "land" => new(Thud, _pieceNow.Position, Volume: .6f, ReferenceDistance: 3),
        _ => null
    };

    public override void Loops(AudioLoops loops) =>
        loops.Add("fire", new(Fire, View.Brazier, Volume: .8f, ReferenceDistance: 2, Group: AudioGroup.Ambience));

    public override JsonObject State => new()
    {
        ["swing"] = new JsonObject { ["count"] = _swings, ["at"] = Q((float)SwingAt(1)), ["effects"] = _full, ["cut"] = _struck },
        ["time"] = new JsonObject { ["world"] = Math.Round(_world.Time, 4), ["rate"] = Q(_world.Rate), ["fighter"] = Q(_fighter.Rate), ["sound"] = Q(_world.SoundSpeed) },
        ["straw"] = new JsonObject
        {
            ["x"] = Q(_pieceNow.Position.X), ["y"] = Q(_pieceNow.Position.Y), ["z"] = Q(_pieceNow.Position.Z), ["bend"] = Q(_bend), ["landings"] = _landed
        },
        ["camera"] = new JsonObject { ["shaking"] = !_shake.Still }
    };

    private static float Q(float n) => MathF.Round(n, 3);

    /// <summary>The camera with its shake. A game with settings passes the player's strength here.</summary>
    internal CameraPose Aim(Scene scene, float aspect, float blend)
    {
        var steady = _camera.PoseAt(blend);
        steady = steady with { FieldOfView = steady.FieldOfView * (1 - .2f * (_zoomBefore + (_zoom - _zoomBefore) * blend)) };
        var pose = _shake.Apply(steady, blend, 1);
        scene.ViewProjection = pose.ViewProjection(aspect);
        scene.CameraShot = _camera.Shot;
        return pose;
    }

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
