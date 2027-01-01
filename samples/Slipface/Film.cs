using System.Globalization;
using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A camera beside the truck, for pictures and films. A shipped game never sets it.
///   SLIP_EYE=right,up,ahead:right,up,ahead:degrees  look from one point to another one, in meters from the middle of the truck
///   SLIP_EYE=...:degrees&gt;...:degrees@60-240  move from the first picture to the second one between two ticks. For sequences
/// The instruments are off meanwhile.
/// </summary>
internal static class Film
{
    private static readonly string[] Path = Environment.GetEnvironmentVariable("SLIP_EYE")?.Split('>', '@') ?? [];
    private static readonly float[][] Shots = [.. Path.Where(p => p.Contains(':')).Select(p => Numbers(p, ',', ':'))];
    private static readonly float[] Ticks = Path.Length == 3 ? Numbers(Path[2], '-') : [0, 1];

    public static bool On => Shots.Length > 0;

    public static CameraPose Camera(ProjectGame game, float blend, double tick)
    {
        float t = Land.Smooth(((float)tick - Ticks[0]) / (Ticks[1] - Ticks[0]));
        float[] first = Shots[0], last = Shots[^1], shot = [.. first.Zip(last, (a, b) => PortableMath.Lerp(a, b, t))];
        var truck = game.Pose(0, blend);
        var ahead = Vector3.Normalize(Vector3.Transform(Vector3.UnitZ, truck.Rotation) with { Y = 0 });
        Vector3 At(int i) => truck.Position + new Vector3(-ahead.Z, 0, ahead.X) * shot[i] + Vector3.UnitY * shot[i + 1] + ahead * shot[i + 2];
        var eye = At(0);
        eye.Y = MathF.Max(eye.Y, game.Loose.Surface.Height(eye.X, eye.Z) + .3f);
        return new(eye, At(3), shot[6] * MathF.PI / 180);
    }

    private static float[] Numbers(string text, params char[] between) => [.. text.Split(between).Select(n => float.Parse(n, CultureInfo.InvariantCulture))];
}
