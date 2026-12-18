using static MantisProject.Finishing;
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
    private CameraTrack _shot;
    private Stage? _stage;

    public override string Title => "Astrolabe";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= CameraTrack.Length;
    public override Replay<GameInput> Replay { get; } = new([new(CameraTrack.Length, GameInput.None)]);

    protected override void OnReset() => _shot = CameraTrack.At(0);
    protected override void OnTick(GameInput input) => _shot = CameraTrack.At(Tick);

    public override JsonObject State => new()
    {
        ["carrier"] = new JsonObject { ["degrees"] = (Tick % CameraTrack.Length) * 360.0 / CameraTrack.Length },
        ["camera"] = new JsonObject
        {
            ["x"] = Round(_shot.Eye.X, 3), ["y"] = Round(_shot.Eye.Y, 3), ["z"] = Round(_shot.Eye.Z, 3)
        }
    };

    public override bool Interpolates => true;

    public override Scene Draw(bool is3D, float aspect, float yaw) => Draw(_shot, aspect);

    // The track is a function of time, so a fractional tick places the camera between
    // the previous and current ticks on displays faster than 60 Hz.
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        Draw(CameraTrack.At(Math.Max(0, Tick - 1 + (double)blend)), aspect);

    private Scene Draw(CameraTrack shot, float aspect) =>
        (_stage ??= new(Dress(Assets.Load(typeof(ProjectGame).Assembly).Scene("clock"), "brass", .4f))).Draw(shot, aspect);
}

internal readonly record struct CameraTrack(Vector3 Eye, Vector3 Aim, float Phase)
{
    public const int Length = 960;

    public static CameraTrack At(double tick)
    {
        double phase = (tick % Length) * (Math.Tau / Length);
        double close = .5 - .5 * Math.Cos(phase);
        double azimuth = .36 * Math.Cos(phase) - .58 * Math.Sin(phase);
        double radius = 4.59 - 2.78 * close * close;
        var eye = new Vector3((float)(radius * Math.Sin(azimuth)),
            (float)(2.36 + .43 * Math.Sin(phase) - 1.23 * close * close), (float)(radius * Math.Cos(azimuth)));
        return new(eye, new(0, 1.29f + .26f * (float)close, 0), (float)phase);
    }
}
