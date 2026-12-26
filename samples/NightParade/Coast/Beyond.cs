using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>An island in the haze, right behind the red gate for whoever comes from the pier. It goes away as one comes nearer, and by night a light burns on it, until one sails out to it.</summary>
internal static class Beyond
{
    private static readonly Vector3 Lies = new(640, Island.Isle.Sea, 1500);
    private static readonly Look Stone = new("ash", default) { Plain = new(new(.10f, .105f, .10f, 1), 0, 1) }, Wood = new("ash", default) { Plain = new(new(.022f, .036f, .024f, 1), 0, 1) }, Fire = new("ash", default) { Plain = new(new(1, .62f, .28f, 1), 0, 1) { Emissive = new(26, 12, 4) } };
    private static float Bump(float x, float z, float wide, float deep, float steep) { float r = Sqrt(x * x / (wide * wide) + z * z / (deep * deep)); return MathF.Max(0, 1 - Pow(r, steep)); }
    private static float High(float x, float z) => 96 * Pow(Bump(x + 70 + .3f * z, z, x < -70 ? 92 : 175, 110, x < -70 ? 1.9f : 1.05f), .9f) + 40 * Bump(x - 138, z - 10, 78, 70, 1.9f) + 9 * Maker.Wave(x * .03f, z * .03f, 4711) - 8;
    /// <summary>One hump with a steep side to the south and a low neck to a second one, and a needle of rock beside it.</summary>
    private static readonly House Shape = new("coast-beyond", (m, _, _) =>
    {
        // The rock below, and the wood that stands on it as one ragged roof.
        m.Sheet(Stone, (u, v) => { float x = (u - .5f) * 460, z = (v - .5f) * 260; return new(x, High(x, z) - 5 + 3 * Maker.Wave(x * .11f, z * .11f, 4712), z); }, 90, 46, Vector3.UnitY, (u, v) => new(u * 20, v * 12));
        m.Sheet(Wood, (u, v) => { float x = (u - .5f) * 460, z = (v - .5f) * 260, h = High(x, z), grows = Easing.Smooth((h - 17 - 9 * Maker.Wave(x * .05f, z * .05f, 4713)) / 7); return new(x, h - 9 + grows * (12 + 9 * Pow(.5f + .5f * Maker.Wave(x * .31f, z * .31f, 4714), 2)), z); }, 190, 80, Vector3.UnitY, (u, v) => new(u * 60, v * 36));
        m.Sheet(Stone, (u, v) => { float r = 13 * (1 - Pow(v, 2.4f)) + 2.5f * Maker.Wave(u * 9, v * 5, 4715) * (1 - v), a = u * Tau; return new(-232 + r * Cos(a) + 6 * v, -4 + 40 * v, 24 + r * Sin(a)); }, 14, 12, Vector3.UnitY, (u, v) => new(u, v), null, (u, v, n) => { var o = new Vector3(Cos(u * Tau), 0, Sin(u * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; });
    }, 260), Light = new("coast-beyond-light", (m, _, _) => m.Box(Fire, new(1.7f, 1.4f, 1.7f), Vector3.Zero), 2);
    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Shape, Light]) yield return () => { while (house.Ahead()) { } }; }

    internal static void Draw(Canvas canvas, ProjectGame w)
    {
        // It is seen from the water and its shore, and always from as far.
        if (canvas.Eye.Z < 560 || canvas.Eye.X is < -480 or > 700) return; var at = Lies + .93f * Exact.Flat(canvas.Eye - DryStep.Middle); var turn = Matrix4x4.CreateRotationY(.82f) * Matrix4x4.CreateTranslation(at);
        Shape.Draw(canvas, turn, RenderPass.Color, moves: true);
        if (w.Hour is > 19.5f or < 4.2f && canvas.Eye.Z < 790) Light.Draw(canvas, Matrix4x4.CreateTranslation(-104, High(-104, -76) + 7, -78) * turn, RenderPass.Color, moves: true);
    }
}
