using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    public override string Title => "Pelagic";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick >= 1440;
    public override Replay<GameInput> Replay { get; } = new([new(1440, GameInput.None)]);
    private Shot _shot;
    private Reef? _reef;

    protected override void OnReset() => _shot = Shot.At(0);

    protected override void OnTick(GameInput input)
    {
        _shot = Shot.At(Tick);
        if (Tick % 240 == 0) Emit(new("wingbeat", "manta"));
        if (IsComplete) Emit(new("returned", "manta"));
    }

    private static float Q(float value) => MathF.Round(value, 3);
    public override JsonObject State => new()
    {
        ["manta"] = new JsonObject
        {
            ["x"] = Q(_shot.Center.X), ["y"] = Q(_shot.Center.Y), ["z"] = Q(_shot.Center.Z),
            ["yaw"] = Q(_shot.Yaw), ["roll"] = Q(_shot.Roll), ["phase"] = Q(_shot.Phase), ["blend"] = Q(_shot.Blend)
        },
        ["camera"] = new JsonObject
        {
            ["x"] = Q(_shot.Eye.X), ["y"] = Q(_shot.Eye.Y), ["z"] = Q(_shot.Eye.Z)
        }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_reef ??= new()).Draw(Shot.At(TickAt(blend)), aspect);
}

// Use one absolute clock for the animal, camera and current. The last frame joins the first.
internal readonly record struct Shot(float Angle, float Phase, float Blend, Vector3 Center, Vector3 Eye,
    float Yaw, float Roll, float Pitch)
{
    public static Shot At(double tick)
    {
        double a = tick % 1440 * (Math.Tau / 1440);
        double phase = tick % 240 / 60d;
        double beat = phase * Math.PI / 2;
        double radius = 8.6 + .47 * Math.Sin(2 * a);
        double x = radius * Math.Cos(a), z = radius * Math.Sin(a);
        double swell = 5.34 + .81 * Math.Sin(a - .28);
        double y = swell + .135 * Math.Cos(beat + .8);
        double elevation = .295 + .245 * Math.Cos(2 * a + .5) - .245 * Math.Sin(a);
        double orbit = .49 - .19 * Math.Sin(2 * a);
        double distance = 8.74 + .13 * Math.Cos(2 * a + .69) - .64 * Math.Cos(a) + .34 * Math.Sin(2 * a - .2);
        var eye = new Vector3((float)(x + distance * Math.Cos(elevation) * Math.Sin(orbit)),
            (float)(swell + distance * Math.Sin(elevation)), (float)(z + distance * Math.Cos(elevation) * Math.Cos(orbit)));
        return new((float)a, (float)phase, (float)(.67 + .31 * Math.Cos(2 * a + .32)),
            new((float)x, (float)y, (float)z), eye, (float)-a, (float)(.155 + .129 * Math.Sin(a * 3)),
            (float)(-.098 * Math.Cos(a - .28) + .052 * Math.Sin(beat)));
    }
}
