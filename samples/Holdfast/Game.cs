using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;

namespace MantisProject;

/// <summary>Something hard met something hard. The view raises dust there and the ear hears it.</summary>
internal readonly record struct Blow(int Tick, int Body, Vector3 Point, Vector3 Normal, float Force);

/// <summary>Climb to the bell of a tower that is still coming down.</summary>
public sealed partial class ProjectGame : CommandGame
{
    public const float RunSpeed = 3.1f, WalkSpeed = 1.4f;
    private const int Fade = 36, Curtain = 460, JumpMemory = 7;
    private const double Grain = 1.0 / 4096;
    internal static readonly CapsuleSettings Body = new()
    {
        Radius = .28f, Height = 1.75f, MaxSlope = 1.2f, Climb = new() { StepHeight = .3f, MantleSpeed = 2.1f, ShimmySpeed = .9f, JumpSpeed = 4.7f, ArmLength = .75f }
    };

    private Tower _tower = null!;
    private CharacterCapsule _climber = null!;
    private Figure _figure = null!;
    private CameraDirector _camera = null!;
    private readonly CameraShake _shake = new();
    private readonly List<Blow> _blows = [];
    private int[] _loud = [];
    private double _yaw, _pitch;
    private float _facing;
    private int _jump, _low, _fading, _falls, _aloft;
    private TraversalStep _step;

    public override string Title => "Holdfast";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Jump";
    public override bool IsComplete => _tower.RungAt >= 0 && Tick >= RungTick + Curtain;

    internal Tower Tower => _tower;
    internal CharacterCapsule Climber => _climber;
    internal Figure Figure => _figure;
    internal CameraDirector Camera => _camera;
    internal CameraShake Shaking => _shake;
    internal IReadOnlyList<Blow> Blows => _blows;
    internal double Yaw => _yaw;
    internal bool Hanging => _climber.Mode == TraversalMode.Hanging;
    internal int RungTick { get; private set; }
    internal float Facing => _facing;
    internal TraversalStep Latest => _step;
    /// <summary>1 while the picture is black between a fall and the next try.</summary>
    internal float Dark => _fading > 0 ? 1 - Math.Abs(_fading - Fade / 2) / (Fade / 2f) : 0;

    protected override void OnReset()
    {
        _tower = new();
        _climber = new(_tower.World, Tower.Rests[0].Feet, Body);
        // Everything finds its place before anybody looks.
        for (int i = 0; i < 90; i++) _tower.World.Step();
        (_yaw, _pitch, _facing) = (Snap(Tower.Rests[0].Yaw), Snap(.2), MathF.PI + (float)Tower.Rests[0].Yaw);
        (_jump, _low, _fading, _falls, _aloft, _step, RungTick) = (0, 0, 0, 0, 0, default, 0);
        _loud = new int[_tower.World.Count];
        _blows.Clear();
        _shake.Clear();
        _figure = new(_tower.World, _climber, _facing);
        _camera = new(Framing, Focus, (float)_yaw, (float)_pitch, Clearance);
        KeepPoses(true);
    }

    private static double Snap(double angle) => Math.Round(angle / Grain) * Grain;

    private static readonly CameraRig Framing = CameraRig.Orbit(5.6f, 1.35f) with { MinPitch = -.7f, MaxPitch = 1.2f, FieldOfView = 1.02f, FollowHalfLife = .09f, RecoverHalfLife = .35f, Radius = .22f };

    private CameraFocus Focus => new(_climber.Feet);

    // The camera stays out of everything that stands still. A slab that flies past does not push it.
    private float Clearance(Vector3 origin, Vector3 direction, float distance, float radius) =>
        _tower.World.CastShape(RigidShape.Sphere(radius), origin, origin + direction * distance, out var hit, filter: new() { Dynamic = false }) ? hit.Fraction * distance : distance;

    protected override void OnCommand(PlayerCommand input)
    {
        KeepPoses(false);
        _yaw = Snap(_yaw - input.LookX);
        _pitch = Math.Clamp(Snap(_pitch - input.LookY), -.7, 1.2);
        if (_fading == 0 && (input.Pressed & Reload) != 0) _fading = Fade;
        if (_fading > 0 && --_fading == Fade / 2) Return();
        Climb(_fading > 0 ? default : input);

        float tremor = _tower.Tremor;
        string? broke = _tower.Step(_climber.Feet);
        if (broke == "bell") RungTick = Tick;
        if (broke != null) Emit(new(broke == "bell" ? "rang" : "broke", broke));
        ReadContacts();
        Read(_poses);
        int steps = _figure.Steps;
        _figure.Update(_climber, _step, _facing);
        if (_figure.Steps != steps) Emit(new("step", "climber", OnWood ? "wood" : "stone"));

        if (_tower.Tremor > tremor + .5f) Emit(new("tremor", "tower"));
        tremor = _tower.Tremor;
        _shake.Sustain(Rumbling, tremor);
        _shake.Tick();
        _camera.Look((float)_yaw, (float)_pitch);
        _camera.Tick(Focus);
    }

    private static readonly Shake Rumbling = Shake.Tremor with { Move = new(.022f, .034f, .014f), Turn = new(.007f, .005f, .009f) };

    private void Climb(PlayerCommand input)
    {
        // Yaw zero looks along -Z, with +X on the right.
        var (sin, cos) = Exact.SinCos(_yaw);
        float x = (float)input.MoveX, y = (float)input.MoveY, length = MathF.Sqrt(x * x + y * y);
        if (length > 1) (x, y) = (x / length, y / length);
        float speed = (input.Held & Crouch) != 0 ? WalkSpeed : RunSpeed;
        var wish = new Vector2(cos * x - sin * y, -sin * x - cos * y) * speed;

        _jump = (input.Pressed & Jump) != 0 ? JumpMemory : Math.Max(0, _jump - 1);
        bool attached = _climber.Mode != TraversalMode.Walking, jump = _jump > 0 && _climber.Grounded;
        // In a jump or a fall the hands take whatever they reach. From the ground, or for a small bounce, they need a word.
        _aloft = _climber.Grounded ? 0 : _aloft + 1;
        bool grab = _aloft > 9 || attached || (input.Held & (Jump | Interact)) != 0;
        bool drop = (input.Pressed & Crouch) != 0;
        // Hanging, a jump is a pull up.
        if (attached && _jump > 0) wish = new Vector2(-_climber.WallNormal.X, -_climber.WallNormal.Z) * speed;
        var before = _climber.Mode;
        float fall = _climber.Velocity.Y;
        bool air = !_climber.Grounded && !attached;
        _step = _climber.Move(new(wish, jump, grab, drop));
        if (jump)
        {
            _jump = 0;
            _aloft = 9;
            Emit(new("jumped", "climber"));
        }
        if (_climber.Mode != before && _climber.Mode == TraversalMode.Hanging) Emit(new("grabbed", "climber"));
        if (_climber.Mode != before && _climber.Mode == TraversalMode.Mantling) Emit(new("pulled", "climber"));
        if (air && _climber.Grounded && fall < -2.5f) Emit(new("landed", "climber", fall < -7 ? "hard" : null));

        Face(wish);
        Note();
    }

    private bool OnWood => _climber.Ground == _tower.Hanging || _climber.Ground == _tower.Stair || _climber.Ground == _tower.Wheel || Array.IndexOf(_tower.Floors, _climber.Ground) >= 0;

    private void Face(Vector2 wish)
    {
        _facing += _climber.Turned;
        float target = _facing;
        if (_climber.Mode != TraversalMode.Walking) target = MathF.Atan2(-_climber.WallNormal.X, -_climber.WallNormal.Z);
        else if (wish.LengthSquared() > .05f) target = MathF.Atan2(wish.X, wish.Y);
        float turn = MathF.IEEERemainder(target - _facing, MathF.Tau);
        _facing += Math.Clamp(turn * .2f, -.2f, .2f);
    }

    /// <summary>Note new places to return to, and falls that need them.</summary>
    private void Note()
    {
        int rest = _tower.Reached;
        var feet = _climber.Feet;
        if (_climber.Grounded && _climber.Mode == TraversalMode.Walking)
        {
            int ground = _climber.Ground, at = Array.IndexOf(_tower.Floors, ground) + 2;
            if (at < 2) at = ground == _tower.Mound && feet.Y > 2.35f ? 1 : 0;
            if (at > rest)
            {
                _tower.Reach(at);
                Emit(new("reached", Tower.Rests[at].Name));
                return;
            }
        }
        float under = Tower.Rests[rest].Feet.Y - feet.Y;
        _low = rest >= 2 && under > 1.4f && (_climber.Grounded || _climber.Mode != TraversalMode.Walking) ? _low + 1 : 0;
        if (_fading == 0 && (_low > 30 || under > 5.5f || _climber.Squeezed > .12f))
        {
            _fading = Fade;
            _falls++;
            Emit(new("fell", "climber"));
        }
    }

    private void Return()
    {
        var rest = Tower.Rests[_tower.Reached];
        _climber.Place(rest.Feet);
        _low = 0;
        _yaw = Snap(rest.Yaw);
        _pitch = Snap(.25);
        _facing = MathF.PI + rest.Yaw;
        _camera.Look((float)_yaw, (float)_pitch);
        _camera.Cut(null, Focus);
        _figure.Reset(_climber, _facing);
        KeepPoses(true);
    }

    private void ReadContacts()
    {
        var world = _tower.World;
        if (_blows.Count > 400) _blows.RemoveRange(0, 200);
        for (int i = 0; i < world.ContactCount; i++)
        {
            var c = world.Contact(i);
            if (c.Speed < 1.6f || c.Impulse < .08f) continue;
            int body = world[c.BodyA].Motion == RigidMotion.Dynamic ? c.BodyA : c.BodyB;
            if (_loud[body] > 0 && Tick - _loud[body] < 14) continue;
            _loud[body] = Tick;
            float force = c.Impulse * c.Speed;
            _blows.Add(new(Tick, body, c.Point, c.Normal, force));
            if (force > .5f) Emit(new("knock", $"body-{body}"));
        }
    }

    // Poses of all bodies one tick back and now. Draw blends them.
    private JointPose[] _posesBefore = [], _poses = [];

    private void KeepPoses(bool both)
    {
        int count = _tower.World.Count;
        if (_poses.Length != count) (_posesBefore, _poses) = (new JointPose[count], new JointPose[count]);
        if (both) Read(_poses);
        _poses.CopyTo(_posesBefore, 0);
    }

    private void Read(JointPose[] poses)
    {
        for (int i = 0; i < poses.Length; i++) poses[i] = new(_tower.PoseOf(i, out var turn), turn);
    }

    internal JointPose Pose(int id, float blend)
    {
        // A stone that was picked up and dropped again did not fly there.
        if (Vector3.DistanceSquared(_posesBefore[id].Position, _poses[id].Position) > 4) return _poses[id];
        return JointPose.Lerp(_posesBefore[id], _poses[id], blend);
    }

    private static double Q(float v) => Math.Round(v, 4);

    public override JsonObject State
    {
        get
        {
            var feet = _climber.Feet;
            var bell = _tower.BellAngle;
            return new()
            {
                ["climber"] = new JsonObject
                {
                    ["x"] = Q(feet.X), ["y"] = Q(feet.Y), ["z"] = Q(feet.Z), ["mode"] = _climber.Mode.ToString().ToLowerInvariant(),
                    ["grounded"] = _climber.Grounded, ["ground"] = GroundName(), ["falls"] = _falls
                },
                ["tower"] = new JsonObject
                {
                    ["rest"] = Tower.Rests[_tower.Reached].Name, ["tremor"] = Q(_tower.Tremor), ["bell"] = Q(bell), ["rung"] = _tower.RungAt >= 0,
                    ["physics"] = _tower.World.Digest().ToString("x16"), ["capsule"] = _climber.Digest().ToString("x16")
                }
            };
        }
    }

    private string GroundName()
    {
        int g = _climber.Ground;
        if (!_climber.Grounded || g < 0) return "none";
        return g == _tower.Mound ? "mound" : g == _tower.Tipper ? "slab" : g == _tower.Hanging ? "floor" : g == _tower.Stair ? "stair" : g == _tower.Wheel ? "wheel"
            : g == _tower.Leaning ? "wall" : Array.IndexOf(_tower.Floors, g) is >= 0 and var at ? Tower.Rests[at + 2].Name : "stone";
    }
}
