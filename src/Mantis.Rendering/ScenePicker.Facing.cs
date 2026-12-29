using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// How one opaque draw stands to the camera, in pixels of the picture. In Through the nearest surface shows its back and
/// is left out, so one looks through it. In Averted it is drawn, but its normals point away, so it is lit from the wrong
/// side. X and Y are the middle of the Through pixels, or of the Averted ones without any.
/// </summary>
internal sealed record PickFacing(PickObject Object, int Seen, int Through, int Averted, int X, int Y);

public static partial class ScenePicker
{
    /// <summary>
    /// Look at every opaque surface nearest to the camera and count which show their backs. Draws that blend, skies, masks
    /// and interfaces do not count. Shader displacement is ignored, as in <see cref="Pick"/>.
    /// </summary>
    internal static PickFacing[] Facing(Scene scene, int width, int height)
    {
        Validate(scene, width, height);
        var found = new Dictionary<int, (int Instance, int Seen, int Through, int Averted, long X, long Y, long AwayX, long AwayY)>();
        var walk = new Walk(scene, width, height, 0, 0, width, height, solid: true);
        walk.Run();
        for (int i = 0; i < width * height; i++)
        {
            if (walk.Nearest(i) is not { } hit) continue;
            var sum = found.GetValueOrDefault(hit.Draw);
            sum.Instance = hit.Instance;
            int x = i % width, y = i / width;
            if (hit.Back) (sum.Through, sum.X, sum.Y) = (sum.Through + 1, sum.X + x, sum.Y + y);
            else
            {
                sum.Seen++;
                if (hit.Averted) (sum.Averted, sum.AwayX, sum.AwayY) = (sum.Averted + 1, sum.AwayX + x, sum.AwayY + y);
            }
            found[hit.Draw] = sum;
        }
        var objects = new Dictionary<(int, int, int), PickObject>();
        return [.. found.OrderBy(f => f.Key).Select(f =>
        {
            var s = f.Value;
            var (x, y, count) = s.Through > 0 ? (s.X, s.Y, s.Through) : (s.AwayX, s.AwayY, Math.Max(1, s.Averted));
            return new PickFacing(Describe(scene, null, f.Key, s.Instance, WorldStage, objects), s.Seen, s.Through, s.Averted, (int)(x / count), (int)(y / count));
        })];
    }

    /// <summary>
    /// Where the solid surfaces of a small picture are, and whether one could stand on them. Null shows the sky or nothing.
    /// It is what somebody who looks at the picture knows about the way ahead.
    /// </summary>
    internal static (Vector3 At, bool Level)?[] Seen(Scene scene, int width, int height)
    {
        Validate(scene, width, height);
        var walk = new Walk(scene, width, height, 0, 0, width, height, solid: true);
        walk.Run();
        return [.. Enumerable.Range(0, width * height).Select(walk.Standing)];
    }
}
