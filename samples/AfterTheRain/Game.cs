using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

namespace MantisProject;

/// <summary>
/// After the Rain. Walk down a wet street at night, past a row of lanterns, light the one that the rain put out
/// and go on to the gate tower. The same recorded walk runs after the rain, in rain, in mist and on dry stone.
/// The seed picks the condition.
/// </summary>
public sealed class ProjectGame : CommandGame
{
    private const float Dt = 1f / TicksPerSecond;
    public const float StartZ = 1.2f;
    /// <summary>The visit ends this long after the traveller reaches the passage under the tower.</summary>
    private const int Rest = 150;
    private static readonly Vector3 Start = Street.At(0, StartZ), Body = new(.26f, .88f, .26f);

    /// <summary>The follow camera, then fixed ones close to the paving: at the start, at the bend and before the tower.</summary>
    private static readonly (string Name, CameraRig Rig, Vector3 Aim)[] Cameras =
    [
        ("follow", new CameraRig { PivotOffset = new(0, 1.4f, 0), Distance = 3, Shoulder = new(-.45f, .05f), FieldOfView = .95f, MinPitch = -.9f, MaxPitch = 1.1f, Radius = .16f, Far = 400 }, default),
        ("start", CameraRig.Fixed(Street.At(-1.5f, 6.4f, .55f), .9f), Street.At(.3f, -12, 1.75f)),
        ("bend", CameraRig.Fixed(Street.At(-1.6f, -50.2f, .42f), .8f), Street.At(.2f, -36, 1.5f)),
        ("tower", CameraRig.Fixed(Street.At(-1.4f, -52.5f, .7f), .95f), new(.2f, 3.2f, -62))
    ];

    private readonly CharacterMotor _start = new(Start, Body);
    private readonly Animator _animator = Traveller.Graph.CreateAnimator();
    // The picture blends the joints of the last two ticks in a pose of its own.
    private readonly SkinPose _drawn = Traveller.Model.CreatePose(SkinningMode.Gpu);
    private Bone[] _bonesBefore = new Bone[Traveller.Model.Bones.Count], _bones = new Bone[Traveller.Model.Bones.Count];
    private readonly CameraDirector _camera;
    private CharacterMotor _motor;
    private View? _view;
    private (Mesh Mesh, RenderPass Passes)[]? _figure;
    private Hud? _hud;
    private Typeface? _face;
    private TextLayout? _words, _letter;
    private float _yaw, _pitch, _heading, _headingBefore, _stride;
    private Vector3 _shown, _shownBefore;
    private int _condition, _bookmark, _cuts, _passed, _litTick, _gateTick;
    private bool _fixed;

    public ProjectGame()
    {
        _motor = _start;
        _camera = new(Cameras[0].Rig, new(Start), 0, 0, CameraProbes.Boxes(Street.Solids));
        Audio[AudioGroup.Ambience] = .8f;
    }

    public override string Title => "After the Rain";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Light the lantern";
    public override bool IsComplete => _gateTick > 0 && Tick >= _gateTick + Rest;
    public override Replay<PlayerCommand> CommandReplay { get; } = Route.Record();
    private Night Weather => Night.All[_condition];

    protected override void OnReset()
    {
        _motor = new(Start, Body);
        _animator.Reset();
        _yaw = _heading = _headingBefore = _stride = 0;
        _pitch = -.07f;
        _shown = _shownBefore = Start;
        _condition = Math.Abs(Seed % Night.All.Length);
        _bookmark = _cuts = _passed = _litTick = _gateTick = 0;
        _fixed = false;
        _camera.Look(0, -_pitch);
        _camera.Cut(Cameras[0].Rig, new(Start));
        _animator.Evaluate(_bones);
        _bones.CopyTo(_bonesBefore, 0);
    }

    private static float Ease(float t) => (t = Math.Clamp(t, 0, 1)) * t * (3 - 2 * t);
    private static float Wrap(float a) => a - Tau * Floor((a + PI) / Tau);

    protected override void OnCommand(PlayerCommand command)
    {
        (_shownBefore, _headingBefore) = (_shown, _heading);
        _yaw = command.AbsoluteLook ? (float)command.LookX : _yaw + (float)command.LookX;
        _pitch = Math.Clamp(command.AbsoluteLook ? (float)command.LookY : _pitch + (float)command.LookY, -1, .8f);
        Walk(command);
        if ((command.Pressed & PlayerButtons.Interact) != 0 && Near)
        {
            _litTick = Tick;
            _animator.SetTrigger("reach");
            Emit(new("lit", "lantern", $"{Street.Dark}"));
        }
        bool turned = (command.Pressed & PlayerButtons.Reload) != 0;
        if (turned)
        {
            _condition = (_condition + 1) % Night.All.Length;
            Emit(new("condition", "street", Weather.Name));
        }
        if ((command.Pressed & PlayerButtons.Inventory) != 0) _fixed = !_fixed;
        float z = _motor.Feet.Z;
        int bookmark = !_fixed ? 0 : z > -16 ? 1 : z > -51 ? 2 : 3;
        if (bookmark != _bookmark)
        {
            _bookmark = bookmark;
            turned = true;
            Emit(new("camera", "camera", Cameras[bookmark].Name));
        }
        _camera.Look(-_yaw, -_pitch);
        var (_, rig, aim) = Cameras[_bookmark];
        var focus = _bookmark == 0 ? new CameraFocus(_shown) : new CameraFocus(_shown, aim);
        if (turned)
        {
            _camera.Cut(rig, focus);
            _cuts++;
        }
        else _camera.Tick(focus);
        if (_gateTick > 0 && Tick == _gateTick + Rest) Emit(new("complete", "tower"));
    }

    private void Walk(PlayerCommand command)
    {
        var wish = new Vector3(Sin(_yaw), 0, -Cos(_yaw)) * (float)command.MoveY + new Vector3(Cos(_yaw), 0, Sin(_yaw)) * (float)command.MoveX;
        if (wish.LengthSquared() > 1) wish = Vector3.Normalize(wish);
        var velocity = wish * ((command.Held & PlayerButtons.Sprint) != 0 ? Traveller.RunSpeed : Traveller.WalkSpeed);
        _motor.Move(new(new(velocity.X, velocity.Z), false, false, false), Street.Solids);
        _shown = _motor.Feet;
        var pace = new Vector2(_motor.Velocity.X, _motor.Velocity.Z);
        float target = pace.Length() > .15f && wish != default ? Atan2(pace.X, -pace.Y) : _heading;
        // Standing at the dark lantern, the traveller turns to it.
        if (wish == default && (Near || _litTick > 0 && Tick < _litTick + 80))
            target = Atan2(Street.Flame(Street.Dark).X - _shown.X, _shown.Z - Street.Flame(Street.Dark).Z);
        _heading = Wrap(_heading + Math.Clamp(Wrap(target - _heading), -7 * Dt, 7 * Dt));

        if (pace.Length() > .2f)
        {
            // One footfall every half cycle of the walk or run.
            int last = (int)(_stride * 2);
            _stride += pace.Length() / float.Lerp(Traveller.WalkSpeed, .68f * Traveller.RunSpeed, Math.Clamp((pace.Length() - Traveller.WalkSpeed) / 1.9f, 0, 1)) * Dt;
            if ((int)(_stride * 2) != last) Emit(new("step", "traveller", Dry ? "dry" : "wet"));
        }
        while (_passed < Street.Posts && _shown.Z < Street.PostZ(_passed)) Emit(new("passed", "lantern", $"{_passed++}"));
        if (_gateTick == 0 && _shown.Z < Street.GateFront + 4 && Abs(_shown.X) < 2)
        {
            _gateTick = Tick;
            Emit(new("arrived", "tower"));
        }
        _animator.SetFloat("vz", MathF.Min(pace.Length(), Traveller.RunSpeed));
        _animator.Update(Dt);
        (_bonesBefore, _bones) = (_bones, _bonesBefore);
        _animator.Evaluate(_bones);
    }

    /// <summary>Close enough to the dark lantern to light it.</summary>
    private bool Near => _litTick == 0 && Vector2.Distance(new(_shown.X, _shown.Z), new(Street.Flame(Street.Dark).X, Street.Flame(Street.Dark).Z)) < 1.6f;
    private bool Dry => Weather.Weather == null || new Weather { Shelters = Street.Shelters }.Cover(_shown) > .5f;
    private float Relit(float blend) => _litTick == 0 ? 0 : Ease((float)(TickAt(blend) - _litTick - 24) / 40);

    // ---- Sound

    public override AudioListener Listener
    {
        get
        {
            var pose = _camera.Pose;
            return new(pose.Eye, Vector3.Normalize(Vector3.Cross(Vector3.Normalize(pose.Target - pose.Eye), Vector3.UnitY)));
        }
    }

    private static SpatialSound At(SoundClip clip, Vector3 at, float volume, float reference = 1.5f, float range = 30, float pitch = 1, AudioGroup group = AudioGroup.Effects) =>
        new(clip, at, volume, ReferenceDistance: reference, MaxDistance: range, Pitch: pitch, Group: group);

    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "step" => At(item.Reason == "wet" ? Sounds.Splash : Sounds.Stone, _shown, .5f, pitch: (int)(_stride * 2) % 2 == 0 ? 1 : .93f),
        "lit" => At(Sounds.Strike, Street.Flame(Street.Dark), .7f),
        "arrived" => At(Sounds.Clock, new(0, 6.65f, Street.GateFront), .5f, 6, 60),
        _ => null
    };

    public override void Loops(AudioLoops loops)
    {
        var eye = _camera.Pose.Eye;
        loops.Add("air", At(Sounds.Air, new(eye.X, 8, eye.Z - 2), .4f, 9, 70, group: AudioGroup.Ambience));
        if (Weather.Weather is not { } weather) return;
        float rain = weather.Conditions(Tick + Night.Soak).Rain;
        if (rain > 0) loops.Add("rain", At(Sounds.Rain, new(eye.X, 4, eye.Z), .7f * rain, 5, 60, group: AudioGroup.Ambience));
        loops.Add("gutter", At(Sounds.Gutter, Street.At(-Street.Lane, eye.Z - 1), .5f, 2, 20, group: AudioGroup.Ambience));
    }

    // ---- State and picture

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var eye = _camera.Pose.Eye;
            var state = new JsonObject
            {
                ["traveller"] = new JsonObject { ["x"] = Q(_shown.X), ["z"] = Q(_shown.Z), ["heading"] = Q(_heading), ["dry"] = Dry },
                ["lanterns"] = new JsonObject { ["passed"] = _passed, ["lit"] = Street.Posts - (_litTick > 0 ? 0 : 1), ["shadowsFrom"] = View.ShadowsFrom(_shown.Z) },
                ["street"] = new JsonObject { ["condition"] = Weather.Name },
                ["camera"] = new JsonObject
                {
                    ["name"] = Cameras[_bookmark].Name, ["cuts"] = _cuts, ["x"] = Q(eye.X), ["y"] = Q(eye.Y), ["z"] = Q(eye.Z), ["yaw"] = Q(_yaw), ["pitch"] = Q(_pitch)
                }
            };
            if (Weather.Weather is { } weather)
            {
                var (air, ground) = (weather.Conditions(Tick + Night.Soak), weather.Surfaces(Tick + Night.Soak));
                state["weather"] = new JsonObject { ["rain"] = Q(air.Rain), ["wetness"] = Q(ground.Wetness), ["puddles"] = Q(ground.Puddles) };
            }
            return state;
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
    {
        if (_view == null)
        {
            var files = Assets.Load(typeof(ProjectGame).Assembly);
            _view = new(files);
            _face = new(files.Font("ui"));
        }
        var scene = _view.Draw(new(_condition, (float)(TickAt(blend) / TicksPerSecond), Tick, _camera.PoseAt(blend), _camera.Shot, Relit(blend), _shown.Z), aspect);
        _figure ??= Traveller.Dress(_drawn);
        _drawn.Blend(_bonesBefore, _bones, blend);
        Instance[] here = [new(CreateRotationY(PI - (_headingBefore + Wrap(_heading - _headingBefore) * blend)) *
            CreateTranslation(Vector3.Lerp(_shownBefore, _shown, blend)), Vector4.One)];
        foreach (var (mesh, passes) in _figure) scene.Batches.Add(new(mesh, here) { Passes = passes, Id = "traveller" });
        if (Near && !IsComplete) Prompt(scene, aspect);
        return scene;
    }

    private void Prompt(Scene scene, float aspect)
    {
        var hud = _hud ??= new();
        hud.Begin(aspect);
        _words ??= TextLayout.Create("Light the lantern", new(_face!, 9) { Color = new(.97f, .95f, .9f, 1) });
        _letter ??= TextLayout.Create("F", new(_face!, 9) { Color = new(.1f, .09f, .08f, 1), Weight = 700 });
        float width = _words.Width + 34, x = (hud.Width - width) / 2, y = hud.Height * .8f;
        hud.Panel(new(x, y, width, 20), new(new(.03f, .03f, .035f, .62f), Radius: 6));
        hud.Panel(new(x + 5, y + 3.5f, 13, 13), new(new(.95f, .9f, .8f, .95f), Radius: 3));
        hud.Text(_letter, x + 11.5f - _letter.Width / 2, y + 10 - _letter.Height / 2);
        hud.Text(_words, x + 24, y + 10 - _words.Height / 2);
        hud.AppendTo(scene);
    }
}
