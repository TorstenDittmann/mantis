using static MantisProject.Finishing;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    public override string Title => "Ornithopter";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= Pose.Length;
    public override Replay<GameInput> Replay { get; } = new([new(Pose.Length, GameInput.None)]);
    private Pose _pose;
    private Workshop? _display;

    protected override void OnReset() => _pose = Pose.At(0);
    protected override void OnTick(GameInput input)
    {
        _pose = Pose.At(Tick);
        if (Tick % 120 == 0) Emit(new("revolution", "crank"));
        if (IsComplete) Emit(new("returned", "studio"));
    }

    public override JsonObject State => new()
    {
        ["crank"] = new JsonObject
        {
            ["angle"] = Round(_pose.Front.Crank, 4),
            ["forewing"] = Round(_pose.Front.Fold, 4), ["hindwing"] = Round(_pose.Rear.Fold, 4)
        },
        ["studio"] = new JsonObject { ["rotation"] = Round(_pose.Rotation, 4) },
        ["camera"] = new JsonObject
        {
            ["x"] = Round(_pose.Eye.X, 4), ["y"] = Round(_pose.Eye.Y, 4), ["z"] = Round(_pose.Eye.Z, 4)
        }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_display ??= new()).Draw(Pose.At(TickAt(blend)), aspect);
}

internal readonly record struct Pose(Vector3 Eye, Drive Front, Drive Rear, float Rotation)
{
    public const int Length = 960;
    public static Pose At(double tick)
    {
        // At half-time the camera and all the machinery return to their original poses.
        // Only the environment differs, by exactly a half turn.
        double orbit = tick % 480 * (Math.Tau / 480);
        // A single smooth arc lets the alternating strokes read against the fixed dial.
        var (s, c) = Math.SinCos(orbit);
        var eye = new Vector3((float)(2.15 * s), (float)(.24 + .58 * c), (float)(12.12 - .22 * s * s));
        float a = (float)(tick % 120 * (Math.Tau / 120) + Math.PI / 2);
        return new(eye, Drive.From(a, .8f, false), Drive.From(-a + PI / 24, .32f, true),
            (float)(tick % Length * (Math.Tau / Length)));
    }
}

// Each wheel carries two diametrically opposite crank pins. Mirror the rocker in X
// and its crank pin in XY, so the length constraint is identical on the two sides.
internal readonly record struct Drive(float Crank, float Fold, float Height, Vector3 Offset)
{
    public const float HingeX = .40f, HingeZ = .16f, Radius = .284f, RodLength = .765f;
    public Vector3 Hinge(int side) => new(side * HingeX, Height, HingeZ);
    public Vector3 Hub => new(0, Height, .57f);
    public Vector3 Pin(int side) => Hub + side * Offset;
    public Vector3 Link(int side) => Hinge(side) + Radius * new Vector3(side * Cos(Fold), 0, Sin(Fold));

    public static Drive From(float crank, float height, bool rear)
    {
        float pinAngle = crank + (rear ? PI / 2 : 0);
        var offset = new Vector3(.076f * Cos(pinAngle), .076f * Sin(pinAngle), 0);
        var d = offset + new Vector3(-HingeX, 0, .57f - HingeZ);
        // Solve |hinge + rotated arm - pin| = rod length in the XZ plane.
        float projection = (d.LengthSquared() + Radius * Radius - RodLength * RodLength) /
            (2 * Radius * Sqrt(d.X * d.X + d.Z * d.Z));
        float angle = Atan2(d.Z, d.X) - Acos(Math.Clamp(projection, -1, 1));
        return new(crank, angle, height, offset);
    }
}

internal sealed partial class Workshop
{
    private static readonly Vector3 Sun = Vector3.Normalize(new(-.73f, .66f, .41f));
    private readonly Matrix4x4 _shadow = Lighting.DirectionalShadow(Vector3.Zero, Sun, 9);
    private readonly EnvironmentMap _studio;
    private readonly Scene _scene = new()
    {
        HdrExposure = -.49f,
        Grading = new ColorGrading(Contrast: 1.01f, Saturation: 1) { DarkHue = .35f }
    };
    private readonly WingPair _fore, _hind;
    private readonly Assembly _wheels, _rods, _jewels;

    public Workshop()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        _studio = assets.Environment("studio");
        InstallCase(Dress(assets.Scene("dial"), "brass", .5f));
        Dress(assets.Scene("automaton"), "brass", .25f).AppendTo(_scene);
        _wheels = new(_scene, Dress(assets.Scene("wheel"), "cast", .15f), 2);
        _rods = new(_scene, Dress(assets.Scene("rod"), "brushed", .2f), 4);
        _jewels = new(_scene, assets.Scene("ocellus"), 4);
        _fore = new(_scene, fore: true);
        _hind = new(_scene, fore: false);
    }

    public Scene Draw(Pose pose, float aspect)
    {
        // Track a point between the insect and the dial. Tracking the foremost
        // gears alone lifts the top bezel right against the edge at high angles.
        var camera = new CameraPose(pose.Eye, new(0, 0, -.93f), Min(1.65f, Max(.434f, 2 * Atan(.376f / aspect))));
        _scene.ViewProjection = camera.ViewProjection(aspect, .28f, 48);
        _scene.Lighting = new(_shadow, new(pose.Eye, 0), new(Sun, 1), default, default);
        _scene.Environment = new EnvironmentLighting(_studio, pose.Rotation, 1);
        Move(pose.Front, _fore, pose.Eye, crank: 0);
        Move(pose.Rear, _hind, pose.Eye, crank: 1);
        return _scene;
    }
}
