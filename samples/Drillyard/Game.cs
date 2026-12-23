using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Mannequin;

namespace MantisProject;

/// <summary>
/// A mannequin runs a drill on a training yard: walk, strafe, run, jump, crouch, reload and backpedal,
/// always while turning. Then three mannequins stop, turn back and change direction together, each animated in another
/// way. Everything advances in the fixed tick, so a seek restores the same poses.
/// </summary>
public sealed class ProjectGame : Game, ICheckpointableGame
{
    public const int DrillLength = 1380, Length = DrillLength + Trial.Length;
    private const float Dt = 1 / 60f, Accel = 5, Gravity = 9.81f, Launch = 3.3f;

    // Seconds from the start, the drill's local velocity (+X is the mannequin's left, +Z its front),
    // the turn rate in radians per second (positive turns left) and the crouch flag.
    public static readonly (float At, string Name, Vector2 Velocity, float Turn, bool Crouch)[] Drill =
    [
        (0, "idle", default, 0, false),
        (1.5f, "walk", new(0, WalkSpeed), .5f, false),
        (5, "strafe", new(-WalkSpeed, 0), -.6f, false),
        (8, "run", new(0, RunSpeed), .45f, false),
        (12, "crouch", new(0, CrouchSpeed), -.5f, true),
        (15, "reload", new(0, WalkSpeed), .6f, false),
        (18, "backpedal", new(0, -WalkSpeed), -.4f, false),
        (20, "pivot", default, .8f, false),
        (21.5f, "rest", default, 0, false),
    ];
    public const int JumpTick = 600, ReloadTick = 924;

    /// <summary>What the matched runner of the trial searches, for the smoke test to measure.</summary>
    public static MotionDatabase TrialMotions => Trial.Database;

    private static readonly SkinnedModel Rig = Build();
    private static readonly AnimatorGraph Graph = Drillbook(Rig);
    private readonly Animator _animator = Graph.CreateAnimator();
    // Gameplay reads joints from a palette-only pose. Drawing deforms its own pose.
    private readonly SkinPose _probe = Rig.CreatePose(SkinningMode.Gpu);
    private readonly FootSlide _left = new(Ankle + .004f), _right = new(Ankle + .004f);
    private readonly Vector3[] _prints = new Vector3[180];
    // Rig-space joint rotations and positions of the previous tick, to measure how far a tick moves the pose.
    private readonly Quaternion[] _turns = new Quaternion[Rig.Bones.Count];
    private readonly Vector3[] _joints = new Vector3[Rig.Bones.Count];
    // The pose and placement of the previous and the current tick. Draw blends them.
    private Bone[] _before = new Bone[Rig.Bones.Count], _bones = new Bone[Rig.Bones.Count];
    private Vector3 _lastPosition;
    private float _lastYaw;
    private float _stepDegrees, _stepMeters;
    private Vector3 _position, _leftFoot, _rightFoot;
    private Vector2 _velocity;
    private float _yaw, _rise;
    private bool _grounded = true;
    private int _printCount;
    private string _segment = "idle";
    private readonly Trial _trial = new();
    private readonly (int Lane, Vector3 At)[] _steps = new (int, Vector3)[180];
    private int _stepCount;
    private Yard? _yard;

    public override string Title => "Drillyard";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    internal static AnimatorGraph Drillbook(SkinnedModel rig)
    {
        BlendPoint P(string clip, float x, float z) => new(clip, new(x, z));
        var move = new BlendSpace("vx", "vz", [
            P("idle", 0, 0),
            P("walk_fwd", 0, WalkSpeed), P("walk_back", 0, -WalkSpeed), P("walk_left", WalkSpeed, 0), P("walk_right", -WalkSpeed, 0),
            P("run_fwd", 0, RunSpeed), P("run_back", 0, -RunSpeed), P("run_left", RunSpeed, 0), P("run_right", -RunSpeed, 0)
        ]) { MatchSpeed = true };
        var crouch = new BlendSpace("vx", "vz", [
            P("crouch_idle", 0, 0), P("crouch_fwd", 0, CrouchSpeed), P("crouch_back", 0, -CrouchSpeed),
            P("crouch_left", CrouchSpeed, 0), P("crouch_right", -CrouchSpeed, 0)
        ]) { MatchSpeed = true };
        var crouched = Condition.IsTrue("crouch");
        var standing = Condition.IsFalse("crouch");
        var landed = Condition.IsTrue("grounded");
        var slow = new Condition("speed", ConditionTest.Less, .5f);
        var body = new AnimatorLayer("body",
        [
            new("move", move), new("crouch", crouch),
            new("jump", new ClipMotion("jump")) { Loop = false },
            new("air", new ClipMotion("air")),
            new("land", new ClipMotion("land")) { Loop = false },
        ],
        [
            new("move", "jump", .15f, Condition.IsTrue("jump")),
            new("crouch", "jump", .15f, Condition.IsTrue("jump")),
            // Keep running until the stride is short enough to crouch into, then keep its phase.
            new("move", "crouch", .3f, crouched, new Condition("speed", ConditionTest.Less, 1.2f)) { MatchPhase = true },
            new("crouch", "move", .3f, standing) { MatchPhase = true },
            // A standing landing plays its own clip. A moving one lands straight into the stride, so the
            // feet never hold still while the body travels, and the impact layer adds the dip.
            new("jump", "land", .06f, landed, slow) { ExitTime = .5f },
            new("jump", "crouch", .15f, landed, crouched) { ExitTime = .5f },
            new("jump", "move", .15f, landed) { ExitTime = .5f },
            new("jump", "air", .12f) { ExitTime = 1 },
            new("air", "land", .06f, landed, slow),
            new("air", "crouch", .15f, landed, crouched),
            new("air", "move", .15f, landed),
            new("land", "crouch", .2f, crouched) { ExitTime = .7f },
            new("land", "move", .2f, standing) { ExitTime = .7f },
        ]);
        var upper = new AnimatorLayer("upper",
        [new("ready", null), new("reload", new ClipMotion("reload")) { Loop = false }],
        [
            new("ready", "reload", .15f, Condition.IsTrue("reload")),
            new("reload", "ready", .25f) { ExitTime = .95f },
        ])
        { Mask = new BoneMask(rig, ("spine", .5f), ("chest", 1)) };
        var impact = new AnimatorLayer("impact",
        [new("none", null), new("impact", new ClipMotion("impact")) { Loop = false }],
        [
            new("none", "impact", .04f, Condition.IsTrue("landed")),
            new("impact", "none", .1f) { ExitTime = .9f },
        ])
        { Blend = LayerBlend.Additive, Mask = new BoneMask(rig, ("spine", 1), ("arm.L", 0), ("arm.R", 0)) };
        return new AnimatorGraph(rig, [
            new("vx", ParameterKind.Float), new("vz", ParameterKind.Float),
            new("crouch", ParameterKind.Bool), new("grounded", ParameterKind.Bool, 1),
            new("speed", ParameterKind.Float), new("jump", ParameterKind.Trigger),
            new("landed", ParameterKind.Trigger), new("reload", ParameterKind.Trigger),
        ], [body, upper, impact]);
    }

    internal static int Segment(int tick)
    {
        int i = Drill.Length - 1;
        while (i > 0 && tick < Drill[i].At * 60 - .5f) i--;
        return i;
    }

    protected override void OnReset()
    {
        _animator.Reset();
        _position = default;
        _velocity = default;
        _yaw = _rise = 0;
        _grounded = true;
        _segment = Drill[0].Name;
        _left.Clear();
        _right.Clear();
        _printCount = _stepCount = 0;
        _trial.Reset();
        Probe();
        Hold();
        Measure();
        _stepDegrees = _stepMeters = 0;
    }

    protected override void OnTick(GameInput input)
    {
        if (Tick > DrillLength)
        {
            if (_trial.Update(Tick - DrillLength) is { } order) Emit(new("order", "trial", order));
            for (int i = 0; i < 3 && Tick % 4 == 0; i++)
            {
                var r = _trial.Runners[i];
                if (r.Left.InContact) _steps[_stepCount++ % _steps.Length] = (i, r.LeftFoot);
                if (r.Right.InContact) _steps[_stepCount++ % _steps.Length] = (i, r.RightFoot);
            }
            return;
        }
        (_before, _bones) = (_bones, _before);
        (_lastPosition, _lastYaw) = (_position, _yaw);
        var drill = Drill[Segment(Tick)];
        var (target, turn, crouch) = (drill.Velocity, drill.Turn, drill.Crouch);
        if (drill.Name != _segment)
        {
            _segment = drill.Name;
            Emit(new("drill", "runner", _segment));
        }

        var change = target - _velocity;
        float limit = Accel * Dt;
        _velocity = change.Length() <= limit ? target : _velocity + Vector2.Normalize(change) * limit;
        _yaw += turn * Dt;
        var world = Vector3.Transform(new Vector3(_velocity.X, 0, _velocity.Y), Matrix4x4.CreateRotationY(_yaw));
        _position += world * Dt;
        if (Tick == JumpTick && _grounded)
        {
            _grounded = false;
            _rise = Launch;
            _animator.SetTrigger("jump");
            Emit(new("jump", "runner"));
        }
        if (!_grounded)
        {
            _rise -= Gravity * Dt;
            _position.Y += _rise * Dt;
            if (_position.Y <= 0)
            {
                _position.Y = 0;
                _rise = 0;
                _grounded = true;
                _animator.SetTrigger("landed");
                Emit(new("land", "runner"));
            }
        }
        if (Tick == ReloadTick)
        {
            _animator.SetTrigger("reload");
            Emit(new("reload", "runner"));
        }

        string before = _animator.State();
        _animator.SetFloat("vx", _velocity.X);
        _animator.SetFloat("vz", _velocity.Y);
        _animator.SetFloat("speed", _velocity.Length());
        _animator.SetBool("crouch", crouch);
        _animator.SetBool("grounded", _grounded);
        _animator.Update(Dt);
        if (_animator.State() != before) Emit(new("state", "runner", _animator.State()));
        Probe();
        Measure();
        _left.Add(_leftFoot, Dt);
        _right.Add(_rightFoot, Dt);
        if (Tick % 4 == 0)
        {
            if (_left.InContact) Print(_leftFoot);
            if (_right.InContact) Print(_rightFoot);
        }
    }

    private void Print(Vector3 p) => _prints[_printCount++ % _prints.Length] = p;

    private static Matrix4x4 Place(Vector3 position, float yaw) =>
        Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(position);

    // After a reset or a restored checkpoint there is no previous tick to blend from.
    private void Hold()
    {
        _bones.CopyTo(_before, 0);
        (_lastPosition, _lastYaw) = (_position, _yaw);
    }

    private void Probe()
    {
        _animator.Evaluate(_bones);
        _probe.Blend(_bones, _bones, 1);
        var placement = Place(_position, _yaw);
        _leftFoot = (_probe.BoneWorld(FootL) * placement).Translation;
        _rightFoot = (_probe.BoneWorld(FootR) * placement).Translation;
    }

    // The largest change of any joint since the last tick, before placement. A transition that pops shows
    // up as a spike against the steady motion around it.
    private void Measure()
    {
        _stepDegrees = _stepMeters = 0;
        for (int i = 0; i < _turns.Length; i++)
        {
            var m = _probe.BoneWorld(i);
            var turn = Quaternion.CreateFromRotationMatrix(m);
            float dot = MathF.Min(1, MathF.Abs(Quaternion.Dot(turn, _turns[i])));
            _stepDegrees = MathF.Max(_stepDegrees, 2 * MathF.Acos(dot) * 180 / MathF.PI);
            _stepMeters = MathF.Max(_stepMeters, Vector3.Distance(m.Translation, _joints[i]));
            _turns[i] = turn;
            _joints[i] = m.Translation;
        }
    }

    private static double Q(float v) => Math.Round(v, 4);
    private static JsonObject Foot(Vector3 p, FootSlide meter) => new()
    {
        ["x"] = Q(p.X), ["y"] = Q(p.Y), ["z"] = Q(p.Z), ["planted"] = meter.InContact,
        ["slide"] = Q(meter.Distance), ["maxSlideSpeed"] = Q(meter.MaxSpeed), ["contacts"] = meter.ContactSamples
    };

    public override JsonObject State
    {
        get
        {
            var weights = new JsonObject();
            foreach (var (name, weight) in _animator.Active()) weights[name] = Q(weight);
            var state = new JsonObject
            {
                ["runner"] = new JsonObject
                {
                    ["x"] = Q(_position.X), ["y"] = Q(_position.Y), ["z"] = Q(_position.Z), ["yaw"] = Q(_yaw),
                    ["vx"] = Q(_velocity.X), ["vz"] = Q(_velocity.Y), ["drill"] = _segment,
                    ["state"] = _animator.State(), ["stateTime"] = Math.Round(_animator.StateTime(), 4),
                    ["blend"] = weights, ["upper"] = _animator.State(1), ["upperWeight"] = Q(UpperWeight())
                },
                ["pose"] = new JsonObject { ["stepDegrees"] = Math.Round(_stepDegrees, 2), ["stepMeters"] = Q(_stepMeters) },
                ["feet"] = new JsonObject { ["left"] = Foot(_leftFoot, _left), ["right"] = Foot(_rightFoot, _right) }
            };
            if (Tick > DrillLength) state["trial"] = _trial.State;
            return state;
        }
    }

    private float UpperWeight()
    {
        float w = 0;
        foreach (var (state, weight) in _animator.Active(1))
            if (state == "reload") w += weight;
        return w;
    }

    public byte[] CaptureCheckpoint()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream))
        {
            var animator = _animator.Capture();
            w.Write(animator.Length);
            w.Write(animator);
            foreach (float f in new[] { _position.X, _position.Y, _position.Z, _velocity.X, _velocity.Y, _yaw, _rise }) w.Write(f);
            w.Write(_grounded);
            w.Write(_segment);
            foreach (var meter in new[] { _left, _right })
            {
                var s = meter.Snapshot;
                foreach (float f in new[] { s.Last.X, s.Last.Y, s.Last.Z, s.Distance, s.MaxSpeed }) w.Write(f);
                w.Write(s.Planted);
                w.Write(s.InContact);
                w.Write(s.ContactSamples);
            }
            w.Write(_stepDegrees);
            w.Write(_stepMeters);
            for (int i = 0; i < _turns.Length; i++)
                foreach (float f in new[] { _turns[i].X, _turns[i].Y, _turns[i].Z, _turns[i].W, _joints[i].X, _joints[i].Y, _joints[i].Z }) w.Write(f);
            w.Write(_printCount);
            foreach (var p in _prints) { w.Write(p.X); w.Write(p.Y); w.Write(p.Z); }
            w.Write(_stepCount);
            foreach (var (lane, p) in _steps) { w.Write(lane); w.Write(p.X); w.Write(p.Y); w.Write(p.Z); }
            _trial.Capture(w);
        }
        return stream.ToArray();
    }

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        _animator.Restore(r.ReadBytes(r.ReadInt32()));
        _position = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        _velocity = new(r.ReadSingle(), r.ReadSingle());
        _yaw = r.ReadSingle();
        _rise = r.ReadSingle();
        _grounded = r.ReadBoolean();
        _segment = r.ReadString();
        foreach (var meter in new[] { _left, _right })
        {
            var last = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            float distance = r.ReadSingle(), max = r.ReadSingle();
            bool planted = r.ReadBoolean(), contact = r.ReadBoolean();
            meter.Snapshot = new(last, planted, contact, distance, max, r.ReadInt32());
        }
        _stepDegrees = r.ReadSingle();
        _stepMeters = r.ReadSingle();
        for (int i = 0; i < _turns.Length; i++)
        {
            _turns[i] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            _joints[i] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        }
        _printCount = r.ReadInt32();
        for (int i = 0; i < _prints.Length; i++) _prints[i] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        _stepCount = r.ReadInt32();
        for (int i = 0; i < _steps.Length; i++) _steps[i] = (r.ReadInt32(), new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
        _trial.Restore(r);
        Probe();
        Hold();
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _yard ??= new(Rig);
        if (Tick > DrillLength)
            return _yard.DrawTrial(_trial, blend, aspect, (float)TickAt(blend) / 60, _steps.AsSpan(0, Math.Min(_stepCount, _steps.Length)));
        int count = Math.Min(_printCount, _prints.Length);
        var position = Vector3.Lerp(_lastPosition, _position, blend);
        return _yard.Draw(_before, _bones, blend, Place(position, float.Lerp(_lastYaw, _yaw, blend)), position,
            (float)TickAt(blend) / 60, aspect, _prints.AsSpan(0, count));
    }
}
