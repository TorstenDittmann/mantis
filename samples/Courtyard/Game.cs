using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// The Courtyard. Climb the trellis to the terrace, take the brass key, come down the stair, unbolt the gate,
/// walk through the shaded arch, unlock the door and light the lantern inside. The same recorded route runs
/// in daylight, at sunset and in rain. The seed picks the condition.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private const float Dt = 1f / TicksPerSecond;
    private const float Reach = 1.5f;
    public static readonly Vector3 Start = new(1.2f, 0, 7.6f);
    private static readonly Vector3 Body = new(.26f, .88f, .26f);
    private static readonly ClimbSettings Climb = new()
    {
        StepHeight = .25f, MantleHeight = .6f, ShoulderHeight = 1.15f, ArmLength = .45f, HandSpacing = .4f,
        ClimbSpeed = .62f, ShimmySpeed = .4f, MantleSpeed = 1.7f, JumpSpeed = 3.6f, Acceleration = 11
    };

    /// <summary>The follow camera, then four fixed ones: the far edge of the square, the arch, beside the door and inside the hall.</summary>
    public static readonly (string Name, CameraRig Rig, Vector3 Aim)[] Cameras =
    [
        ("follow", new CameraRig { PivotOffset = new(0, 1.42f, 0), Distance = 2.9f, Shoulder = new(.38f, .08f), FieldOfView = .92f, MinPitch = -.9f, MaxPitch = 1.1f, Radius = .16f, Far = 400 }, default),
        ("square", CameraRig.Fixed(new(-1.9f, 1.05f, 8.2f), .86f), new(.5f, 2.15f, -7)),
        ("arch", CameraRig.Fixed(new(1.9f, 1.05f, -3.9f), .92f), new(-.45f, 1.75f, -11.5f)),
        ("door", CameraRig.Fixed(new(1.3f, 1.5f, -8.4f), .86f), new(-.25f, 1.25f, -12.2f)),
        ("hall", CameraRig.Fixed(new(3.9f, 1.75f, -12.5f), 1.02f), new(-.3f, 1.15f, -17))
    ];

    private readonly CharacterMotor _start = new(Start, Body);
    private readonly Animator _animator = Traveller.Graph.CreateAnimator();
    private readonly SkinPose _pose = Traveller.Model.CreatePose(SkinningMode.Gpu);
    // The picture blends the joints of the last two ticks in a pose of its own.
    private readonly SkinPose _drawn = Traveller.Model.CreatePose(SkinningMode.Gpu);
    private Bone[] _bonesBefore = new Bone[Traveller.Model.Bones.Count], _bones = new Bone[Traveller.Model.Bones.Count];
    private readonly PhysicsBox[] _world = [.. Level.Solids, Level.Gate, Level.DoorShut];
    private readonly AudioEnvironment _acoustics;
    private readonly AcousticPortal _doorway;
    private readonly CameraDirector _camera;
    private CharacterMotor _motor;
    private View? _view;
    private (Mesh Mesh, RenderPass Passes)[]? _figure;
    private Hud? _hud;
    private Typeface? _face;
    private TextLayout? _words, _letter;
    private string _prompt = "";
    private float _yaw, _pitch, _heading, _headingBefore, _stride;
    private Vector3 _shown, _shownBefore;
    private int _condition, _bookmark, _lampTick, _airborne, _gateTick, _doorTick, _cuts;
    private bool _key, _gate, _door, _entered, _terrace, _fixed;
    private float _shade, _indoors, _shadeBefore, _indoorsBefore;
    private TraversalMode _mode;
    private Matrix4x4 _handL, _handR;

    public ProjectGame()
    {
        _motor = _start;
        _camera = new(Cameras[0].Rig, new(Start), 0, 0, CameraProbes.Boxes(_world));
        Audio[AudioGroup.Ambience] = .8f;
        _acoustics = new(Audio) { Blend = 2 };
        var hall = _acoustics.AddRoom("hall", new(-Level.HallHalf, 0, Level.HallBack), new(Level.HallHalf, Level.HallTop, Level.HallFront), new(.55f, .45f, .24f));
        var passage = _acoustics.AddRoom("passage", new(-Level.ArchHalf, 0, Level.HallFront), new(Level.ArchHalf, Level.ArchCrown, Level.North), new(.6f, .3f, .3f));
        _acoustics.AddPortal("arch", new(0, 1.8f, Level.North), passage);
        _doorway = _acoustics.AddPortal("door", new(0, 1.1f, Level.HallFront), hall, passage, open: 0);
    }

    public override string Title => "The Courtyard";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Interact";
    /// <summary>The visit ends four seconds after the lantern is lit.</summary>
    public override bool IsComplete => _lampTick > 0 && Tick >= _lampTick + 240;
    public override Replay<PlayerCommand> CommandReplay { get; } = Route.Record();
    public Mood Light => Mood.All[_condition];

    protected override void OnReset()
    {
        _motor = new(Start, Body);
        _animator.Reset();
        _yaw = _heading = _headingBefore = 0;
        _pitch = -.07f;
        _stride = 0;
        _shown = _shownBefore = Start;
        _condition = Math.Abs(Seed % Mood.All.Length);
        _bookmark = _lampTick = _airborne = _gateTick = _doorTick = _cuts = 0;
        _key = _gate = _door = _entered = _terrace = _fixed = false;
        _mode = TraversalMode.Walking;
        _world[^2] = Level.Gate;
        _world[^1] = Level.DoorShut;
        _doorway.Open = 0;
        _camera.Look(-_yaw, -_pitch);
        _camera.Cut(Cameras[0].Rig, new(Start));
        (_shade, _indoors) = Cover(_camera.Pose.Eye);
        (_shadeBefore, _indoorsBefore) = (_shade, _indoors);
        Pose();
        _bones.CopyTo(_bonesBefore, 0);
        _acoustics.Update(_camera.Pose.Eye);
    }

    private static Vector3 Ahead(float yaw) => new(Sin(yaw), 0, -Cos(yaw));
    private static float Ease(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);
    private static float Wrap(float a) => a - Tau * Floor((a + PI) / Tau);

    protected override void OnCommand(PlayerCommand command)
    {
        (_shownBefore, _headingBefore, _shadeBefore, _indoorsBefore) = (_shown, _heading, _shade, _indoors);
        _yaw = command.AbsoluteLook ? (float)command.LookX : _yaw + (float)command.LookX;
        _pitch = Math.Clamp(command.AbsoluteLook ? (float)command.LookY : _pitch + (float)command.LookY, -1, .8f);
        Walk(command);
        if ((command.Pressed & PlayerButtons.Interact) != 0) Interact();
        if ((command.Pressed & PlayerButtons.Reload) != 0)
        {
            _condition = (_condition + 1) % Mood.All.Length;
            Emit(new("condition", "square", Light.Name));
        }
        if ((command.Pressed & PlayerButtons.Inventory) != 0) _fixed = !_fixed;
        // The fixed cameras hand over as the traveller walks on.
        float z = _motor.Feet.Z;
        int bookmark = !_fixed ? 0 : z < Level.HallFront - .7f ? 4 : z < -8.6f ? 3 : z < -3.6f && Abs(_motor.Feet.X) < 3 ? 2 : 1;
        bool cut = bookmark != _bookmark;
        if (cut) Emit(new("camera", "camera", Cameras[bookmark].Name));
        _bookmark = bookmark;
        bool turned = cut || (command.Pressed & PlayerButtons.Reload) != 0;

        _camera.Look(-_yaw, -_pitch);
        var (_, rig, aim) = Cameras[_bookmark];
        var focus = _bookmark == 0 ? new CameraFocus(_shown) : new CameraFocus(_shown, aim);
        if (turned)
        {
            _camera.Cut(rig, focus);
            _cuts++;
        }
        else _camera.Tick(focus);

        // Eyes adapt over a third of a second, or at once on a cut.
        var (shade, indoors) = Cover(_camera.Pose.Eye);
        float adapt = turned ? 1 : 1 - Exp2(-Dt / .3f);
        _shade += (shade - _shade) * adapt;
        _indoors += (indoors - _indoors) * adapt;
        if (turned) (_shadeBefore, _indoorsBefore) = (_shade, _indoors);
        _doorway.Open = Swing(_doorTick, 75);
        _acoustics.Update(_camera.Pose.Eye);
        if (_lampTick > 0 && Tick == _lampTick + 240) Emit(new("complete", "lantern"));
        static float Exp2(float x) => Pow(2, x);
    }

    private void Walk(PlayerCommand command)
    {
        var wish = Ahead(_yaw) * (float)command.MoveY + new Vector3(Cos(_yaw), 0, Sin(_yaw)) * (float)command.MoveX;
        if (wish.LengthSquared() > 1) wish = Vector3.Normalize(wish);
        bool sprint = (command.Held & PlayerButtons.Sprint) != 0;
        var velocity = wish * (sprint ? Traveller.RunSpeed : Traveller.WalkSpeed);
        // Only the trellis can be climbed. Pushing into it is enough to take hold.
        var feet = _motor.Feet;
        bool trellis = feet.X < Level.West + 1 && feet.X > Level.West && feet.Y < 2 &&
            feet.Z > Level.TrellisNorth + .3f && feet.Z < Level.TrellisSouth - .3f && Vector3.Dot(wish, -Vector3.UnitX) > .6f;
        var before = _motor.Mode;
        // Shimmy stays on the battens: swallow sideways input near the edges.
        if (before is TraversalMode.Climbing or TraversalMode.Hanging && (feet.Z < Level.TrellisNorth + .4f && velocity.Z < 0 || feet.Z > Level.TrellisSouth - .4f && velocity.Z > 0))
            velocity.Z = 0;
        var step = _motor.Move(new(new(velocity.X, velocity.Z), (command.Pressed & PlayerButtons.Jump) != 0, trellis,
            (command.Pressed & PlayerButtons.Crouch) != 0), _world, settings: Climb);
        _mode = _motor.Mode;
        if (step.Event == TraversalEvent.Grabbed) Emit(new("grab", "trellis"));
        if (step.Event == TraversalEvent.Mantled)
        {
            Emit(new("climbed", "terrace"));
            _terrace = true;
        }

        // Steps move the body at once. The figure and the camera follow over a few ticks.
        feet = _motor.Feet;
        bool attached = _mode != TraversalMode.Walking;
        // Stepping down a stair leaves the ground for a few ticks. Only a jump or a real drop counts as a fall.
        _airborne = attached || _motor.Grounded ? 0 : _motor.Velocity.Y > .5f ? 60 : _airborne + 1;
        bool falling = _airborne > 16;
        float height = attached || falling ? feet.Y : _shown.Y + (feet.Y - _shown.Y) * (1 - Pow(2, -Dt / .045f));
        _shown = new(feet.X, height, feet.Z);
        var pace = new Vector2(_motor.Velocity.X, _motor.Velocity.Z);
        float target = attached ? Atan2(-_motor.WallNormal.X, _motor.WallNormal.Z) : pace.Length() > .15f && wish != default ? Atan2(pace.X, -pace.Y) : _heading;
        _heading = Wrap(_heading + Math.Clamp(Wrap(target - _heading), -9 * Dt, 9 * Dt));

        if (!attached && !falling && pace.Length() > .2f)
        {
            // One footfall every half cycle of the walk or run.
            float cycle = pace.Length() / float.Lerp(Traveller.WalkSpeed, .68f * Traveller.RunSpeed, Math.Clamp((pace.Length() - Traveller.WalkSpeed) / 1.9f, 0, 1));
            int last = (int)(_stride * 2);
            _stride += cycle * Dt;
            if ((int)(_stride * 2) != last) Emit(new("step", "traveller", feet.Z < Level.HallFront ? "hall" : feet.Z < Level.North ? "passage" : feet.Y > 1 ? "terrace" : "square"));
        }
        if (_mode is TraversalMode.Climbing)
        {
            int last = (int)(_shownBefore.Y / (Traveller.ClimbCycle / 2));
            if ((int)(_shown.Y / (Traveller.ClimbCycle / 2)) != last) Emit(new("rung", "trellis"));
        }
        if (!_entered && feet.Z < Level.HallFront - .4f)
        {
            _entered = true;
            Emit(new("entered", "hall"));
        }

        _animator.SetFloat("vz", MathF.Min(pace.Length(), Traveller.RunSpeed));
        float phase = feet.Y / Traveller.ClimbCycle;
        _animator.SetFloat("climb", phase - Floor(phase));
        _animator.SetBool("climbing", _mode is TraversalMode.Climbing or TraversalMode.Hanging);
        _animator.SetBool("mantling", _mode is TraversalMode.Mantling);
        _animator.SetBool("grounded", !falling);
        _animator.Update(Dt);
        Pose();
    }

    private void Pose()
    {
        (_bonesBefore, _bones) = (_bones, _bonesBefore);
        _animator.Evaluate(_bones);
        _animator.Apply(_pose);
        var place = Placement(1);
        (_handL, _handR) = (_pose.BoneWorld(Traveller.GripL) * place, _pose.BoneWorld(Traveller.GripR) * place);
    }

    private Matrix4x4 Placement(float blend) =>
        CreateRotationY(PI - (_headingBefore + Wrap(_heading - _headingBefore) * blend)) * CreateTranslation(Vector3.Lerp(_shownBefore, _shown, blend));

    // ---- Things to do

    private (string Prompt, string Thing)? Near()
    {
        var feet = _motor.Feet;
        if (_mode != TraversalMode.Walking) return null;
        bool Close(Vector3 at, float reach = Reach) => new Vector2(at.X - feet.X, at.Z - feet.Z).Length() < reach && Abs(at.Y - feet.Y - 1) < 1.2f;
        if (!_key && Close(Level.KeyHook)) return ("Take the key", "key");
        if (!_gate && Close(Level.GateBolt, 1.1f)) return feet.Z < Level.GateZ ? ("Draw the bolt", "gate") : ("Bolted from the other side", "bolted");
        if (!_door && Close(Level.DoorHandle, 1.7f) && feet.Z > Level.DoorZ) return _key ? ("Unlock the door", "door") : ("Locked. A key hangs on the terrace", "locked");
        if (_lampTick == 0 && Close(Level.HallLamp, 1.9f)) return ("Light the lantern", "lantern");
        return null;
    }

    private void Interact()
    {
        if (Near() is not { } near) return;
        switch (near.Thing)
        {
            case "key":
                _key = true;
                break;
            case "gate":
                _gate = true;
                _gateTick = Tick;
                // The leaf stands clear of the way once it opens.
                _world[^2] = PhysicsBox.FromBounds(new(Level.StairOuter - .02f, 0, Level.GateZ), new(Level.StairOuter + .16f, 1.95f, Level.GateZ + .1f));
                break;
            case "door":
                _door = true;
                _doorTick = Tick;
                _world[^1] = Level.DoorOpen;
                break;
            case "lantern":
                _lampTick = Tick;
                break;
        }
        _animator.SetTrigger("reach");
        Emit(new(near.Thing, near.Thing is "locked" ? "door" : near.Thing is "bolted" ? "gate" : near.Thing));
    }

    private float Swing(int since, int length, float blend = 1) => since == 0 ? 0 : Ease((float)(TickAt(blend) - since - 12) / length);

    // How far the eye stands in the passage and in the hall.
    private static (float Shade, float Indoors) Cover(Vector3 eye)
    {
        if (Abs(eye.X) > Level.HallHalf + .1f || eye.Y > Level.HallTop) return default;
        float hall = Ease((Level.HallFront + .4f - eye.Z) / 1.2f);
        float shade = Abs(eye.X) < Level.ArchHalf + .1f ? Ease((Level.North + .2f - eye.Z) / 1.8f) : hall;
        return (shade * (1 - hall), hall);
    }

    // ---- Sound

    public override AudioListener Listener
    {
        get
        {
            var pose = _camera.Pose;
            var right = Vector3.Cross(Vector3.Normalize(pose.Target - pose.Eye), Vector3.UnitY);
            return new(pose.Eye, Vector3.Normalize(right));
        }
    }

    private SpatialSound At(SoundClip clip, Vector3 at, float volume, float reference = 1.5f, float range = 30, float pitch = 1, AudioGroup group = AudioGroup.Effects) =>
        _acoustics.Place(new(clip, at, volume, ReferenceDistance: reference, MaxDistance: range, Pitch: pitch, Group: group), _camera.Pose.Eye);

    public override SpatialSound? SpatialSoundFor(GameEvent item)
    {
        var feet = _motor.Feet;
        var chest = feet + new Vector3(0, 1.2f, 0);
        return item.Kind switch
        {
            "step" => At(Sounds.Stone, feet, item.Reason == "square" ? .5f : .62f, pitch: ((int)(_stride * 2) % 2 == 0 ? 1 : .93f) * (Light.Wet && item.Reason == "square" ? .82f : 1)),
            "rung" or "grab" => At(Sounds.Rung, chest, .7f),
            "climbed" => At(Sounds.Cloth, chest, .8f),
            "key" => At(Sounds.Key, Level.KeyHook, .5f),
            "gate" => At(Sounds.Bolt, Level.GateBolt, .8f),
            "door" => At(Sounds.Hinge, Level.DoorHandle, .9f),
            "locked" => At(Sounds.Lock, Level.DoorHandle, .6f),
            "bolted" => At(Sounds.Bolt, Level.GateBolt, .4f),
            "lantern" => At(Sounds.Strike, Level.HallLamp, .7f),
            "complete" => At(Sounds.Home, Level.HallLamp, .5f, 4),
            _ => null
        };
    }

    public override void Loops(AudioLoops loops)
    {
        var eye = _camera.Pose.Eye;
        loops.Add("fountain", At(Sounds.Fountain, Level.Fountain + new Vector3(0, .7f, 0), .55f, 1.6f, 28, group: AudioGroup.Ambience));
        loops.Add("fire", At(Sounds.Fire, Level.Hearth, .7f, 1.6f, 16, group: AudioGroup.Ambience));
        loops.Add("air", At(Sounds.Air, new(eye.X * .5f, 7, 1), .5f, 9, 70, group: AudioGroup.Ambience));
        // Rain comes from the open square, so it dulls and narrows behind the arch and the door.
        if (Light.Wet) loops.Add("rain", At(Sounds.Rain, new(Math.Clamp(eye.X, -6, 6), 2.5f, MathF.Max(eye.Z, Level.North + 2)), .6f, 5, 60, group: AudioGroup.Ambience));
    }

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "grab" or "climbed" => new(.2f, .3f, 90), "gate" or "door" => new(.35f, .2f, 160), _ => null
    };

    // ---- State and picture

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var feet = _motor.Feet;
            var eye = _camera.Pose.Eye;
            return new()
            {
                ["traveller"] = new JsonObject
                {
                    ["x"] = Q(feet.X), ["y"] = Q(feet.Y), ["z"] = Q(feet.Z), ["heading"] = Q(_heading), ["mode"] = _mode.ToString(), ["motion"] = _animator.State(),
                    ["dry"] = Light.Wet && Sheltered(feet)
                },
                ["hands"] = new JsonObject
                {
                    ["left"] = new JsonArray(Q(_handL.M41), Q(_handL.M42), Q(_handL.M43)), ["right"] = new JsonArray(Q(_handR.M41), Q(_handR.M42), Q(_handR.M43))
                },
                ["key"] = new JsonObject { ["taken"] = _key },
                ["gate"] = new JsonObject { ["open"] = Q(Swing(_gateTick, 50)) },
                ["door"] = new JsonObject { ["open"] = Q(Swing(_doorTick, 75)), ["unlocked"] = _door },
                ["lantern"] = new JsonObject { ["lit"] = _lampTick > 0 },
                ["terrace"] = new JsonObject { ["reached"] = _terrace },
                ["hall"] = new JsonObject { ["entered"] = _entered },
                ["square"] = new JsonObject { ["condition"] = Light.Name, ["room"] = _acoustics.RoomAt(eye)?.Name ?? "outdoors" },
                ["camera"] = new JsonObject
                {
                    ["name"] = Cameras[_bookmark].Name, ["cuts"] = _cuts, ["x"] = Q(eye.X), ["y"] = Q(eye.Y), ["z"] = Q(eye.Z), ["yaw"] = Q(_yaw), ["pitch"] = Q(_pitch)
                }
            };
        }
    }

    private static bool Sheltered(Vector3 feet)
    {
        foreach (var roof in Level.Shelters)
            if (feet.X > roof.Min.X && feet.X < roof.Max.X && feet.Z > roof.Min.Z && feet.Z < roof.Max.Z && feet.Y < roof.Min.Y) return true;
        return false;
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (_view == null)
        {
            var files = Assets.Load(typeof(ProjectGame).Assembly);
            _view = new(files);
            _face = new(files.Font("ui"));
        }
        double tick = TickAt(blend);
        float lamp = _lampTick == 0 ? 0 : Ease((float)(tick - _lampTick - 14) / 30);
        var scene = _view.Draw(new(_condition, (float)(tick / TicksPerSecond), Tick, _camera.PoseAt(blend), _camera.Shot, Swing(_doorTick, 75, blend), Swing(_gateTick, 50, blend), _key, lamp,
            float.Lerp(_shadeBefore, _shade, blend), float.Lerp(_indoorsBefore, _indoors, blend)), aspect);
        _figure ??= Traveller.Dress(_drawn);
        _drawn.Blend(_bonesBefore, _bones, blend);
        Instance[] here = [new(Placement(blend), Vector4.One)];
        foreach (var (mesh, passes) in _figure) scene.Batches.Add(new(mesh, here) { Passes = passes, Id = "traveller" });
        Interface(scene, aspect);
        return scene;
    }

    private void Interface(Scene scene, float aspect)
    {
        if (Near() is not { } near || IsComplete) return;
        var hud = _hud ??= new();
        hud.Begin(aspect);
        bool can = near.Thing is not ("locked" or "bolted");
        if (_prompt != near.Prompt)
        {
            _prompt = near.Prompt;
            _words = TextLayout.Create(_prompt, new(_face!, 9) { Color = new(.97f, .95f, .9f, 1) });
            _letter ??= TextLayout.Create("F", new(_face!, 9) { Color = new(.1f, .09f, .08f, 1), Weight = 700 });
        }
        float lead = can ? 24 : 10, width = _words!.Width + lead + 10, x = (hud.Width - width) / 2, y = hud.Height * .8f;
        hud.Panel(new(x, y, width, 20), new(new(.03f, .03f, .035f, .62f), Radius: 6));
        if (can)
        {
            hud.Panel(new(x + 5, y + 3.5f, 13, 13), new(new(.95f, .9f, .8f, .95f), Radius: 3));
            hud.Text(_letter!, x + 11.5f - _letter!.Width / 2, y + 10 - _letter.Height / 2);
        }
        hud.Text(_words, x + lead, y + 10 - _words.Height / 2);
        hud.AppendTo(scene);
    }
}
