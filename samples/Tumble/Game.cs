using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Figure;

namespace MantisProject;

/// <summary>
/// A figure climbs stairs and is knocked down by thrown balls: backward down the stairs, sideways on the landing
/// and again while it gets up. Each time it goes limp, finds a free place to stand and walks on.
/// </summary>
public sealed class ProjectGame : Game
{
    public const int Length = 2100;
    private const float Dt = Physics3D.TickSeconds, BallSpeed = 9;
    // Horizontal impulse on the collider that topples the figure, in mass · units/s.
    private const float Toppling = .06f;
    private static readonly SkinnedModel Rig = Build();
    private static readonly AnimatorGraph Graph = new(Rig, [new("z", ParameterKind.Float), new("back", ParameterKind.Trigger), new("front", ParameterKind.Trigger)],
        [new("body",
        [
            new("move", new BlendSpace("z", "z", [new("idle", Vector2.Zero), new("walk", new(WalkSpeed))]) { MatchSpeed = true }),
            new("back", new ClipMotion("back")) { Loop = false }, new("front", new ClipMotion("front")) { Loop = false }
        ],
        [
            new(null, "back", 0, Condition.IsTrue("back")), new(null, "front", 0, Condition.IsTrue("front")),
            new("back", "move", .25f) { ExitTime = .99f }, new("front", "move", .25f) { ExitTime = .99f }
        ])]);

    private readonly Animator _animator = Graph.CreateAnimator();
    private readonly BodyIk _ik = new(Rig, "hips", ["spine", "chest"],
    [
        new("left foot", "thigh.L", "shin.L", "foot.L", Vector3.UnitZ) { Contact = new(0, -Ankle, .05f) },
        new("right foot", "thigh.R", "shin.R", "foot.R", Vector3.UnitZ) { Contact = new(0, -Ankle, .05f) },
    ]);
    private readonly FootPlanter _feet;
    private readonly Bone[] _shown = new Bone[Rig.Bones.Count];
    // The previous tick, for drawing: its pose, the balls and the camera's focus.
    private readonly Bone[] _before = new Bone[Rig.Bones.Count];
    private readonly JointPose[] _ballsBefore = new JointPose[3];
    private Vector3 _focusBefore;
    private readonly SkinPose _pose = Rig.CreatePose(SkinningMode.Gpu);
    private readonly Vector3[] _joints = new Vector3[Rig.Bones.Count];
    private readonly int[] _balls = new int[3];
    private RigidWorld _world = null!;
    private Ragdoll _ragdoll = null!;
    private CharacterMotor _motor = null!;
    private Matrix4x4 _placement = Matrix4x4.Identity;
    private Vector3 _focus;
    private int _guard, _thrown, _falls, _fastest;
    private float _speed, _pace, _yaw, _air, _step;
    private View? _view;

    public ProjectGame() => _feet = new FootPlanter(_ik, ["left foot", "right foot"]);

    public override string Title => "Tumble";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    /// <summary>The ragdoll's bodies and the shown joints, for the regression test.</summary>
    public RigidWorld World => _world;
    public Ragdoll Ragdoll => _ragdoll;
    public ReadOnlySpan<Vector3> Joints => _joints;
    public CharacterMotor Motor => _motor;

    protected override void OnReset()
    {
        _world = new RigidWorld { AngularDamping = .3f };
        foreach (var s in Course.Solids) _world.Add(RigidMotion.Static, [RigidShape.Box(s.HalfSize)], s.Center, friction: .7f);
        _motor = new(Vector3.Zero, new(.2f, .85f, .2f));
        // While upright, one box is all that touches the world. It moves like the motor and nothing pushes it.
        _guard = _world.Add(RigidMotion.Kinematic, [RigidShape.Box(_motor.HalfSize)], Vector3.UnitY * _motor.HalfSize.Y);
        for (int i = 0; i < _balls.Length; i++)
        {
            _balls[i] = _world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(Course.Radius, density: 1.5f)], new(0, -5, 0), restitution: .2f);
            _world.SetEnabled(_balls[i], false);
        }
        _ragdoll = new(_world, Rig, Parts());
        _animator.Reset();
        _feet.Reset();
        _speed = _pace = _yaw = _air = 0;
        _thrown = _falls = _fastest = 0;
        _focus = new(0, .95f, 0);
        Pose();
        _shown.CopyTo(_before, 0);
        _focusBefore = _focus;
        _step = 0;
    }

    protected override void OnTick(GameInput input)
    {
        bool upright = _ragdoll.Mode != RagdollMode.Limp;
        var before = _motor.Feet;
        if (upright) Walk();
        Throw();

        // The collider takes the hit. The ragdoll then receives exactly the impulse that the ball lost.
        _world.SetPose(_guard, before + Vector3.UnitY * _motor.HalfSize.Y, Quaternion.Identity);
        _world.SetVelocity(_guard, (_motor.Feet - before) / Dt);
        Span<Vector3> speeds = stackalloc Vector3[_balls.Length];
        for (int i = 0; i < speeds.Length; i++) speeds[i] = _world[_balls[i]].Velocity;
        // Read after the throw, so a new ball starts from the hand.
        for (int i = 0; i < _balls.Length; i++) _ballsBefore[i] = At(i);
        _world.Step();
        if (upright)
        {
            foreach (var (ball, was) in _balls.Zip(speeds.ToArray()))
            {
                var now = _world[ball];
                if (!now.Enabled) continue;
                var gap = Vector3.Abs(now.Position - _world[_guard].Position) - _motor.HalfSize;
                var impulse = (was - now.Velocity) * now.Mass * new Vector3(1, 0, 1);
                if (MathF.Max(gap.X, MathF.Max(gap.Y, gap.Z)) > Course.Radius + .05f || impulse.Length() < Toppling) continue;
                if (_ragdoll.Mode != RagdollMode.Limp) Fall();
                _ragdoll.Push(impulse, now.Position);
            }
        }
        else if (_ragdoll.Rest.Still > .4f || _ragdoll.Time > 5) Rise();
        Pose();
    }

    private void Walk()
    {
        bool gettingUp = _animator.State() != "move";
        // Turn back to the course before walking on.
        if (!gettingUp) _yaw -= Math.Clamp(_yaw, -2.5f * Dt, 2.5f * Dt);
        bool walk = Tick > 60 && !gettingUp && MathF.Abs(_yaw) < .3f && _motor.Feet.Z < Course.End;
        _speed += Math.Clamp((walk ? WalkSpeed : 0) - _speed, -3 * Dt, 3 * Dt);
        float back = Math.Clamp(-_motor.Feet.X, -1, 1) * _speed * .6f;
        _motor.Traverse(new(back, _speed), Course.Solids, stepHeight: .2f);
        _air = _motor.Grounded ? 0 : _air + Dt;
        float pace = new Vector2(_motor.Velocity.X, _motor.Velocity.Z).Length();
        _pace += Math.Clamp(pace - _pace, -8 * Dt, 8 * Dt);
        _animator.SetFloat("z", _pace);
    }

    // Down the stairs at the fifth step, from the side on the landing, and once more while getting up from that.
    private void Throw()
    {
        var feet = _motor.Feet;
        Vector3? from = _thrown switch
        {
            0 when _ragdoll.Mode == RagdollMode.Animated && feet.Z > Course.FirstStair + 4 * Course.Tread => new(.05f, 1.25f, 2.6f),
            1 when _ragdoll.Mode == RagdollMode.Animated && feet.Z > 6 => new(-2.6f, 1.2f, .05f),
            2 when _falls == 2 && _animator.State() != "move" && _animator.StateTime() > .45 => new(1.8f, .7f, .6f),
            _ => null
        };
        if (from is not { } offset) return;
        int ball = _balls[_thrown++];
        var aim = new Vector3(0, offset.Y, 0) - offset;
        _world.SetPose(ball, feet + offset, Quaternion.Identity);
        // Lead the walk and lift the throw against gravity.
        float time = aim.Length() / BallSpeed;
        _world.SetVelocity(ball, aim / time + _motor.Velocity * new Vector3(1, 0, 1) + new Vector3(0, 9.81f * .5f * time, 0));
        _world.SetEnabled(ball, true);
        Emit(new("throw", "ball"));
    }

    private void Fall()
    {
        _ragdoll.Fall();
        _world.SetEnabled(_guard, false);
        _falls++;
        _speed = _pace = 0;
        Emit(new("fall", "figure"));
    }

    private void Rise()
    {
        var rest = _ragdoll.Rest;
        var forward = rest.Facing * LieBehind;
        // Prefer the place where the clip ends. Otherwise take the nearest one to the hips.
        if (!Physics3D.FindStanding(rest.Hips + forward, _motor.HalfSize, .4f, .35f, .6f, Course.Solids, [], [], out var feet) &&
            !Physics3D.FindStanding(rest.Hips, _motor.HalfSize, 1.5f, .35f, 1, Course.Solids, [], [], out feet)) return;
        _ragdoll.Rise();
        _motor = new(feet, _motor.HalfSize);
        _world.SetEnabled(_guard, true);
        _yaw = rest.Yaw;
        _air = 0;
        _feet.Reset();
        _animator.SetTrigger(rest.FaceUp ? "back" : "front");
        _animator.SetFloat("z", 0);
        Emit(new("rise", "figure", rest.FaceUp ? "back" : "front"));
    }

    private JointPose At(int ball) => new(_world[_balls[ball]].Position, _world[_balls[ball]].Orientation);

    private static Matrix4x4 Local(Bone bone) =>
        Matrix4x4.CreateFromQuaternion(bone.Rotation) * Matrix4x4.CreateTranslation(bone.Translation);

    // Keep the last pose, but measured from this tick's placement. Rising moves the placement at once while the body
    // stays where it lies, so blending the two placements would throw the body across the landing.
    private void Rebase(Matrix4x4 last)
    {
        var hips = Local(_before[Hips]) * Local(_before[0]) * last;
        Matrix4x4.Invert(Local(_shown[0]) * _placement, out var here);
        _before[0] = _shown[0];
        if (Matrix4x4.Decompose(hips * here, out _, out var turn, out var at))
            _before[Hips] = _before[Hips] with { Translation = at, Rotation = turn };
    }

    private void Pose()
    {
        _shown.CopyTo(_before, 0);
        _focusBefore = _focus;
        var last = _placement;
        _animator.Update(Dt);
        _animator.Evaluate(_shown);
        var root = Matrix4x4.CreateRotationY(_yaw) * Matrix4x4.CreateTranslation(_motor.Feet);
        bool limp = _ragdoll.Mode == RagdollMode.Limp;
        if (!limp)
        {
            // The feet hold the ground once the body is over them.
            bool stands = _animator.State() == "move" || _animator.StateTime() > .62;
            _feet.Update(_shown, root, Course.Ground, stands && _air < .25f, Dt);
            _placement = _feet.Placement;
        }
        _ragdoll.Apply(_shown, _placement);
        if (!limp) _ik.Solve(_shown, _placement, _feet.Goals);
        _ragdoll.Track(_shown, _placement);
        Rebase(last);

        _ik.Solve(_shown, _pose, _placement, []);
        _step = 0;
        for (int i = 0; i < _joints.Length; i++)
        {
            var p = (_pose.BoneWorld(i) * _placement).Translation;
            // The root has no body and moves to the new place at once.
            if (Tick > 0 && i > 0) Longer(Vector3.Distance(p, _joints[i]), i);
            _joints[i] = p;
        }
        _focus = Vector3.Lerp(_focus, _joints[Hips], .08f);
    }

    private void Longer(float moved, int bone)
    {
        if (moved > _step) (_step, _fastest) = (moved, bone);
    }

    private static double Q(float v) => Math.Round(v, 4);

    public override JsonObject State
    {
        get
        {
            var hips = _joints[Hips];
            var rest = _ragdoll.Rest;
            var state = new JsonObject
            {
                ["figure"] = new JsonObject
                {
                    ["mode"] = _ragdoll.Mode.ToString().ToLowerInvariant(), ["clip"] = _animator.State(), ["falls"] = _falls,
                    ["x"] = Q(hips.X), ["y"] = Q(hips.Y), ["z"] = Q(hips.Z), ["largestStep"] = Q(_step), ["fastest"] = Rig.Bones[_fastest].Name
                },
                ["collider"] = new JsonObject
                {
                    ["enabled"] = _world[_guard].Enabled, ["x"] = Q(_motor.Feet.X), ["y"] = Q(_motor.Feet.Y), ["z"] = Q(_motor.Feet.Z)
                },
                ["body"] = new JsonObject { ["still"] = Q(rest.Still), ["faceUp"] = rest.FaceUp, ["enabled"] = _world[_ragdoll.Bodies[0]].Enabled },
                ["world"] = new JsonObject { ["digest"] = _world.Digest().ToString("x16") }
            };
            var balls = new JsonObject();
            for (int i = 0; i < _thrown; i++)
            {
                var p = _world[_balls[i]].Position;
                balls[$"{i + 1}"] = new JsonObject { ["x"] = Q(p.X), ["y"] = Q(p.Y), ["z"] = Q(p.Z) };
            }
            state["balls"] = balls;
            return state;
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _view ??= new(Rig);
        return _view.Draw(_before, _shown, blend, _placement,
            Enumerable.Range(0, _thrown).Select(i => JointPose.Lerp(_ballsBefore[i], At(i), blend)), Vector3.Lerp(_focusBefore, _focus, blend), aspect);
    }
}
