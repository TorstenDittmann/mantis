using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Climber;

namespace MantisProject;

/// <summary>
/// A figure with an idle and a flat walk crosses stairs, a ramp and rubble, climbs a ladder, mantles and turns a
/// valve wheel with both hands until the wheel slides out of reach and back.
/// </summary>
public sealed class ProjectGame : Game
{
    public const int Length = 1500;
    private const float Dt = Physics3D.TickSeconds, Stand = Course.WheelZ - .42f;
    private static readonly SkinnedModel Rig = Build();
    private static readonly AnimatorGraph Graph = new(Rig, [new("x", ParameterKind.Float), new("z", ParameterKind.Float)],
        [new("body", [new("move", new BlendSpace("x", "z", [new("idle", Vector2.Zero), new("walk", new(0, WalkSpeed))]) { MatchSpeed = true })], [])]);
    // Fingers point toward the wall and slightly up.
    private static readonly Quaternion Grip = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -1.9f);

    private readonly Animator _animator = Graph.CreateAnimator();
    private readonly BodyIk _ik = Solver(Rig);
    private readonly FootPlanter _feet;
    private readonly LimbReach[] _reach = [new(0, .3f), new(1, .3f), new(2, .32f), new(3, .32f)];
    private readonly IkGoal[] _goals = new IkGoal[4];
    private readonly Bone[] _animated = new Bone[Rig.Bones.Count];
    // The solved pose and the props of the previous and the current tick. Draw blends them.
    private Bone[] _before = new Bone[Rig.Bones.Count], _solved = new Bone[Rig.Bones.Count];
    private Matrix4x4 _lastPlacement = Matrix4x4.Identity;
    private JointPose _lastWheel;
    private readonly SkinPose _pose = Rig.CreatePose(SkinningMode.Gpu);
    private readonly Vector3[] _joints = new Vector3[Rig.Bones.Count];
    private CharacterMotor _motor = new(Vector3.Zero, new(.2f, .85f, .2f));
    private TraversalMode _mode;
    private Matrix4x4 _placement = Matrix4x4.Identity;
    private JointPose _wheel;
    private float _speed, _pace, _back, _step, _air;
    private int _arrived, _fastest;
    private View? _view;

    public ProjectGame() => _feet = new FootPlanter(_ik, ["left foot", "right foot"]);

    public override string Title => "Scramble";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Length;
    public override Replay<GameInput> Replay { get; } = new([new(Length, GameInput.None)]);

    protected override void OnReset()
    {
        _motor = new(Vector3.Zero, _motor.HalfSize);
        _mode = _motor.Mode;
        _animator.Reset();
        _feet.Reset();
        foreach (var r in _reach) r.Reset();
        _speed = _pace = _back = _step = _air = 0;
        _arrived = _fastest = 0;
        Pose();
        _solved.CopyTo(_before, 0);
        (_lastPlacement, _lastWheel) = (_placement, _wheel);
        _step = 0;
    }

    protected override void OnTick(GameInput input)
    {
        // Walk, and hold on to whatever stops the walk. The motor climbs and mantles from there.
        bool walk = Tick > 60 && _motor.Feet.Z < Stand;
        float target = walk ? WalkSpeed : 0;
        _speed += Math.Clamp(target - _speed, -3 * Dt, 3 * Dt);
        bool wall = _motor.Feet.Z > Course.Wall - .5f && _motor.Feet.Z < Course.Wall;
        var step = _motor.Move(new(new(0, _motor.Mode == TraversalMode.Walking ? _speed : WalkSpeed), Grab: wall),
            Course.Solids, [], Course.Ramps, new ClimbSettings { ClimbSpeed = .55f, MantleSpeed = 1.1f, ArmLength = .62f });
        if (step.Mode != _mode) Emit(new("mode", "climber", step.Mode.ToString().ToLowerInvariant()));
        _mode = step.Mode;
        if (_arrived == 0 && !walk && Tick > 60)
        {
            _arrived = Tick;
            Emit(new("arrived", "climber"));
        }
        bool attached = _mode is TraversalMode.Climbing or TraversalMode.Hanging;
        // Leave room for the knees between the body and the wall.
        float back = attached ? .2f : 0;
        _back += Math.Clamp(back - _back, -.8f * Dt, .8f * Dt);
        _air = _motor.Grounded ? 0 : _air + Dt;
        // The motor stops dead at the wall. The stride fades over a few ticks.
        float pace = _mode == TraversalMode.Walking ? new Vector2(_motor.Velocity.X, _motor.Velocity.Z).Length() : 0;
        _pace += Math.Clamp(pace - _pace, -8 * Dt, 8 * Dt);
        _animator.SetFloat("z", _pace);
        _animator.Update(Dt);
        Pose();
    }

    private void Pose()
    {
        (_before, _solved) = (_solved, _before);
        (_lastPlacement, _lastWheel) = (_placement, _wheel);
        _animator.Evaluate(_animated);
        var feet = _motor.Feet;
        var root = Matrix4x4.CreateTranslation(feet - Vector3.UnitZ * _back);
        // Falling off a stair's edge is still walking. Only a longer fall lets go of the ground.
        bool grounded = _mode == TraversalMode.Walking && _air < .25f;
        _feet.Update(_animated, root, Course.Ground, grounded, Dt);
        _placement = _feet.Placement;

        // The wheel turns back and forth, then slides out of reach and returns.
        float t = _arrived == 0 ? 0 : (Tick - _arrived) * Dt;
        float Ramp(float from, float to) => Smooth(Math.Clamp((t - from) / (to - from), 0, 1));
        float slide = 1.5f * (Ramp(4, 5.2f) - Ramp(6.2f, 7.4f));
        _wheel = new(new(0, Course.Top + 1.12f, Course.WheelZ + slide),
            Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .8f * MathF.Sin(1.8f * MathF.Max(0, t - .8f)) * (1 - Ramp(3.4f, 4))));

        bool climbing = _mode is TraversalMode.Climbing or TraversalMode.Hanging;
        for (int i = 0; i < 4; i++)
        {
            bool foot = i < 2, left = i % 2 == 0;
            float side = left ? -1 : 1;
            JointPose? hold = null;
            if (_mode == TraversalMode.Climbing || foot && climbing)
            {
                // A hand moves with the opposite foot.
                var rung = Course.Ladder.Hold(feet.Y, foot ? .3f : 1.45f, side * (foot ? .1f : .19f), left == foot ? 0 : .5f);
                hold = new(rung.Position + (foot ? new(0, .015f, 0) : default), foot ? Quaternion.Identity : Grip);
            }
            else if (!foot && _motor.Hands.Holding) hold = new(left ? _motor.Hands.Left : _motor.Hands.Right, Grip);
            else if (!foot && _arrived != 0) hold = _wheel.Child(new(-side * Course.Rim, 0, 0), pitch: -MathF.PI / 2);
            var goal = _reach[i].Update(hold, Dt);
            // Knees and elbows point outward on the ladder.
            if (goal.Weight > 0 && foot) goal = goal with { Pole = new Vector3(-side * .8f, .2f, 1) };
            _goals[i] = foot ? goal.Over(_feet.Goals[i]) : goal;
        }
        _animated.CopyTo(_solved, 0);
        _ik.Solve(_solved.AsSpan(), _placement, _goals);
        _pose.Blend(_solved, _solved, 1);

        _step = 0;
        for (int i = 0; i < _joints.Length; i++)
        {
            var p = (_pose.BoneWorld(i) * _placement).Translation;
            float moved = Tick > 0 ? Vector3.Distance(p, _joints[i]) : 0;
            if (moved > _step) (_step, _fastest) = (moved, i);
            _joints[i] = p;
        }
    }

    private static float Smooth(float t) => t * t * (3 - 2 * t);
    private static double Q(float v) => Math.Round(v, 4);

    public override JsonObject State
    {
        get
        {
            var limbs = new JsonObject();
            for (int i = 0; i < 4; i++)
            {
                var c = _ik.Contacts[i];
                var limb = new JsonObject
                {
                    ["x"] = Q(c.Position.X), ["y"] = Q(c.Position.Y), ["z"] = Q(c.Position.Z),
                    ["weight"] = Q(c.Weight), ["error"] = Q(c.Error), ["reachable"] = c.Reachable
                };
                if (i < 2)
                {
                    var f = _feet.Contacts[i];
                    (limb["planted"], limb["gap"], limb["drift"]) = (f.Planted, Q(f.Gap), Q(f.Drift));
                }
                limbs[_ik.Limbs[i].Name] = limb;
            }
            var p = _motor.Feet;
            return new()
            {
                ["climber"] = new JsonObject
                {
                    ["y"] = Q(p.Y), ["z"] = Q(p.Z), ["mode"] = _mode.ToString().ToLowerInvariant(), ["hipShift"] = Q(_ik.HipShift.Length()),
                    ["largestStep"] = Q(_step), ["fastest"] = Rig.Bones[_fastest].Name
                },
                ["wheel"] = new JsonObject { ["z"] = Q(_wheel.Position.Z) },
                ["limbs"] = limbs
            };
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        _view ??= new(Rig);
        return _view.Draw(_before, _solved, blend, Matrix4x4.Lerp(_lastPlacement, _placement, blend),
            JointPose.Lerp(_lastWheel, _wheel, blend), aspect);
    }
}
