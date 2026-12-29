using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The Expedition. Walk up a stony ridge before dawn, climb a cliff while the sun rises, and stand above the clouds. The
/// camera comes close to her face on the summit, and the player can take over in any moment. A flag at the cairn ends it.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private const float Dt = 1f / TicksPerSecond;
    private const float Stroke = .54f, HaulSpeed = .62f;
    /// <summary>Ticks after the flag is up.</summary>
    private const int Rest = 330;
    private static readonly Vector3 Body = new(.24f, .88f, .24f);

    private enum Mode { Walk, Climb, Mantle, Haul }

    /// <summary>The wind before sunrise. It blows across the ridge, away from the sun.</summary>
    public static WeatherTimeline Weather { get; } = new(315, new WeatherKey(0) { Wind = new(-4.2f, -1.1f), Gusts = 1 });

    private static readonly CameraRig Follow = new()
    {
        PivotOffset = new(0, 1.45f, 0), Distance = 3.1f, Shoulder = new(.45f, .1f), FieldOfView = .92f, MinPitch = -.8f, MaxPitch = 1.2f, Radius = .18f, Near = .08f, Far = 9000
    };
    private static readonly CameraRig Climbing = Follow with { PivotOffset = new(0, 1.25f, .1f), Distance = 3.0f, Shoulder = new(.2f, .1f), FieldOfView = .95f, FollowHalfLife = .12f };
    private static readonly CameraRig Raising = Follow with { PivotOffset = new(-.3f, 1.75f, 0), Distance = 4.4f, Shoulder = new(.4f, 0) };

    private static readonly CameraRig Ending = Follow with { PivotOffset = new(-.4f, 2.1f, 0), Distance = 6.2f, Shoulder = new(.6f, 0), FollowHalfLife = .3f };

    private readonly record struct Bookmark(string Name, Vector3 Eye, Vector3 Aim, float FieldOfView);

    private static Vector3 On(float x, float z, float up) => new(x, Peak.Height(x, z) + up, z);
    /// <summary>Fixed cameras for reviewing the same picture again. Tab shows the nearest one.</summary>
    private static readonly Bookmark[] Bookmarks =
    [
        new("start", On(4.2f, 45.5f, .8f), On(.8f, 49.5f, 1.2f), .9f),
        new("ridge", On(-6.4f, 24, 1.1f), On(-1.5f, 28, 1.1f), .9f),
        new("foot", On(4.6f, 7.5f, .9f), new(0, Peak.Foot + 2.2f, 1), .95f),
        new("wall", new(5.6f, Peak.Foot + 6.4f, 5.4f), new(.1f, Peak.Foot + 5.4f, .3f), .8f),
        new("edge", new(4.3f, Peak.Crest + 1.5f, .9f), new(.3f, Peak.Crest + .2f, -.9f), .8f),
        new("cairn", On(5.6f, -20.2f, .7f), new(Peak.Cairn.X - .7f, Peak.Crest + 3.9f, Peak.Cairn.Y), .85f),
    ];

    private static readonly IkLimb[] Limbs = MakeLimbs();
    private static readonly int[] Ends = [.. Limbs.Select(l => Climber.Model.FindBone(l.End))];
    /// <summary>The pole beside the cairn. She stands south of it, and the halyard runs down on her side.</summary>
    internal static readonly Vector3 Pole = new(Peak.Cairn.X - 1.15f, Peak.Height(Peak.Cairn.X - 1.15f, Peak.Cairn.Y + .5f), Peak.Cairn.Y + .5f);
    internal const float PoleHeight = 4.7f, FlagWidth = 1.5f, FlagHeight = .95f, FlagLow = 1.75f, FlagHigh = 4.55f;
    private static readonly Vector3 Stand = new(Pole.X, Peak.Height(Pole.X, Pole.Z + .42f), Pole.Z + .42f);

    private readonly Terrain _terrain = new(Peak.Height, cellSize: .5f, capacity: 256, maxSlope: 1.2f);
    private readonly Animator _animator = Climber.Graph.CreateAnimator();
    private readonly BodyIk _ik = new(Climber.Model, "pelvis", ["spine_01", "spine_02", "spine_03"],
        [Leg("left foot", "l"), Leg("right foot", "r")]) { MaxHipShift = .2f };
    private readonly BodyIk _grip = new(Climber.Model, "pelvis", ["spine_01", "spine_02", "spine_03"], Limbs) { MaxHipShift = .16f, MaxSpineTurn = .3f };
    private readonly Grip _body = new();
    private readonly FootPlanter _feet;
    private readonly Dress _dress = new();
    private readonly Face _face = Climber.Faces.CreateFace(new Blinking("blink", 3.4f, 11));
    private readonly TimelinePlayer _scene = new();
    private readonly Bone[] _animated = new Bone[Climber.Model.Bones.Count], _held = new Bone[Climber.Model.Bones.Count];
    private Bone[] _bonesBefore = new Bone[Climber.Model.Bones.Count], _bones = new Bone[Climber.Model.Bones.Count];
    private float[] _shapesBefore = new float[Climber.Model.Morphs.Count], _shapes = new float[Climber.Model.Morphs.Count];
    private Matrix4x4 _placeBefore, _place;
    private readonly CameraDirector _camera;
    // What stops her, and the part of it that stops the camera. The pole and the cairn are too thin for that.
    private readonly List<PhysicsBox> _solids = [], _stones = [];
    private readonly List<ScatterPoint> _found = [];
    private CharacterMotor _motor = new(default, Body);
    private Ascent? _ascent;
    private Mode _mode;
    private View? _view;
    private float _yaw, _pitch, _heading, _stride, _walked, _hour, _progress, _breath, _effort, _focus, _focusBefore, _calm;
    private Vector2 _lean;
    private Vector3 _gaze, _shift, _mantleFrom, _mantleTo, _lipL, _lipR, _head, _headBefore;
    private Vector3 _haulFrom;
    private float _hauled, _haulHeading;
    private int _mantle, _haulTick, _fade, _fadeLength, _bookmark, _cuts, _flagTick, _takeover, _takeovers, _sceneTick, _climbs;
    private bool _fixed, _sceneDone, _released, _topped, _spent;
    private Ring _from, _shown;
    private CameraPose _last;
    // The worst of the visit, for the checks.
    private float _worstHold, _worstGap, _worstStep, _worstTurn, _worstSlip, _worstInside;
    private readonly int[] _planted = new int[2];
    private readonly Vector3[] _sole = new Vector3[2];
    private int _plants;
    // What she leaves behind, for the picture: prints in the snow, breath and what her boots and hands stir up.
    internal readonly record struct Print(Vector3 At, float Heading, float Snow, int Tick, bool Left);
    internal readonly record struct Puff(Vector3 At, Vector3 Way, Vector3 Wind, int Tick, float Size, float Thick, float Life, float Fall);
    private readonly List<Print> _prints = [];
    private readonly List<Puff> _puffs = [];
    internal IReadOnlyList<Print> Prints => _prints;
    internal IReadOnlyList<Puff> Puffs => _puffs;

    public ProjectGame()
    {
        _feet = new(_ik, ["left foot", "right foot"]);
        _camera = new(Follow, default, 0, 0, CameraProbes.Combine(CameraProbes.Boxes(_stones), CameraProbes.Rays(
            (Vector3 origin, Vector3 direction, float distance, out float hit, out Vector3 normal) =>
            {
                // On the cliff only the ground below counts, and Clear keeps the camera above that.
                (hit, normal) = (distance, Vector3.UnitY);
                if (_mode is Mode.Climb or Mode.Mantle) return false;
                bool found = _terrain.Raycast(origin, direction, distance, out var ground);
                (hit, normal) = (ground.Distance, ground.Normal);
                return found;
            })));
        Audio[AudioGroup.Ambience] = .8f;
    }

    /// <summary>A leg that touches the ground with the middle of its sole.</summary>
    private static IkLimb Leg(string name, string side)
    {
        var ankle = Dress.World(CollectionsMarshal.AsSpan([.. Climber.Model.Bones]), Climber.Model.FindBone("foot_" + side));
        Matrix4x4.Invert(ankle, out var local);
        return new(name, "thigh_" + side, "calf_" + side, "foot_" + side, Vector3.UnitZ)
        {
            Contact = Vector3.Transform(new(ankle.Translation.X, 0, ankle.Translation.Z + .05f), local),
            Normal = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, local)), Forward = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, local))
        };
    }

    private static IkLimb[] MakeLimbs()
    {
        var bones = Climber.Model.Bones;
        // Boots stand on the tips of their soles.
        Vector3 Toe(string side)
        {
            Matrix4x4 ankle = Dress.World(CollectionsMarshal.AsSpan([.. bones]), Climber.Model.FindBone("foot_" + side)), ball = Dress.World(CollectionsMarshal.AsSpan([.. bones]), Climber.Model.FindBone("ball_" + side));
            Matrix4x4.Invert(ankle, out var local);
            return Vector3.Transform(new(ball.Translation.X, .012f, ball.Translation.Z + .060f), local);
        }
        return
        [
            new("left hand", "upperarm_l", "lowerarm_l", "hand_l", new(.7f, -1, -.3f)) { Contact = Grip.Knuckle(0) },
            new("right hand", "upperarm_r", "lowerarm_r", "hand_r", new(-.7f, -1, -.3f)) { Contact = Grip.Knuckle(1) },
            new("left foot", "thigh_l", "calf_l", "foot_l", new(.6f, .2f, 1)) { Contact = Toe("l") },
            new("right foot", "thigh_r", "calf_r", "foot_r", new(-.6f, .2f, 1)) { Contact = Toe("r") },
        ];
    }

    public override string Title => "The Expedition";
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => _flagTick > 0 && Tick >= _flagTick + Rest;
    public override Replay<PlayerCommand> CommandReplay { get; } = Route.Record();
    internal Terrain Terrain => _terrain;
    internal Dress Clothes => _dress;
    /// <summary>The hour of the day, which follows how far she has come and not the clock.</summary>
    internal float Hour => _hour;
    internal float FlagTop(float blend) => FlagLow + _hauledBefore + (_hauled - _hauledBefore) * blend;
    internal float GripOnLine(float blend) => float.Lerp(_onLineBefore, _onLine, blend);
    internal float PullAt(float blend) => float.Lerp(_hauledBefore, _hauled, blend) / Stroke;
    private float _hauledBefore, _onLine, _onLineBefore;
    internal float Raised => (_hauled) / (FlagHigh - FlagLow);
    internal bool Hauling => _mode == Mode.Haul;
    /// <summary>What the player can do now, for the interface.</summary>
    internal string? Hint => _scene.Playing ? _sceneTick is > 70 and < 240 ? "MOVE TO TAKE OVER" : null
        : _mode == Mode.Haul && Raised < 1 ? _hauled < .3f ? "FORWARD  RAISE THE FLAG" : null
        : Tick < 300 && _walked < 3 ? "WASD  WALK      SHIFT  RUN" : _mode == Mode.Climb && _ascent!.Moves < 6 ? "WASD  CLIMB" : null;

    protected override void OnReset()
    {
        foreach (var tile in _terrain.Tiles.ToArray()) _terrain.Unload(tile);
        _terrain.Stream(new(0, 14), 74);
        _motor = new(On(Peak.Start.X, Peak.Start.Y, 0), Body);
        _animator.Reset();
        _feet.Reset();
        _body.Reset();
        _scene.Stop();
        _face.Restore(Climber.Faces.CreateFace(new Blinking("blink", 3.4f, 11)).Capture());
        _ascent = null;
        _mode = Mode.Walk;
        _pitch = _stride = _walked = _progress = _breath = _effort = _focus = _focusBefore = _calm = _hauled = _hauledBefore = 0;
        _onLine = _onLineBefore = 0;
        _lean = default;
        _worstHold = _worstGap = _worstStep = _worstTurn = _worstSlip = _worstInside = 0;
        _prints.Clear();
        _puffs.Clear();
        _plants = _planted[0] = _planted[1] = 0;
        _yaw = -.25f;
        _heading = -.3f;
        _hour = Hours(0);
        _eyes = _gaze = -Vector3.UnitZ;
        _gazeAt = "far";
        _gust = 0;
        Array.Clear(_shapes);
        _shift = default;
        _mantle = _haulTick = _fade = _cuts = _flagTick = _takeovers = _climbs = 0;
        _takeover = _sceneTick = -1;
        _bookmark = -1;
        _fixed = _sceneDone = _released = _topped = _spent = false;
        Surround();
        Pose(default);
        _bones.CopyTo(_bonesBefore, 0);
        _shapes.CopyTo(_shapesBefore, 0);
        _placeBefore = _place;
        _dress.Reset(_bones, _place, Weather.Wind(0) with { Velocity = Weather.Wind(0).Velocity * Gale() }, this);
        _camera.Look(-_yaw, 0);
        _camera.Cut(Follow, new(_motor.Feet));
        _last = _camera.Pose;
        _headBefore = _head = _motor.Feet + new Vector3(0, 1.62f, 0);
    }

    protected override void OnCommand(PlayerCommand command)
    {
        _yaw = command.AbsoluteLook ? (float)command.LookX : _yaw + (float)command.LookX;
        _pitch = Math.Clamp(command.AbsoluteLook ? (float)command.LookY : _pitch + (float)command.LookY, -1.1f, .8f);
        var stick = new Vector2((float)command.MoveX, (float)command.MoveY);
        if (stick.LengthSquared() > 1) stick = Vector2.Normalize(stick);
        // The stick that raised the flag has to come back before it moves her again.
        _spent &= stick.Length() > .2f;
        if (_spent) stick = default;
        var before = _motor.Feet;
        Surround();
        (_bonesBefore, _bones) = (_bones, _bonesBefore);
        (_shapesBefore, _shapes) = (_shapes, _shapesBefore);
        _placeBefore = _place;
        _hauledBefore = _hauled;
        _headBefore = _head;

        Act(command, stick);
        var feet = _mode switch
        {
            Mode.Walk => Walk(command, stick),
            Mode.Climb => Climb(stick),
            Mode.Mantle => Mantle(),
            _ => Haul(command, stick)
        };
        float pace = (feet - before).Length() / Dt;
        _onLineBefore = _onLine;
        _onLine = _mode == Mode.Haul ? Ease(14, 40, _haulTick) : Max(0, _onLine - Dt * 5);
        Live(feet, pace);
        _animator.Update(Dt);
        Pose(feet);
        _dress.Step(_bones, _place, Weather.Wind(Tick) with { Velocity = Weather.Wind(Tick).Velocity * Gale() }, _mode == Mode.Climb ? Wall.Body(_place.Translation.X, _place.Translation.Y - Peak.Rock + .5f) - .14f : null, this);
        Vapor();
        Film(command, feet);
        if (_flagTick > 0 && Tick == _flagTick + Rest) Emit(new("complete", "summit"));
    }

    /// <summary>A storm crosses the open ridge. The cliff breaks it at its foot, and it grows again on the way up.</summary>
    internal float Gale() => float.Lerp(float.Lerp(.75f, 1.45f, Math.Clamp((_motor.Feet.Y - Peak.Foot) / 10, 0, 1)), 2.1f, Ease(8, 22, _motor.Feet.Z));

    private static float Hours(float progress) => float.Lerp(5.94f, 7.0f, progress);

    /// <summary>The body's work: breath, warmth and the hour that follow what she has done.</summary>
    private void Live(Vector3 feet, float pace)
    {
        float work = _mode is Mode.Climb or Mode.Mantle ? .45f + .5f * Min(1, pace / .5f) : _mode == Mode.Haul ? .5f : pace > 2 ? .7f : pace > .3f ? .35f : .12f;
        _effort += (work - _effort) * (1 - Exp(-Dt / (work > _effort ? 2.5f : 7)));
        float before = _breath - Floor(_breath);
        _breath += Dt * float.Lerp(.22f, .55f, _effort);
        float now = _breath - Floor(_breath);
        if (now < before) Emit(new("breath", "climber", "in"));
        else if (before < .44f && now >= .44f) Emit(new("breath", "climber", "out"));
        float up = Math.Clamp((Peak.Start.Y - feet.Z) / (Peak.Start.Y - 2), 0, 1) * .34f;
        if (_mode is Mode.Climb or Mode.Mantle || _topped) up = .34f + .33f * Math.Clamp((feet.Y - Peak.Foot) / (Peak.Crest - Peak.Foot), 0, 1);
        if (_topped) up += .33f * Math.Clamp((Peak.Edge(0) - feet.Z) / 23, 0, 1);
        _progress = Max(_progress, up);
        _hour += (Hours(_progress) - _hour) * (1 - Exp(-Dt / 1.5f));
    }

    // ---- What she does

    private void Turn(float to, float speed) => _heading = Ring.Wrap(_heading + Math.Clamp(Ring.Wrap(to - _heading), -speed * Dt, speed * Dt));

    /// <summary>Freeze the pose of the last tick and let the new one replace it over some ticks.</summary>
    private void Blend(int ticks)
    {
        _bonesBefore.CopyTo(_held, 0);
        _fade = _fadeLength = ticks;
    }

    private void Act(PlayerCommand command, Vector2 stick)
    {
        if (_scene.Playing)
        {
            _released |= stick.Length() < .2f;
            bool take = _released && stick.Length() > .35f || (command.Pressed & (PlayerButtons.Use | PlayerButtons.Interact | PlayerButtons.Jump)) != 0;
            if (take && _sceneTick > 0) Release(true);
            return;
        }
        var feet = _motor.Feet;
        var here = new Vector2(feet.X, feet.Z);
        if (_mode == Mode.Walk && _topped && !_sceneDone && Vector2.Distance(here, Peak.Outlook) < 1.1f)
        {
            _scene.Play(Closeup.Scene);
            _sceneDone = true;
            _released = false;
            _sceneTick = 0;
            _fixed = false;
            Emit(new("scene", "sunrise", "begins"));
        }
        else if (_mode == Mode.Walk && _topped && _flagTick == 0 && Vector2.Distance(here, new(Stand.X, Stand.Z)) < .75f && stick.Y > -.2f)
        {
            _mode = Mode.Haul;
            (_haulTick, _haulFrom, _haulHeading) = (0, feet, _heading);
            _animator.SetBool("hauling", true);
            _camera.Blend(Raising, .9f);
            Emit(new("grabbed", "halyard"));
        }
    }

    private void Release(bool taken)
    {
        if (taken)
        {
            _takeover = 0;
            _takeovers++;
            _from = _shown;
            _scene.Stop();
        }
        _face.Express(null, 1, .5f);
        _sceneTick = -1;
        Emit(new("scene", "sunrise", taken ? "taken" : "ends"));
    }

    private Vector3 Walk(PlayerCommand command, Vector2 stick)
    {
        var wish = new Vector2(Sin(_yaw), -Cos(_yaw)) * stick.Y + new Vector2(Cos(_yaw), Sin(_yaw)) * stick.X;
        float most = (command.Held & PlayerButtons.Sprint) != 0 ? Climber.RunSpeed : Climber.WalkSpeed;
        var before = _motor.Feet;
        float? face = null;
        if (_scene.Playing)
        {
            // She walks the last steps to the best view by herself.
            var way = Peak.Outlook - new Vector2(before.X, before.Z);
            wish = way.Length() < .06f || _scene.Tick > 90 ? default : way * Min(1.6f, .8f / way.Length());
            most = .8f;
            if (wish.Length() < .35f) face = Closeup.Facing;
        }
        // The edge of the world: the ridge falls off steeply beyond it.
        var velocity = Fence(before, wish * most);
        // Snow and loose stones slow her down.
        velocity *= 1 - .18f * Peak.Snow(before.X, before.Z);
        _motor.Traverse(velocity, CollectionsMarshal.AsSpan(_solids), stepHeight: .32f, acceleration: 26, terrain: _terrain);
        var feet = _motor.Feet;
        var pace = new Vector2(feet.X - before.X, feet.Z - before.Z) / Dt;
        _walked += pace.Length() * Dt;
        if (face is { } toward) Turn(toward, 2.4f);
        else if (pace.Length() > .15f && wish != default) Turn(Atan2(pace.X, -pace.Y), 5);
        if (pace.Length() > .2f)
        {
            int last = (int)(_stride * 2);
            _stride += pace.Length() / float.Lerp(1.5f, 2.16f, Math.Clamp((pace.Length() - Climber.WalkSpeed) / 1.6f, 0, 1)) * Dt;
            if ((int)(_stride * 2) != last) Emit(new("step", "climber", Peak.Snow(feet.X, feet.Z) > .5f ? "snow" : Peak.Ground.Find(_terrain, feet.X, feet.Z).Name));
        }
        _animator.SetFloat("vz", Min(pace.Length(), Climber.RunSpeed));

        // Push against the cliff to take hold of it.
        if (!_topped && wish.Y < -.45f && Abs(feet.X) < Ascent.Sides + .25f && feet.Z - Wall.Body(feet.X, Peak.Foot - Peak.Rock + .5f) < Climber.Reach + .42f && _motor.Grounded)
        {
            Span<Vector3> limbs = stackalloc Vector3[4];
            for (int i = 0; i < 4; i++) limbs[i] = Vector3.Transform(Limbs[i].Contact, Dress.World(_bonesBefore, Ends[i]) * _placeBefore) - new Vector3(0, Peak.Rock, 0);
            _ascent = new(new(Math.Clamp(feet.X, -Ascent.Sides, Ascent.Sides), 0), feet.Y - Peak.Rock, feet.Z, limbs);
            _mode = Mode.Climb;
            _climbs++;
            _shift = new(feet.X - _ascent.Place.X, 0, 0);
            _animator.SetBool("climbing", true);
            Blend(20);
            _camera.Blend(Climbing, 1.2f);
            Emit(new("grabbed", "wall"));
        }
        return feet;
    }

    private Vector2 Fence(Vector3 p, Vector2 v)
    {
        if (!_topped)
        {
            float side = 8.5f;
            if (p.X > side && v.X > 0 || p.X < -side && v.X < 0) v.X = 0;
            if (p.Z > Peak.Start.Y + 4 && v.Y > 0) v.Y = 0;
            return v;
        }
        if (p.X > 9 && v.X > 0 || p.X < -7 && v.X < 0) v.X = 0;
        if (p.Z < -31 && v.Y < 0 || p.Z > Peak.Edge(p.X) - .45f && v.Y > 0) v.Y = 0;
        return v;
    }

    private float Lip(float x, out float z)
    {
        // The first place from the front where the rock is as high as the summit.
        for (z = 1.4f; z > -2.4f; z -= .05f)
            if (Wall.Above(x, z) is { } top && Peak.Rock + top > Peak.Crest - .42f) return Max(Peak.Rock + top, z < Peak.Edge(x) ? Peak.Height(x, z) : 0);
        z = Peak.Edge(x);
        return Peak.Height(x, z - .05f);
    }

    private Vector3 Climb(Vector2 stick)
    {
        var a = _ascent!;
        float ground = _motor.Feet.Y;
        float lip = Lip(a.Place.X, out _), most = lip - ground - 1.57f;
        a.Step(stick, most, Dt);
        if (a.Took >= 0) Emit(new("hold", a.Took switch { 0 => "left hand", 1 => "right hand", 2 => "left foot", _ => "right foot" }, a.Limbs[a.Took].Ledge > .02f ? "ledge" : "rock"));
        // Snow and grit fall from the ledge that she takes.
        if (a.Took >= 0)
            for (int i = 0; i < 5; i++)
                Stir(a.Limbs[a.Took].At + new Vector3((Hash(Tick, i) - .5f) * .12f, Peak.Rock - .01f, .03f), new((Hash(Tick, i + 9) - .5f) * .4f, -.1f, .25f + .3f * Hash(Tick, i + 20)), .012f + .016f * Hash(Tick, i + 30), .16f, .8f, 2.2f);
        _animator.SetFloat("lean", Math.Clamp((a.Limbs[0].At.Y - a.Limbs[1].At.Y) / .36f, -1, 1));
        Turn(0, 4);
        var feet = new Vector3(a.Place.X, ground + a.Place.Y, a.Out + _body.Press);
        if (a.Place.Y >= most - .02f && stick.Y > .3f)
        {
            _mode = Mode.Mantle;
            _mantle = 0;
            _mantleFrom = feet;
            float x = a.Place.X;
            _lipL = new(x - .24f, Lip(x - .24f, out float zl) + .015f, 0) { Z = zl - .04f };
            _lipR = new(x + .24f, Lip(x + .24f, out float zr) + .015f, 0) { Z = zr - .04f };
            float to = Min(Peak.Edge(x) - .5f, Min(zl, zr) - .3f);
            _mantleTo = new(x, Peak.Height(x, to), to);
            _animator.SetBool("mantling", true);
            _animator.SetBool("climbing", false);
            Emit(new("reached", "edge"));
        }
        else if (a.Place.Y <= .02f && stick.Y < -.3f && a.Speed < .1f)
        {
            // Back on the ground.
            _mode = Mode.Walk;
            _ascent = null;
            _motor = new(feet with { Y = _terrain.Height(feet.X, feet.Z) }, Body);
            _animator.SetBool("climbing", false);
            _animator.SetFloat("vz", 0);
            _feet.Reset();
            Blend(24);
            _camera.Blend(Follow, 1);
            Emit(new("released", "wall"));
        }
        return feet;
    }

    private Vector3 Mantle()
    {
        _mantle++;
        float u = Math.Clamp(_mantle * Dt / Climber.MantleSeconds, 0, 1), went = u * Climber.MantlePath;
        float up = Min(1, went / Climber.MantleRise), on = Math.Clamp((went - Climber.MantleRise * .86f) / (Climber.MantlePath - Climber.MantleRise * .86f), 0, 1);
        on = on * on * (3 - 2 * on);
        var feet = new Vector3(_mantleTo.X, float.Lerp(_mantleFrom.Y, _mantleTo.Y, up), float.Lerp(_mantleFrom.Z, _mantleTo.Z, on));
        if (u < 1) return feet;
        _mode = Mode.Walk;
        _topped = true;
        _motor = new(_mantleTo with { Y = _terrain.Height(_mantleTo.X, _mantleTo.Z) }, Body);
        _animator.SetBool("mantling", false);
        _animator.SetFloat("vz", 0);
        _feet.Reset();
        Blend(16);
        _camera.Blend(Follow, 1.4f);
        Emit(new("reached", "summit"));
        return _motor.Feet;
    }

    private Vector3 Haul(PlayerCommand command, Vector2 stick)
    {
        const int Near = 40;
        _haulTick++;
        float t = Math.Clamp(_haulTick / (float)Near, 0, 1);
        t = t * t * (3 - 2 * t);
        _heading = _haulHeading + Ring.Wrap(0 - _haulHeading) * t;
        var feet = Vector3.Lerp(_haulFrom, Stand, t);
        feet.Y = _terrain.Height(feet.X, feet.Z);
        _animator.SetFloat("vz", t is > .05f and < .95f ? .5f : 0);
        float whole = FlagHigh - FlagLow;
        if (_haulTick > Near && _flagTick == 0)
        {
            bool pull = stick.Y > .3f || (command.Held & (PlayerButtons.Use | PlayerButtons.Interact)) != 0;
            int stroke = (int)(_hauled / Stroke);
            // Every stroke starts slowly and ends slowly.
            float part = _hauled / Stroke - stroke;
            if (pull) _hauled = Min(whole, _hauled + HaulSpeed * (.45f + 1.0f * Sin(PI * part)) * Dt);
            if ((int)(_hauled / Stroke) != stroke) Emit(new("pull", "halyard"));
            if (_hauled >= whole)
            {
                _flagTick = Tick;
                Emit(new("raised", "flag"));
            }
        }
        float s = _hauled / Stroke;
        int k = (int)s;
        _animator.SetFloat("pull", k % 2 == 0 ? s - k : 1 - (s - k));
        // She may walk away before the flag is up, and after it.
        if ((_haulTick > Near && stick.Y < -.4f || _flagTick > 0 && Tick > _flagTick + 50) && _mode == Mode.Haul)
        {
            _mode = Mode.Walk;
            _motor = new(feet with { Z = feet.Z + (_flagTick > 0 ? 0 : .02f) }, Body);
            _animator.SetBool("hauling", false);
            _animator.SetFloat("vz", 0);
            Blend(26);
            _spent = true;
            _camera.Blend(_flagTick == 0 ? Follow : Ending, _flagTick == 0 ? .8f : 4);
            Emit(new("released", "halyard"));
        }
        return feet;
    }

    private void Tread(Vector3 at, bool left)
    {
        foreach (var p in _prints) if (p.Left == left && Tick - p.Tick < 90 && Vector3.DistanceSquared(p.At, at) < .04f) return;
        if (_prints.Count == 260) _prints.RemoveAt(0);
        float snow = Ease(.30f, .62f, Peak.Snow(at.X, at.Z));
        _prints.Add(new(at with { Y = _terrain.Height(at.X, at.Z) }, _heading + (left ? -.10f : .10f), snow, Tick, left));
        // Powder and grit jump up in front of the boot.
        for (int i = 0; i < 4; i++)
            Stir(at + new Vector3((Hash(Tick, i) - .5f) * .14f, .03f, (Hash(Tick, i + 9) - .5f) * .14f),
                new Vector3(Sin(_heading) * .7f + Hash(Tick, i + 20) - .5f, .35f + .5f * Hash(Tick, i + 30), -Cos(_heading) * .7f + Hash(Tick, i + 40) - .5f), .05f + .05f * snow, .10f + .26f * snow, .75f, .9f);
    }

    private void Stir(Vector3 at, Vector3 way, float size, float thick, float life, float fall)
    {
        if (_puffs.Count == 160) _puffs.RemoveAt(0);
        _puffs.Add(new(at, way, Weather.Wind(Tick).At(at) * Gale(), Tick, size, thick, life, fall));
    }

    // Warm air leaves her mouth in the second half of every breath.
    private void Vapor()
    {
        _puffs.RemoveAll(p => Tick - p.Tick > p.Life * 60);
        float phase = _breath - Floor(_breath);
        if (phase is < .46f or > .86f || Tick % 3 != 0) return;
        var head = Dress.World(_bones, Climber.Head) * _place;
        var front = Vector3.Normalize(Vector3.TransformNormal(Vector3.Transform(Vector3.UnitZ, Quaternion.Inverse(Rests[Climber.Head])), head));
        var up = Vector3.Normalize(Vector3.TransformNormal(Vector3.Transform(Vector3.UnitY, Quaternion.Inverse(Rests[Climber.Head])), head));
        float hard = Sin(PI * (phase - .46f) / .40f);
        Stir(head.Translation + front * .115f - up * .035f, front * (.7f + .8f * _effort) * hard - up * .18f + new Vector3(0, .04f, 0), .022f, (.13f + .13f * _effort) * hard, 1.5f, -.05f);
    }

    // Everything solid within reach of the body and of the camera behind it.
    private void Surround()
    {
        Vector2 here = new(_motor.Feet.X, _motor.Feet.Z), reach = new(4.6f);
        _solids.Clear();
        foreach (var scatter in (ReadOnlySpan<TerrainScatter>)[Peak.Boulders, Peak.Stones])
        {
            _found.Clear();
            scatter.Collect(_terrain, here - reach, here + reach, _found);
            foreach (var stone in _found)
                if (stone.Scale > .3f) _solids.Add(new(stone.Position + new Vector3(0, .2f * stone.Scale, 0), new Vector3(.62f, .55f, .62f) * stone.Scale));
        }
        if (_mode == Mode.Walk && !_topped && here.Y < 7)
            for (int i = -20; i < 20; i++)
            {
                float x = (i + .5f) * .5f, front = Abs(x) < 4.9f ? Wall.Body(x, Peak.Foot - Peak.Rock + .6f) + .08f : 1.7f;
                _solids.Add(new(new(x, Peak.Foot + 1.5f, front - 2), new(.25f, 3, 2)));
            }
        _stones.Clear();
        _stones.AddRange(_solids);
        if (_topped)
        {
            _solids.Add(new(new(Peak.Cairn.X, Peak.Height(Peak.Cairn.X, Peak.Cairn.Y) + .5f, Peak.Cairn.Y), new(.5f, .6f, .5f)));
            _solids.Add(new(Pole + new Vector3(0, 1.5f, 0), new(.05f, 1.5f, .05f)));
        }
    }

    // ---- Pose

    private void Pose(Vector3 at)
    {
        if (Tick == 0) at = _motor.Feet;
        _animator.Evaluate(_animated);
        Breathe(_animated);
        if (_onLine > 0) Grip.TakeStrain(_animated, _hauled / Stroke, _onLine);
        _calm += ((_mode == Mode.Climb ? 1 : 0) - _calm) * (1 - Exp(-Dt / .25f));
        if (_mode is Mode.Climb or Mode.Mantle)
        {
            float lean = _mode == Mode.Climb ? _ascent!.Lean : 0;
            // Leaning turns her around her soles.
            _place = Matrix4x4.CreateRotationX(-lean) * Matrix4x4.CreateRotationY(PI - _heading) * Matrix4x4.CreateTranslation(at);
            _animated.CopyTo(_bones, 0);
            Span<IkGoal> goals = stackalloc IkGoal[4];
            Span<bool> holding = [true, true];
            int count = 0;
            if (_mode == Mode.Climb) _body.Lean(_bones, _ascent!, Dt);
            if (_mode == Mode.Climb)
                for (int i = 0; i < 4; i++)
                {
                    var hold = _ascent!.Limbs[i].At;
                    // The sole of the boot ends behind the ball, and fingers bend over the edge.
                    var at_ = Grip.At(i, hold);
                    float there = _ascent.Limbs[i].T, near = Max(Ease(.65f, 1, there), 1 - Ease(0, .25f, there));
                    var animated = Quaternion.CreateFromRotationMatrix(Dress.World(_bones, Ends[i]) * _place);
                    goals[count++] = new(i, at_) { Rotation = _body.Lay(i, at_, animated, near, Dt) };
                    if (i < 2) holding[i] = there > .8f;
                }
            else
            {
                float went = Math.Clamp(_mantle * Dt / Climber.MantleSeconds, 0, 1) * Climber.MantlePath;
                float hands = Ease(1.72f, 1.35f, went), feet = Ease(.55f, .1f, went), reach = Ease(0, .32f, went);
                for (int i = 0; i < 4; i++)
                {
                    var free = Vector3.Transform(Limbs[i].Contact, Dress.World(_bones, Ends[i]) * _place);
                    var hold = i < 2 ? Vector3.Lerp(Held(i), i == 0 ? _lipL : _lipR, reach) + Arc(reach) : Held(i);
                    var contact = _body.Over(i, Vector3.Lerp(free, hold, i < 2 ? hands : feet), Dt);
                    goals[count++] = i < 2
                        ? Grip.PressOnLip(i, contact, Quaternion.CreateFromRotationMatrix(Dress.World(_bones, Ends[i]) * _place), reach * hands)
                        : new(i, contact);
                }
            }
            _grip.Solve(_bones.AsSpan(), _place, goals[..count]);
            for (int i = 0; i < 2 && Grip.EaseWrists(_bones, _place, goals); i++)
                _grip.Solve(_bones.AsSpan(), _place, goals[..count]);
            _body.Settle(_bones, _place, holding, Dt);
            if (_mode == Mode.Climb && _fade == 0) _worstInside = Max(_worstInside, _body.Inside);
            if (_mode == Mode.Climb && _fade == 0)
                foreach (var c in _grip.Contacts)
                    if (_ascent!.Limbs[c.Limb] is { T: >= 1 } l && !Grip.Free(l.At)) _worstHold = Max(_worstHold, c.Error);
        }
        else
        {
            var root = Matrix4x4.CreateRotationY(PI - _heading) * Matrix4x4.CreateTranslation(at);
            _feet.Update(_animated, root, (Vector3 p, float up, float down, out GroundHit hit) => Physics3D.FindGround(p, up, down, default, default, default, out hit, _terrain), _motor.Grounded, Dt);
            _place = _feet.Placement;
            _animated.CopyTo(_bones, 0);
            _ik.Solve(_bones.AsSpan(), _place, _feet.Goals);
            if (_fade == 0 && _mode == Mode.Walk && Tick > 30)
                for (int i = 0; i < 2; i++)
                {
                    // Measured on the solved legs, from the tick after a foot has come down.
                    var at_ = _ik.Contacts[i].Position;
                    var ground = _feet.Contacts[i];
                    _planted[i] = ground is { Planted: true, Supported: true } ? _planted[i] + 1 : 0;
                    if (_planted[i] == 3) Tread(at_, i == 0);
                    if (_planted[i] > 12)
                    {
                        _worstSlip = Max(_worstSlip, Vector2.Distance(new(at_.X, at_.Z), new(_sole[i].X, _sole[i].Z)));
                        _worstGap = Max(_worstGap, Abs(at_.Y - ground.Ground.Height));
                        _plants++;
                    }
                    _sole[i] = at_;
                }
            if (_mode != Mode.Walk) _planted[0] = _planted[1] = 0;
            if (_mode == Mode.Haul)
            {
                float on = _onLine, s = _hauled / Stroke, f = s - (int)s;
                bool left = (int)s % 2 == 0;
                IkGoal Hand(int hand, bool pulling)
                {
                    // The working hand follows the rope. Let the other hand open at
                    // the bottom, pass the fist, then settle onto the line above it.
                    float height = pulling ? 1 - f : Ease(.055f, .95f, f);
                    var line = new Vector3(Pole.X, Stand.Y + 1.08f + Stroke * height, Pole.Z + .08f);
                    return Grip.OnLine(hand, line, height, pulling ? 0 : Sin(PI * Ease(0, 1, f)), on);
                }
                Span<IkGoal> hands = [Hand(0, left), Hand(1, !left)];
                _grip.Solve(_bones.AsSpan(), _place, hands);
            }
        }
        // What the change of mode moved her by goes away slowly.
        _shift *= Exp(-Dt / .12f);
        _place.Translation += _shift;
        if (_fade > 0)
        {
            float keep = Ease(0, 1, _fade / (float)_fadeLength);
            for (int i = 0; i < _bones.Length; i++) _bones[i] = Bone.Lerp(_bones[i], _held[i], keep);
            _fade--;
        }
        Look();
    }


    private Vector3 Held(int limb) => Grip.At(limb, _ascent!.Limbs[limb].At);
    private static Vector3 Arc(float t) => new(0, .05f * Sin(PI * t), .10f * Sin(PI * t));

    private static float Ease(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static readonly int Spine = Climber.Model.FindBone("spine_02"), CollarL = Climber.Model.FindBone("clavicle_l"), CollarR = Climber.Model.FindBone("clavicle_r");

    private void Breathe(Bone[] bones)
    {
        // Breathing in is quicker than breathing out.
        float phase = _breath - Floor(_breath), air = phase < .4f ? Ease(0, .4f, phase) : 1 - Ease(.4f, 1, phase), depth = .012f + .035f * _effort;
        Nod(Spine, -air * depth);
        Nod(Climber.Chest, -air * depth * .7f);
        Nod(Climber.Neck, air * depth * 1.3f);
        // On foot she leans against the wind, and every gust pushes her a little. In the lee of the cliff she stands straight.
        var push = _mode == Mode.Walk ? Weather.Wind(Tick).At(_motor.Feet) * Gale() * (_topped ? -.0125f : -.0125f * Ease(4, 14, _motor.Feet.Z)) : default;
        float sin = Sin(_heading), cos = Cos(_heading);
        _lean += (new Vector2(push.X * sin - push.Z * cos, push.X * cos + push.Z * sin) - _lean) * (1 - Exp(-Dt / .35f));
        float down = _lean.X + .35f * _lean.Length();
        foreach (var (bone, share) in ((int, float)[])[(Spine, .55f), (Climber.Chest, .45f), (Climber.Neck, -.3f)])
        {
            Nod(bone, down * share);
            Turn(bone, Vector3.UnitZ, _lean.Y * share);
        }
        foreach (int bone in (ReadOnlySpan<int>)[CollarL, CollarR]) bones[bone] = bones[bone] with { Translation = bones[bone].Translation * (1 + air * depth * .5f) };

        void Nod(int bone, float angle) => Turn(bone, Vector3.UnitX, angle);

        void Turn(int bone, Vector3 about, float angle)
        {
            // The turn happens about an axis of the rig, seen from the bone at rest.
            var axis = Vector3.Transform(about, Quaternion.Inverse(Rests[bone]));
            bones[bone] = bones[bone] with { Rotation = bones[bone].Rotation * Quaternion.CreateFromAxisAngle(axis, angle) };
        }
    }

    // Each bone's rotation in the rig at rest.
    private static readonly Quaternion[] Rests = [.. Enumerable.Range(0, Climber.Model.Bones.Count).Select(i => Spun(CollectionsMarshal.AsSpan([.. Climber.Model.Bones]), i))];

    private static Quaternion Spun(ReadOnlySpan<Bone> bones, int bone)
    {
        var q = Quaternion.Identity;
        for (; bone >= 0; bone = bones[bone].Parent) q = bones[bone].Rotation * q;
        return q;
    }

    /// <summary>Turn neck, head and eyes to what holds her attention.</summary>
    private void Look()
    {
        Vector3 ahead = new(Sin(_heading), 0, -Cos(_heading));
        var head = Dress.World(_bones, Climber.Head) * _place;
        Vector3 want = ahead;
        float speed = .22f;
        if (_scene.Playing)
        {
            var sun = View.Sun(_hour);
            want = _gazeAt switch
            {
                "sun" => sun, "low" => ahead - new Vector3(0, .45f, 0) + new Vector3(0, 0, .15f), "clouds" => new Vector3(.8f, -.22f, .62f),
                "camera" => _last.Eye - head.Translation, _ => ahead + new Vector3(0, .02f, 0)
            };
            speed = .30f;
        }
        else if (_mode == Mode.Climb)
        {
            // She looks for the next hold.
            int next = 0;
            for (int i = 0; i < 4; i++) if (_ascent!.Limbs[i].T < 1) next = i;
            var to = _ascent!.Limbs[next];
            want = Vector3.Normalize((to.T < 1 ? to.To : to.At) + new Vector3(0, Peak.Rock, 0) - head.Translation) + new Vector3(0, .35f, -.3f);
            speed = .3f;
        }
        else if (_mode == Mode.Mantle) want = ahead - new Vector3(0, .25f, 0);
        else if (_mode == Mode.Haul) want = Pole + new Vector3(-.3f, FlagLow + _hauled - .5f, 0) - head.Translation;
        else if (_flagTick > 0) want = Pole + new Vector3(-.6f, FlagHigh - .4f, 0) - head.Translation;
        else want = new Vector3(Sin(_yaw), Sin(_pitch) * .8f - .10f, -Cos(_yaw)) + ahead * .8f;
        if (want.LengthSquared() < .01f) want = ahead;
        want = Vector3.Normalize(want);
        _gaze = Vector3.Normalize(_gaze + (want - _gaze) * (1 - Exp(-Dt / speed)));
        // Eyes jump ahead of the head and never stand quite still.
        int interval = Tick / 60;
        int look = Tick % 60 < 12 + 32 * Hash(interval, 4) ? interval : interval + 1;
        var fixation = want + new Vector3(Hash(look, 1) - .5f, (Hash(look, 2) - .5f) * .6f, Hash(look, 3) - .5f) * (_gazeAt == "camera" ? .015f : .07f);

        Aim(Climber.Neck, _gaze, .35f, .5f);
        Aim(Climber.Head, _gaze, .62f, .6f);
        // A saccade takes a few ticks. Converge on the lens when she meets our eyes.
        _eyes = Vector3.Normalize(Vector3.Lerp(_eyes, fixation, .52f));
        var convergence = (_gazeAt == "camera" ? .5f : 0) *
            ((Dress.World(_bones, Climber.EyeL) * _place).Translation - (Dress.World(_bones, Climber.EyeR) * _place).Translation);
        Aim(Climber.EyeL, _eyes - convergence, 1, .42f);
        Aim(Climber.EyeR, _eyes + convergence, 1, .42f);
        _head = (Dress.World(_bones, Climber.Head) * _place).Translation + new Vector3(0, .06f, 0);
    }

    private Vector3 _eyes;
    private float _gust;
    private string _gazeAt = "far";
    private static float Hash(int a, int b) => Peak.Pick(new(a * 1.37f, 0, b * 2.11f), 77);

    /// <summary>Turn a bone part of the way until what was the front of the rig points somewhere.</summary>
    private void Aim(int bone, Vector3 to, float share, float most)
    {
        var turn = Spun(_bones, bone);
        var ahead = Vector3.Transform(Vector3.UnitZ, turn * Quaternion.Inverse(Rests[bone]));
        var goal = Vector3.Normalize(Vector3.TransformNormal(to, Matrix4x4.Transpose(_place)));
        var axis = Vector3.Cross(ahead, goal);
        float angle = Atan2(axis.Length(), Vector3.Dot(ahead, goal)) * share;
        if (axis.Length() < 1e-5f) return;
        var by = Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), most * Tanh(angle / most));
        int parent = _bones[bone].Parent;
        _bones[bone] = _bones[bone] with { Rotation = Quaternion.Normalize(Quaternion.Inverse(Spun(_bones, parent)) * by * turn) };
    }

    // ---- Camera and face

    // Layer short reactions over the slower expression changes, on the same clock as the body.
    private void React()
    {
        ref float Shape(string name) => ref _shapes[Climber.Model.FindMorph(name)];
        float phase = _breath - Floor(_breath);
        float inhale = Ease(0, .26f, phase) * Ease(.52f, .33f, phase);
        float exhale = Ease(.39f, .63f, phase) * Ease(.93f, .68f, phase);
        float strain = Shape("mouthPressLeft") / .45f;
        float smile = Shape("mouthSmileLeft");
        float air = (.035f + .13f * _effort) * (1 - strain) * (1 - .75f * smile);
        Shape("jawOpen") += air * (.48f * inhale + exhale);
        Shape("mouthShrugLower") += .38f * air * exhale;
        Shape("noseSneerLeft") += .08f * inhale * _effort;
        Shape("noseSneerRight") += .07f * inhale * _effort;

        // Lids follow the vertical component of the eye rotation relative to the skull.
        var up = Vector3.Transform(Vector3.UnitY, Spun(_bones, Climber.Head) * Quaternion.Inverse(Rests[Climber.Head]));
        float pitch = Vector3.Dot(Vector3.TransformNormal(up, _place), _eyes);
        float wind = -Vector3.Dot(Weather.Wind(Tick).At(_head), _eyes) * Gale();
        _gust = float.Lerp(_gust, Ease(3, 10, wind), .085f);
        // A quick protective blink when the glare hits, then another as she looks down.
        float glare = Ease(132, 136, _sceneTick) * Ease(151, 140, _sceneTick);
        float glance = Ease(232, 236, _sceneTick) * Ease(246, 238, _sceneTick);
        float blink = Max(Shape("eyeBlinkLeft"), Max(glare, glance));
        Shape("eyeBlinkLeft") = Shape("eyeBlinkRight") = blink;
        float open = 1 - blink;
        Shape("eyeLookDownLeft") = Shape("eyeLookDownRight") = .55f * Ease(0, -.42f, pitch) * open;
        Shape("eyeLookUpLeft") = Shape("eyeLookUpRight") = .38f * Ease(0, .42f, pitch) * open;
        float squint = .21f * _gust * (1 - Shape("eyeWideLeft") * 3);
        Shape("eyeSquintLeft") = Min(1, Shape("eyeSquintLeft") + squint) * open;
        Shape("eyeSquintRight") = Min(1, Shape("eyeSquintRight") + .82f * squint) * open;
        Shape("eyeWideLeft") *= open;
        Shape("eyeWideRight") *= open;
        Shape("cheekSquintLeft") += .11f * _gust;
        Shape("cheekSquintRight") += .09f * _gust;

        // One corner lifts first as she begins to smile.
        Shape("mouthSmileRight") *= .62f + .38f * Ease(.14f, .67f, smile);
    }

    private void Film(PlayerCommand command, Vector3 feet)
    {
        if ((command.Pressed & PlayerButtons.Inventory) != 0 && !_scene.Playing) _fixed = !_fixed;
        int bookmark = _fixed ? Nearest(feet) : -1;
        _camera.Look(-_yaw, -_pitch);
        var focus = new CameraFocus(feet, bookmark < 0 ? null : Bookmarks[bookmark].Aim);
        int shot = _camera.Shot;
        if (bookmark != _bookmark)
        {
            _bookmark = bookmark;
            _camera.Cut(bookmark < 0 ? _mode switch { Mode.Climb or Mode.Mantle => Climbing, Mode.Haul => Raising, _ => Follow }
                : CameraRig.Fixed(Bookmarks[bookmark].Eye, Bookmarks[bookmark].FieldOfView) with { Near = .08f, Far = 9000 }, focus);
            _cuts++;
            Emit(new("camera", "camera", bookmark < 0 ? "follow" : Bookmarks[bookmark].Name));
        }
        else _camera.Tick(focus);

        _focusBefore = _focus;
        if (_scene.Playing)
        {
            _scene.Advance();
            foreach (var cue in _scene.Cues)
            {
                if (cue.Name == "gaze") _gazeAt = cue.Target!;
                if (cue.Name == "face") _face.Express(cue.Target == "rest" ? null : cue.Target, 1, cue.Target is "wonder" or "smile" ? 1.1f : .7f);
            }
            _sceneTick = _scene.Tick;
            _shown = Closeup.At(_scene.Tick, _heading, Ring.From(_camera.Pose, _head));
            _camera.Show(Clear(_shown.At(_head)));
            _focus = Closeup.Focus.At(_scene.Tick);
            if (!_scene.Playing) Release(false);
        }
        else if (_takeover >= 0)
        {
            _takeover++;
            float t = Ease(0, Closeup.Return, _takeover);
            _shown = Ring.Lerp(_from, Ring.From(_camera.Pose, _head), t);
            _camera.Show(Clear(_shown.At(_head)));
            if (_takeover >= Closeup.Return) _takeover = -1;
        }
        else _camera.Show(Clear(_camera.Pose));
        if (!_scene.Playing)
        {
            _gazeAt = "far";
            _focus = Max(0, _focus - Dt * 1.6f);
            string? mood = _mode is Mode.Climb && _ascent!.Speed > .08f || _mode == Mode.Mantle || _mode == Mode.Haul && Raised < 1 ? "strain" : _flagTick > 0 ? "smile" : _effort > .55f ? "breath" : null;
            _face.Express(mood, mood == "strain" ? .8f : 1, .6f);
        }
        _face.Update(Dt);
        Array.Clear(_shapes);
        for (int i = 0; i < _shapes.Length; i++) _shapes[i] = Climber.Model.MorphDefaults[i];
        _face.Evaluate(_shapes);
        React();

        var pose = _camera.Pose;
        if (_camera.Shot == shot)
        {
            _worstStep = Max(_worstStep, Vector3.Distance(pose.Eye, _last.Eye));
            _worstTurn = Max(_worstTurn, Acos(Math.Clamp(Vector3.Dot(Vector3.Normalize(pose.Target - pose.Eye), Vector3.Normalize(_last.Target - _last.Eye)), -1, 1)));
        }
        _last = pose;
    }

    // Keep the camera out of the snow and the cliff.
    private CameraPose Clear(CameraPose pose)
    {
        if (!_topped && pose.Eye.Y > Peak.Foot - 2)
        {
            float inside = Wall.Body(pose.Eye.X, pose.Eye.Y - Peak.Rock) + .55f - pose.Eye.Z;
            float push = inside < -.5f ? 0 : inside > .5f ? inside : (inside + .5f) * (inside + .5f) / 2;
            pose = pose with { Eye = pose.Eye + new Vector3(0, 0, push) };
        }
        float ground = _terrain.Height(pose.Eye.X, pose.Eye.Z) + .25f;
        float under = ground - pose.Eye.Y;
        // Rises smoothly from a little above the limit.
        float lift = under < -.3f ? 0 : under > .3f ? under : (under + .3f) * (under + .3f) / 1.2f;
        return pose with { Eye = pose.Eye + new Vector3(0, lift, 0) };
    }

    private int Nearest(Vector3 feet)
    {
        if (_mode == Mode.Climb || _mode == Mode.Mantle) return feet.Y > Peak.Crest - 3.2f ? 4 : feet.Y > Peak.Foot + 2 ? 3 : 2;
        return _topped ? feet.Z > -8 ? 4 : 5 : feet.Z > 38 ? 0 : feet.Z > 13 ? 1 : 2;
    }

    // ---- Sound

    public override AudioListener Listener
    {
        get
        {
            var pose = _camera.Pose;
            return new(pose.Eye, Vector3.Normalize(Vector3.Cross(Vector3.Normalize(pose.Target - pose.Eye), Vector3.UnitY)));
        }
    }

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "step" => new(item.Reason == "snow" ? Pick(Sounds.Snow) : Pick(Sounds.Gravel), _motor.Feet, .9f, ReferenceDistance: 2, MaxDistance: 25, Pitch: .94f + .12f * Hash(Tick, 6), Group: AudioGroup.Effects),
        "hold" => new(item.ObjectId.EndsWith("hand", StringComparison.Ordinal) ? Pick(Sounds.Grip) : Pick(Sounds.Gravel), _place.Translation + new Vector3(0, 1, 0), .6f, ReferenceDistance: 2, MaxDistance: 25,
            Pitch: .9f + .2f * Hash(Tick, 5), Group: AudioGroup.Effects),
        "pull" or "grabbed" => new(item.ObjectId == "halyard" ? Pick(Sounds.Rope) : Pick(Sounds.Grip), _place.Translation + new Vector3(0, 1.2f, 0), .75f, ReferenceDistance: 2, MaxDistance: 25, Group: AudioGroup.Effects),
        "raised" => new(Pick(Sounds.Rope), Pole + new Vector3(0, 4, 0), .8f, ReferenceDistance: 3, MaxDistance: 40, Pitch: .8f, Group: AudioGroup.Effects),
        "breath" => new(item.Reason == "in" ? Pick(Sounds.In) : Pick(Sounds.Out), _head, .14f + .55f * _effort, ReferenceDistance: 1.4f, MaxDistance: 14, Pitch: .82f + .30f * _effort, Group: AudioGroup.Effects),
        _ => null
    };

    private SoundClip Pick(SoundClip[] takes) => takes[(int)(Hash(Tick, 8) * takes.Length) % takes.Length];

    public override void Loops(AudioLoops loops)
    {
        var eye = _camera.Pose.Eye;
        // One is a full storm. Two takes on two sides are as wide as the open ridge.
        float blow = Weather.Wind(Tick).At(eye).Length() * Gale() / 10;
        loops.Add("wind", new(Sounds.Wind[0], eye + new Vector3(6, 1, 1), Min(1, 1.1f * blow), ReferenceDistance: 8, MaxDistance: 70, Pitch: .92f + .10f * blow, Group: AudioGroup.Ambience));
        loops.Add("lee", new(Sounds.Wind[1], eye + new Vector3(-6, 1, -1), Min(1, .8f * blow), ReferenceDistance: 8, MaxDistance: 70, Pitch: .90f + .08f * blow, Group: AudioGroup.Ambience));
        loops.Add("whistle", new(Sounds.Whistle, eye + new Vector3(2, 2, -6), .14f + .5f * Math.Clamp(blow - .3f, 0, 1), ReferenceDistance: 8, MaxDistance: 70, Pitch: 1, Group: AudioGroup.Ambience));
        loops.Add("coat", new(Sounds.Coat, _place.Translation + new Vector3(0, .8f, 0), .6f * Min(1, blow * blow), ReferenceDistance: 2.5f, MaxDistance: 20, Pitch: .85f + .2f * Min(1, blow), Group: AudioGroup.Effects));
        if (_topped) loops.Add("flag", new(Sounds.Flag, Pole + new Vector3(-.6f, FlagLow + _hauled, 0), .7f * Min(1, .4f + blow), ReferenceDistance: 3, MaxDistance: 40, Pitch: 1, Group: AudioGroup.Ambience));
    }

    // ---- State and picture

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var (at, eye) = (_place.Translation, _camera.Pose.Eye);
            return new()
            {
                ["climber"] = new JsonObject
                {
                    ["mode"] = _scene.Playing ? "scene" : _mode.ToString().ToLowerInvariant(), ["x"] = Q(at.X), ["y"] = Q(at.Y), ["z"] = Q(at.Z), ["heading"] = Q(_heading),
                    ["walked"] = Q(_walked), ["holding"] = _mode == Mode.Climb ? _ascent!.Holding : 0, ["moves"] = _ascent?.Moves ?? 0, ["climbs"] = _climbs, ["topped"] = _topped, ["effort"] = Q(_effort),
                },
                ["contact"] = new JsonObject { ["hold"] = Q(_worstHold), ["gap"] = Q(_worstGap), ["slip"] = Q(_worstSlip), ["inside"] = Q(_worstInside), ["planted"] = _plants },
                ["cloth"] = _dress.State(_bones, _place, Tick),
                ["face"] = new JsonObject
                {
                    ["expression"] = _face.Expression, ["smile"] = Q(Shape("mouthSmileLeft")), ["wonder"] = Q(Shape("browInnerUp")), ["blink"] = Q(Shape("eyeBlinkLeft")), ["strain"] = Q(Shape("browDownLeft")),
                    ["jaw"] = Q(Shape("jawOpen")), ["smileRight"] = Q(Shape("mouthSmileRight")), ["down"] = Q(Shape("eyeLookDownLeft")),
                },
                ["scene"] = new JsonObject { ["tick"] = _sceneTick, ["seen"] = _sceneDone, ["takeovers"] = _takeovers, ["returning"] = _takeover >= 0 },
                ["flag"] = new JsonObject { ["raised"] = Q(Raised), ["up"] = _flagTick > 0 },
                ["camera"] = new JsonObject
                {
                    ["name"] = _bookmark < 0 ? _scene.Playing ? "scene" : "follow" : Bookmarks[_bookmark].Name, ["cuts"] = _cuts, ["x"] = Q(eye.X), ["y"] = Q(eye.Y), ["z"] = Q(eye.Z),
                    ["yaw"] = Q(_yaw), ["pitch"] = Q(_pitch), ["step"] = Q(_worstStep), ["turn"] = Q(_worstTurn), ["clear"] = Q(eye.Y - _terrain.Height(eye.X, eye.Z)),
                },
                ["hour"] = Q(_hour),
            };

            float Shape(string name) => _shapes[Climber.Model.FindMorph(name)];
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        Matrix4x4.Decompose(_placeBefore, out _, out var from, out var a);
        Matrix4x4.Decompose(_place, out _, out var to, out var b);
        var place = Matrix4x4.CreateFromQuaternion(Quaternion.Slerp(from, to, blend)) * Matrix4x4.CreateTranslation(Vector3.Lerp(a, b, blend));
        return (_view ??= new(this)).Draw(this, _camera.PoseAt(blend), _camera.Shot, aspect, TickAt(blend), blend,
            new(_bonesBefore, _bones, _shapesBefore, _shapes, place, float.Lerp(_focusBefore, _focus, blend), Vector3.Lerp(_headBefore, _head, blend)));
    }
}

/// <summary>The climber between two ticks.</summary>
internal readonly record struct Moment(Bone[] Before, Bone[] After, float[] ShapesBefore, float[] ShapesAfter, Matrix4x4 Place, float Focus, Vector3 Head);
