using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;
using static System.Numerics.Matrix4x4;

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

    public override Scene Draw(bool is3D, float aspect, float yaw) =>
        (_display ??= new()).Draw(_pose, aspect);
}

internal readonly record struct Pose(Vector3 Eye, Drive Front, Drive Rear, float Rotation)
{
    public const int Length = 960;
    public static Pose At(int tick)
    {
        // At half-time the camera and all the machinery return to their original poses.
        // Only the environment differs, by exactly a half turn.
        double orbit = tick % 480 * (Math.Tau / 480);
        var eye = new Vector3((float)(1.92 * Math.Sin(orbit)), (float)(.32 + .72 * Math.Sin(orbit * 2)),
            (float)(11.97 + .21 * Math.Cos(orbit)));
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
    private readonly EnvironmentMap _studio = Softboxes.Bake();
    private readonly Scene _scene = new() { HdrExposure = -.49f };
    private readonly Part _wheel = Wheel();
    private readonly Part _fore = Wing(true);
    private readonly Part _hind = Wing(false);
    private readonly Part _rod = ConnectingRod();
    private readonly int _fixed;

    public Workshop()
    {
        Case().Draw(_scene, Identity, RenderPass.Color);
        Body().Draw(_scene, Identity);
        _fixed = _scene.Batches.Count;
    }

    public Scene Draw(Pose pose, float aspect)
    {
        _scene.Batches.RemoveRange(_fixed, _scene.Batches.Count - _fixed);
        var camera = new CameraPose(pose.Eye, Vector3.Zero, Min(1.65f, Max(.406f, 2 * Atan(.371f / aspect))));
        _scene.ViewProjection = camera.ViewProjection(aspect, .28f, 48);
        _scene.Lighting = new(_shadow, new(pose.Eye, 0), new(Sun, 1), default, default);
        _scene.Environment = new EnvironmentLighting(_studio, pose.Rotation, 1);
        Move(pose.Front, _fore, pose.Eye);
        Move(pose.Rear, _hind, pose.Eye);
        return _scene;
    }

    private void Move(Drive drive, Part wing, Vector3 eye)
    {
        _wheel.Draw(_scene, CreateRotationZ(drive.Crank) * CreateTranslation(drive.Hub));
        foreach (int side in Signs)
        {
            var model = CreateScale(side, 1, 1) * CreateRotationY(-side * drive.Fold) * CreateTranslation(drive.Hinge(side));
            var middle = Vector3.Transform(X * 1.67f, model);
            float incidence = Abs(Vector3.Dot(Vector3.Normalize(eye - middle), Vector3.TransformNormal(Z, model)));
            wing.Draw(_scene, model, film: Film(incidence));
            var pin = drive.Pin(side);
            var link = drive.Link(side);
            _rod.Draw(_scene, CreateWorld(pin, pin - link, Y));
        }
    }
}
